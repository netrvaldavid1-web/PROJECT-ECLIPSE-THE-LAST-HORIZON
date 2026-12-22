// Fasády jako geometrie: otvory ve zdi, ostění, rámy, parapety, okenice a samostatné sklo.
// Zeď je čistý fotoskenovaný materiál (WallMat), místnost za sklem počítá shader Eclipse/Window.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        /// <summary>Sbírá plochy v souřadnicích jedné stěny: x vpravo při pohledu z ulice, y nahoru, z ven.</summary>
        sealed class WallSpace
        {
            public readonly List<Vector3> V = new(), N = new();
            public readonly List<Vector2> UV = new();
            public readonly List<int> T = new();
            public Vector3 Origin, Right, Out;

            Vector3 P(float x, float y, float z) => Origin + Right * x + Vector3.up * y + Out * z;

            /// <summary>Čtyřúhelník; pořadí vrcholů se podle normály opraví samo.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2[] uv = null)
            {
                int i = V.Count;
                V.Add(P(a.x, a.y, a.z)); V.Add(P(b.x, b.y, b.z)); V.Add(P(c.x, c.y, c.z)); V.Add(P(d.x, d.y, d.z));
                Vector3 n = (Right * normal.x + Vector3.up * normal.y + Out * normal.z).normalized;
                for (int k = 0; k < 4; k++) { N.Add(n); UV.Add(uv != null ? uv[k] : new Vector2(k is 1 or 2 ? 1 : 0, k >= 2 ? 1 : 0)); }
                bool flip = Vector3.Dot(Vector3.Cross(V[i + 2] - V[i], V[i + 1] - V[i]) + Vector3.Cross(V[i + 3] - V[i], V[i + 2] - V[i]), n) < 0f;
                T.AddRange(flip ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            public void Front(float x0, float x1, float y0, float y1, float z)
            {
                if (x1 - x0 > .001f && y1 - y0 > .001f)
                    Quad(new(x0, y0, z), new(x1, y0, z), new(x1, y1, z), new(x0, y1, z), Vector3.forward);
            }

            /// <summary>Hranol bez zadní stěny; sides: 1 vlevo, 2 vpravo, 4 dole, 8 nahoře.</summary>
            public void Bar(float x0, float x1, float y0, float y1, float back, float front, int sides = 15)
            {
                Front(x0, x1, y0, y1, front);
                if ((sides & 1) != 0) Quad(new(x0, y0, back), new(x0, y0, front), new(x0, y1, front), new(x0, y1, back), Vector3.left);
                if ((sides & 2) != 0) Quad(new(x1, y0, back), new(x1, y0, front), new(x1, y1, front), new(x1, y1, back), Vector3.right);
                if ((sides & 4) != 0) Quad(new(x0, y0, back), new(x1, y0, back), new(x1, y0, front), new(x0, y0, front), Vector3.down);
                if ((sides & 8) != 0) Quad(new(x0, y1, back), new(x1, y1, back), new(x1, y1, front), new(x0, y1, front), Vector3.up);
            }

            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (V.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                m.SetVertices(V); m.SetNormals(N); m.SetUVs(0, UV); m.SetTriangles(T, 0);
                m.RecalculateBounds(); m.RecalculateTangents();
                return m;
            }
        }

        // otvor v poli fasády: vlevo, dole, vpravo, nahoře (podíl šířky osy a výšky patra), hloubka ostění v metrech
        static (float l, float b, float r, float t, float depth) Opening(string style) => style switch
        {
            "Curtain" => (.03f, .06f, .97f, .97f, .06f),
            "Modern" => (.20f, .22f, .80f, .92f, .12f),
            "Warehouse" => (.14f, .24f, .86f, .84f, .20f),
            "Arched" => (.33f, .22f, .67f, .82f, .20f),
            _ => (.33f, .22f, .67f, .84f, .18f)
        };

        static int _windowBlock; // každé stěně patří vlastní blok čísel oken, aby se místnosti neopakovaly

        /// <summary>Postaví zdi s okenními otvory, střechu a okna. solid(směr stěny, střed pole, patro) = pole bez okna.</summary>
        static void BuildFacade(GameObject go, Vector3 size, float bay, string style, Material wallMat, Material roofMat,
            bool withRoof, Func<Vector3, Vector3, int, bool> solid)
        {
            var o = Opening(style);
            bool arched = style == "Arched", metal = style is "Modern" or "Curtain" or "Warehouse", tall = size.y > 40f;
            WallSpace wall = new(), glass = new(), frame = new(), trim = new(), shutter = new();
            var parts = new[] { wall, glass, frame, trim, shutter };
            Vector3 h = size * .5f;
            int floors = Mathf.Max(1, Mathf.RoundToInt(size.y / Floor));
            float fh = size.y / floors;
            var sides = new (Vector3 origin, Vector3 right, Vector3 dir, float len)[]
            {
                (new(-h.x, 0, -h.z), Vector3.right, Vector3.back, size.x),
                (new(h.x, 0, h.z), Vector3.left, Vector3.forward, size.x),
                (new(-h.x, 0, h.z), Vector3.back, Vector3.left, size.z),
                (new(h.x, 0, -h.z), Vector3.forward, Vector3.right, size.z)
            };
            foreach (var side in sides)
            {
                foreach (var p in parts) { p.Origin = side.origin; p.Right = side.right; p.Out = side.dir; }
                int cols = Mathf.Max(1, Mathf.RoundToInt(side.len / bay));
                float tile = side.len / cols;
                var block = new Vector2(_windowBlock * 37 % 1024, _windowBlock * 53 % 1024);
                _windowBlock++;
                for (int f = 0; f < floors; f++)
                for (int c = 0; c < cols; c++)
                {
                    float x0 = c * tile, y0 = f * fh, x1 = x0 + tile, y1 = y0 + fh;
                    if (solid != null && solid(side.dir, side.origin + side.right * (x0 + tile * .5f), f)) { wall.Front(x0, x1, y0, y1, 0f); continue; }
                    float a = x0 + o.l * tile, b = x0 + o.r * tile, lo = y0 + o.b * fh, hi = y0 + o.t * fh;
                    Window(new Vector4(a, b, lo, hi), new Vector4(x0, x1, y0, y1), block + new Vector2(c, f), f);
                }
            }

            void Window(Vector4 w, Vector4 cell, Vector2 id, int level)
            {
                float a = w.x, b = w.y, lo = w.z, hi = w.w, d = -o.depth, mid = (a + b) * .5f, r = (b - a) * .5f;
                float spring = arched ? hi - r : hi;
                Vector2 Uv(float x, float y) => id + new Vector2(Mathf.InverseLerp(cell.x, cell.y, x), Mathf.InverseLerp(cell.z, cell.w, y));
                void Pane(Vector3 p, Vector3 q, Vector3 s, Vector3 t)
                    => glass.Quad(p, q, s, t, Vector3.forward, new[] { Uv(p.x, p.y), Uv(q.x, q.y), Uv(s.x, s.y), Uv(t.x, t.y) });

                // zeď kolem otvoru a ostění
                wall.Front(cell.x, a, cell.z, cell.w, 0f);
                wall.Front(b, cell.y, cell.z, cell.w, 0f);
                wall.Front(a, b, cell.z, lo, 0f);
                wall.Quad(new(a, lo, d), new(a, lo, 0), new(a, spring, 0), new(a, spring, d), Vector3.right);
                wall.Quad(new(b, lo, d), new(b, lo, 0), new(b, spring, 0), new(b, spring, d), Vector3.left);
                wall.Quad(new(a, lo, d), new(b, lo, d), new(b, lo, 0), new(a, lo, 0), Vector3.up);
                Pane(new(a, lo, d), new(b, lo, d), new(b, spring, d), new(a, spring, d));

                float fw = style == "Curtain" ? .05f : style == "Warehouse" ? .045f : .07f, ff = d + (metal ? .04f : .06f);
                if (arched)
                {
                    const int Seg = 8;
                    for (int i = 0; i < Seg; i++)
                    {
                        float t0 = Mathf.PI * (1f - i / (float)Seg), t1 = Mathf.PI * (1f - (i + 1) / (float)Seg);
                        Vector2 p = new(Mathf.Cos(t0), Mathf.Sin(t0)), q = new(Mathf.Cos(t1), Mathf.Sin(t1));
                        Vector3 At(Vector2 u, float radius, float z) => new(mid + u.x * radius, spring + u.y * radius, z);
                        Vector3 pa = At(p, r, 0), qa = At(q, r, 0), n = new(-(p.x + q.x), -(p.y + q.y), 0);
                        wall.Quad(pa, qa, new(qa.x, cell.w, 0), new(pa.x, cell.w, 0), Vector3.forward);
                        wall.Quad(At(p, r, d), At(q, r, d), qa, pa, n);
                        Pane(new(pa.x, spring, d), new(qa.x, spring, d), At(q, r, d), At(p, r, d));
                        frame.Quad(At(p, r - fw, ff), At(q, r - fw, ff), At(q, r, ff), At(p, r, ff), Vector3.forward);
                        trim.Quad(At(p, r, .035f), At(q, r, .035f), At(q, r + .17f, .035f), At(p, r + .17f, .035f), Vector3.forward);
                        trim.Quad(At(p, r + .17f, 0), At(q, r + .17f, 0), At(q, r + .17f, .035f), At(p, r + .17f, .035f), -n);
                        trim.Quad(At(p, r, 0), At(q, r, 0), At(q, r, .035f), At(p, r, .035f), n);
                    }
                }
                else
                {
                    wall.Front(a, b, hi, cell.w, 0f);
                    wall.Quad(new(a, hi, d), new(b, hi, d), new(b, hi, 0), new(a, hi, 0), Vector3.down);
                    frame.Bar(a, b, hi - fw, hi, d, ff, 4);
                }

                // rám a příčky; vysoko nad ulicí stačí čelní plochy
                int vs = tall && level > 7 ? 0 : 3, hs = tall && level > 7 ? 0 : 12;
                frame.Bar(a, a + fw, lo, spring, d, ff, vs & 2);
                frame.Bar(b - fw, b, lo, spring, d, ff, vs & 1);
                frame.Bar(a + fw, b - fw, lo, lo + fw, d, ff, hs & 8);
                float thin = metal ? .022f : .035f, bf = ff - .012f;
                if (style == "Warehouse")
                {
                    for (int i = 1; i < 5; i++)
                    {
                        float x = Mathf.Lerp(a, b, i / 5f), y = Mathf.Lerp(lo, hi, i / 5f);
                        frame.Bar(x - .014f, x + .014f, lo + fw, hi - fw, d, bf, 3);
                        frame.Bar(a + fw, b - fw, y - .013f, y + .013f, d, bf - .006f, 12);
                    }
                }
                else
                {
                    float my = style == "Curtain" ? lo + (hi - lo) * .28f : style == "Modern" ? lo + (hi - lo) * .3f : arched ? spring : lo + (hi - lo) * .68f;
                    frame.Bar(mid - thin, mid + thin, lo + fw, arched ? hi - fw : hi - fw, d, bf, vs);
                    frame.Bar(a + fw, b - fw, my - thin, my + thin, d, bf + .006f, hs);
                }

                if (style == "Curtain") return;
                if (style == "Modern") { frame.Bar(a - .03f, b + .03f, lo - .035f, lo, 0f, .05f); return; } // oplechování parapetu
                trim.Bar(a - .13f, b + .13f, lo - .10f, lo, 0f, .10f);
                if (style == "Warehouse") { trim.Bar(a - .12f, b + .12f, hi, hi + .22f, 0f, .02f); return; }
                trim.Bar(a - .12f, a, lo, spring, 0f, .03f, 3);
                trim.Bar(b, b + .12f, lo, spring, 0f, .03f, 3);
                if (!arched) trim.Bar(a - .17f, b + .17f, hi, hi + .20f, 0f, .05f);
                if (style != "Shutters") return;
                float sw = Mathf.Min((b - a) * .5f, (cell.y - cell.x) * o.l - .2f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float sx = s < 0 ? a - .14f - sw : b + .14f, ex = sx + sw, rail = .055f;
                    shutter.Bar(sx, sx + rail, lo, hi, 0f, .05f, 3);
                    shutter.Bar(ex - rail, ex, lo, hi, 0f, .05f, 3);
                    foreach (float y in new[] { lo, (lo + hi) * .5f - rail * .5f, hi - rail }) shutter.Bar(sx + rail, ex - rail, y, y + rail, 0f, .05f, 12);
                    const int Slats = 20;
                    for (int i = 0; i < Slats; i++)
                    {
                        float y = Mathf.Lerp(lo + rail, hi - rail, i / (float)Slats), step = (hi - lo - 2 * rail) / Slats;
                        shutter.Quad(new(sx + rail, y, .042f), new(ex - rail, y, .042f), new(ex - rail, y + step, .012f), new(sx + rail, y + step, .012f), new Vector3(0, .03f, step));
                    }
                }
            }

            var body = go.AddComponent<MeshFilter>();
            body.sharedMesh = wall.ToMesh("Facade_Wall");
            go.AddComponent<MeshRenderer>().sharedMaterial = wallMat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            AddPart(go.transform, "Facade_Glass", glass, WindowGlass());
            AddPart(go.transform, "Facade_Frames", frame, metal ? Mat("Window_FrameDark", new Color(.13f, .135f, .14f), .5f, null, .6f) : Mat("Window_FrameWhite", new Color(.76f, .75f, .71f), .38f));
            AddPart(go.transform, "Facade_Trim", trim, Mat("Window_Trim", Color.white));
            AddPart(go.transform, "Facade_Shutters", shutter, Mat("Window_Shutter", new Color(.15f, .22f, .19f), .35f));
            var roof = new WallSpace { Origin = Vector3.zero, Right = Vector3.right, Out = Vector3.forward };
            if (withRoof) roof.Quad(new(-h.x, size.y, -h.z), new(h.x, size.y, -h.z), new(h.x, size.y, h.z), new(-h.x, size.y, h.z), Vector3.up);
            AddPart(go.transform, "Facade_Roof", roof, roofMat);
        }

        static Material WindowGlass()
        {
            var m = Mat("Window_Glass", Color.white, 1f);
            var shader = Shader.Find("Eclipse/Window");
            if (shader == null) throw new InvalidOperationException("Chybí shader Eclipse/Window.");
            m.shader = shader;
            m.EnableKeyword("_NORMALMAP");
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            return m;
        }
    }
}
#endif
