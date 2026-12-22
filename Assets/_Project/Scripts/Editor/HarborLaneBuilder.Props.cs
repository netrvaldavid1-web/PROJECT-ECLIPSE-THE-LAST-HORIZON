// Výbava ulic (opuštěná auta, mobiliář, odpadky). Návrh: GPT 6.3 Astra přes OmniRoute; revize Claude.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        // Vozidla z Inboxu (betaverze modelů). 0-1 moderní, 2-4 starší osobní, 5-6 užitková.
        static readonly string[] PrVehicles = { "AuricE2", "VellmanC4", "Kestrel90", "Kestrel96", "Kestrel98", "Northline92", "Northline99" };
        static readonly Dictionary<string, int[]> PrTraffic = new()
        {
            // váhy v pořadí PrVehicles
            ["Meridian"] = new[] { 38, 34, 6, 6, 6, 6, 4 },
            ["OldQuarter"] = new[] { 8, 6, 22, 20, 28, 10, 6 },
            ["Campus"] = new[] { 22, 16, 14, 14, 26, 6, 2 },
            ["Harbor"] = new[] { 7, 8, 16, 17, 14, 20, 18 },
        };

        static Material PrMat(string name, float r, float g, float b, float smooth = .2f, float metal = 0f)
            => Mat("PR_" + name, new Color(r, g, b), smooth, null, metal);

        static Transform PrGroup(string name, Transform parent, Vector3 pos, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            return go.transform;
        }

        static Transform PrPart(Transform parent, string name, Vector3 pos, Vector3 size,
            Material mat, PrimitiveType shape = PrimitiveType.Cube, Vector3 rotation = default,
            bool collider = false)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = "PR_" + name;
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = size;
            t.localRotation = Quaternion.Euler(rotation);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            return t;
        }

        static void PrCollider(Transform root, Vector3 center, Vector3 size)
        {
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        static int PrCarType(string district)
        {
            var weights = PrTraffic.TryGetValue(district, out var w) ? w : PrTraffic["Harbor"];
            int n = RI(0, 99);
            for (int i = 0; i < weights.Length; i++) if ((n -= weights[i]) < 0) return i;
            return weights.Length - 1;
        }

        static void BuildCar(Transform parent, Vector3 pos, float yaw, int type)
        {
            var car = InboxAssets.Place(PrVehicles[type], parent, pos, yaw, StaticFlags);
            if (car == null) { Debug.LogError("Chybí prefab vozidla " + PrVehicles[type] + " (Eclipse/Inbox/Rebuild Prefabs)"); return; }
            // zhruba třetina vozů zůstane v původní barvě modelu
            InboxAssets.Repaint(car, RI(0, InboxAssets.PaintCount + 3));
        }

        /// <summary>Paleta s bednami na ryby nebo kanystrem (přístav).</summary>
        static void PrHarborGoods(Transform g, bool pallet)
        {
            void Put(string name, Vector3 local, float yaw)
                => InboxAssets.Place(name, g, g.TransformPoint(local), g.eulerAngles.y + yaw, StaticFlags);
            float y = 0f;
            if (pallet) { Put("Pallet_1200", Vector3.zero, 90f); y = .145f; }
            int stack = RI(pallet ? 0 : 1, 4);
            for (int i = 0; i < stack; i++) Put("FishCrate_600", new(0, y + i * .215f, pallet ? -.28f : 0f), 90f + R(-4f, 4f));
            if (pallet && R(0, 1) < .5f) Put("FishCrate_600", new(0, y, .3f), 90f + R(-8f, 8f));
            else if (pallet && R(0, 1) < .4f) Put("FuelCan_20L", new(.1f, y, .32f), R(0, 360));
        }

        static void PrFurniture(Transform parent, string kind, Vector3 pos, float yaw)
        {
            var g = PrGroup("PR_" + kind, parent, pos, yaw);
            var metal = PrMat("Metal", .2f, .21f, .22f, .5f, .6f);
            var wood = PrMat("Wood", .42f, .3f, .2f);
            var crate = PrMat("Crate", .45f, .33f, .2f);
            void B(string n, Vector3 p, Vector3 d, Material m, bool c = false)
                => PrPart(g, n, p, d, m, collider: c);

            switch (kind)
            {
                case "Bin":
                    B("Bin", new(0, .5f, 0), new(.6f, 1, .6f), PrMat("Bin", .18f, .24f, .2f), true);
                    B("Rim", new(0, .96f, 0), new(.64f, .08f, .64f), metal);
                    if (R(0, 1) < .4f)
                    {
                        var bag = PrMat("Bag", .05f, .05f, .06f);
                        PrPart(g, "Bag", new(0, .21f, .56f), new(.52f, .42f, .48f), bag, PrimitiveType.Sphere);
                        PrPart(g, "Bag", new(.05f, 1.03f, 0), new(.49f, .28f, .5f), bag, PrimitiveType.Sphere);
                    }
                    break;
                case "Bench":
                    for (int i = 0; i < 3; i++)
                    {
                        B("Seat", new(-.18f + i * .18f, .46f, 0), new(.16f, .07f, 1.8f), wood);
                        B("Back", new(.25f, .61f + i * .14f, 0), new(.065f, .12f, 1.8f), wood);
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        B("Leg", new(0, .22f, s * .69f), new(.42f, .44f, .08f), metal);
                        B("Support", new(.25f, .47f, s * .69f), new(.06f, .94f, .06f), metal);
                    }
                    PrCollider(g, new(0, .25f, 0), new(.55f, .5f, 1.8f));
                    break;
                case "Shelter":
                    B("Roof", new(0, 2.48f, 0), new(1.6f, .12f, 4), metal);
                    B("BackGlass", new(.7f, 1.27f, 0), new(.06f, 2.3f, 3.8f),
                        PrMat("ShelterGlass", .55f, .62f, .66f, .9f), true);
                    for (int s = -1; s <= 1; s += 2)
                        B("Post", new(.7f, 1.22f, s * 1.9f), new(.1f, 2.44f, .1f), metal, true);
                    B("Pole", new(-.65f, 1.4f, 1.68f), new(.08f, 2.8f, .08f), metal, true);
                    B("Sign", new(-.65f, 2.68f, 1.68f), new(.08f, .48f, .48f), PrMat("Sign", .15f, .32f, .49f));
                    break;
                case "Signal":
                    B("Pole", new(0, 1.6f, 0), new(.12f, 3.2f, .12f), metal);
                    B("Housing", new(0, 2.79f, 0), new(.38f, .94f, .28f), metal);
                    for (int i = 0; i < 3; i++)
                        PrPart(g, "Lens", new(0, 2.5f + i * .29f, -.15f), new(.22f, .02f, .22f),
                            PrMat("LensOff", .1f, .1f, .09f), PrimitiveType.Cylinder, new(90, 0, 0));
                    break;
                case "Bollard":
                    PrPart(g, "Bollard", new(0, .45f, 0), new(.16f, .45f, .16f), metal, PrimitiveType.Cylinder);
                    PrCollider(g, new(0, .45f, 0), new(.16f, .9f, .16f));
                    break;
                case "HarborPallet": PrHarborGoods(g, true); break;
                case "HarborCrates": PrHarborGoods(g, false); break;
                case "Pallet":
                    for (int i = -2; i <= 2; i++)
                        B("Plank", new(i * .19f, .13f, 0), new(.16f, .05f, 1.2f), crate);
                    for (int i = -1; i <= 1; i++)
                        B("Runner", new(0, .05f, i * .48f), new(.94f, .1f, .1f), wood);
                    break;
                case "Crate":
                    B("Crate", new(0, .29f, 0), new(.72f, .58f, .8f), crate);
                    B("Tape", new(0, .584f, 0), new(.1f, .008f, .8f), wood);
                    break;
                case "Rack":
                    B("RackRail", new(0, .42f, 0), new(.06f, .06f, 3.2f), metal);
                    for (int s = -1; s <= 1; s += 2)
                        B("RackLeg", new(0, .21f, s * 1.55f), new(.06f, .42f, .06f), metal);
                    int count = RI(1, 4);
                    for (int i = 0; i < count; i++)
                    {
                        float z = (i - (count - 1) * .5f) * .78f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            PrPart(g, "BikeWheel", new(s * .53f, .33f, z), new(.66f, .025f, .66f),
                                PrMat("Tyre", .06f, .06f, .06f), PrimitiveType.Cylinder, new(90, 0, 0));
                            PrPart(g, "BikeRim", new(s * .53f, .33f, z), new(.56f, .027f, .56f),
                                metal, PrimitiveType.Cylinder, new(90, 0, 0));
                            PrPart(g, "Frame", new(s * .31f, .55f, z), new(.65f, .055f, .055f),
                                metal, rotation: new(0, 0, -s * 45));
                        }
                        B("Frame", new(0, .74f, z), new(.62f, .055f, .055f), metal);
                        B("Seat", new(.2f, .87f, z), new(.25f, .08f, .16f), wood);
                        B("HandlePost", new(-.3f, .86f, z), new(.045f, .32f, .045f), metal);
                        B("Handle", new(-.3f, 1.02f, z), new(.055f, .055f, .54f), metal);
                    }
                    break;
            }
        }

        static int DressStreets(Transform parent, float xMin, float xMax, float zMin, float zMax,
            float[] nsStreetsX, float nsWidth, float nsWalk, float[] ewStreetsZ,
            float ewWidth, float ewWalk, string district, List<Rect> keepClear = null)
        {
            var cars = PrGroup("Cars", parent, Vector3.zero);
            var furniture = PrGroup("Furniture", parent, Vector3.zero);
            var litter = PrGroup("Litter", parent, Vector3.zero);
            var occupied = keepClear != null ? new List<Rect>(keepClear) : new List<Rect>(); // místa, kam nic nedávat
            int total = 0;
            bool old = district == "OldQuarter", campus = district == "Campus";
            bool meridian = district == "Meridian", harbor = district == "Harbor";
            float fill = old ? .15f : campus ? .2f : meridian ? .6f : .45f;

            bool Free(Rect r)
            {
                if (r.xMin < xMin || r.xMax > xMax || r.yMin < zMin || r.yMax > zMax) return false;
                foreach (float x in nsStreetsX)
                    foreach (float z in ewStreetsZ)
                        if (r.xMin < x + nsWidth / 2 + nsWalk + 4 && r.xMax > x - nsWidth / 2 - nsWalk - 4 &&
                            r.yMin < z + ewWidth / 2 + ewWalk + 4 && r.yMax > z - ewWidth / 2 - ewWalk - 4)
                            return false;
                foreach (var other in occupied) if (r.Overlaps(other)) return false;
                return true;
            }

            void Street(bool ns, float center, float width, float walk, float[] crossings, float clearance)
            {
                if (center < (ns ? xMin : zMin) || center > (ns ? xMax : zMax)) return;
                float lo = ns ? zMin : xMin, hi = ns ? zMax : xMax, half = width / 2;
                float heading = ns ? 0 : 90;
                Vector3 P(float d, float t, float y = 0) => ns ? new(center + d, y, t) : new(t, y, center - d);
                Rect BoundsAt(Vector3 p, float a, float b) => ns
                    ? new(p.x - a, p.z - b, 2 * a, 2 * b) : new(p.x - b, p.z - a, 2 * b, 2 * a);

                bool Place(string kind, int side, float t, float offset, float a, float b)
                {
                    if (offset < a || offset + a > walk) return false;
                    Vector3 p = P(side * (half + offset), t, .15f);
                    Rect r = BoundsAt(p, a, b);
                    if (!Free(r)) return false;
                    occupied.Add(r);
                    PrFurniture(furniture, kind, p, heading + (side < 0 ? 180 : 0));
                    return true;
                }

                bool shelter = false;
                for (int s = -1; s <= 1; s += 2)
                {
                    foreach (float cross in crossings)
                        for (int k = -1; k <= 1; k += 2)
                            Place("Signal", s, cross + k * (clearance + .28f), .38f, .21f, .21f);
                    if ((harbor || meridian) && !shelter)
                        for (float t = lo + 6; t < hi && !shelter; t += 7)
                            shelter = Place("Shelter", s, t, 1f, .81f, 2.01f);
                    for (float t = lo + R(1, 6); t < hi; t += old ? R(7, 13) : R(15, 25))
                        Place("Bin", s, t, .55f, .33f, .82f);
                    for (float t = lo + R(3, 10); t < hi; t += campus ? R(9, 17) : R(25, 45))
                        Place("Bench", s, t, .85f, .32f, .92f);
                    if (campus)
                        for (float t = lo + 8; t < hi; t += R(18, 30))
                            Place("Rack", s, t, 1.1f, .9f, 1.62f);
                    if (meridian)
                        for (float t = lo + 1; t < hi; t += 3)
                            if ((t - lo) % 42 < 24) Place("Bollard", s, t, .28f, .1f, .1f);
                    if (old || harbor)
                        for (float t = lo + 2; t < hi; t += old ? R(4, 9) : R(7, 14))
                            if (harbor && R(0, 1) < .4f) Place("HarborPallet", s, t, walk - .55f, .49f, .61f);
                            else if (harbor && R(0, 1) < .6f) Place("HarborCrates", s, t, walk - .4f, .26f, .33f);
                            else Place("Crate", s, t, walk - .44f, .37f, .41f);
                }

                bool Car(int s, float t, float d, float angle, int type)
                {
                    float rad = angle * Mathf.Deg2Rad;
                    Vector3 size = InboxAssets.Size(PrVehicles[type]);
                    float a = size.x / 2 + .04f, b = size.z / 2 + .03f;
                    float c = Mathf.Abs(Mathf.Cos(rad)), q = Mathf.Abs(Mathf.Sin(rad));
                    float dx = a * c + b * q, dz = b * c + a * q;
                    if (Mathf.Abs(d) + dx > half) return false;
                    Vector3 p = P(d, t);
                    Rect r = BoundsAt(p, dx, dz);
                    if (!Free(r)) return false;
                    occupied.Add(r);
                    BuildCar(cars, p, heading + (s < 0 ? 180 : 0) + angle, type);
                    total++;
                    return true;
                }

                for (float start = lo; start < hi; start += 100)
                {
                    float end = Mathf.Min(start + 100, hi);
                    int n = RI(0, 2);
                    if (end - start < 100 && R(0, 100) > end - start) n = 0;
                    if (n > 0 && R(0, 1) < .05f && width >= 6)
                    {
                        float t = R(start, end), angle = R(30, 60) * (RI(0, 1) == 0 ? -1 : 1);
                        float separation = 2.03f * Mathf.Cos(angle * Mathf.Deg2Rad)
                            + 1.1f * Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad));
                        if (Car(1, t - separation, 0, angle, 3))
                            Car(-1, t + separation, 0, -angle, 3);
                    }
                    else for (int i = 0; i < n; i++)
                    {
                        int s = RI(0, 1) == 0 ? -1 : 1;
                        Car(s, R(start, end), s * Mathf.Max(.4f, (half - 2.2f) / 2),
                            R(-25, 25), PrCarType(district));
                    }
                }
                for (int s = -1; s <= 1; s += 2)
                    for (float t = lo + R(2.7f, 6); t < hi; t += R(5.5f, 9))
                        if (R(0, 1) < fill)
                        {
                            int type = PrCarType(district); // odstup od obrubníku podle šířky vozu včetně zrcátek
                            Car(s, t, s * (half - InboxAssets.Size(PrVehicles[type]).x / 2 - .06f), 0, type);
                        }

                int papers = Mathf.RoundToInt((hi - lo) * R(.1f, .25f));
                for (int i = 0, attempts = 0; i < papers && attempts < papers * 6; attempts++)
                {
                    int s = RI(0, 1) == 0 ? -1 : 1;
                    bool pavement = walk >= .52f && R(0, 1) < .65f;
                    float d = pavement ? half + R(.26f, walk - .26f) : half - R(.26f, 1.3f);
                    Vector3 p = P(s * d, R(lo, hi), pavement ? .156f : .006f);
                    Rect r = BoundsAt(p, .251f, .251f);
                    if (!Free(r)) continue;
                    occupied.Add(r);
                    PrPart(litter, "Paper", p, new(.3f, .01f, .4f), PrMat("Paper", .8f, .78f, .72f),
                        rotation: new(0, R(0, 360), 0));
                    i++;
                }
            }

            foreach (float x in nsStreetsX)
                Street(true, x, nsWidth, nsWalk, ewStreetsZ, ewWidth / 2 + ewWalk + 4);
            foreach (float z in ewStreetsZ)
                Street(false, z, ewWidth, ewWalk, nsStreetsX, nsWidth / 2 + nsWalk + 4);
            return total;
        }
    }
}
#endif