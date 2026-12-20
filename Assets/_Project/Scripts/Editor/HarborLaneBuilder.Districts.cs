using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    // Čtvrti Meridian Heights a University Hill (fáze 5b). Návrh: GPT (Codex) přes OmniRoute; revize Claude.
    public static partial class HarborLaneBuilder
    {
        static int FillHighriseBlock(Transform parent, float x0, float x1, float z0, float z1, bool landmark)
        {
            float w = x1 - x0, d = z1 - z0;
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f;
            Box("MH_Plaza", new Vector3(cx, 0.025f, cz), new Vector3(w, 0.05f, d),
                Mat("MH_Plaza", new Color(.5f, .5f, .48f)), parent, false);

            if (landmark)
            {
                float side = Mathf.Min(30f, w, d);
                float bodyHeight = 182f;
                Material glass = Mat("MH_CalderGlass", new Color(.1f, .13f, .16f), .9f, FacadeTextureStyle("Modern"), .4f);
                float[] levels = { 109.2f, 145.6f, 167.44f, bodyHeight };
                float[] sides = { side, side - 8f, side - 16f, side - 24f };
                float bottom = 0f;
                for (int i = 0; i < levels.Length; i++)
                {
                    float height = levels[i] - bottom;
                    MakeFacade("CalderTower_Section", new Vector3(cx, bottom, cz),
                        new Vector3(Mathf.Max(2f, sides[i]), height, Mathf.Max(2f, sides[i])),
                        R(3f, 4f), glass, Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, true);
                    bottom = levels[i];
                }

                Box("CalderTower_Spire", new Vector3(cx, bodyHeight + 12.5f, cz),
                    new Vector3(1.2f, 25f, 1.2f), Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, false);
                Box("CalderTower_Lobby", new Vector3(cx, 4.8f, cz - side * .5f - 2.5f),
                    new Vector3(side, 9.6f, 5f), glass, parent, false);
                GameObject entry = new GameObject("CalderTower_EntryPoint");
                entry.transform.SetParent(parent, false);
                entry.transform.position = new Vector3(cx, 0f, cz - side * .5f - 5.5f);
                return 1;
            }

            float podiumW = Mathf.Max(1f, w - 2f), podiumD = Mathf.Max(1f, d - 2f);
            Material podium = Mat("MH_Podium", new Color(.32f, .34f, .36f), .2f, FacadeTextureStyle("Modern"));
            MakeFacade("MH_Podium", new Vector3(cx, 0f, cz), new Vector3(podiumW, 2f * Floor, podiumD),
                4f, podium, Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, true);

            var placed = new List<Rect>();
            int wanted = RI(1, 3), built = 0;
            Material[] towerMats =
            {
                Mat("MH_GlassBlue", new Color(.18f, .27f, .34f), .85f, FacadeTextureStyle("Modern"), .3f),
                Mat("MH_GlassGreen", new Color(.2f, .3f, .29f), .85f, FacadeTextureStyle("Modern"), .3f),
                Mat("MH_Steel", new Color(.45f, .47f, .5f), .6f, FacadeTextureStyle("Modern"), .5f),
                Mat("MH_Concrete", new Color(.55f, .55f, .53f), .2f, FacadeTextureStyle("Modern"))
            };
            for (int attempt = 0; attempt < 36 && built < wanted; attempt++)
            {
                float tw = Mathf.Min(R(16f, 28f), podiumW - 2f);
                float td = Mathf.Min(R(16f, 28f), podiumD - 2f);
                if (tw < 8f || td < 8f) break;
                float tx = R(x0 + 1f + tw * .5f, x1 - 1f - tw * .5f);
                float tz = R(z0 + 1f + td * .5f, z1 - 1f - td * .5f);
                Rect rect = new Rect(tx - tw * .5f - 2f, tz - td * .5f - 2f, tw + 4f, td + 4f);
                bool overlap = false;
                foreach (Rect r in placed) if (rect.Overlaps(r)) { overlap = true; break; }
                if (overlap) continue;

                placed.Add(rect);
                float height = Mathf.Round(R(40f, 130f) / Floor) * Floor;
                Material wall = towerMats[RI(0, towerMats.Length - 1)];
                string name = "MH_Tower_" + built;
                MakeFacade(name, new Vector3(tx, 2f * Floor, tz), new Vector3(tw, height, td),
                    R(3f, 4f), wall, Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, true);

                if (R(0f, 1f) < .5f)
                {
                    float crownH = RI(2, 4) * Floor;
                    Box(name + "_Crown", new Vector3(tx, 2f * Floor + height + crownH * .5f, tz),
                        new Vector3(tw * .72f, crownH, td * .72f), wall, parent, true);
                }
                Box(name + "_Mechanical", new Vector3(tx, 2f * Floor + height + 1f, tz),
                    new Vector3(tw * .35f, 2f, td * .35f), Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, false);
                int antennas = RI(0, 2);
                for (int a = 0; a < antennas; a++)
                    Box(name + "_Antenna", new Vector3(tx + (a == 0 ? -tw * .2f : tw * .2f),
                        2f * Floor + height + 4f, tz), new Vector3(.18f, 8f, .18f),
                        Mat("MH_Roof", new Color(.2f, .2f, .21f)), parent, false);
                built++;
            }
            return built;
        }

        static int FillCampusBlock(Transform parent, float x0, float x1, float z0, float z1, bool institute)
        {
            float w = x1 - x0, d = z1 - z0;
            float cx = (x0 + x1) * .5f, cz = (z0 + z1) * .5f;
            Box("UH_Lawn", new Vector3(cx, .02f, cz), new Vector3(w, .04f, d),
                Mat("UH_Lawn", new Color(.27f, .38f, .2f)), parent, false);
            bool paths = w > 60f && d > 60f; // cesty křížem jen přes velké bloky
            if (paths) Box("UH_CrossPath_X", new Vector3(cx, .025f, cz), new Vector3(w, .05f, 3f),
                Mat("UH_Path", new Color(.62f, .58f, .5f)), parent, false);
            if (paths) Box("UH_CrossPath_Z", new Vector3(cx, .026f, cz), new Vector3(3f, .052f, d),
                Mat("UH_Path", new Color(.62f, .58f, .5f)), parent, false);

            Material modern = Mat("UH_Modern", new Color(.6f, .62f, .6f), .2f, FacadeTextureStyle("Modern"));
            Material limestone = Mat("UH_Limestone", new Color(.8f, .77f, .68f), .2f, FacadeTextureStyle("Arched"));
            Material roof = Mat("UH_Roof", new Color(.25f, .25f, .26f));
            int buildings = 0;
            var footprints = new List<Rect>();

            if (institute)
            {
                float bw = Mathf.Min(40f, w - 8f), bd = Mathf.Min(16f, d - 8f);
                float h = 4f * Floor;
                MakeFacade("Institute_of_Atmospheric_Physics", new Vector3(cx, 0f, cz),
                    new Vector3(bw, h, bd), 4f, modern, roof, parent, true);
                Box("Institute_ObservatoryDrum", new Vector3(cx, h + 1.5f, cz),
                    new Vector3(10f, 3f, 10f), Mat("UH_Dome", new Color(.75f, .77f, .78f), .6f, null, .6f), parent, false);
                GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                dome.name = "Institute_ObservatoryDome";
                dome.transform.SetParent(parent, false);
                dome.transform.position = new Vector3(cx, h + 3f, cz);
                dome.transform.localScale = new Vector3(10f, 10f, 10f);
                Object.DestroyImmediate(dome.GetComponent<Collider>());
                dome.GetComponent<Renderer>().sharedMaterial = Mat("UH_Dome", new Color(.75f, .77f, .78f), .6f, null, .6f);
                GameObjectUtility.SetStaticEditorFlags(dome, StaticFlags);
                for (int i = -1; i <= 1; i++)
                    Box("Institute_WeatherMast", new Vector3(cx + i * .35f, h + 7.5f, cz),
                        new Vector3(.12f, 15f, .12f), Mat("UH_Dome", new Color(.75f, .77f, .78f), .6f, null, .6f), parent, false);
                GameObject entry = new GameObject("Institute_EntryPoint");
                entry.transform.SetParent(parent, false);
                entry.transform.position = new Vector3(cx, 0f, cz - bd * .5f - .1f);
                footprints.Add(new Rect(cx - bw * .5f, cz - bd * .5f, bw, bd));
                buildings = 1;
            }
            else
            {
                int wanted = RI(2, 4);
                for (int attempt = 0; attempt < 60 && buildings < wanted; attempt++)
                {
                    bool alongX = RI(0, 1) == 0;
                    float maxLen = Mathf.Min(55f, (alongX ? w : d) - 8f);
                    if (maxLen < 18f) continue;
                    float length = R(18f, maxLen), depth = R(12f, 18f);
                    float bw = alongX ? length : depth, bd = alongX ? depth : length;
                    if (bw > w - 8f || bd > d - 8f) continue;
                    float bx = R(x0 + 4f + bw * .5f, x1 - 4f - bw * .5f);
                    float bz = R(z0 + 4f + bd * .5f, z1 - 4f - bd * .5f);
                    if (paths && (Mathf.Abs(bz - cz) < bd * .5f + 1.5f || Mathf.Abs(bx - cx) < bw * .5f + 1.5f)) continue;
                    Rect rect = new Rect(bx - bw * .5f - 2f, bz - bd * .5f - 2f, bw + 4f, bd + 4f);
                    bool overlap = false;
                    foreach (Rect r in footprints) if (rect.Overlaps(r)) { overlap = true; break; }
                    if (overlap) continue;
                    footprints.Add(rect);

                    bool neo = R(0f, 1f) < .5f;
                    float h = (neo ? RI(3, 4) : RI(2, 5)) * Floor;
                    Material wall = neo ? limestone : modern;
                    MakeFacade(neo ? "UH_Neoclassical" : "UH_ModernCampus",
                        new Vector3(bx, 0f, bz), new Vector3(bw, h, bd), 4f, wall,
                        neo ? Mat("UH_RoofCopper", new Color(.34f, .5f, .44f)) : roof, parent, true);
                    if (neo)
                    {
                        // sloupoví na delší straně, směrem k bližšímu okraji bloku
                        float face = alongX
                            ? bz + (Mathf.Abs(bz - z0) < Mathf.Abs(bz - z1) ? -bd * .5f - 1f : bd * .5f + 1f)
                            : bx + (Mathf.Abs(bx - x0) < Mathf.Abs(bx - x1) ? -bw * .5f - 1f : bw * .5f + 1f);
                        int columns = RI(6, 8);
                        for (int c = 0; c < columns; c++)
                        {
                            GameObject col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                            col.name = "UH_PorticoColumn";
                            col.transform.SetParent(parent, false);
                            float along = -length * .5f + length * (c + .5f) / columns;
                            col.transform.position = alongX ? new Vector3(bx + along, h * .5f, face) : new Vector3(face, h * .5f, bz + along);
                            col.transform.localScale = new Vector3(.9f, h * .5f, .9f);
                            Object.DestroyImmediate(col.GetComponent<Collider>());
                            col.GetComponent<Renderer>().sharedMaterial = limestone;
                            GameObjectUtility.SetStaticEditorFlags(col, StaticFlags);
                        }
                        MakeGable(parent.gameObject, alongX ? new Vector3(bx, h, face) : new Vector3(face, h, bz),
                            alongX ? new Vector3(length, 2f, 2f) : new Vector3(2f, 2f, length), alongX, Mat("UH_RoofCopper", new Color(.34f, .5f, .44f)), 2f);
                    }
                    buildings++;
                }
            }

            Material bark = Mat("UH_Bark", new Color(.3f, .22f, .15f));
            Material leaves = Mat("UH_Leaves", new Color(.22f, .33f, .17f));
            Material autumn = Mat("UH_LeavesAutumn", new Color(.55f, .38f, .16f));
            int trees = RI(6, 14), made = 0;
            for (int tries = 0; tries < 160 && made < trees; tries++)
            {
                float tx = R(x0 + 3f, x1 - 3f), tz = R(z0 + 3f, z1 - 3f);
                if (paths && (Mathf.Abs(tx - cx) < 3.5f || Mathf.Abs(tz - cz) < 3.5f)) continue;
                bool blocked = false;
                foreach (Rect r in footprints) if (r.Contains(new Vector2(tx, tz))) { blocked = true; break; }
                if (blocked) continue;
                GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.name = "UH_TreeTrunk";
                trunk.transform.SetParent(parent, false);
                trunk.transform.position = new Vector3(tx, 1.5f, tz);
                trunk.transform.localScale = new Vector3(.4f, 1.5f, .4f);
                trunk.GetComponent<Renderer>().sharedMaterial = bark;
                GameObjectUtility.SetStaticEditorFlags(trunk, StaticFlags);
                float diameter = R(4f, 6f);
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = "UH_TreeCrown";
                crown.transform.SetParent(parent, false);
                crown.transform.position = new Vector3(tx, 3.5f, tz);
                crown.transform.localScale = Vector3.one * diameter;
                Object.DestroyImmediate(crown.GetComponent<Collider>());
                crown.GetComponent<Renderer>().sharedMaterial = R(0f, 1f) < .4f ? autumn : leaves;
                GameObjectUtility.SetStaticEditorFlags(crown, StaticFlags);
                made++;
            }
            return buildings;
        }

        static void MakeFacade(string name, Vector3 bottomCenter, Vector3 size, float bayWidth,
            Material wall, Material cap, Transform parent, bool collider)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = bottomCenter;
            go.AddComponent<MeshFilter>().sharedMesh = FacadeBox(size, bayWidth);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { wall, cap };
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            if (collider)
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, size.y * .5f, 0f);
                box.size = size;
            }
        }
    }
}