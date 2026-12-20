// Bohaté procedurální textury fasád (cihla, kámen, omítka, obklad) s normal mapou, bezešvé 256 px.
// Návrh: GPT 6.3 Astra přes OmniRoute; revize a zapojení Claude.
#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        /// <summary>
        /// One seamless window bay per storey, with matching tangent-space normals.
        /// windowStyle: Window, Arched, Shutters, Warehouse, Modern.
        /// wallKind: Brick, Stone, Render, Panel.
        /// </summary>
        static Texture2D RichFacadeTexture(string windowStyle, string wallKind, out Texture2D normalMap)
        {
            const int size = 256;
            const int mask = size - 1;
            const float inv = 1f / size;

            string stem = $"{TexDir}/T_Facade2_{windowStyle}_{wallKind}";
            string bcPath = stem + "_BC.png";
            string nPath = stem + "_N.png";

            if (File.Exists(bcPath) && File.Exists(nPath))
            {
                normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
            }

            Directory.CreateDirectory(TexDir);

            // Stable FNV-1a seed, independent of the building generator's random state.
            uint seed = 2166136261u;
            foreach (char c in windowStyle + "|" + wallKind)
                seed = unchecked((seed ^ c) * 16777619u);

            var rng = new System.Random(unchecked((int)seed));
            float Rand(float min, float max) =>
                min + (max - min) * (float)rng.NextDouble();

            float Frac(float x) => x - Mathf.Floor(x);
            float Sq(float x) => x * x;
            float Edge(float x) => Mathf.Min(Frac(x), 1f - Frac(x));
            float Smooth(float a, float b, float x)
            {
                float t = Mathf.Clamp01((x - a) / (b - a));
                return t * t * (3f - 2f * t);
            }

            Color Grey(float value) => new Color(value, value, value, 1f);

            // Four translated samples produce periodic noise in both directions.
            float ox = Rand(10f, 90f), oy = Rand(10f, 90f);
            float Noise(float u, float v, float sx, float sy)
            {
                float x = ox + u * sx, y = oy + v * sy;
                float tx = u * u * (3f - 2f * u);
                float ty = v * v * (3f - 2f * v);
                float a = Mathf.Lerp(Mathf.PerlinNoise(x, y),
                                     Mathf.PerlinNoise(x - sx, y), tx);
                float b = Mathf.Lerp(Mathf.PerlinNoise(x, y - sy),
                                     Mathf.PerlinNoise(x - sx, y - sy), tx);
                return Mathf.Lerp(a, b, ty);
            }

            bool brick = wallKind == "Brick";
            bool stone = wallKind == "Stone";
            bool panel = wallKind == "Panel";
            bool arched = windowStyle == "Arched";
            bool shutters = windowStyle == "Shutters";
            bool warehouse = windowStyle == "Warehouse";
            bool modern = windowStyle == "Modern";
            bool metal = warehouse || modern;

            int cols = brick ? 15 : stone ? 3 : 3;
            int rows = brick ? 36 : stone ? 4 : 2;
            var blocks = new Color[cols * rows];
            var relief = new float[blocks.Length];

            for (int i = 0; i < blocks.Length; i++)
            {
                float value = brick ? Rand(.72f, .99f) :
                              stone ? Rand(.77f, .96f) : Rand(.82f, .92f);
                float hue = Rand(-.018f, .018f);
                blocks[i] = new Color(value + hue, value, value - hue, 1f);
                relief[i] = Rand(-.012f, .012f);
            }

            var albedo = new Color[size * size];
            var heights = new float[size * size];
            var normals = new Color[size * size];

            float left = modern ? .22f : warehouse ? .14f : arched ? .34f : .27f;
            float right = 1f - left;
            float bottom = modern ? .06f : warehouse ? .24f : .22f;
            float top = modern ? .94f : arched ? .80f : .84f;
            float inset = modern ? .016f : warehouse ? .022f : .03f;
            float sillY = bottom - (modern ? .014f : .025f);
            float sillLeft = left - (modern ? .012f : .036f);
            float sillRight = 1f - sillLeft;

            float curtainSide = Rand(0f, 1f) < .5f ? -1f : 1f;
            float curtainWidth = Rand(.18f, .31f);
            float streakA = Rand(.008f, .017f);
            float streakB = Rand(.008f, .017f);
            float phase = Rand(0f, 6.283185f);

            // Short, tapered plaster cracks, kept inside the tile.
            var crackX = new float[4];
            var crackY = new float[4];
            var crackLength = new float[4];
            var crackSlope = new float[4];

            for (int i = 0; i < crackX.Length; i++)
            {
                crackX[i] = (i & 1) == 0 ? Rand(.06f, .18f) : Rand(.82f, .94f);
                crackY[i] = Rand(.30f, .94f);
                crackLength[i] = Rand(.08f, .23f);
                crackSlope[i] = Rand(-.15f, .15f);
            }

            Color painted = new Color(.88f, .87f, .83f);
            Color iron = new Color(.235f, .25f, .26f);
            Color frame = metal ? iron : painted;

            for (int y = 0; y < size; y++)
            {
                float v = (y + .5f) * inv;

                for (int x = 0; x < size; x++)
                {
                    int index = y * size + x;
                    float u = (x + .5f) * inv;
                    float dx = Mathf.Abs(u - .5f);
                    float grain = Rand(-1f, 1f);
                    float blotch = Noise(u, v, 4f, 4f) - .5f;
                    float grime = Noise(u, v, 17f, 6f);
                    float detail = Noise(u, v, 34f, 29f) - .5f;

                    Color c;
                    float h;

                    // Integer cell counts and even running-bond courses.
                    if (brick || stone || panel)
                    {
                        float cy = v * rows;
                        int row = Mathf.FloorToInt(cy);
                        float cx = u * cols + (!panel && (row & 1) != 0 ? .5f : 0f);
                        int col = Mathf.FloorToInt(cx) % cols;
                        int id = row * cols + col;

                        float ex = Edge(cx) * size / cols;
                        float ey = Edge(cy) * size / rows;
                        float d = Mathf.Min(ex, ey);
                        float joint = panel ? .58f : stone ? .65f : .72f;
                        float face = Smooth(joint - .45f, joint + .65f,
                                            d + (panel ? 0f : detail * .45f));

                        Color mortar = Grey(panel ? .39f : stone ? .68f : .95f);
                        float variation = panel ? grain * .004f :
                            grain * .018f + detail * .065f + blotch * .045f;

                        c = Color.Lerp(mortar, blocks[id] + Grey(variation), face);
                        h = Mathf.Lerp(panel ? -.085f : -.105f,
                            relief[id] + (panel ? .001f : .009f) * grain
                            + detail * (panel ? .003f : .023f), face);

                        // Slightly worn arrises on masonry.
                        if (!panel)
                            c *= 1f - .035f * face * (1f - Smooth(1f, 2.4f, d));
                    }
                    else
                    {
                        c = Grey(.88f + blotch * .14f + detail * .035f + grain * .013f);
                        h = blotch * .022f + detail * .009f + grain * .004f;

                        for (int k = 0; k < crackX.Length; k++)
                        {
                            float t = (crackY[k] - v) / crackLength[k];
                            if (t <= 0f || t >= 1f) continue;

                            float path = crackX[k] + t * crackLength[k] * crackSlope[k]
                                + .005f * Mathf.Sin(t * 19f + k)
                                + .002f * Mathf.Sin(t * 57f + k * 3f);
                            float crack = (1f - Smooth(.0005f, .003f, Mathf.Abs(u - path)))
                                * Mathf.Sin(t * Mathf.PI);
                            c *= 1f - .11f * crack;
                            h -= .034f * crack;
                        }
                    }

                    // Periodic storey-line dirt and rain below the sill corners.
                    float baseDirt = 1f - Smooth(0f, .06f, Mathf.Min(v, 1f - v));
                    float rain = 0f;
                    if (v < sillY)
                    {
                        float fall = sillY - v;
                        float drift = (grime - .5f) * .014f;
                        float a = (u - sillLeft - drift) / streakA;
                        float b = (u - sillRight - drift) / streakB;
                        rain = (Mathf.Exp(-Sq(a)) + Mathf.Exp(-Sq(b)))
                            * (1f - Smooth(.01f, .19f, fall))
                            * Smooth(0f, .018f, v);
                    }

                    float dirt = Mathf.Min(.12f, .036f * baseDirt
                        + .055f * Mathf.Clamp01(grime) + .084f * rain);
                    c *= 1f - dirt;

                    // Masonry surround following the elliptical arched head.
                    if (arched && v >= top)
                    {
                        float ax = (u - .5f) / .16f;
                        float ay = (v - top) / .10f;
                        float radius = Mathf.Sqrt(ax * ax + ay * ay);
                        float angle = Mathf.Atan2(ay, ax) / Mathf.PI;
                        float sector = angle * 13f;
                        bool key = Mathf.Abs(angle - .5f) < .5f / 13f;
                        float outer = key ? 1.49f : 1.36f;

                        if (radius >= 1f && radius <= outer)
                        {
                            float face = Smooth(.012f, .07f, Edge(sector));
                            float tone = .90f + .035f * Mathf.Sin(Mathf.Floor(sector) * 7.3f);
                            c = Grey(Mathf.Lerp(.70f, key ? .98f : tone, face)
                                     + grain * .012f);
                            h = Mathf.Lerp(-.045f, key ? .13f : .085f, face);
                        }
                    }

                    // Shallow segmental brick lintel with radial mortar joints.
                    if (warehouse && dx < .39f && v >= top)
                    {
                        float rise = .072f * (1f - Sq(dx / .39f));
                        float band = v - top - rise;
                        if (band >= 0f && band < .052f)
                        {
                            float sector = .5f + (u - .5f) / (.78f + band * .42f);
                            float face = Smooth(.018f, .075f, Edge(sector * 23f));
                            float tone = .79f + .095f *
                                Mathf.Sin(Mathf.Floor(sector * 23f) * 13.7f + phase);
                            c = Grey(Mathf.Lerp(.95f, tone, face) + grain * .015f);
                            h = Mathf.Lerp(-.055f, .085f, face);
                        }
                    }

                    // Painted timber shutters with raised rails and overlapping slats.
                    if (shutters && dx >= .24f && dx <= .38f &&
                        v >= bottom && v <= top)
                    {
                        float sx = (dx - .24f) / .14f;
                        float sy = (v - bottom) / (top - bottom);
                        bool rail = sx < .115f || sx > .885f ||
                                    sy < .035f || sy > .965f || Mathf.Abs(sy - .5f) < .019f;
                        float slat = Frac(sy * 23f);
                        float ridge = Smooth(0f, .16f, slat) * (1f - .65f * slat);
                        float value = rail ? 1.12f : .75f + .39f * ridge;
                        c = new Color(.105f, .215f, .165f) * (value + grain * .025f);
                        h = rail ? .155f : .065f + ridge * .075f;
                    }

                    // Opening and matching inset, including the arched glass.
                    bool opening = u >= left && u <= right && v >= bottom && v <= top;
                    bool glass = u >= left + inset && u <= right - inset &&
                                 v >= bottom + inset && v <= top - inset;

                    if (arched)
                    {
                        if (v > top)
                            opening = Sq(dx / .16f) + Sq((v - top) / .10f) <= 1f;
                        if (v >= top - inset)
                            glass = dx <= .16f - inset && (v <= top ||
                                Sq(dx / (.16f - inset)) +
                                Sq((v - top) / (.10f - inset)) <= 1f);
                    }

                    if (opening)
                    {
                        float gu = (u - left - inset) / (right - left - 2f * inset);
                        float gv = (v - bottom - inset) / (top - bottom - 2f * inset);
                        bool bar;

                        if (warehouse)
                            bar = Edge(gu * 3f) < .032f || Edge(gv * 4f) < .044f;
                        else if (modern)
                            bar = dx < .006f;
                        else
                            bar = dx < .009f || (!arched && Mathf.Abs(v - .66f) < .009f);

                        if (!glass || bar)
                        {
                            float bevel = Mathf.Min(.5f - left - dx, v - bottom);
                            if (!arched) bevel = Mathf.Min(bevel, top - v);
                            float shade = bar ? .94f : .90f + .10f * Smooth(0f, .009f, bevel);
                            c = frame * (shade + grain * .012f);
                            h = bar ? .105f : .145f + .025f * Smooth(0f, .009f, bevel);
                        }
                        else if (modern && v >= .29f && v <= .365f)
                        {
                            float edge = Mathf.Min(v - .29f, .365f - v);
                            c = new Color(.19f, .225f, .245f) *
                                (.83f + .17f * Smooth(0f, .006f, edge));
                            h = .035f;
                        }
                        else
                        {
                            float sky = Mathf.Clamp01(gv);
                            float diagonal = Mathf.Exp(-Sq((gu - .62f * gv - .13f) / .075f));
                            float side = curtainSide < 0f ? gu : 1f - gu;
                            float curtain = 1f - Smooth(curtainWidth - .035f,
                                                        curtainWidth + .035f, side);
                            float folds = .65f + .35f * Mathf.Sin(gu * 87f + phase);
                            float light = .093f + .045f * sky + .011f * diagonal
                                + .012f * curtain * folds + blotch * .009f;
                            c = new Color(light * .86f, light, light * 1.14f);
                            h = -.145f;
                        }
                    }

                    // Projecting sill with a lighter upper lip and shaded underside.
                    if (u >= sillLeft && u <= sillRight && v >= sillY && v < bottom)
                    {
                        float t = (v - sillY) / (bottom - sillY);
                        float lip = Smooth(0f, .28f, t);
                        c = (metal ? iron : Grey(.91f)) * (.76f + .24f * lip + grain * .01f);
                        h = .13f + .105f * lip;
                    }

                    c.a = 1f;
                    albedo[index] = c;
                    heights[index] = h;
                }
            }

            // Wrapped central differences in Unity's positive-Y tangent convention.
            const float normalStrength = 3.2f;
            for (int y = 0; y < size; y++)
            {
                int row = y * size;
                int below = ((y - 1) & mask) * size;
                int above = ((y + 1) & mask) * size;

                for (int x = 0; x < size; x++)
                {
                    float dx = heights[row + ((x + 1) & mask)]
                             - heights[row + ((x - 1) & mask)];
                    float dy = heights[above + x] - heights[below + x];
                    Vector3 n = new Vector3(-dx * normalStrength, -dy * normalStrength, 1f).normalized;
                    normals[row + x] = new Color(n.x * .5f + .5f, n.y * .5f + .5f,
                                                 n.z * .5f + .5f, 1f);
                }
            }

            void WriteTexture(string path, Color[] pixels, bool isNormal)
            {
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, isNormal);
                try
                {
                    tex.SetPixels(pixels);
                    tex.Apply(false, false);
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(tex);
                }

                AssetDatabase.ImportAsset(path,
                    ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = isNormal
                    ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !isNormal;
                importer.convertToNormalmap = false;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            WriteTexture(bcPath, albedo, false);
            WriteTexture(nPath, normals, true);

            normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
        }

        static void ApplyNormalMap(Material m, Texture2D normalMap, float strength = 1f)
        {
            if (m == null || normalMap == null) return;

            m.SetTexture("_BumpMap", normalMap);
            m.SetFloat("_BumpScale", strength);
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
        }
    }
}
#endif