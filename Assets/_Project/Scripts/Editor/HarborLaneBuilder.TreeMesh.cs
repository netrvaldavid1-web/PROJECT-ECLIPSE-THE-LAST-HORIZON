#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        struct Br { public Vector3 a, b, c; public float r0, r1; public int lv; }

        static (Mesh bark, Mesh leaves) TreeMeshes(int seed, float height, int lod)
        {
            if (lod < 0) lod = 0; else if (lod > 2) lod = 2;
            var rng = new System.Random(seed);
            float H = height < 0.5f ? 0.5f : height;
            float R = 0.022f * H, cap = 0.275f * H;
            float yaw0 = (float)rng.NextDouble() * Mathf.PI * 2f;
            var sk = new List<Br>(96);
            var spots = new List<Vector3>(128);
            float TrunkR(float u)
            {
                u = Mathf.Clamp01(u);
                return R * (Mathf.Lerp(1f, 0.42f, u) + 1.15f * Mathf.Exp(-u * 14f));
            }
            Vector3 Bz(Vector3 a, Vector3 b, Vector3 c, float t)
            {
                float k = 1f - t;
                return k * k * a + 2f * k * t * b + t * t * c;
            }
            Vector3 Bd(Vector3 a, Vector3 b, Vector3 c, float t)
            {
                Vector3 d = 2f * (1f - t) * (b - a) + 2f * t * (c - b);
                return d.sqrMagnitude < 1e-10f ? Vector3.up : d.normalized;
            }
            float Range(float lo, float hi) => lo + (float)rng.NextDouble() * (hi - lo);
            float Ang(float a)
            {
                float x = (a + Mathf.PI) % (Mathf.PI * 2f);
                if (x < 0f) x += Mathf.PI * 2f;
                return Mathf.Abs(x - Mathf.PI);
            }
            Vector3 Lim(Vector3 p)
            {
                float h = Mathf.Sqrt(p.x * p.x + p.z * p.z);
                if (h > cap) { float s = cap / h; p.x *= s; p.z *= s; }
                return p;
            }
            Vector3 lean = new Vector3(Mathf.Cos(yaw0), 0f, Mathf.Sin(yaw0)) * (H * 0.035f);
            Vector3 a0 = Vector3.zero;
            Vector3 b0 = lean * 0.45f + new Vector3(Range(-0.012f, 0.012f) * H, H * 0.33f, Range(-0.012f, 0.012f) * H);
            Vector3 c0 = lean + new Vector3(Range(-0.02f, 0.02f) * H, H * Range(0.57f, 0.66f), Range(-0.02f, 0.02f) * H);
            sk.Add(new Br { a = a0, b = b0, c = c0, r0 = R, r1 = R * 0.42f, lv = 0 });
            int nL = 7 + rng.Next(4);
            for (int i = 0; i < nL; i++)
            {
                float u = Mathf.Clamp(Mathf.Lerp(0.50f, 0.98f, i / (nL - 1f)) + Range(-0.012f, 0.012f), 0.48f, 0.995f);
                Vector3 o = Bz(a0, b0, c0, u);
                float elev = Range(35f, 60f) * Mathf.Deg2Rad;
                float yaw = yaw0 + i * 2.399963f + Range(-0.22f, 0.22f);
                float side = 0.5f + 0.5f * Mathf.Cos(yaw - yaw0);
                float reach = cap * Mathf.Lerp(0.78f, 1.04f, side) * Range(0.96f, 1.03f);
                Vector3 dir = new Vector3(Mathf.Sin(elev) * Mathf.Cos(yaw), Mathf.Cos(elev), Mathf.Sin(elev) * Mathf.Sin(yaw));
                Vector3 tip = o + new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * reach;
                tip.y = Mathf.Clamp(o.y + H * Mathf.Lerp(0.18f, 0.38f, Range(0f, 1f)) * Mathf.Lerp(0.88f, 1.12f, side), o.y + 0.1f * H, H * 0.99f);
                if (i >= nL - 2) tip.y = Mathf.Max(tip.y, H * 0.93f);
                tip = Lim(tip);
                Vector3 ctrl = o + dir * (Vector3.Distance(o, tip) * 0.58f);
                float r0 = TrunkR(u) * Range(0.40f, 0.52f);
                sk.Add(new Br { a = o, b = ctrl, c = tip, r0 = r0, r1 = r0 * 0.18f, lv = 1 });
                bool gap = i == nL / 2; // jedna větev už opadala
                if (!gap) for (float q = 0.45f; q < 1.05f; q += 0.13f) spots.Add(Bz(o, ctrl, tip, Mathf.Min(q, 1f)));
                var limb = sk[sk.Count - 1];
                int nT = 5 + rng.Next(3);
                for (int k = 0; k < nT; k++)
                {
                    float tu = Range(0.42f, 0.94f);
                    Vector3 to = Bz(limb.a, limb.b, limb.c, tu);
                    Vector3 pt = Bd(limb.a, limb.b, limb.c, tu);
                    float ty = Mathf.Atan2(pt.z, pt.x) + Range(-1.05f, 1.05f);
                    float te = Range(35f, 60f) * Mathf.Deg2Rad;
                    Vector3 td = new Vector3(Mathf.Sin(te) * Mathf.Cos(ty), Mathf.Cos(te), Mathf.Sin(te) * Mathf.Sin(ty));
                    float tl = H * Range(0.07f, 0.14f) * Mathf.Lerp(0.82f, 1.12f, side);
                    Vector3 ttip = to + Vector3.Slerp(td, Vector3.up, 0.5f) * tl;
                    if (ttip.y < to.y + tl * 0.2f) ttip.y = to.y + tl * 0.2f;
                    ttip = Lim(ttip);
                    Vector3 tc = to + td * (tl * 0.55f);
                    float pr = Mathf.Lerp(limb.r0, limb.r1, tu);
                    sk.Add(new Br { a = to, b = tc, c = ttip, r0 = pr * 0.55f, r1 = pr * 0.14f, lv = 2 });
                    if (!gap) { spots.Add(Bz(to, tc, ttip, 0.5f)); spots.Add(ttip); }
                }
            }
            if (spots.Count == 0) spots.Add(new Vector3(0f, H * 0.75f, 0f));
            Vector3 crown = Vector3.zero;
            for (int i = 0; i < spots.Count; i++) crown += spots[i];
            crown /= spots.Count;
            int maxLv = lod == 0 ? 2 : lod == 1 ? 1 : 0;
            var bv = new List<Vector3>(1600);
            var bn = new List<Vector3>(1600);
            var bu = new List<Vector2>(1600);
            var bt = new List<int>(4800);
            for (int bi = 0; bi < sk.Count; bi++)
            {
                Br br = sk[bi];
                if (br.lv > maxLv) continue;
                int seg = br.lv == 0 ? (lod == 0 ? 8 : 5) : br.lv == 1 ? (lod == 0 ? 6 : 4) : 4;
                int rings = br.lv == 0 ? 7 : br.lv == 1 ? 5 : 3;
                int stride = seg + 1, baseV = bv.Count;
                float dist = 0f;
                Vector3 prev = br.a;
                Vector3 sideRef = Vector3.Cross(Bd(br.a, br.b, br.c, 0f), Vector3.up);
                if (sideRef.sqrMagnitude < 1e-6f) sideRef = Vector3.right;
                for (int r = 0; r < rings; r++)
                {
                    float t = r / (rings - 1f);
                    Vector3 p = Bz(br.a, br.b, br.c, t);
                    Vector3 tan = Bd(br.a, br.b, br.c, t);
                    dist += Vector3.Distance(prev, p);
                    prev = p;
                    sideRef = Vector3.ProjectOnPlane(sideRef, tan);
                    if (sideRef.sqrMagnitude < 1e-8f) sideRef = Vector3.Cross(tan, Vector3.right);
                    sideRef.Normalize();
                    Vector3 bin = Vector3.Cross(sideRef, tan);
                    float rad = br.lv == 0 ? TrunkR(t) : Mathf.Lerp(br.r0, br.r1, t);
                    float circ = Mathf.PI * 2f * rad;
                    for (int j = 0; j <= seg; j++)
                    {
                        float ang = j * (Mathf.PI * 2f / seg);
                        Vector3 nrm = sideRef * Mathf.Cos(ang) + bin * Mathf.Sin(ang);
                        bv.Add(p + nrm * rad);
                        bn.Add(nrm);
                        bu.Add(new Vector2(j / (float)seg * circ, dist));
                    }
                }
                for (int r = 0; r < rings - 1; r++)
                {
                    int row = baseV + r * stride, nxt = row + stride;
                    for (int j = 0; j < seg; j++)
                    {
                        int i0 = row + j, i1 = i0 + 1, i2 = nxt + j, i3 = i2 + 1;
                        bt.Add(i0); bt.Add(i2); bt.Add(i1);
                        bt.Add(i1); bt.Add(i2); bt.Add(i3);
                    }
                }
            }
            var bark = new Mesh { name = "TreeBark" };
            bark.SetVertices(bv); bark.SetNormals(bn); bark.SetUVs(0, bu); bark.SetTriangles(bt, 0);
            bark.RecalculateBounds(); bark.RecalculateTangents();
            int nLeaves = lod == 0 ? 1100 : lod == 1 ? 380 : 90;
            float sMin = lod == 0 ? 0.60f : lod == 1 ? 1.15f : 1.8f;
            float sMax = lod == 0 ? 0.95f : lod == 1 ? 1.65f : 1.8f;
            float jit = H * (lod == 2 ? 0.10f : 0.085f);
            var lv = new List<Vector3>(nLeaves * 4);
            var ln = new List<Vector3>(nLeaves * 4);
            var lu = new List<Vector2>(nLeaves * 4);
            var lt = new List<int>(nLeaves * 6);
            for (int n = 0; n < 1100; n++)
            {
                int si = rng.Next(spots.Count);
                float jx = Range(-1f, 1f), jy = Range(-0.4f, 0.85f), jz = Range(-1f, 1f);
                float jr = Range(0.2f, 1f), s01 = Range(0f, 1f), tw = Range(0f, Mathf.PI * 2f);
                int cell = rng.Next(4);
                if (n >= nLeaves) continue;
                Vector3 jv = new Vector3(jx, jy, jz);
                if (jv.sqrMagnitude < 1e-8f) jv = Vector3.up;
                Vector3 pos = spots[si] + jv.normalized * (jit * jr);
                Vector3 nr = (pos - crown).normalized * 0.75f + new Vector3(jz, Mathf.Abs(jx), jy); // plochy listů míří různě, ne jako slupka
                if (nr.sqrMagnitude < 1e-8f) nr = Vector3.up;
                nr.Normalize();
                Vector3 bx = Vector3.Cross(nr, Mathf.Abs(nr.y) > 0.92f ? Vector3.right : Vector3.up).normalized;
                bx = (bx * Mathf.Cos(tw) + Vector3.Cross(nr, bx) * Mathf.Sin(tw)).normalized;
                float hs = Mathf.Lerp(sMin, sMax, s01) * 0.5f;
                Vector3 by = Vector3.Cross(nr, bx) * hs;
                bx *= hs;
                int v = lv.Count;
                lv.Add(pos - bx - by); lv.Add(pos + bx - by); lv.Add(pos - bx + by); lv.Add(pos + bx + by);
                Vector3 ln0 = (pos - crown).normalized; // osvětlení koruny jako celku
                for (int q = 0; q < 4; q++) ln.Add(ln0);
                float ou = (cell & 1) * 0.5f, ov = (cell >> 1) * 0.5f;
                lu.Add(new Vector2(ou, ov)); lu.Add(new Vector2(ou + 0.5f, ov));
                lu.Add(new Vector2(ou, ov + 0.5f)); lu.Add(new Vector2(ou + 0.5f, ov + 0.5f));
                lt.Add(v); lt.Add(v + 1); lt.Add(v + 2);
                lt.Add(v + 1); lt.Add(v + 3); lt.Add(v + 2);
            }
            var leaves = new Mesh { name = "TreeLeaves" };
            leaves.SetVertices(lv); leaves.SetNormals(ln); leaves.SetUVs(0, lu); leaves.SetTriangles(lt, 0);
            leaves.RecalculateBounds(); leaves.RecalculateTangents();
            return (bark, leaves);
        }
    }
}
#endif