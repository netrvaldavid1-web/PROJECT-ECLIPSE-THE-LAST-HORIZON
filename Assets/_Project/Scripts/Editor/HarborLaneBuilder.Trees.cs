// Podzimní listnaté stromy: šest prefabů se třemi úrovněmi detailu. Kůra je sken (Poly Haven, CC0), listy kreslí tools/textures/leaves.py.
// Geometrii počítá TreeMeshes (návrh Grok 4.7 přes OmniRoute, revize Claude).
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        const string TreeDir = "Assets/_Project/Prefabs/Trees";
        const int TreeVariants = 6;
        const float TreeHeight = 9f;

        static GameObject PlaceTree(Transform parent, Vector3 pos, float height, int seed)
        {
            var rnd = new System.Random(seed);
            int variant = rnd.Next(TreeVariants);
            string path = $"{TreeDir}/Tree_{variant}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) prefab = CreateTree(variant, path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f));
            go.transform.localScale = Vector3.one * (height / TreeHeight);
            return go;
        }

        static GameObject CreateTree(int variant, string path)
        {
            BlockoutMeshCombiner.EnsureFolder(TreeDir + "/Meshes");
            var root = new GameObject($"Tree_{variant}");
            var lods = new LOD[3];
            float[] heights = { .32f, .11f, .012f };
            for (int lod = 0; lod < 3; lod++)
            {
                var (bark, leaves) = TreeMeshes(500 + variant * 17, TreeHeight, lod);
                var a = Part($"Bark_LOD{lod}", bark, BarkMaterial());
                var b = Part($"Leaves_LOD{lod}", leaves, LeafMaterial());
                lods[lod] = new LOD(heights[lod], new Renderer[] { a, b });
            }
            var group = root.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
            var trunk = root.AddComponent<CapsuleCollider>();
            trunk.radius = TreeHeight * .024f; trunk.height = 3f; trunk.center = new Vector3(0f, 1.5f, 0f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;

            MeshRenderer Part(string name, Mesh mesh, Material m)
            {
                AssetDatabase.CreateAsset(mesh, $"{TreeDir}/Meshes/Tree_{variant}_{name}.asset");
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m;
                return r;
            }
        }

        static Material BarkMaterial()
        {
            const string stem = ScanDir + "/S_Bark";
            var m = Mat("Tree_Bark", Color.white, 1f, ScanTexture(stem + "_BC.jpg", false, true));
            ApplyNormalMap(m, ScanTexture(stem + "_N.jpg", true, false));
            m.SetTexture("_MetallicGlossMap", ScanTexture(stem + "_M.png", false, false));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            return m;
        }

        static Material LeafMaterial()
        {
            const string stem = "Assets/_Project/Art/Textures/Trees/S_Leaves";
            var bc = ScanTexture(stem + "_BC.png", false, true);
            var imp = (TextureImporter)AssetImporter.GetAtPath(stem + "_BC.png");
            if (!imp.mipMapsPreserveCoverage)
            {
                imp.alphaIsTransparency = true; imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = .4f;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            var m = Mat("Tree_Leaves", new Color(.92f, .90f, .84f), .22f, bc);
            ApplyNormalMap(m, ScanTexture(stem + "_N.png", true, false));
            m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .4f); m.SetFloat("_Cull", (float)CullMode.Off);
            // normály míří ven z koruny, u odvrácených listů by plochý úhel zrcadlil oblohu
            m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.renderQueue = (int)RenderQueue.AlphaTest;
            return m;
        }
    }
}
#endif
