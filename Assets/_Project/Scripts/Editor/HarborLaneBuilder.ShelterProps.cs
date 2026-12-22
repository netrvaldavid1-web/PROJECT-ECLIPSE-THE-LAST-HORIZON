// Polní lůžka a látky v úkrytu. Návrh: Grok 4.7 přes OmniRoute; revize Claude.
#if UNITY_EDITOR
using System;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        static Transform ShPrim(Transform p, PrimitiveType t, string n, Vector3 lp, Vector3 eu, Vector3 sc, Material m)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = n;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var tr = go.transform;
            tr.SetParent(p, false);
            tr.localPosition = lp;
            tr.localEulerAngles = eu;
            tr.localScale = sc;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return tr;
        }

        static GameObject ShRoot(Transform p, string n, Vector3 floor, float yaw)
        {
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = floor;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        static int[] ShTris(int sx, int sz, bool flip = false)
        {
            int vx = sx + 1, t = 0;
            var tris = new int[sx * sz * 6];
            for (int iz = 0; iz < sz; iz++)
            for (int ix = 0; ix < sx; ix++)
            {
                int a = iz * vx + ix, b = a + vx, c = a + 1, d = b + 1;
                tris[t++] = a; tris[t++] = flip ? c : b; tris[t++] = flip ? b : c;
                tris[t++] = c; tris[t++] = flip ? d : b; tris[t++] = flip ? b : d;
            }
            return tris;
        }

        static Mesh ShMesh(string n, Vector3[] v, Vector2[] uv, int[] tris)
        {
            var m = new Mesh { name = n };
            m.vertices = v; m.uv = uv; m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        static Mesh ShSurf(string n, int sx, int sz, float x0, float x1, float z0, float z1, Func<float, float, float> yAt)
        {
            int vx = sx + 1, vz = sz + 1, k = 0;
            var v = new Vector3[vx * vz];
            var uv = new Vector2[v.Length];
            for (int iz = 0; iz < vz; iz++)
            for (int ix = 0; ix < vx; ix++, k++)
            {
                float u = ix / (float)sx, w = iz / (float)sz, x = Mathf.Lerp(x0, x1, u), z = Mathf.Lerp(z0, z1, w);
                v[k] = new Vector3(x, yAt(x, z), z);
                uv[k] = new Vector2(u, w);
            }
            return ShMesh(n, v, uv, ShTris(sx, sz));
        }

        static void ShGo(Transform p, string n, Mesh mesh, Material mat, Vector3 lp, Vector3 eu, Vector3 sc)
        {
            var go = new GameObject(n);
            var tr = go.transform;
            tr.SetParent(p, false);
            tr.localPosition = lp;
            tr.localEulerAngles = eu;
            tr.localScale = sc;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static Mesh ShPillow()
        {
            const int su = 14, sv = 8;
            int vx = su + 1, vy = sv + 1, k = 0;
            var v = new Vector3[vx * vy];
            var uv = new Vector2[v.Length];
            for (int iy = 0; iy < vy; iy++)
            for (int ix = 0; ix < vx; ix++, k++)
            {
                float u = ix / (float)su, w = iy / (float)sv, th = u * Mathf.PI * 2f, ph = w * Mathf.PI, sp = Mathf.Sin(ph);
                float x = sp * Mathf.Cos(th), y = Mathf.Cos(ph), z = sp * Mathf.Sin(th);
                v[k] = new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .55f), Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), .8f), Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), .62f));
                uv[k] = new Vector2(u, w);
            }
            return ShMesh("Pillow", v, uv, ShTris(su, sv, true));
        }

        static GameObject BuildCot(Transform parent, Vector3 floorPos, float yawDeg, int seed)
        {
            var rng = new System.Random(seed);
            var root = ShRoot(parent, "Cot", floorPos, yawDeg);
            var tr = root.transform;
            var steel = Mat("CotSteel", new Color(.35f, .38f, .42f), .55f, null, .72f);
            var cloth = Mat("CotCanvas", new Color(.63f, .57f, .45f), .06f);
            var wool = Mat("CotBlanket", new Color(.33f, .32f, .29f), .05f);
            var pillowM = Mat("CotPillow", new Color(.80f, .77f, .70f), .04f);
            float ang = Mathf.Atan2(.34f, .2f) * Mathf.Rad2Deg, leg = Mathf.Sqrt(.34f * .34f + .2f * .2f);
            foreach (float z in new[] { -.8f, 0f, .8f })
            {
                ShPrim(tr, PrimitiveType.Cylinder, "Leg", new Vector3(0f, .2f, z), new Vector3(0f, 0f, -ang), new Vector3(.02f, leg, .02f), steel);
                ShPrim(tr, PrimitiveType.Cylinder, "Leg", new Vector3(0f, .2f, z), new Vector3(0f, 0f, ang), new Vector3(.02f, leg, .02f), steel);
            }
            for (int s = -1; s <= 1; s += 2)
                ShPrim(tr, PrimitiveType.Cylinder, "Rail", new Vector3(.365f * s, .4f, 0f), new Vector3(90f, 0f, 0f), new Vector3(.02f, .975f, .02f), steel);
            ShGo(tr, "Canvas", ShSurf("Canvas", 12, 5, -.34f, .34f, -.93f, .93f, (x, z) =>
            {
                float xn = x / .34f, zn = (z + .93f) / 1.86f;
                return .38f - (1f - xn * xn) * (.7f + .3f * Mathf.Sin(zn * Mathf.PI)) * .065f;
            }), cloth, Vector3.zero, Vector3.zero, Vector3.one);
            float hang = rng.Next(2) == 0 ? 1f : -1f;
            float x0 = hang > 0f ? -.34f : -.58f, x1 = hang > 0f ? .58f : .34f;
            float pA = (float)rng.NextDouble() * 6.28318f, pB = (float)rng.NextDouble() * 6.28318f, pC = (float)rng.NextDouble() * 6.28318f;
            ShGo(tr, "Blanket", ShSurf("Blanket", 24, 16, x0, x1, -.9f, .42f, (x, z) =>
            {
                float u = (z + .9f) / 1.32f, v = (x - x0) / (x1 - x0);
                float fold = .011f * Mathf.Sin(u * 20f + pA) * Mathf.Sin(v * 10f + pB) + .007f * Mathf.Sin(u * 7f + v * 16f + pC);
                float over = Mathf.Max(0f, hang > 0f ? x - .37f : -.37f - x);
                return .42f + fold - over * over * 7.2f;
            }), wool, Vector3.zero, Vector3.zero, Vector3.one);
            ShGo(tr, "Pillow", ShPillow(), pillowM, new Vector3(0f, .4f, .68f), new Vector3(6f, (float)rng.NextDouble() * 14f - 7f, 3f), new Vector3(.26f, .06f, .15f));
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, .21f, 0f);
            box.size = new Vector3(.75f, .42f, 1.95f);
            return root;
        }
    }
}
#endif
