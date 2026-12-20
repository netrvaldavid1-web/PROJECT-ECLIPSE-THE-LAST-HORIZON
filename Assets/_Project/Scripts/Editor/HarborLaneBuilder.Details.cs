// Detaily budov (parapety, vchody, štíty obchodů, okapy, klimatizace, požární schodiště, střešní technika).
// Návrh: GPT 6.3 Astra přes OmniRoute; revize Claude.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        static void DetailBuilding(GameObject building, Vector3 basePos, Vector3 size,
            Vector3 outward, bool alongX, string style, int storeys, float bay,
            bool shop, bool gableRoof, bool oldQuarter)
        {
            Transform parent = building.transform;
            float width = alongX ? size.x : size.z;
            float depth = alongX ? size.z : size.x;
            float half = width * .5f;
            float height = size.y;
            Vector3 lateral = alongX ? Vector3.right : Vector3.forward;
            Vector3 front = basePos + outward * (depth * .5f);
            int columns = Mathf.Max(1, Mathf.RoundToInt(width / Mathf.Max(.01f, bay)));
            float tile = width / columns;
            bool townhouse = style == "Townhouse";
            bool tenement = style == "Tenement";
            bool warehouse = style == "Warehouse";
            bool modern = style == "Modern";

            Material stone = Mat("DT_Stone", new Color(.72f, .7f, .65f));
            Material door = Mat("DT_Door", new Color(.18f, .12f, .08f));
            Material pipe = Mat("DT_Pipe", new Color(.2f, .21f, .21f), .4f, null, .5f);
            Material ac = Mat("DT_ACUnit", new Color(.75f, .76f, .74f));
            Material steel = Mat("DT_FireEscape", new Color(.12f, .12f, .13f), .3f, null, .6f);

            Vector3 OnFacade(float x, float y, float offset)
                => front + lateral * x + Vector3.up * y + outward * offset;

            Vector3 Dimensions(float w, float h, float d)
                => alongX ? new Vector3(w, h, d) : new Vector3(d, h, w);

            float Column(int i) => -half + (i + .5f) * tile;

            GameObject FacadeBox(string name, float x, float y, float offset,
                float w, float h, float d, Material material, bool collider = false)
                => Box(name, OnFacade(x, y, offset), Dimensions(w, h, d),
                    material, parent, collider);

            GameObject Primitive(string name, PrimitiveType type, Vector3 position,
                Vector3 scale, Quaternion rotation, Material material)
            {
                GameObject go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetPositionAndRotation(position, rotation);
                go.transform.localScale = scale;
                go.transform.SetParent(parent, true);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
                return go;
            }

            // Batch repeated cube details by material to keep the hierarchy small.
            var batches = new Dictionary<Material, List<CombineInstance>>();
            var batchNames = new Dictionary<Material, string>();
            Mesh cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");

            void Batch(string name, float x, float y, float offset,
                float w, float h, float d, Material material)
            {
                if (!batches.TryGetValue(material, out List<CombineInstance> parts))
                {
                    parts = new List<CombineInstance>();
                    batches.Add(material, parts);
                    batchNames.Add(material, name);
                }
                parts.Add(new CombineInstance
                {
                    mesh = cube,
                    transform = parent.worldToLocalMatrix * Matrix4x4.TRS(
                        OnFacade(x, y, offset), Quaternion.identity, Dimensions(w, h, d))
                });
            }

            int loadingColumn = warehouse ? RI(0, columns - 1) : -1;
            int entranceColumn = shop ? -1 : RI(0, columns - 1);
            if (warehouse && !shop && columns > 1 && entranceColumn == loadingColumn)
                entranceColumn = (entranceColumn + 1) % columns;

            int escapeColumn = tenement && !oldQuarter && storeys > 1 && R(0f, 1f) < .35f
                ? RI(0, columns - 1) : -1;

            float sillWidth = Mathf.Min(tile * .88f, tile * .65f + .2f);
            Material spandrel = modern
                ? Mat("DT_Spandrel", new Color(.25f, .27f, .29f), .5f, null, .5f)
                : null;

            for (int level = 1; level < storeys; level++)
            {
                float floorY = level * Floor;
                if (modern)
                {
                    Batch("Spandrel bands", 0f, floorY + .54f, .03f,
                        width, .25f, .06f, spandrel);
                    continue;
                }

                for (int i = 0; i < columns; i++)
                {
                    if (i == loadingColumn) continue;
                    float x = Column(i);
                    Batch("Stone window details", x, floorY + .65f, .06f,
                        sillWidth, .1f, .12f, stone);
                    if (townhouse && oldQuarter)
                        Batch("Stone window details", x, floorY + 2.85f, .085f,
                            sillWidth, .18f, .17f, stone);
                }
            }

            float entryX = shop ? 0f : Column(entranceColumn);
            if (!shop)
            {
                int steps = RI(1, 2);
                float rise = steps * .17f;
                Material plate = Mat("DT_Plate", new Color(.15f, .2f, .35f));
                FacadeBox("Entrance door", entryX, rise + 1.15f, .026f,
                    1.2f, 2.3f, .052f, door);
                for (int side = -1; side <= 1; side += 2)
                    Batch("Stone surrounds", entryX + side * .675f, rise + 1.15f,
                        .095f, .15f, 2.3f, .19f, stone);
                Batch("Stone surrounds", entryX, rise + 2.4f, .1f,
                    1.58f, .2f, .2f, stone);
                FacadeBox("House number plate", entryX + .675f, rise + 1.55f,
                    .205f, .14f, .12f, .035f, plate);

                for (int i = 0; i < steps; i++)
                {
                    float run = .42f + (steps - 1 - i) * .32f;
                    FacadeBox("Entrance step", entryX, .085f + i * .17f,
                        run * .5f, 1.65f, .17f, run, stone, true);
                }
            }
            else
            {
                Color[] palette =
                {
                    new Color(.12f, .25f, .18f), new Color(.45f, .12f, .1f),
                    new Color(.1f, .15f, .3f), new Color(.15f, .15f, .15f),
                    new Color(.55f, .42f, .18f), new Color(.32f, .3f, .28f)
                };
                int index = RI(0, palette.Length - 1);
                Material sign = Mat("DT_Sign_" + index, palette[index]);
                float signWidth = width * R(.6f, .8f);
                FacadeBox("Shop fascia", 0f, 2.87f, .075f,
                    signWidth, .6f, .15f, sign);
                if (R(0f, 1f) < .3f)
                {
                    float x = (RI(0, 1) == 0 ? -1f : 1f) * (half - .4f);
                    FacadeBox("Blade sign bracket", x, 3.08f, .45f,
                        .065f, .065f, .9f, pipe);
                    FacadeBox("Blade sign", x, 2.75f, .58f,
                        .09f, .6f, .6f, sign);
                }
            }

            if (townhouse || tenement || oldQuarter)
            {
                Material plinth = Mat("DT_Plinth", new Color(.42f, .4f, .37f));
                float gap = shop ? width * .45f : .76f;
                float gapX = shop ? 0f : entryX;
                float left = Mathf.Clamp(gapX - gap, -half, half);
                float right = Mathf.Clamp(gapX + gap, -half, half);
                if (left + half > .02f)
                    Batch("Base plinth", (left - half) * .5f, .3f, .025f,
                        left + half, .6f, .05f, plinth);
                if (half - right > .02f)
                    Batch("Base plinth", (right + half) * .5f, .3f, .025f,
                        half - right, .6f, .05f, plinth);
            }

            int pipeCount = RI(1, 2);
            float pipeSide = RI(0, 1) == 0 ? -1f : 1f;
            for (int i = 0; i < pipeCount; i++)
            {
                Batch("Rainwater pipes", pipeSide * (half - .12f), height * .5f,
                    .115f, .12f, height, .12f, pipe);
                pipeSide = -pipeSide;
            }
            if (gableRoof)
                Batch("Rainwater pipes", 0f, height - .075f, .075f,
                    width, .15f, .15f, pipe);

            if (tenement || modern)
            {
                int count = RI(0, 4);
                var slots = new List<int>();
                for (int level = 1; level < storeys; level++)
                    for (int i = 0; i < columns; i++)
                        if (i != escapeColumn) slots.Add(level * columns + i);

                for (int i = 0; i < count && slots.Count > 0; i++)
                {
                    int pick = RI(0, slots.Count - 1);
                    int slot = slots[pick];
                    slots.RemoveAt(pick);
                    Batch("Facade AC units", Column(slot % columns),
                        (slot / columns) * Floor + .32f, .235f,
                        .8f, .55f, .35f, ac);
                }
            }

            if (escapeColumn >= 0)
            {
                float x = Column(escapeColumn);
                float run = Mathf.Max(.2f, tile - .55f);
                for (int level = 1; level < storeys; level++)
                {
                    float y = level * Floor;
                    Batch("Fire escape platforms", x, y - .06f, .6f,
                        tile, .12f, 1.2f, steel);
                    Batch("Fire escape platforms", x, y + .52f, 1.18f,
                        tile, 1.04f, .055f, steel);
                    if (level + 1 >= storeys) continue;

                    Vector3 direction = lateral * (level % 2 == 0 ? run : -run)
                        + Vector3.up * Floor;
                    Primitive("Fire escape stair", PrimitiveType.Cube,
                        OnFacade(x, y + Floor * .5f, .61f),
                        new Vector3(.72f, .12f, direction.magnitude),
                        Quaternion.LookRotation(direction, Vector3.up), steel);
                }
            }

            if (warehouse)
            {
                float x = Column(loadingColumn);
                // Keep glazed shops and single-bay pedestrian entrances clear.
                bool rearLoading = shop || columns == 1;
                float loadingOffset = rearLoading ? -depth - .045f : .045f;
                Batch("Warehouse doors", x, 1.45f, loadingOffset,
                    Mathf.Min(2.8f, tile * .9f), 2.9f, .09f, door);
                for (int level = 1; level < storeys; level++)
                    Batch("Warehouse doors", x, level * Floor + 1.32f,
                        .045f, 1.4f, 2.2f, .09f, door);
                FacadeBox("Warehouse hoist beam", x, height - .28f,
                    .5f, .18f, .22f, 1f, steel);
            }

            if (!gableRoof)
            {
                Vector3 roof = basePos + Vector3.up * height;
                var occupied = new List<Rect>();
                float usableX = size.x - 2f;
                float usableZ = size.z - 2f;
                int items = RI(1, 4);
                bool hasTank = false, hasHut = false;

                for (int i = 0; i < items; i++)
                {
                    for (int attempt = 0; attempt < 32; attempt++)
                    {
                        int kind = modern && i == 0 ? 5 : RI(0, 4);
                        if (kind == 0 && (!tenement || oldQuarter || hasTank)) kind = 1;
                        if (kind == 2 && hasHut) kind = 1;
                        float w = 1.4f, d = .9f;
                        if (kind == 0) w = d = 2.2f;
                        if (kind == 2) { w = 2.2f; d = 2.4f; }
                        if (kind == 3) { w = 1.1f; d = .15f; }
                        if (kind == 4) w = d = .8f;
                        if (kind == 5)
                        {
                            float factor = Mathf.Sqrt(R(.3f, .5f));
                            w = Mathf.Min(usableX, size.x * factor);
                            d = Mathf.Min(usableZ, size.z * factor);
                        }
                        if (w <= 0f || d <= 0f || w > usableX || d > usableZ) continue;
                        float dx = (usableX - w) * .5f, dz = (usableZ - d) * .5f;
                        float x = kind == 5 ? 0f : R(-dx, dx);
                        float z = kind == 5 ? 0f : R(-dz, dz);
                        Rect rect = new Rect(x - w * .5f, z - d * .5f, w, d);
                        bool blocked = false;
                        foreach (Rect other in occupied)
                            if (other.Overlaps(rect)) { blocked = true; break; }
                        if (blocked) continue;
                        occupied.Add(new Rect(rect.x - .15f, rect.y - .15f, w + .3f, d + .3f));
                        Vector3 p = roof + new Vector3(x, 0f, z);

                        if (kind == 0)
                        {
                            hasTank = true;
                            Material tank = Mat("DT_Tank", new Color(.4f, .32f, .25f));
                            Primitive("Water tank", PrimitiveType.Cylinder, p + Vector3.up * 1.95f,
                                new Vector3(2.2f, 1.25f, 2.2f), Quaternion.identity, tank);
                            for (int a = -1; a <= 1; a += 2)
                                for (int b = -1; b <= 1; b += 2)
                                    Box("Tank leg", p + new Vector3(a * .65f, .35f, b * .65f),
                                        new Vector3(.12f, .7f, .12f), steel, parent, false);
                        }
                        else if (kind == 3 || kind == 4)
                        {
                            float h = kind == 3 ? 2f : .65f;
                            Box("Roof mast", p + Vector3.up * (h * .5f),
                                new Vector3(.055f, h, .055f), pipe, parent, false);
                            if (kind == 3)
                                Box("TV aerial", p + Vector3.up * 1.85f,
                                    new Vector3(1.1f, .045f, .045f), pipe, parent, false);
                            else
                                Primitive("Satellite dish", PrimitiveType.Sphere, p + Vector3.up * .74f,
                                    new Vector3(.8f, .14f, .8f), Quaternion.Euler(38f, 0f, 0f),
                                    Mat("DT_Dish", new Color(.85f, .85f, .83f)));
                        }
                        else
                        {
                            if (kind == 2) hasHut = true;
                            float h = kind == 1 ? .9f : 2.6f;
                            Material m = kind == 1 ? ac : Mat("DT_RoofHut", new Color(.5f, .48f, .45f));
                            Box(kind == 1 ? "Roof HVAC" : kind == 5 ? "Mechanical penthouse" : "Roof access",
                                p + Vector3.up * (h * .5f), new Vector3(w, h, d), m, parent, false);
                        }
                        break;
                    }
                }

                if (modern)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Batch("Roof railing", 0f, height + .97f, side == 1 ? -.15f : -depth + .15f,
                            width - .3f, .34f, .045f, steel);
                        Batch("Roof railing", side * (half - .15f), height + .97f, -depth * .5f,
                            .045f, .34f, depth - .3f, steel);
                    }
            }

            foreach (var pair in batches)
            {
                GameObject go = new GameObject(batchNames[pair.Key]);
                go.transform.SetParent(parent, false);
                Mesh mesh = new Mesh { name = go.name };
                if (pair.Value.Count * cube.vertexCount > 65535)
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
                GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            }
        }
    }
}
#endif