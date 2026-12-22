// Modely dodané uživatelem (Eclipse_Inbox) a volné skeny F_* (Poly Haven, CC0; tools/inbox/fetch_free.py + import_free.py).
// Převod GLB -> FBX dělá tools/inbox/import_inbox.py, tady vznikají materiály a prefaby.
// Výměna za novější verzi: přidat složku Nazev_vNN do Inboxu, spustit skript, menu Eclipse/Inbox/Rebuild Prefabs
// a pak přestavět město (HarborLaneBuilder.Build + BuildCells), protože barevné varianty laku jsou uložené ve scénách.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.EditorTools
{
    public static class InboxAssets
    {
        public const string Root = "Assets/_Project/Art/Inbox";
        const string MatDir = Root + "/Materials", PrefabDir = "Assets/_Project/Prefabs/Inbox";

        [Serializable] sealed class MatInfo { public string name, @base, tex; public float[] color; public float metallic, smoothness, alpha; public bool ao; }
        [Serializable] sealed class ModelInfo { public string name, paint; public MatInfo[] materials; }

        /// <summary>Hotový prefab, nebo null (pak se použije náhradní geometrie z primitiv).</summary>
        public static GameObject Prefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");

        /// <summary>Rozměry kolize prefabu (x šířka, y výška, z délka).</summary>
        public static Vector3 Size(string name)
        {
            var p = Prefab(name);
            return p != null && p.TryGetComponent(out BoxCollider b) ? b.size : Vector3.zero;
        }

        /// <summary>Vloží instanci prefabu (scéna neukládá geometrii modelu).</summary>
        public static GameObject Place(string name, Transform parent, Vector3 pos, float yaw, StaticEditorFlags flags)
        {
            var prefab = Prefab(name);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            GameObjectUtility.SetStaticEditorFlags(go, flags);
            return go;
        }

        /// <summary>Barvy laku (sRGB). Neutrální textura má střední odraz 0,6, proto se barva při použití dělí.</summary>
        static readonly (string id, Color color)[] Paints =
        {
            ("White", new Color(.80f, .80f, .77f)), ("Silver", new Color(.56f, .58f, .60f)), ("Graphite", new Color(.20f, .21f, .23f)),
            ("Navy", new Color(.10f, .16f, .30f)), ("Maroon", new Color(.36f, .09f, .09f)), ("Forest", new Color(.12f, .24f, .17f)),
            ("Beige", new Color(.66f, .59f, .45f)), ("Rust", new Color(.46f, .20f, .11f)),
        };
        public static int PaintCount => Paints.Length;

        /// <summary>Přebarví lak instance; index mimo rozsah nechá původní barvu modelu.</summary>
        public static void Repaint(GameObject instance, int paint)
        {
            if (instance == null || paint < 0 || paint >= Paints.Length) return;
            foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    var alt = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{mats[i].name}_{Paints[paint].id}.mat");
                    if (alt == null) continue;
                    mats[i] = alt; changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static void BuildPaints(MatInfo i)
        {
            var neutral = Tex(i.tex + "_BCneutral", true, false);
            foreach (var (id, color) in Paints)
            {
                string path = $"{MatDir}/IN_{i.name}_{id}.mat";
                painted.Add($"{i.name}_{id}");
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(done[i.name]); AssetDatabase.CreateAsset(m, path); }
                else m.CopyPropertiesFromMaterial(done[i.name]);
                var lin = color.linear / 0.6f; lin.a = 1f;
                for (int c = 0; c < 3; c++) lin[c] = Mathf.Min(1f, lin[c]);
                m.SetColor("_BaseColor", lin.gamma);
                m.SetTexture("_BaseMap", neutral);
                EditorUtility.SetDirty(m);
            }
        }

        static readonly Dictionary<string, Material> done = new();
        static readonly HashSet<string> painted = new();

        [MenuItem("Eclipse/Inbox/Rebuild Prefabs")]
        public static void RebuildMenu() => Debug.Log(Rebuild());

        public static string Rebuild()
        {
            Directory.CreateDirectory(MatDir); Directory.CreateDirectory(PrefabDir);
            AssetDatabase.Refresh();
            var log = new List<string>();
            done.Clear(); painted.Clear();
            foreach (string json in Directory.GetFiles(Root + "/Models", "*.json"))
            {
                var info = JsonUtility.FromJson<ModelInfo>(File.ReadAllText(json));
                string fbx = $"{Root}/Models/{info.name}.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.isReadable = false; importer.addCollider = false;
                importer.importTangents = ModelImporterTangents.CalculateMikk;
                foreach (var mi in info.materials)
                {
                    if (!done.TryGetValue(mi.name, out var mat)) done[mi.name] = mat = BuildMaterial(mi);
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mi.name), mat);
                }
                if (!string.IsNullOrEmpty(info.paint)) BuildPaints(Array.Find(info.materials, x => x.name == info.paint));
                importer.SaveAndReimport();
                log.Add(BuildPrefab(info.name, fbx));
            }
            // materiály starších verzí modelů (jen naše generované IN_*)
            foreach (string path in Directory.GetFiles(MatDir, "IN_*.mat"))
            {
                string id = Path.GetFileNameWithoutExtension(path).Substring(3);
                if (!done.ContainsKey(id) && !painted.Contains(id)) AssetDatabase.DeleteAsset(path.Replace('\\', '/'));
            }
            AssetDatabase.SaveAssets();
            return $"materiály {done.Count}\n" + string.Join("\n", log);
        }

        static Material BuildMaterial(MatInfo i)
        {
            string path = $"{MatDir}/IN_{i.name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.CopyPropertiesFromMaterial(new Material(m.shader)); // čistý stav (verze modelu mohla změnit průhlednost i mapy)
            m.SetOverrideTag("RenderType", ""); m.SetShaderPassEnabled("DepthOnly", true);
            m.SetColor("_BaseColor", new Color(i.color[0], i.color[1], i.color[2], i.alpha));
            m.SetFloat("_Metallic", i.metallic);
            m.SetFloat("_Smoothness", i.smoothness);
            if (!string.IsNullOrEmpty(i.tex))
            {
                m.SetTexture("_BaseMap", Tex(i.tex + "_BC", true, false));
                if (File.Exists(TexPath(i.tex + "_N")))
                { m.SetTexture("_BumpMap", Tex(i.tex + "_N", false, true)); m.EnableKeyword("_NORMALMAP"); }
                m.SetTexture("_MetallicGlossMap", Tex(i.tex + "_MS", false, false)); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                if (i.ao) { m.SetTexture("_OcclusionMap", Tex(i.tex + "_MS", false, false)); m.EnableKeyword("_OCCLUSIONMAP"); }
                m.SetFloat("_Smoothness", 1f);
            }
            if (i.alpha < 0.99f)
            {
                m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetOverrideTag("RenderType", "Transparent"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetShaderPassEnabled("DepthOnly", false);
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        // modely ze skenů (tools/inbox/import_free.py) mají barvu a normálu v JPG
        static string TexPath(string name) => File.Exists($"{Root}/Textures/{name}.jpg") ? $"{Root}/Textures/{name}.jpg" : $"{Root}/Textures/{name}.png";

        static Texture2D Tex(string name, bool srgb, bool normal)
        {
            string path = TexPath(name);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) { Debug.LogError("Chybí textura " + path); return null; }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != type || ti.sRGBTexture != srgb || ti.maxTextureSize != 1024)
            {
                ti.textureType = type; ti.sRGBTexture = srgb; ti.maxTextureSize = 1024;
                ti.anisoLevel = 4; ti.alphaIsTransparency = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static string BuildPrefab(string name, string fbx)
        {
            var root = new GameObject(name);
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
                // LODGroup z importu FBX nahradíme vlastním (hranice podle velikosti předmětu)
                if (model.TryGetComponent(out LODGroup auto)) UnityEngine.Object.DestroyImmediate(auto);
                var lods = new List<LOD>();
                float size = 0f;
                Bounds b = default;
                for (int i = 0; i < 3; i++)
                {
                    var r = Array.Find(model.GetComponentsInChildren<MeshRenderer>(), x => x.name.EndsWith("_LOD" + i));
                    if (r == null) return name + ": CHYBÍ LOD" + i;
                    if (i == 0) { b = r.bounds; size = Mathf.Max(b.size.x, b.size.y, b.size.z); }
                    if (i > 0 && size < 1f) r.shadowCastingMode = ShadowCastingMode.Off;
                    float h = i == 0 ? 0.22f : i == 1 ? 0.07f : 0.012f;
                    lods.Add(new LOD(h, new Renderer[] { r }));
                }
                var group = root.AddComponent<LODGroup>();
                group.SetLODs(lods.ToArray()); group.RecalculateBounds();
                var box = root.AddComponent<BoxCollider>();
                box.center = b.center; box.size = b.size;
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{name}.prefab");
                return $"{name}: {b.size.x:F2} x {b.size.y:F2} x {b.size.z:F2} m, spodek {b.min.y:F3}";
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
