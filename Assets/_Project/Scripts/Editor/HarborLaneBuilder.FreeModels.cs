// Osazení volných skenovaných modelů (Poly Haven, CC0; seznam tools/inbox/free_models.json). Čelo modelů míří na +Z, délka je v ose X.
// Obměna se počítá z polohy (Pick), ne z generátoru města: rozvržení ulic se tím nemění.
#if UNITY_EDITOR
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        static int Pick(Vector3 p, int count)
        {
            unchecked
            {
                uint h = (uint)Mathf.RoundToInt(p.x * 10f) * 73856093u ^ (uint)Mathf.RoundToInt(p.z * 10f) * 19349663u ^ (uint)Mathf.RoundToInt(p.y * 10f) * 83492791u;
                h ^= h >> 13; h *= 1274126177u; h ^= h >> 16;
                return (int)(h % (uint)count);
            }
        }

        static GameObject Put(string model, Transform parent, Vector3 pos, float yaw, float scale = 1f, bool collider = true)
        {
            var go = InboxAssets.Place(model, parent, pos, yaw, StaticFlags);
            if (go == null) { Debug.LogError($"Chybí prefab {model} (Eclipse/Inbox/Rebuild Prefabs)"); return null; }
            if (scale != 1f) go.transform.localScale = Vector3.one * scale;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Místo pro koš: popelnice s pytli, rozvodná skříň, hydrant nebo sud. Místní -X míří do vozovky.</summary>
        static void PutStreetUtility(Transform g, bool bags)
        {
            Vector3 p = g.position;
            float yaw = g.eulerAngles.y - 90f;
            int kind = Pick(p, 10);
            if (bags) kind = kind % 5; // pytle patří k popelnici
            if (kind < 6) Put(kind % 2 == 0 ? "F_TrashCan" : "F_TrashCanRusty", g, p, yaw + Pick(p, 40) - 20f);
            else if (kind == 6) Put("F_UtilityBox", g, p, yaw);
            else if (kind == 7) Put("F_UtilityBoxWide", g, p, yaw);
            else if (kind == 8) Put("F_Hydrant", g, p, yaw);
            else Put("F_BarrelBlue", g, p, Pick(p, 360));
            if (!bags) return;
            Put("F_TrashBag", g, g.TransformPoint(new Vector3(0f, 0f, .58f)), Pick(p, 360), 1f, false);
            if (Pick(p, 3) > 0) Put("F_TrashBag", g, g.TransformPoint(new Vector3(.08f, 0f, -.6f)), Pick(p, 291), .85f, false);
        }

        static void PutStreetCrate(Transform g)
        {
            Vector3 p = g.position;
            float yaw = g.eulerAngles.y - 90f + Pick(p, 13) - 6f;
            switch (Pick(p, 7))
            {
                case 0: Put("F_WoodChest", g, p, yaw); break;
                case 1:
                    Put("F_PlasticCrate", g, p, yaw); Put("F_PlasticCrate", g, p + Vector3.up * .235f, yaw + 5f); break;
                case 2: Put("F_Planter", g, p, yaw, .62f); break;
                case 3: Put("F_BarrelRed", g, p, Pick(p, 360)); break;
                default:
                    Put("F_CardboardBox", g, p, yaw);
                    if (Pick(p, 3) > 0) Put("F_CardboardBox", g, p + Vector3.up * .335f, yaw + 14f, .8f, false);
                    break;
            }
        }

        /// <summary>Vršky šachet v ose vozovky, bez kolize (vyčnívají 1 cm).</summary>
        static void PutManholes(Transform parent, bool ns, float center, float lo, float hi)
        {
            for (float t = lo + 17f; t < hi - 4f; t += 41f)
            {
                var p = ns ? new Vector3(center - 1.1f, -.05f, t) : new Vector3(t, -.05f, center + 1.1f);
                Put("F_Manhole", parent, p, Pick(p, 360), 1f, false);
            }
        }

        /// <summary>Jednotka klimatizace na fasádě; position je střed skříně, outward směr od zdi.</summary>
        static void PutAirCon(Transform parent, Vector3 position, Vector3 outward)
            => Put("F_AirCon", parent, position + Vector3.down * .62f, Quaternion.LookRotation(outward).eulerAngles.y, 1f, false);

        static void DressQuay(Transform h)
        {
            foreach (float x in new[] { -112f, -48f, 8f, 52f, 118f }) Put("F_Lifebuoy", h, new Vector3(x, .05f, -88.1f), 0f);
            Put("F_Buoy", h, new Vector3(-31f, 0f, -87f), 40f);
            Put("F_Buoy", h, new Vector3(-29.4f, 0f, -86.4f), 160f);
            foreach (float x in new[] { -84f, -26f, 33f, 91f })
            {
                Put("F_BarrelBlue", h, new Vector3(x, 0f, -87.2f), Pick(new Vector3(x, 0, 0), 360));
                Put("F_BarrelRed", h, new Vector3(x + .72f, 0f, -87f), Pick(new Vector3(x, 1, 0), 360));
                Put("F_Jerrycan", h, new Vector3(x + 1.3f, 0f, -87.2f), 25f);
            }
            for (int i = 0; i < 4; i++) Put(i % 2 == 0 ? "F_BarrierStriped" : "F_Barrier", h, new Vector3(-38f + i * 1.75f, 0f, -88f), i * 3f - 4f);
        }

        /// <summary>Lavička (dvě za sebou podle délky původní) a zeleň na náměstí.</summary>
        static void PutSquareBench(Vector3 pos, float facing)
        {
            var g = PrGroup("Square_Bench", _root, new Vector3(pos.x, 0f, pos.z), facing);
            for (int s = -1; s <= 1; s += 2) Put("F_Bench", g, g.TransformPoint(new Vector3(s * 1.05f, .03f, 0f)), facing);
            Put("F_Planter", g, g.TransformPoint(new Vector3(2.75f, .03f, 0f)), facing);
        }

        static void DressShelter(Transform s, Vector3 c)
        {
            for (int i = 0; i < 5; i++) BuildCot(s, c + new Vector3(-6.5f + i * 2.6f, 0f, 3.6f), 0f, 40 + i);
            for (int i = 0; i < 3; i++) PutIronBed(s, c + new Vector3(-6.5f + i * 2.6f, 0f, -3.6f), 180f, i);
            // stůl triáže se zdravotnickým materiálem a vysílačkou
            Put("F_MetalDesk", s, c + new Vector3(1.5f, 0f, 0f), 180f);
            Put("F_MedicalBox", s, c + new Vector3(.9f, .79f, .1f), 172f, 1f, false);
            Put("F_Radio", s, c + new Vector3(1.95f, .79f, .15f), 185f, 1f, false);
            Put("F_Lantern", s, c + new Vector3(1.4f, .79f, .3f), 20f, 1f, false);
            Put("F_PlasticChair", s, c + new Vector3(2.9f, 0f, -.9f), 300f);
            Put("F_PlasticChair", s, c + new Vector3(-.6f, 0f, 1.1f), 150f);
            Put("F_Wheelchair", s, c + new Vector3(-7f, 0f, .9f), 100f);
            // zásoby
            Put("F_Shelf", s, c + new Vector3(7.7f, 0f, 2.3f), 270f);
            Put("F_CardboardBox", s, c + new Vector3(7.7f, .56f, 2.05f), 95f, .9f, false);
            Put("F_PlasticCrate", s, c + new Vector3(7.7f, 1.04f, 2.3f), 90f, .85f, false);
            Put("F_MilitaryCrate", s, c + new Vector3(6.4f, 0f, 4.4f), 182f);
            Put("F_MilitaryCrate", s, c + new Vector3(6.4f, .3f, 4.4f), 176f, 1f, false);
            Put("F_CardboardBox", s, c + new Vector3(7.25f, 0f, 4.4f), 88f);
            Put("F_CardboardBox", s, c + new Vector3(7.25f, .335f, 4.4f), 100f, .85f, false);
            Put("F_PlasticCrate", s, c + new Vector3(7.3f, 0f, 3.6f), 85f);
            Put("F_Jerrycan", s, c + new Vector3(5.7f, 0f, 4.5f), 160f);
        }

        /// <summary>Skenovaný železný rám s matrací, přikrývkou a polštářem (geometrie látek z BuildCot).</summary>
        static void PutIronBed(Transform parent, Vector3 pos, float yaw, int seed)
        {
            var root = PrGroup("IronBed", parent, pos, yaw);
            Put("F_Bed", root, pos, yaw);
            const float deck = .52f;
            ShPrim(root, PrimitiveType.Cube, "Mattress", new Vector3(0f, deck + .06f, 0f), Vector3.zero, new Vector3(.8f, .12f, 1.84f), Mat("BedMattress", new Color(.68f, .65f, .58f), .05f));
            float phase = seed * 1.7f;
            ShGo(root, "Blanket", ShSurf("Blanket", 22, 18, -.43f, .43f, -.92f, .4f, (x, z) =>
                deck + .135f + .010f * Mathf.Sin(z * 14f + phase) * Mathf.Sin(x * 11f + phase * 2f) - Mathf.Max(0f, Mathf.Abs(x) - .38f) * 1.6f),
                Mat("CotBlanket", new Color(.33f, .32f, .29f), .05f), Vector3.zero, Vector3.zero, Vector3.one);
            ShGo(root, "Pillow", ShPillow(), Mat("CotPillow", new Color(.80f, .77f, .70f), .04f), new Vector3(.03f, deck + .15f, .68f), new Vector3(5f, seed * 6f - 5f, 0f), new Vector3(.29f, .06f, .17f));
        }
    }
}
#endif
