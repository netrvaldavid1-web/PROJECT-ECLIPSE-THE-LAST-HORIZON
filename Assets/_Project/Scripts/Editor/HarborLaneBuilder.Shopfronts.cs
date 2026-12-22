// Výlohy obchodů a balkony jako geometrie. Vlastní náhoda podle polohy budovy, aby se nezměnilo rozložení města.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        /// <summary>Výloha před plnou zdí: sokl, sloupky, světlíky, dveře, římsa s cedulí; podle seed i roleta, prkna nebo markýza.</summary>
        static void BuildShopfront(Transform parent, Vector3 basePos, Vector3 outward, bool alongX, float depth, float width, int seed)
        {
            var rnd = new System.Random(seed);
            float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            Vector3 right = Vector3.Cross(outward, Vector3.up).normalized;
            Vector3 origin = basePos - parent.position + outward * (depth * .5f) - right * (width * .5f);
            WallSpace New() => new() { Origin = origin, Right = right, Out = outward };
            WallSpace paint = New(), glass = New(), stone = New(), metal = New(), wood = New(), cloth = New();
            int variant = rnd.Next(10); // 0-4 malované dřevo, 5-6 hliník, 7-8 stažená roleta, 9 zatlučeno prkny
            bool modern = variant is 5 or 6, shutter = variant is 7 or 8, boards = variant == 9;
            const float Riser = .5f, Transom = 2.02f, Head = 2.42f, Top = 2.95f, G = .04f;
            var room = new Vector2(rnd.Next(1024), rnd.Next(1024));
            void Glass(float x0, float x1, float y0, float y1, float z)
            {
                Vector2 Uv(float x, float y) => room + new Vector2(x / 3.6f, y / 3.2f);
                glass.Quad(new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z), Vector3.forward, new[] { Uv(x0, y0), Uv(x1, y0), Uv(x1, y1), Uv(x0, y1) });
            }

            // krajní pilastry s patkou a hlavicí
            var side = modern ? metal : paint;
            foreach (float x in new[] { 0f, width - .3f })
            {
                side.Bar(x, x + .3f, 0f, Head, 0f, .15f);
                if (modern) continue;
                stone.Bar(x - .02f, x + .32f, 0f, .24f, 0f, .19f);
                side.Bar(x - .015f, x + .315f, Head - .16f, Head, .01f, .18f);
                side.Bar(x + .06f, x + .24f, .36f, Head - .28f, .15f, .163f);
            }

            // dveře
            float l = .3f, r = width - .3f, dw = 1.02f;
            float dx = rnd.Next(3) switch { 0 => l + .12f, 1 => (l + r - dw) * .5f, _ => r - dw - .12f };
            stone.Bar(dx - .1f, dx + dw + .1f, 0f, .07f, 0f, .34f);
            var leaf = modern ? metal : paint;
            leaf.Bar(dx - .08f, dx, .07f, Head, 0f, .13f);
            leaf.Bar(dx + dw, dx + dw + .08f, .07f, Head, 0f, .13f);
            leaf.Bar(dx, dx + dw, Transom + .07f, Transom + .14f, 0f, .12f);
            float bottom = modern ? .2f : .82f;
            leaf.Bar(dx + .01f, dx + .12f, .08f, Transom + .06f, 0f, .07f);
            leaf.Bar(dx + dw - .12f, dx + dw - .01f, .08f, Transom + .06f, 0f, .07f);
            leaf.Bar(dx + .12f, dx + dw - .12f, .08f, bottom, 0f, .068f);
            leaf.Bar(dx + .12f, dx + dw - .12f, Transom - .06f, Transom + .06f, 0f, .068f);
            if (!modern) leaf.Bar(dx + .22f, dx + dw - .22f, .34f, bottom - .1f, .068f, .08f);
            metal.Bar(dx + .13f, dx + dw - .13f, .09f, .28f, .068f, .074f);        // okopový plech
            metal.Bar(dx + dw - .085f, dx + dw - .055f, .95f, 1.35f, .10f, .125f); // madlo
            metal.Bar(dx + dw - .08f, dx + dw - .06f, .97f, 1.0f, .07f, .10f);
            metal.Bar(dx + dw - .08f, dx + dw - .06f, 1.3f, 1.33f, .07f, .10f);
            Glass(dx + .12f, dx + dw - .12f, bottom, Transom - .06f, G);
            Glass(dx, dx + dw, Transom + .14f, Head, G);

            // zasklená pole vlevo a vpravo od dveří
            Bay(l, dx - .08f);
            Bay(dx + dw + .08f, r);

            void Bay(float x0, float x1)
            {
                float w = x1 - x0;
                if (w < .05f) return;
                if (w < .5f) { side.Bar(x0, x1, 0f, Head, 0f, .10f, 0); return; }
                stone.Bar(x0, x1, 0f, .12f, 0f, .15f, 8);
                (modern ? metal : paint).Bar(x0, x1, .12f, Riser, 0f, .11f, 0);
                if (shutter)
                {
                    Slats(x0, x1, .52f);
                    return;
                }
                side.Bar(x0, x1, Riser, Riser + .06f, 0f, .16f, 12);
                Glass(x0, x1, Riser + .06f, Head, G);
                int panes = Mathf.Max(1, Mathf.RoundToInt(w / (modern ? 1.9f : 1.35f)));
                float step = w / panes, half = modern ? .025f : .035f;
                for (int i = 0; i < panes; i++)
                {
                    float a = x0 + i * step, b = a + step;
                    if (i > 0) side.Bar(a - half, a + half, Riser + .06f, Head, G, .11f, 3);
                    if (modern) continue;
                    paint.Bar(a + .12f, b - .12f, .2f, Riser - .07f, .11f, .124f);
                    for (int k = 1; k < 3; k++) paint.Bar(a + step * k / 3f - .013f, a + step * k / 3f + .013f, Transom, Head, G, .08f, 3); // světlík
                }
                side.Bar(x0, x1, Transom - .03f, Transom + .03f, G, modern ? .10f : .12f, 12);
                if (!boards) return;
                for (float y = Riser + .1f; y < 1.95f; y += .27f)
                {
                    float skew = Rnd(-.03f, .03f), y1 = y + .22f, a = x0 + Rnd(-.05f, .1f), b = x1 + Rnd(-.1f, .05f), z = .165f + Rnd(0f, .012f);
                    wood.Quad(new(a, y, z), new(b, y + skew, z), new(b, y1 + skew, z), new(a, y1, z), Vector3.forward, new[] { new Vector2(0, y), new Vector2(b - a, y), new Vector2(b - a, y1), new Vector2(0, y1) });
                    wood.Quad(new(a, y1, .12f), new(b, y1 + skew, .12f), new(b, y1 + skew, z), new(a, y1, z), Vector3.up);
                    wood.Quad(new(a, y, .12f), new(b, y + skew, .12f), new(b, y + skew, z), new(a, y, z), Vector3.down);
                }
            }

            void Slats(float x0, float x1, float from)
            {
                metal.Bar(x0, x0 + .05f, from, Head, 0f, .12f, 3);
                metal.Bar(x1 - .05f, x1, from, Head, 0f, .12f, 3);
                const float P = .085f;
                for (float y = from; y < Head - .01f; y += P)
                {
                    float m = Mathf.Min(y + P * .5f, Head), e = Mathf.Min(y + P, Head);
                    metal.Quad(new(x0 + .05f, y, .06f), new(x1 - .05f, y, .06f), new(x1 - .05f, m, .085f), new(x0 + .05f, m, .085f), new Vector3(0, -.025f, P * .5f));
                    metal.Quad(new(x0 + .05f, m, .085f), new(x1 - .05f, m, .085f), new(x1 - .05f, e, .06f), new(x0 + .05f, e, .06f), new Vector3(0, .025f, P * .5f));
                }
            }

            // římsa s cedulí
            var fascia = modern ? metal : paint;
            fascia.Bar(-.02f, width + .02f, Head, Top, 0f, .17f);
            fascia.Bar(-.04f, width + .04f, Head - .02f, Head + .035f, .01f, .21f);
            if (!modern)
            {
                fascia.Bar(-.05f, width + .05f, Top - .03f, Top + .03f, .01f, .24f);
                fascia.Bar(-.08f, width + .08f, Top + .03f, Top + .085f, .01f, .30f);
            }
            PlaceShopSign(parent, basePos + outward * (depth * .5f + .17f) + Vector3.up * ((Head + Top) * .5f), outward, width * .8f, .42f, seed);

            // markýza: vysunutá, nebo složená v kazetě
            if (!modern && !boards && rnd.Next(10) < 6)
            {
                float x0 = .15f, x1 = width - .15f;
                if (rnd.Next(2) == 0) cloth.Bar(x0, x1, Head - .15f, Head - .03f, .15f, .29f);
                else
                {
                    const float Y0 = 2.40f, Y1 = 2.14f, Z0 = .2f, Z1 = 1.15f;
                    cloth.Quad(new(x0, Y0, Z0), new(x1, Y0, Z0), new(x1, Y1, Z1), new(x0, Y1, Z1), new Vector3(0, Z1 - Z0, Y0 - Y1));
                    cloth.Quad(new(x0, Y0 - .01f, Z0), new(x1, Y0 - .01f, Z0), new(x1, Y1 - .01f, Z1), new(x0, Y1 - .01f, Z1), new Vector3(0, Z0 - Z1, Y1 - Y0));
                    cloth.Bar(x0, x1, Y1 - .16f, Y1, Z1 - .012f, Z1, 0);
                    cloth.Quad(new(x0, Y1 - .16f, Z1 - .012f), new(x1, Y1 - .16f, Z1 - .012f), new(x1, Y1, Z1 - .012f), new(x0, Y1, Z1 - .012f), Vector3.back);
                    foreach (float x in new[] { x0 + .25f, x1 - .27f }) metal.Bar(x, x + .02f, Y1 - .03f, Y1 - .01f, Z0, Z1 - .02f, 7);
                }
            }

            Color[] paints = { new(.13f, .22f, .17f), new(.33f, .13f, .12f), new(.14f, .19f, .28f), new(.13f, .13f, .13f), new(.62f, .57f, .46f), new(.36f, .40f, .38f) };
            Color[] cloths = { new(.42f, .14f, .12f), new(.17f, .28f, .21f), new(.16f, .22f, .32f), new(.60f, .54f, .42f) };
            int pi = rnd.Next(paints.Length), ci = rnd.Next(cloths.Length);
            AddPart(parent, "Shop_Woodwork", paint, Mat("Shop_Paint_" + pi, paints[pi], .42f));
            AddPart(parent, "Shop_Glazing", glass, WindowGlass());
            AddPart(parent, "Shop_Stone", stone, Mat("DT_Plinth", new Color(.42f, .4f, .37f)));
            AddPart(parent, "Shop_Metal", metal, shutter ? Mat("Shop_Shutter", new Color(.45f, .46f, .46f), .45f, null, .7f) : Mat("Shop_Metal", new Color(.22f, .225f, .23f), .55f, null, .8f));
            AddPart(parent, "Shop_Boards", wood, Mat("Shop_Boards", new Color(.50f, .39f, .26f), .15f));
            AddPart(parent, "Shop_Awning", cloth, Mat("Shop_Awning_" + ci, cloths[ci], .1f));
        }

        /// <summary>Balkon s kamennou deskou na konzolách a kovovým zábradlím z tyčí; at = střed desky u zdi.</summary>
        static void BuildBalcony(Transform parent, Vector3 at, Vector3 outward)
        {
            const float W = 1.7f, D = .95f, H = 1.0f;
            Vector3 right = Vector3.Cross(outward, Vector3.up).normalized;
            WallSpace New() => new() { Origin = at - parent.position - right * (W * .5f), Right = right, Out = outward };
            WallSpace slab = New(), iron = New();
            slab.Bar(0f, W, -.14f, 0f, 0f, D);
            slab.Bar(-.03f, W + .03f, -.05f, -.01f, 0f, D + .03f);
            foreach (float x in new[] { .18f, W - .32f })
            {
                slab.Bar(x, x + .14f, -.28f, -.13f, 0f, D * .7f);
                slab.Bar(x, x + .14f, -.44f, -.27f, 0f, D * .35f);
            }
            iron.Bar(0f, W, H - .04f, H, D - .06f, D - .01f);
            iron.Quad(new(0, H - .04f, D - .06f), new(W, H - .04f, D - .06f), new(W, H, D - .06f), new(0, H, D - .06f), Vector3.back);
            iron.Bar(0f, W, .08f, .11f, D - .05f, D - .02f);
            foreach (float x in new[] { 0f, W - .04f })
            {
                iron.Bar(x, x + .04f, H - .04f, H, 0f, D - .06f);
                iron.Bar(x, x + .04f, .08f, .11f, 0f, D - .05f);
                for (float z = .1f; z < D - .1f; z += .115f) Rod(x + .012f, z);
            }
            for (float x = .012f; x < W; x += .118f) Rod(x, D - .043f);
            void Rod(float x, float z)
            {
                iron.Bar(x, x + .016f, 0f, H - .03f, z, z + .016f, 3);
                iron.Quad(new(x, 0, z), new(x + .016f, 0, z), new(x + .016f, H - .03f, z), new(x, H - .03f, z), Vector3.back);
            }
            AddPart(parent, "Balcony_Slab", slab, Mat("DT_Stone", Color.white));
            AddPart(parent, "Balcony_Railing", iron, Mat("Balcony_Iron", new Color(.09f, .095f, .1f), .4f, null, .5f));
        }

        static void AddPart(Transform parent, string name, WallSpace part, Material m)
        {
            if (part.V.Count == 0) return;
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = part.ToMesh(name);
            child.AddComponent<MeshRenderer>().sharedMaterial = m;
            GameObjectUtility.SetStaticEditorFlags(child, StaticFlags);
        }
    }
}
#endif
