using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    // Styly budov Harbor Lane (fáze 5): inspirace Speicherstadt, amsterdamské kanálové domy, dublinské Docklands.
    // Návrh kódu: GPT (Codex) přes OmniRoute, revize a opravy Claude.
    public static partial class HarborLaneBuilder
    {
        enum BuildingStyle { Townhouse, Warehouse, Tenement, Modern }

        /// <summary>Čtvrť, pro kterou se staví: "Harbor" (cihla, sklady) nebo "OldQuarter" (kámen, 18.–19. stol.).</summary>
        static string _district = "Harbor";
        static bool OldQuarter => _district == "OldQuarter";

        static Texture2D FacadeTextureStyle(string style)
        {
            if (style != "Arched" && style != "Warehouse" && style != "Modern" && style != "Shutters")
                return FacadeTexture();

            string path = $"{TexDir}/T_Facade_{style}_BC.png";
            if (File.Exists(path))
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            var pixels = new Color[128 * 128];
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.11f, y * 0.11f);
                float c = 0.91f + (n - 0.5f) * 0.055f;
                pixels[y * 128 + x] = new Color(c, c, c, 1);
            }

            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = Mathf.Max(0, y0); y < Mathf.Min(128, y1); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(128, x1); x++)
                    pixels[y * 128 + x] = c;
            }

            Color frame = style == "Modern" ? new Color(.22f, .25f, .27f) : new Color(.61f, .57f, .48f);
            Color glass = style == "Modern" ? new Color(.12f, .25f, .31f) : new Color(.16f, .25f, .29f);
            if (style == "Warehouse")
            {
                for (int y = 18; y < 128; y += 16) Rect(0, y, 128, y + 1, new Color(.79f, .77f, .72f));
                Rect(18, 30, 110, 108, frame);
                Rect(22, 34, 106, 104, glass);
                for (int i = 1; i < 3; i++)
                {
                    Rect(22 + i * 28, 34, 24 + i * 28, 104, frame);
                    Rect(22, 34 + i * 23, 106, 36 + i * 23, frame);
                }
            }
            else if (style == "Modern")
            {
                Rect(29, 8, 99, 121, frame);
                Rect(33, 12, 95, 117, glass);
                Rect(62, 12, 64, 117, frame);
            }
            else
            {
                int left = style == "Arched" ? 43 : 34;
                int right = style == "Arched" ? 85 : 94;
                Rect(left, 36, right, 108, frame);
                Rect(left + 3, 39, right - 3, 105, glass);
                if (style == "Arched")
                {
                    for (int y = 0; y < 26; y++)
                    {
                        float half = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((y - 13f) / 13f, 2))) * 21;
                        Rect(Mathf.RoundToInt(64 - half), 108 + y, Mathf.RoundToInt(65 + half), 109 + y, frame);
                    }
                    Rect(62, 42, 66, 104, frame);
                    Rect(44, 71, 84, 74, frame);
                }
                else
                {
                    Rect(62, 39, 66, 105, frame);
                    Rect(37, 70, 91, 73, frame);
                    Color shutter = new Color(.18f, .24f, .19f);
                    Rect(17, 41, 31, 106, shutter);
                    Rect(97, 41, 111, 106, shutter);
                    for (int y = 48; y < 104; y += 8)
                    {
                        Rect(18, y, 30, y + 1, new Color(.3f, .32f, .25f));
                        Rect(98, y, 110, y + 1, new Color(.3f, .32f, .25f));
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static GameObject StyledBuilding(Transform parent, Vector3 basePos, Vector3 size, Vector3 streetDir)
        {
            int roll = RI(0, 99);
            BuildingStyle style = OldQuarter
                ? (roll < 60 ? BuildingStyle.Townhouse : BuildingStyle.Tenement)
                : roll < 40 ? BuildingStyle.Townhouse :
                  roll < 65 ? BuildingStyle.Warehouse : roll < 90 ? BuildingStyle.Tenement : BuildingStyle.Modern;
            string styleName = style.ToString();
            if (style == BuildingStyle.Warehouse)
                size.y = RI(2, 4) * Floor;
            int storeys = Mathf.Max(1, Mathf.RoundToInt(size.y / Floor));

            string texStyle = style == BuildingStyle.Warehouse ? "Warehouse" :
                style == BuildingStyle.Modern ? "Modern" :
                style == BuildingStyle.Townhouse ? (RI(0, 1) == 0 ? "Arched" : "Shutters") :
                (RI(0, 1) == 0 ? "Window" : "Shutters");

            string[] names = { "Brick", "Ochre", "Cream", "Rose", "Sand", "Grey", "White", "Blue", "Sage", "Brown" };
            Color[] colors = {
                new Color(.48f,.19f,.14f), new Color(.68f,.48f,.29f), new Color(.77f,.68f,.53f),
                new Color(.68f,.39f,.34f), new Color(.72f,.59f,.42f), new Color(.48f,.49f,.47f),
                new Color(.82f,.79f,.71f), new Color(.34f,.43f,.48f), new Color(.48f,.54f,.43f),
                new Color(.34f,.24f,.2f)
            };
            int ci = style == BuildingStyle.Warehouse ? RI(0, 3) :
                style == BuildingStyle.Townhouse ? RI(1, 6) :
                style == BuildingStyle.Modern ? RI(5, 9) : RI(1, 7);
            float smooth = style == BuildingStyle.Modern ? .72f : .2f;
            Material wall;
            if (OldQuarter)
            {
                // kámen a omítky starého města: vápenec, pískovec, šedý kámen, okr
                string[] stoneNames = { "Limestone", "Sandstone", "GreyStone", "PaleOchre", "Plaster" };
                Color[] stone = { new Color(.78f,.75f,.67f), new Color(.71f,.6f,.45f), new Color(.55f,.55f,.52f), new Color(.8f,.68f,.48f), new Color(.86f,.83f,.77f) };
                int si = RI(0, stoneNames.Length - 1);
                string kind = si <= 2 ? "Stone" : "Render";
                Texture2D texture = RichFacadeTexture(texStyle, kind, out Texture2D normal);
                wall = Mat($"Facade_OQ_{styleName}_{texStyle}_{stoneNames[si]}", stone[si], .15f, texture);
                ApplyNormalMap(wall, normal);
            }
            else
            {
                // cihla u skladů a cihlových barev, obklad u moderních, jinak omítka
                string kind = style == BuildingStyle.Modern ? "Panel"
                    : style == BuildingStyle.Warehouse || names[ci] == "Brick" || names[ci] == "Brown" || names[ci] == "Rose" ? "Brick"
                    : "Render";
                Texture2D texture = RichFacadeTexture(texStyle, kind, out Texture2D normal);
                wall = Mat($"Facade_{styleName}_{texStyle}_{names[ci]}", colors[ci], smooth, texture);
                ApplyNormalMap(wall, normal);
            }
            Material roofMat = style == BuildingStyle.Warehouse ? Mat("Roof_Warehouse", new Color(.19f, .16f, .15f))
                : RI(0, 2) == 0 ? Mat("Roof_Terracotta", new Color(.52f, .27f, .19f)) : Mat("Roof_Slate", new Color(.24f, .25f, .27f));
            float bay = R(3f, 4.4f);

            var go = new GameObject($"Building_{styleName}");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = FacadeBox(size, bay);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { wall, roofMat };
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, size.y * .5f, 0);
            collider.size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);

            bool alongX = Mathf.Abs(streetDir.x) < .5f;
            float facadeWidth = alongX ? size.x : size.z;
            float depth = alongX ? size.z : size.x;
            Vector3 outward = streetDir.normalized;
            Vector3 facadeCenter = basePos + Vector3.up * 1.4f + outward * (depth * .5f + .08f);
            Vector3 facadeSize = alongX ? new Vector3(facadeWidth, 2.6f, .15f) : new Vector3(.15f, 2.6f, facadeWidth);
            bool shop = style == BuildingStyle.Tenement && facadeWidth > 10f ? true : RI(0, 99) < 45;
            if (shop)
            {
                float width = facadeWidth * R(.7f, .9f);
                Vector3 ss = alongX ? new Vector3(width, 2.6f, .15f) : new Vector3(.15f, 2.6f, width);
                Box("Shopfront", facadeCenter, ss, Mat("Shop_Glass", new Color(.12f,.17f,.19f), .65f), go.transform, false);
                if (RI(0, 99) < 60)
                {
                    Color[] awnings = { new Color(.55f,.15f,.12f), new Color(.18f,.34f,.22f), new Color(.12f,.2f,.32f), new Color(.62f,.42f,.19f) };
                    int ai = RI(0, 3);
                    Vector3 ac = facadeCenter + Vector3.up * 1.55f + outward * .5f;
                    Vector3 az = alongX ? new Vector3(width, .08f, 1.1f) : new Vector3(1.1f, .08f, width);
                    GameObject awning = Box("ShopAwning", ac, az, Mat($"Awning_{ai}", awnings[ai], .1f), go.transform, false);
                    // sklon dolů směrem od zdi
                    float tilt = alongX ? 20f * Mathf.Sign(outward.z) : -20f * Mathf.Sign(outward.x);
                    awning.transform.rotation = Quaternion.AngleAxis(tilt, alongX ? Vector3.right : Vector3.forward);
                }
            }

            if ((style == BuildingStyle.Townhouse || style == BuildingStyle.Tenement) && RI(0, 1) == 0)
            {
                int count = Mathf.Clamp(Mathf.FloorToInt(facadeWidth / bay), 1, 3);
                for (int floor = 1; floor < storeys; floor++)
                for (int i = 0; i < count; i++)
                {
                    float offset = (i - (count - 1) * .5f) * facadeWidth / count;
                    Vector3 center = basePos + Vector3.up * (floor * Floor + .35f) + outward * (depth * .5f + .45f);
                    if (alongX) center.x += offset; else center.z += offset;
                    Vector3 slab = alongX ? new Vector3(1.6f,.15f,1f) : new Vector3(1f,.15f,1.6f);
                    Box("Balcony", center, slab, roofMat, go.transform, false);
                    // plné čelo balkonu (kovové/zděné), aby nepůsobilo jako plovoucí tyč
                    Vector3 rail = alongX ? new Vector3(1.6f, .95f, .06f) : new Vector3(.06f, .95f, 1.6f);
                    Box("BalconyFront", center + Vector3.up * .55f + outward * .47f, rail, Mat("Balcony_Iron", new Color(.16f, .17f, .17f), .35f, null, .4f), go.transform, false);
                }
            }

            Material trim = Mat("Facade_Trim", new Color(.77f,.72f,.62f));
            if (style == BuildingStyle.Townhouse || style == BuildingStyle.Tenement)
                Box("GroundCornice", basePos + Vector3.up * Floor, new Vector3(size.x + .7f,.25f,size.z + .7f), trim, go.transform, false);
            if (style != BuildingStyle.Modern)
                Box("TopCornice", basePos + Vector3.up * size.y, new Vector3(size.x + .7f,.25f,size.z + .7f), trim, go.transform, false);

            int roofChoice = style == BuildingStyle.Warehouse ? 0 : RI(0, 3);
            bool gable = roofChoice == 1 || (style == BuildingStyle.Townhouse && RI(0, 2) == 0);
            if (roofChoice == 2 && style != BuildingStyle.Warehouse)
            {
                float inset = R(1.5f, 2.5f);
                Vector3 extraSize = new Vector3(Mathf.Max(2, size.x - inset * 2), Floor, Mathf.Max(2, size.z - inset * 2));
                Vector3 extraPos = basePos + Vector3.up * size.y - outward * inset + Vector3.up * (Floor * .5f);
                Box("SetbackStorey", extraPos, extraSize, wall, go.transform, true);
                Box("SetbackCap", extraPos + Vector3.up * (Floor * .5f), new Vector3(extraSize.x + .3f,.25f,extraSize.z + .3f), roofMat, go.transform, false);
            }
            else if (gable)
            {
                bool front = style == BuildingStyle.Townhouse && RI(0, 1) == 0;
                MakeGable(go, basePos + Vector3.up * (size.y + .12f), size, front ? !alongX : alongX, roofMat);
            }
            else
            {
                Box("FlatParapet", basePos + Vector3.up * (size.y + .4f),
                    new Vector3(size.x + .3f,.8f,size.z + .3f), roofMat, go.transform, false);
                if (style == BuildingStyle.Warehouse)
                    Box("HoistGable", basePos + outward * (depth * .5f + .12f) + Vector3.up * (size.y + 1.1f),
                        alongX ? new Vector3(3.2f,1.4f,.35f) : new Vector3(.35f,1.4f,3.2f), roofMat, go.transform, false);
            }

            if ((style == BuildingStyle.Townhouse || style == BuildingStyle.Tenement) && RI(0, 2) == 0)
                for (int i = 0, n = RI(0, 2); i < n; i++)
                    Box("Chimney", basePos + Vector3.up * (size.y + 1.2f) +
                        new Vector3(R(-size.x * .35f, size.x * .35f), 0, R(-size.z * .35f, size.z * .35f)),
                        new Vector3(.65f,2.4f,.65f), roofMat, go.transform, false);

            // detaily fasády a střechy; ustupující patro má vlastní střechu, technika by do něj zasahovala
            bool setback = roofChoice == 2 && style != BuildingStyle.Warehouse;
            DetailBuilding(go, basePos, size, outward, alongX, styleName, storeys, bay, shop, gable || setback, OldQuarter);

            return go;
        }

        /// <summary>Sedlová střecha (trojboký hranol, ploché stínování). ridgeX = hřeben podél osy X.</summary>
        static void MakeGable(GameObject parent, Vector3 origin, Vector3 size, bool ridgeX, Material mat, float height = -1f)
        {
            float h = height > 0f ? height : R(2.2f, 3.5f), hx = size.x / 2 + .2f, hz = size.z / 2 + .2f;
            Vector3 a = new(-hx, 0, -hz), b = new(hx, 0, -hz), c = new(hx, 0, hz), d = new(-hx, 0, hz);
            Vector3 r0 = ridgeX ? new Vector3(-hx, h, 0) : new Vector3(0, h, -hz);
            Vector3 r1 = ridgeX ? new Vector3(hx, h, 0) : new Vector3(0, h, hz);
            var verts = new List<Vector3>(); var tris = new List<int>();
            Vector3 mid = new(0, h * .3f, 0);
            void Tri(Vector3 p, Vector3 q, Vector3 w)
            {
                Vector3 n = Vector3.Cross(q - p, w - p);
                if (Vector3.Dot(n, (p + q + w) / 3f - mid) < 0) (q, w) = (w, q);
                int i0 = verts.Count; verts.Add(p); verts.Add(q); verts.Add(w);
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            }
            if (ridgeX)
            {
                Tri(a, b, r1); Tri(a, r1, r0);      // jižní svah
                Tri(d, c, r1); Tri(d, r1, r0);      // severní svah
                Tri(a, d, r0); Tri(b, c, r1);       // štíty
            }
            else
            {
                Tri(a, d, r1); Tri(a, r1, r0);      // západní svah
                Tri(b, c, r1); Tri(b, r1, r0);      // východní svah
                Tri(a, b, r0); Tri(d, c, r1);       // štíty
            }
            var mesh = new Mesh { name = "GableRoof" };
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var roof = new GameObject("GableRoof");
            roof.transform.SetParent(parent.transform, false);
            roof.transform.position = origin;
            roof.AddComponent<MeshFilter>().sharedMesh = mesh;
            roof.AddComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(roof, StaticFlags);
        }
    }
}