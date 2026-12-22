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
            int ci = style == BuildingStyle.Warehouse ? RI(0, 3) :
                style == BuildingStyle.Townhouse ? RI(1, 6) :
                style == BuildingStyle.Modern ? RI(5, 9) : RI(1, 7);
            Material wall;
            if (OldQuarter)
            {
                // kámen a omítky starého města: vápenec, pískovec, šedý kámen, okr
                string[] stoneNames = { "Limestone", "Sandstone", "GreyStone", "PaleOchre", "Plaster" };
                int si = RI(0, stoneNames.Length - 1);
                string kind = si <= 2 ? "Stone" : "Render";
                wall = WallMat(kind, stoneNames[si]);
            }
            else
            {
                // cihla u skladů a cihlových barev, obklad u moderních, jinak omítka
                string kind = style == BuildingStyle.Modern ? "Panel"
                    : style == BuildingStyle.Warehouse || names[ci] == "Brick" || names[ci] == "Brown" || names[ci] == "Rose" ? "Brick"
                    : "Render";
                wall = WallMat(kind, names[ci]);
            }
            Material roofMat = style == BuildingStyle.Warehouse ? Mat("Roof_Warehouse", new Color(.19f, .16f, .15f))
                : RI(0, 2) == 0 ? Mat("Roof_Terracotta", new Color(.52f, .27f, .19f)) : Mat("Roof_Slate", new Color(.24f, .25f, .27f));
            float bay = R(3f, 4.4f);

            var go = new GameObject($"Building_{styleName}");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            var collider = go.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, size.y * .5f, 0);
            collider.size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);

            bool alongX = Mathf.Abs(streetDir.x) < .5f;
            float facadeWidth = alongX ? size.x : size.z;
            float depth = alongX ? size.z : size.x;
            Vector3 outward = streetDir.normalized;
            bool shop = style == BuildingStyle.Tenement && facadeWidth > 10f ? true : RI(0, 99) < 45;
            if (shop)
            {
                float width = facadeWidth * R(.7f, .9f);
                if (RI(0, 99) < 60) RI(0, 3); // dříve barva markýzy; losování zůstává, aby se nezměnilo rozložení města
                int seed = Mathf.RoundToInt(basePos.x * 73f) * 31 + Mathf.RoundToInt(basePos.z * 73f);
                BuildShopfront(go.transform, basePos, outward, alongX, depth, width, seed);
            }

            if ((style == BuildingStyle.Townhouse || style == BuildingStyle.Tenement) && RI(0, 1) == 0)
            {
                int count = Mathf.Clamp(Mathf.FloorToInt(facadeWidth / bay), 1, 3);
                for (int floor = 1; floor < storeys; floor++)
                for (int i = 0; i < count; i++)
                {
                    float offset = (i - (count - 1) * .5f) * facadeWidth / count;
                    float axis = facadeWidth / Mathf.Max(1, Mathf.RoundToInt(facadeWidth / bay)); // balkon patří pod okno
                    offset = (Mathf.Floor((offset + facadeWidth * .5f) / axis) + .5f) * axis - facadeWidth * .5f;
                    Vector3 at = basePos + Vector3.up * (floor * Floor + .42f) + outward * (depth * .5f);
                    if (alongX) at.x += offset; else at.z += offset;
                    BuildBalcony(go.transform, at, outward);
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
                var upper = new GameObject("SetbackStorey");
                upper.transform.SetParent(go.transform, false);
                upper.transform.position = extraPos - Vector3.up * (Floor * .5f);
                BuildFacade(upper, extraSize, bay, texStyle, wall, roofMat, false, null);
                var upperCollider = upper.AddComponent<BoxCollider>();
                upperCollider.center = Vector3.up * (Floor * .5f);
                upperCollider.size = extraSize;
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

            // okna až po detailech: ty losují, kde je vchod a nakládací vrata, a tam okno být nesmí
            float half = facadeWidth * .5f, tileWidth = facadeWidth / Mathf.Max(1, Mathf.RoundToInt(facadeWidth / bay));
            bool Solid(Vector3 side, Vector3 at, int level)
            {
                bool front = Vector3.Dot(side, outward) > .9f, back = Vector3.Dot(side, outward) < -.9f;
                if (!front && !back) return false;
                int column = Mathf.FloorToInt(((alongX ? at.x : at.z) + half) / tileWidth);
                if (back) return level == 0 && column == _loadingColumn && (shop || facadeWidth / tileWidth < 1.5f);
                return level == 0 && (shop || column == _entranceColumn) || column == _loadingColumn;
            }
            BuildFacade(go, size, bay, texStyle, wall, roofMat, true, Solid);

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