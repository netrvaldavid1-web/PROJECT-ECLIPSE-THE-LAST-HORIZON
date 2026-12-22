using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.EditorTools
{
    /// <summary>Výsledek <see cref="BlockoutMeshCombiner.Combine"/>.</summary>
    public struct CombineReport
    {
        public int renderersBefore;
        public int renderersDisabled;
        public int combinedObjects;
        public int skippedInteractive;

        public override string ToString() =>
            $"CombineReport: renderersBefore={renderersBefore}, renderersDisabled={renderersDisabled}, " +
            $"combinedObjects={combinedObjects}, skippedInteractive={skippedInteractive}";
    }

    /// <summary>
    /// Sloučí statickou vizuální geometrii pod rootem do meshů po (buňka × materiál).
    /// Originály zůstanou (kolidery, NavMesh), vypne se jen jejich MeshRenderer.
    /// </summary>
    public static class BlockoutMeshCombiner
    {
        public const string CombinedRootName = "CombinedGeometry";

        sealed class Group
        {
            public int cx, cz;
            public Material material;
            public readonly List<CombineInstance> instances = new();
            public readonly List<MeshRenderer> sources = new();
            public long vertices;
        }

        /// <param name="stripSources">True: zdrojové renderery po sloučení odstraní (MeshRenderer + MeshFilter,
        /// prázdné objekty bez potomků celé). Zmenší scénu, ale sloučení pak nejde zopakovat nad stejným rootem.</param>
        public static CombineReport Combine(Transform root, float cellSize = 64f, string meshAssetFolder = null, bool stripSources = false,
            System.Func<Material, float> worldUvTile = null)
        {
            var report = new CombineReport();
            if (root == null) return report;
            if (cellSize < 0.01f) cellSize = 0.01f;

            // 1) Idempotence: zruš předchozí výsledek a vrať viditelnost originálům.
            bool hadPrevious = false;
            var prev = root.Find(CombinedRootName);
            while (prev != null)
            {
                hadPrevious = true;
                Object.DestroyImmediate(prev.gameObject);
                prev = root.Find(CombinedRootName);
            }

            var all = root.GetComponentsInChildren<MeshRenderer>(true);
            if (hadPrevious)
            {
                foreach (var r in all)
                {
                    if (r == null || r.enabled) continue;
                    if (r.gameObject.activeInHierarchy && !IsExcludedByName(r) && !IsInteractive(r.transform, root))
                        r.enabled = true;
                }
            }

            // 2) Sběr a seskupení.
            var groups = new List<Group>();
            var lookup = new Dictionary<(int, int, Material), Group>();

            foreach (var r in all)
            {
                if (r == null) continue;
                report.renderersBefore++;
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (IsExcludedByName(r)) continue;
                if (IsInteractive(r.transform, root)) { report.skippedInteractive++; continue; }

                var mf = r.GetComponent<MeshFilter>();
                var mesh = mf != null ? mf.sharedMesh : null;
                if (mesh == null || !mesh.isReadable) continue;

                var center = r.bounds.center;
                int cx = Mathf.FloorToInt(center.x / cellSize);
                int cz = Mathf.FloorToInt(center.z / cellSize);

                var mats = r.sharedMaterials;
                bool used = false;
                for (int i = 0; i < mats.Length && i < mesh.subMeshCount; i++)
                {
                    var mat = mats[i];
                    if (mat == null) continue;
                    var key = (cx, cz, mat);
                    if (!lookup.TryGetValue(key, out var g))
                    {
                        g = new Group { cx = cx, cz = cz, material = mat };
                        lookup[key] = g;
                        groups.Add(g);
                    }
                    g.instances.Add(new CombineInstance
                    {
                        mesh = mesh,
                        subMeshIndex = i,
                        transform = r.transform.localToWorldMatrix, // přepočte se na origin buňky níže
                    });
                    g.vertices += mesh.vertexCount;
                    if (!g.sources.Contains(r)) g.sources.Add(r);
                    used = true;
                }
                if (used) report.renderersDisabled++; // upraveno níže na unikátní renderery
            }

            // unikátní zdrojové renderery
            var disabledSet = new HashSet<MeshRenderer>();
            foreach (var g in groups) foreach (var s in g.sources) disabledSet.Add(s);
            report.renderersDisabled = disabledSet.Count;

            if (groups.Count == 0) return report;

            // 3) Výstup.
            var combinedRoot = new GameObject(CombinedRootName);
            combinedRoot.transform.SetParent(root, false);
            combinedRoot.transform.localPosition = Vector3.zero;
            combinedRoot.transform.localRotation = Quaternion.identity;
            combinedRoot.transform.localScale = Vector3.one;

            bool saveAssets = !string.IsNullOrEmpty(meshAssetFolder);
            if (saveAssets) EnsureFolder(meshAssetFolder);

            var usedNames = new HashSet<string>();
            var meshes = new List<Mesh>(groups.Count);
            foreach (var g in groups)
            {
                var origin = new Vector3(g.cx * cellSize, 0f, g.cz * cellSize);
                var toLocal = Matrix4x4.Translate(-origin);
                var arr = g.instances.ToArray();
                for (int i = 0; i < arr.Length; i++) arr[i].transform = toLocal * arr[i].transform;

                string baseName = $"Combined_{g.cx}_{g.cz}_{Sanitize(g.material.name)}";
                string name = baseName;
                for (int n = 2; !usedNames.Add(name); n++) name = baseName + "_" + n;

                var mesh = new Mesh { name = name };
                if (g.vertices > 65535) mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(arr, true, true);
                float tile = worldUvTile != null ? worldUvTile(g.material) : 0f;
                if (tile > 0f) { ApplyWorldUVs(mesh, origin, tile); mesh.RecalculateTangents(); }
                mesh.RecalculateBounds();

                // tečny potřebuje jen materiál s normálovou mapou
                if (!HasNormalMap(g.material)) mesh.tangents = null;
                meshes.Add(mesh);
            }

            if (saveAssets) meshes = CombinedMeshSet.Save(meshAssetFolder.TrimEnd('/', '\\').Replace('\\', '/') + "/Meshes.asset", meshes);

            for (int k = 0; k < groups.Count; k++)
            {
                var g = groups[k];
                var mesh = meshes[k];
                string name = mesh.name;
                var origin = new Vector3(g.cx * cellSize, 0f, g.cz * cellSize);
                var go = new GameObject(name);
                go.transform.SetParent(combinedRoot.transform, false);
                go.transform.position = origin;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = g.material;
                mr.shadowCastingMode = g.material.name.StartsWith("M_Window_") && !g.material.name.EndsWith("_Trim")
                    ? ShadowCastingMode.Off : ShadowCastingMode.On; // rámy a skla leží v zapuštění, stín vrhá zeď
                mr.receiveShadows = true;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                report.combinedObjects++;
            }
            GameObjectUtility.SetStaticEditorFlags(combinedRoot, StaticEditorFlags.BatchingStatic);

            foreach (var r in disabledSet) r.enabled = false;
            if (stripSources) StripSources(disabledSet);

            if (saveAssets) AssetDatabase.SaveAssets();
            if (root.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
            return report;
        }

        /// <summary>Odstraní vypnuté zdroje: renderer a filter (meshe mimo assety by jinak zůstaly uložené ve scéně),
        /// a objekt samotný, když mu pak zbyl jen Transform a nemá potomky. Kolize zůstávají.</summary>
        static void StripSources(IEnumerable<MeshRenderer> sources)
        {
            var candidates = new List<GameObject>();
            foreach (var r in sources)
            {
                if (r == null) continue;
                var go = r.gameObject;
                var filter = go.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (filter != null) Object.DestroyImmediate(filter);
                candidates.Add(go);
            }
            foreach (var go in candidates)
                if (go != null && go.transform.childCount == 0 && go.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(go);
        }

/// <summary>Přepočítá UV0 podle světových metrů (1 dlaždice = tile m), aby textura nebyla roztažená
        /// přes různě velké kvádry. Vodorovné plochy: (x, z). Ostatní: u vodorovně podél plochy, v nahoru po ploše
        /// (u střech po spádu), takže řady tašek a břidlic jsou vodorovné.</summary>
        public static void ApplyWorldUVs(Mesh mesh, Vector3 origin, float tile)
        {
            var verts = mesh.vertices;
            var normals = mesh.normals;
            if (normals == null || normals.Length != verts.Length) { mesh.RecalculateNormals(); normals = mesh.normals; }
            var uv = new Vector2[verts.Length];
            float inv = 1f / tile;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = verts[i] + origin, n = normals[i];
                if (Mathf.Abs(n.y) > 0.97f) { uv[i] = new Vector2(p.x, p.z) * inv; continue; }
                var h = new Vector3(n.x, 0f, n.z).normalized;
                var along = new Vector3(-h.z, 0f, h.x);
                var up = (Vector3.up - n * n.y).normalized;       // směr do kopce po ploše
                uv[i] = new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, up)) * inv;
            }
            mesh.uv = uv;
        }

        static bool HasNormalMap(Material m) => m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null;

        static bool IsExcludedByName(Component c) => c.gameObject.name.StartsWith("Leaf");

        /// <summary>True, pokud objekt nebo některý rodič (do rootu, bez něj) nese jinou komponentu než Transform/MeshFilter/MeshRenderer/Collider.</summary>
        static bool IsInteractive(Transform t, Transform root)
        {
            var comps = new List<Component>();
            for (var cur = t; cur != null && cur != root; cur = cur.parent)
            {
                if (cur.name == CombinedRootName) return true;
                cur.GetComponents(comps);
                foreach (var c in comps)
                {
                    if (c == null) return true; // chybějící skript
                    if (c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider) continue;
                    return true;
                }
            }
            return false;
        }

        static string Sanitize(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s)
                sb.Append(char.IsLetterOrDigit(ch) || ch == '-' || ch == '_' ? ch : '_');
            return sb.Length == 0 ? "Mat" : sb.ToString();
        }

        internal static void EnsureFolder(string folder)
        {
            folder = folder.TrimEnd('/', '\\').Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            // složka na disku, kterou databáze ještě nezná: CreateFolder by založil „… 1“, „… 2“ …
            if (Directory.Exists(folder)) { AssetDatabase.ImportAsset(folder); return; }
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
