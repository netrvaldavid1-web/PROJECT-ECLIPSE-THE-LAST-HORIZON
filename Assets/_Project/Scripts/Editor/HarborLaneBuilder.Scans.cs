// Fotoskenované materiály (Poly Haven, CC0): povrchy ulic/střech a zdí.
// Textury generují tools/textures/surfaces.py.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        const string ScanDir = "Assets/_Project/Art/Textures/Scans";

        /// <summary>Velikost dlaždice skenu v metrech podle údajů Poly Haven; 0 = druh nemá sken.</summary>
        static float ScanTile(string kind) => kind switch
        {
            "Asphalt" => 4f, "Pavement" => 1.8f, "StonePaving" => 1.8f, "Cobble" => 2f, "Courtyard" => 3.1f,
            "QuayConcrete" => 3f, "Roof_Slate" => 8f, "Roof_Terracotta" => 2.5f, "Roof_Warehouse" => 2.7f,
            "Wood" => 2f, "Warehouse" => 2f, "ShelterFloor" or "WorkshopFloor" or "PharmacyFloor" => 3f,
            "Roof" => 3f, "UH_Lawn" => 2f, "Facade_Trim" or "DT_Stone" or "Window_Trim" => 3.2f, "DT_Plinth" => 2.71f,
            _ => kind.StartsWith("Wall_Brick") || kind.StartsWith("Wall_Stone") ? 3f
                : kind.StartsWith("Wall_Render") ? 3.2f : kind.StartsWith("Wall_Panel") ? 2.71f : 0f
        };

        static string ScanFile(string kind) => kind switch
        {
            "UH_Lawn" => "Lawn", "Facade_Trim" or "DT_Stone" or "Window_Trim" => "Wall_Render_Plaster",
            "Wood" => "Planks", "Warehouse" => "Corrugated", "ShelterFloor" or "WorkshopFloor" or "PharmacyFloor" => "QuayConcrete",
            "DT_Plinth" => "Wall_Panel_Podium", _ => kind
        };

        /// <summary>Nastaví materiálu povrchu fotoskenované textury a shader reagující na déšť. False = druh nemá sken.</summary>
        static bool ApplyScan(Material m, string kind)
        {
            if (ScanTile(kind) <= 0f) return false;
            string file = ScanFile(kind), stem = $"{ScanDir}/S_{file}";
            bool wall = file.StartsWith("Wall_");
            var bc = ScanTexture(stem + "_BC.jpg", false, true);
            if (bc == null) return false;
            var shader = Shader.Find("Eclipse/Ground");
            if (shader == null) throw new System.InvalidOperationException("Chybí shader Eclipse/Ground.");
            m.shader = shader;
            if (wall) stem = stem.Substring(0, stem.LastIndexOf('_')); // normály a maska jsou pro všechny barvy zdi společné
            bool roof = kind.StartsWith("Roof");
            bool pattern = roof || wall && !file.StartsWith("Wall_Render") || kind is "Wood" or "Warehouse" or "Pavement" or "StonePaving" or "Cobble" or "Courtyard"; // spáry se nesmí míchat
            m.SetTexture("_BaseMap", bc);
            m.SetColor("_BaseColor", Color.white); // barva je zapečená v textuře
            m.SetTexture("_BumpMap", ScanTexture(stem + "_N.jpg", true, false));
            m.SetFloat("_BumpScale", 1f);
            m.SetTexture("_MetallicGlossMap", ScanTexture(stem + "_M.png", false, false)); // R kov, G AO, B výška, A hladkost
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_DetailAlbedoMapScale", pattern ? 0f : 1f);
            m.SetFloat("_DetailNormalMapScale", roof || wall || kind is "UH_Lawn" or "Wood" or "Warehouse" || kind.EndsWith("Floor") ? 0f : kind == "Asphalt" ? .6f : .4f);
            return true;
        }

        /// <summary>Zeď z fotoskenu v reálném měřítku (Brick, Stone, Render, Panel); okna staví BuildFacade jako geometrii.</summary>
        static Material WallMat(string wallKind, string colorName)
        {
            string name = $"Wall_{wallKind}_{colorName}";
            if (!File.Exists($"{ScanDir}/S_{name}_BC.jpg"))
                throw new FileNotFoundException($"Chybí textura S_{name}_BC.jpg – spusť tools/textures/surfaces.py.");
            return Mat(name, Color.white);
        }

        const float SignAspect = 4096f / 3f / (2048f / 8f); // atlas 3 × 8 cedulí

        /// <summary>Osadí na čelo výlohy ceduli z atlasu ShopSigns (tools/textures/signs.py) bez zkreslení písma.</summary>
        static void PlaceShopSign(Transform parent, Vector3 center, Vector3 outward, float width, float height, int seed)
        {
            const string dir = "Assets/_Project/Art/Textures/Signs/ShopSigns";
            var m = Mat("ShopSigns", Color.white, 1f, ScanTexture(dir + "_BC.png", false, true));
            m.SetTexture("_MetallicGlossMap", ScanTexture(dir + "_MS.png", false, false));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            float h = Mathf.Min(height, width / SignAspect), w = h * SignAspect;
            int cell = new System.Random(seed).Next(24);
            float u = cell % 3 / 3f, v = cell / 3 / 8f, pad = .002f;
            Vector3 right = Vector3.Cross(outward, Vector3.up).normalized; // vpravo při pohledu z ulice
            var mesh = new Mesh { name = "ShopSign" };
            Vector3 r = right * (w * .5f), t = Vector3.up * (h * .5f);
            mesh.vertices = new[] { -r - t, r - t, r + t, -r + t };
            mesh.normals = new[] { outward, outward, outward, outward };
            mesh.uv = new[] { new Vector2(u + pad, v + pad), new Vector2(u + 1f / 3f - pad, v + pad), new Vector2(u + 1f / 3f - pad, v + 1f / 8f - pad), new Vector2(u + pad, v + 1f / 8f - pad) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            if (Vector3.Dot(Vector3.Cross(mesh.vertices[2] - mesh.vertices[0], mesh.vertices[1] - mesh.vertices[0]), outward) < 0f)
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var go = new GameObject("ShopSign");
            go.transform.SetParent(parent, false);
            go.transform.position = center + outward * .012f;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
        }

        /// <summary>Mraky z fotografií oblohy (tools/textures/clouds.py), lineární data ve 4K.</summary>
        internal static Texture2D CloudMap()
        {
            const string path = "Assets/_Project/Art/Textures/Sky/S_Clouds.png";
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti.sRGBTexture || ti.maxTextureSize != 4096 || ti.mipmapEnabled)
            {
                ti.sRGBTexture = false; ti.maxTextureSize = 4096; ti.mipmapEnabled = false;
                ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D ScanTexture(string path, bool normal, bool srgb)
        {
            if (!File.Exists(path)) return null;
            if (AssetImporter.GetAtPath(path) is not TextureImporter imp)
            {
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                imp = (TextureImporter)AssetImporter.GetAtPath(path);
            }
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type || imp.sRGBTexture != srgb || imp.anisoLevel != 12)
            {
                imp.textureType = type;
                imp.sRGBTexture = srgb;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Trilinear;
                imp.anisoLevel = 12;
                imp.mipmapEnabled = true;
                imp.streamingMipmaps = true;
                imp.maxTextureSize = path.Contains("Signs") ? 4096 : 2048;
                imp.textureCompression = TextureImporterCompression.CompressedHQ;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
#endif
