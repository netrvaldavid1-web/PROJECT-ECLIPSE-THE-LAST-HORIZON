// Procedurální textury povrchů ulic a střech (asfalt, dlažby, kočičí hlavy, nábřeží, břidlice, tašky, plech, lepenka), 512 px + normal mapa.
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
        /// Returns a seamless surface texture and its tangent-space normal map.
        /// World-space UVs are measured in metres divided by tileMeters.
        /// </summary>
        static Texture2D SurfaceTexture(string kind, out Texture2D normalMap, out float tileMeters)
        {
            normalMap = null;
            switch (kind)
            {
                case "Asphalt":         tileMeters = 8f; break;
                case "Pavement":        tileMeters = 2.4f; break;
                case "StonePaving":     tileMeters = 3f; break;
                case "Cobble":          tileMeters = 2f; break;
                case "Courtyard":       tileMeters = 4f; break;
                case "QuayConcrete":    tileMeters = 6f; break;
                case "Roof_Slate":      tileMeters = 2f; break;
                case "Roof_Terracotta": tileMeters = 2f; break;
                case "Roof_Warehouse":  tileMeters = 4f; break;
                case "Roof":            tileMeters = 4f; break;
                default: tileMeters = 0f; return null;
            }

            string prefix = $"{TexDir}/T_Surface_{kind}";
            string bcPath = prefix + "_BC.png";
            string nPath = prefix + "_N.png";

            if (File.Exists(bcPath) && File.Exists(nPath))
            {
                Texture2D bc = AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
                normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
                if (bc != null && normalMap != null)
                    return bc;
            }

            Directory.CreateDirectory(TexDir);
            var surface = new SurfacePainter(kind);
            surface.Paint(kind);
            surface.Save(bcPath, nPath);

            ImportSurfaceMap(bcPath, false);
            ImportSurfaceMap(nPath, true);

            normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(nPath);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(bcPath);
        }

        static void ImportSurfaceMap(string path, bool normal)
        {
            AssetDatabase.ImportAsset(path,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal
                ? TextureImporterType.NormalMap
                : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.convertToNormalmap = false;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.maxTextureSize = 512;
            importer.SaveAndReimport();
        }

        sealed class SurfacePainter
        {
            const int S = 512;
            const int Mask = S - 1;
            const int Count = S * S;
            const float Tau = Mathf.PI * 2f;

            readonly System.Random random;
            readonly float[] value = new float[Count];
            readonly float[] height = new float[Count];
            readonly float[] moss = new float[Count];
            readonly float[] grain = new float[Count];
            readonly float[] fine;
            readonly float[] medium;
            readonly float[] broad;
            readonly float[] cloud;

            public SurfacePainter(string kind)
            {
                uint hash = 2166136261u;
                unchecked
                {
                    foreach (char c in kind)
                        hash = (hash ^ c) * 16777619u;
                }

                random = new System.Random((int)(hash & 0x7fffffffu));
                for (int i = 0; i < Count; i++)
                    grain[i] = Next(-1f, 1f);

                fine = Noise(128, 128);
                medium = Noise(37, 37);
                broad = Noise(11, 11);
                cloud = Noise(5, 5);
            }

            float Next(float min = 0f, float max = 1f)
            {
                return min + (float)random.NextDouble() * (max - min);
            }

            static int Pixel(int x, int y)
            {
                return (x & Mask) + ((y & Mask) << 9);
            }

            static float Smooth(float a, float b, float x)
            {
                float t = Mathf.Clamp01((x - a) / (b - a));
                return t * t * (3f - 2f * t);
            }

            static float Frac(float x) => x - Mathf.Floor(x);

            static float Edge(float x) => Mathf.Min(x, 1f - x);

            // Periodic lattice noise with independently selectable axis frequencies.
            float[] Noise(int nx, int ny)
            {
                var lattice = new float[nx * ny];
                var output = new float[Count];
                for (int i = 0; i < lattice.Length; i++)
                    lattice[i] = Next(-1f, 1f);

                for (int y = 0; y < S; y++)
                {
                    float fy = y * (float)ny / S;
                    int y0 = (int)fy;
                    int y1 = (y0 + 1) % ny;
                    float ty = Smooth(0f, 1f, fy - y0);

                    for (int x = 0; x < S; x++)
                    {
                        float fx = x * (float)nx / S;
                        int x0 = (int)fx;
                        int x1 = (x0 + 1) % nx;
                        float tx = Smooth(0f, 1f, fx - x0);
                        float a = Mathf.Lerp(lattice[y0 * nx + x0], lattice[y0 * nx + x1], tx);
                        float b = Mathf.Lerp(lattice[y1 * nx + x0], lattice[y1 * nx + x1], tx);
                        output[y * S + x] = Mathf.Lerp(a, b, ty);
                    }
                }
                return output;
            }

            // Rotated, wrapped elliptical stamps with optional irregular boundaries.
            void Spot(float cx, float cy, float rx, float ry, float angle,
                float shade, float relief, float rough = 0f, float green = 0f,
                float inner = 0.25f, float grit = 0f)
            {
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                int extent = Mathf.CeilToInt(Mathf.Max(rx, ry) * (1f + rough) + 1f);

                for (int y = Mathf.FloorToInt(cy) - extent; y <= cy + extent; y++)
                for (int x = Mathf.FloorToInt(cx) - extent; x <= cx + extent; x++)
                {
                    int i = Pixel(x, y);
                    float dx = x - cx, dy = y - cy;
                    float u = (dx * c + dy * s) / rx;
                    float v = (dy * c - dx * s) / ry;
                    float d = Mathf.Sqrt(u * u + v * v);
                    d += rough * (0.65f * medium[i] + 0.35f * fine[i]);
                    float w = 1f - Smooth(inner, 1f, d);
                    if (w <= 0f) continue;

                    value[i] += w * (shade + grit * grain[i]);
                    height[i] += w * (relief + grit * fine[i]);
                    moss[i] = Mathf.Max(moss[i], green * w);
                }
            }

            void Scatter(int count, float minRadius, float maxRadius,
                float aspect, float shade, float relief, float rough = 0.2f,
                float green = 0f, float grit = 0f)
            {
                for (int n = 0; n < count; n++)
                {
                    float radius = Next(minRadius, maxRadius);
                    float strength = Next(0.55f, 1f);
                    Spot(Next(0, S), Next(0, S), radius,
                        radius * Next(aspect, 1f), Next(0, Tau),
                        shade * strength, relief * strength, rough, green, 0.3f, grit);
                }
            }

            void Crack(float x, float y, float angle, int steps, float width, int branches)
            {
                float heading = angle;
                for (int k = 0; k < steps; k++)
                {
                    heading += Next(-0.45f, 0.45f);
                    heading = Mathf.Lerp(heading, angle, 0.12f);
                    float distance = Next(1.7f, 4.5f);
                    float dx = Mathf.Cos(heading) * distance;
                    float dy = Mathf.Sin(heading) * distance;
                    float radius = width * Next(0.7f, 1.25f)
                        * Mathf.Lerp(1f, 0.45f, k / (float)steps);

                    for (float t = 0f; t < distance; t += 0.65f)
                    {
                        float px = x + dx * t / distance;
                        float py = y + dy * t / distance;
                        int r = Mathf.CeilToInt(radius + 1f);
                        for (int iy = (int)py - r; iy <= py + r; iy++)
                        for (int ix = (int)px - r; ix <= px + r; ix++)
                        {
                            float a = ix - px, b = iy - py;
                            float w = 1f - Smooth(radius * 0.15f, radius + 0.45f,
                                Mathf.Sqrt(a * a + b * b));
                            int i = Pixel(ix, iy);
                            value[i] = Mathf.Min(value[i], 0.94f - 0.53f * w);
                            height[i] = Mathf.Min(height[i], 0.08f - 0.29f * w);
                        }
                    }

                    x += dx;
                    y += dy;
                    if (branches > 0 && k > 3 && Next() < 0.09f)
                    {
                        Crack(x, y, heading + (Next() < 0.5f ? -1f : 1f) * Next(0.6f, 1.3f),
                            random.Next(4, 15), width * 0.65f, branches - 1);
                    }
                }
            }

            public void Paint(string kind)
            {
                for (int i = 0; i < Count; i++)
                {
                    value[i] = 0.91f + 0.026f * broad[i] + 0.017f * medium[i]
                        + 0.014f * fine[i] + 0.016f * grain[i];
                    height[i] = 0.018f * fine[i] + 0.009f * grain[i] + 0.025f * medium[i];
                }

                switch (kind)
                {
                    case "Asphalt": Asphalt(); break;
                    case "Pavement": Masonry(4, 4, kind); break;
                    case "StonePaving": Masonry(5, 4, kind); break;
                    case "Cobble": Masonry(20, 14, kind); break;
                    case "Courtyard": Courtyard(); break;
                    case "QuayConcrete": Masonry(2, 2, kind); break;
                    case "Roof_Slate": Courses(8, 10, true); break;
                    case "Roof_Terracotta": Courses(7, 8, false); break;
                    case "Roof_Warehouse": Warehouse(); break;
                    case "Roof": FlatRoof(); break;
                }
            }

            void Asphalt()
            {
                for (int i = 0; i < Count; i++)
                {
                    value[i] += 0.043f * grain[i] + 0.027f * fine[i];
                    height[i] += 0.028f * grain[i] + 0.022f * fine[i];
                }

                for (int p = 0; p < 5; p++)
                {
                    int x0 = random.Next(S), y0 = random.Next(S);
                    int w = random.Next(32, 113), h = random.Next(23, 80);
                    float shade = Next(-0.09f, 0.025f);
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = Pixel(x0 + x, y0 + y);
                        float d = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                        float edge = 1f - Smooth(0f, 2f, d + fine[i]);
                        value[i] += shade - 0.085f * edge;
                        height[i] += 0.045f - 0.09f * edge;
                    }
                }

                Scatter(7, 12, 39, 0.4f, -0.15f, 0f, 0.32f);
                for (int n = 0; n < 6; n++)
                    Crack(Next(0, S), Next(0, S), Next(0, Tau), random.Next(20, 65), 1.35f, 2);
                Scatter(5, 5, 14, 0.55f, -0.35f, -0.38f, 0.35f, 0f, 0.11f);
            }

            void Masonry(int rows, int cols, string kind)
            {
                bool stone = kind == "StonePaving", cobble = kind == "Cobble";
                bool quay = kind == "QuayConcrete";
                float rowH = S / (float)rows, colW = S / (float)cols;
                float joint = cobble ? 1.25f : stone ? 1.15f : quay ? 0.9f : 0.78f;
                float bevel = cobble ? 2.1f : stone ? 2.8f : 1.35f;

                for (int row = 0; row < rows; row++)
                {
                    float offset = (stone || cobble) ? (row % 2) * colW * 0.5f : 0f;
                    float left = offset;
                    for (int col = 0; col < cols; col++)
                    {
                        float right = offset + (col + 1) * colW;
                        if (stone && col < cols - 1) right += Next(-0.25f, 0.25f) * colW;
                        float shade = Next(-1f, 1f) * (cobble ? 0.075f : 0.045f);
                        float tx = Next(-0.14f, 0.14f), ty = Next(-0.14f, 0.14f);
                        float chip = Next() < 0.4f ? Next(2f, 8f) : 0f;

                        for (int y = Mathf.CeilToInt(row * rowH); y < (row + 1) * rowH; y++)
                        for (int x = Mathf.CeilToInt(left); x < right; x++)
                        {
                            int i = Pixel(x, y);
                            float u = (x - left) / (right - left);
                            float v = (y - row * rowH) / rowH;
                            float dx = Edge(u) * (right - left), dy = Edge(v) * rowH;
                            float d = Mathf.Min(dx, dy);
                            d += (stone || cobble ? 0.65f : 0.18f) * fine[i];
                            if (!cobble && u < 0.5f && v < 0.5f)
                                d = Mathf.Min(d, dx + dy - chip + 1.7f * fine[i]);

                            float seam = 1f - Smooth(joint - 0.5f, joint + 0.55f, d);
                            float face = Smooth(joint - 0.3f, joint + bevel, d);
                            float dome = 16f * u * (1f - u) * v * (1f - v);
                            float speckle = stone || cobble ? 0.048f : 0.012f;
                            value[i] += shade + speckle * grain[i] - 0.055f * (1f - face);
                            value[i] -= seam * (0.38f + 0.05f * broad[i] - 0.04f * grain[i]);
                            height[i] += (tx * (u - 0.5f) + ty * (v - 0.5f)) * face;
                            height[i] -= (1f - face) * (cobble ? 0.37f : 0.24f);
                            if (cobble) height[i] += 0.27f * dome + seam * grain[i] * 0.055f;
                            if (stone) value[i] -= 0.07f * (1f - face) * (1f + medium[i]);
                            if (quay)
                            {
                                float mark = 1f - Smooth(0f, 1.6f, Edge(Frac(u * 5f)) * colW / 5f);
                                value[i] -= mark * 0.036f;
                                height[i] -= mark * 0.035f;
                            }
                        }
                        left = right;
                    }
                }

                if (kind == "Pavement")
                {
                    Crack(128, 175, 0.3f, 34, 1.05f, 1);
                    Crack(387, 384, -1.2f, 27, 0.95f, 1);
                    Scatter(39, 1.2f, 4.5f, 0.6f, -0.25f, 0.025f);
                }
                if (!quay) return;

                for (int i = 0; i < Count; i++)
                    value[i] += 0.11f * Smooth(0.24f, 0.8f, broad[i] + medium[i] * 0.4f);
                for (int n = 0; n < 12; n++)
                    Spot(Next(0, S), Next(0, S), Next(1.5f, 5f), Next(9f, 39f),
                        Next(-0.12f, 0.12f), -0.14f, 0f, 0.25f);
                Scatter(17, 3f, 13f, 0.45f, -0.23f, -0.24f, 0.42f, 0f, 0.12f);
            }

            void Courtyard()
            {
                for (int i = 0; i < Count; i++)
                {
                    float patch = Smooth(0.12f, 0.75f, cloud[i] + broad[i] * 0.6f + fine[i] * 0.2f);
                    value[i] += 0.04f * grain[i] - 0.12f * patch;
                    height[i] += 0.04f * grain[i] + 0.08f * medium[i];
                    moss[i] = patch * 0.8f;
                }

                const int cells = 88;
                float size = S / (float)cells;
                for (int y = 0; y < cells; y++)
                for (int x = 0; x < cells; x++)
                {
                    if (Next() < 0.36f) continue;
                    float radius = Next(0.9f, 3.2f);
                    Spot((x + Next(0.2f, 0.8f)) * size, (y + Next(0.2f, 0.8f)) * size,
                        radius, radius * Next(0.5f, 1f), Next(0, Tau),
                        Next(-0.16f, 0.09f), Next(0.06f, 0.21f), 0.15f);
                }

                for (int n = 0; n < 15; n++)
                {
                    float x = Next(0, S), y = Next(0, S);
                    for (int j = 0; j < 8; j++)
                        Spot(x + Next(-4, 4), y + Next(-4, 4), Next(2, 6), 0.85f,
                            Next(0, Tau), -0.16f, 0.08f, 0.1f, 1f);
                }
                Scatter(24, 3f, 7f, 0.32f, -0.24f, 0.07f, 0.3f);
            }

            void Courses(int rows, int cols, bool slate)
            {
                float rowH = S / (float)rows, colW = S / (float)cols;
                float[] streak = Noise(61, 6);
                for (int row = 0; row < rows; row++)
                {
                    float offset = slate ? (row % 2) * colW * 0.5f : 0f;
                    float left = offset;
                    for (int col = 0; col < cols; col++)
                    {
                        float right = offset + (col + 1) * colW;
                        if (slate && col < cols - 1) right += Next(-0.11f, 0.11f) * colW;
                        float shade = Next(-0.055f, 0.055f);
                        bool broken = slate && ((row == 2 && col == 3) || (row == 6 && col == 8));

                        for (int y = Mathf.CeilToInt(row * rowH); y < (row + 1) * rowH; y++)
                        for (int x = Mathf.CeilToInt(left); x < right; x++)
                        {
                            int i = Pixel(x, y);
                            float u = (x - left) / (right - left);
                            float v = (y - row * rowH) / rowH;
                            float bottom = v * rowH + (slate ? fine[i] * 0.65f : 0f);
                            float shadow = 1f - Smooth(0f, slate ? 4f : 6f, bottom);
                            float gap = 1f - Smooth(0.2f, 1.8f, Edge(u) * (right - left));
                            float ridge = 0.5f + 0.5f * Mathf.Cos(Tau * (u - 0.25f));
                            value[i] += shade - 0.34f * shadow - 0.22f * gap;
                            height[i] += 0.35f * (1f - v) - 0.19f * gap - 0.13f * shadow;
                            if (slate)
                            {
                                height[i] += 0.035f * medium[i];
                                if (broken && v < 0.52f + 0.3f * u + 0.08f * medium[i])
                                {
                                    value[i] -= 0.32f;
                                    height[i] -= 0.48f;
                                }
                            }
                            else
                            {
                                height[i] += 1.7f * ridge;
                                value[i] += 0.032f * ridge
                                    - 0.15f * Smooth(0.2f, 0.9f, streak[i] + broad[i] * 0.5f);
                            }
                        }
                        left = right;
                    }
                }
                if (slate) Scatter(85, 1.5f, 6f, 0.6f, -0.105f, 0.035f, 0.4f);
            }

            void Warehouse()
            {
                float[] streak = Noise(53, 5);
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = Pixel(x, y);
                    float u = Frac(x * 16f / S), v = Frac(y * 3f / S);
                    float rib = 1f - Smooth(0.035f, 0.19f, Edge(u));
                    float lap = 1f - Smooth(0f, 0.024f, v);
                    float rust = Smooth(0.25f, 0.85f, broad[i] + streak[i] * 0.6f + fine[i] * 0.25f);
                    value[i] += 0.025f * rib - 0.22f * lap - 0.17f * rust;
                    height[i] = 0.66f * rib + 0.21f * (1f - v) - 0.09f * lap
                        + 0.007f * grain[i] + 0.015f * rust * fine[i];
                }

                for (int row = 0; row < 3; row++)
                for (int col = 0; col < 16; col++)
                    Spot(col * 32f + 7f, row * S / 3f + 6f, 1.8f, 1.8f, 0f, -0.3f, 0.19f);
                Scatter(12, 6f, 19f, 0.4f, -0.045f, -0.32f, 0.12f);
            }

            void FlatRoof()
            {
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = Pixel(x, y);
                    float u = Frac(x * 4f / S);
                    float v = Frac(y * 2f / S + (x / 128 % 2) * 0.5f);
                    float seam = 1f - Smooth(0f, 3f, Mathf.Min(u * 128f, v * 256f));
                    value[i] += 0.025f * grain[i] - 0.21f * seam;
                    height[i] += 0.15f * (1f - u) - 0.12f * seam + 0.018f * grain[i];
                }
                Scatter(1800, 0.7f, 2.1f, 0.55f, -0.115f, 0.12f);
                Scatter(23, 3f, 10f, 0.65f, -0.035f, 0.28f, 0.08f);
                Scatter(8, 17f, 54f, 0.35f, -0.19f, -0.045f, 0.08f);
            }

            public void Save(string bcPath, string nPath)
            {
                var colors = new Color[Count];
                var normals = new Color[Count];

                double sum = 0;
                for (int i = 0; i < Count; i++)
                    sum += Mathf.Clamp(value[i], 0.35f, 1f);
                float correction = 0.885f - (float)(sum / Count);

                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    int i = Pixel(x, y);
                    float a = Mathf.Clamp(value[i] + correction, 0.35f, 1f);
                    float green = Mathf.Clamp01(moss[i]);
                    colors[i] = new Color(a * (1f - 0.085f * green), a,
                        a * (1f - 0.14f * green), 1f);

                    float dx = (height[Pixel(x + 1, y)] - height[Pixel(x - 1, y)]) * 0.5f;
                    float dy = (height[Pixel(x, y + 1)] - height[Pixel(x, y - 1)]) * 0.5f;
                    Vector3 n = new Vector3(-3f * dx, -3f * dy, 1f).normalized;
                    normals[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f,
                        n.z * 0.5f + 0.5f, 1f);
                }

                WritePng(bcPath, colors);
                WritePng(nPath, normals);
            }

            static void WritePng(string path, Color[] pixels)
            {
                // Raw channel values are already encoded for their target importer.
                var texture = new Texture2D(S, S, TextureFormat.RGBA32, false, true);
                try
                {
                    texture.SetPixels(pixels);
                    texture.Apply(false, false);
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
        }
    }
}
#endif