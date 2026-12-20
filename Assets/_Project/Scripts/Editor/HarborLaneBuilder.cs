using System.Collections.Generic;
using System.IO;
using Eclipse.AI;
using Eclipse.Gameplay;
using Eclipse.Gameplay.Interaction;
using Eclipse.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Eclipse.EditorTools
{
    /// <summary>
    /// Procedurálně postaví BLOK-OUT čtvrti Harbor Lane (~300 × 240 m) – fáze 2.
    /// Jednoduché tvary nahradí ve fázi 3+ modulární kit z Blenderu. Stavba je deterministická (pevné semínko),
    /// takže ji lze kdykoli zopakovat: menu Eclipse → Build Harbor Lane.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class HarborLaneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/World/HarborLane/HarborLane.unity";
        const string MatDir = "Assets/_Project/Art/Materials/Blockout";
        const string TexDir = "Assets/_Project/Art/Textures/Blockout";
        const float Floor = 3.2f;
        const string CombinedMeshDir = "Assets/_Project/Scenes/World/HarborLane/CombinedMeshes";

        static readonly Dictionary<string, Material> Mats = new();
        static System.Random _rng;
        static Transform _root;

        [MenuItem("Eclipse/Build Harbor Lane")]
        public static string Build()
        {
            _rng = new System.Random(2034);
            Mats.Clear();
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("HarborLane_Blockout").transform;

            BuildGroundAndStreets();
            int buildings = BuildCityBlocks();
            BuildHarbor();
            BuildStreetProps();
            int interactables = BuildInteractables();
            var world = BuildWorldSystems();
            var combine = BlockoutMeshCombiner.Combine(_root, 64f, CombinedMeshDir);
            var player = BuildPlayer(PlayerStart, 90f);
            var director = BuildChapter1(player, world);
            BakeNavMesh();
            int npcs = BuildNpcs(world.GetComponent<WorldTimeDriver>());
            Debug.Log("Slučování meshů: " + combine);
            string playerName = player.name;
            BuildNetwork(player, director, world);

            EditorSceneManager.SaveScene(scene, ScenePath);
            RefreshSceneNetworkObjects();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            return $"Harbor Lane: {combine.combinedObjects} sloučených meshů, {buildings} budov, {interactables} interaktivních objektů, {npcs} NPC, hráč '{playerName}' (síťový prefab). Scéna: {ScenePath}";
        }

        // ---------- materiály ----------

        static Material Mat(string name, Color color, float smoothness = 0.2f, Texture2D tex = null, float metallic = 0f)
        {
            if (Mats.TryGetValue(name, out var m)) return m;
            string path = $"{MatDir}/M_{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            Mats[name] = m;
            return m;
        }

        /// <summary>Textura jednoho „pole“ fasády: zeď s oknem (1 patro × 1 okenní osa).</summary>
        static Texture2D FacadeTexture()
        {
            string path = $"{TexDir}/T_Facade_Window_BC.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int W = 128, H = 128;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                bool frame = u > 0.27f && u < 0.73f && v > 0.22f && v < 0.84f;
                bool glass = u > 0.30f && u < 0.70f && v > 0.25f && v < 0.81f;
                bool mullion = glass && Mathf.Abs(u - 0.5f) < 0.012f;
                bool sill = u > 0.25f && u < 0.75f && v > 0.19f && v < 0.22f;
                float noise = Mathf.PerlinNoise(x * 0.15f, y * 0.15f) * 0.08f;
                Color c = new Color(0.92f - noise, 0.91f - noise, 0.88f - noise); // zeď (barvu dává materiál)
                if (sill) c = new Color(0.75f, 0.74f, 0.72f);
                if (frame) c = new Color(0.82f, 0.82f, 0.8f);
                if (glass) c = new Color(0.16f, 0.19f, 0.22f) * (1f + (v - 0.25f) * 0.6f);
                if (mullion) c = new Color(0.82f, 0.82f, 0.8f);
                if (v < 0.03f) c *= 0.85f; // linka mezi patry
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- geometrie ----------

        /// <summary>Kvádr s pivotem dole uprostřed; UV stěn = počet okenních os × počet pater,
        /// takže se fasáda opakuje podle velikosti budovy. Submesh 0 = stěny, 1 = střecha.</summary>
        static Mesh FacadeBox(Vector3 size, float bayWidth)
        {
            var m = new Mesh { name = $"Facade_{size.x:F0}x{size.y:F0}x{size.z:F0}" };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var sides = new List<int>(); var caps = new List<int>();
            Vector3 h = size * 0.5f;
            void Quad(Vector3 o, Vector3 a, Vector3 b, Vector3 normal, float uLen, float vLen, List<int> tris)
            {
                int i = v.Count;
                v.Add(o); v.Add(o + a); v.Add(o + a + b); v.Add(o + b);
                for (int k = 0; k < 4; k++) n.Add(normal);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(uLen, 0)); uv.Add(new Vector2(uLen, vLen)); uv.Add(new Vector2(0, vLen));
                tris.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
            float fx = Mathf.Max(1f, Mathf.Round(size.x / bayWidth)), fz = Mathf.Max(1f, Mathf.Round(size.z / bayWidth)), fy = size.y / Floor;
            Quad(new Vector3(-h.x, 0, -h.z), new Vector3(size.x, 0, 0), new Vector3(0, size.y, 0), Vector3.back, fx, fy, sides);
            Quad(new Vector3(h.x, 0, h.z), new Vector3(-size.x, 0, 0), new Vector3(0, size.y, 0), Vector3.forward, fx, fy, sides);
            Quad(new Vector3(-h.x, 0, h.z), new Vector3(0, 0, -size.z), new Vector3(0, size.y, 0), Vector3.left, fz, fy, sides);
            Quad(new Vector3(h.x, 0, -h.z), new Vector3(0, 0, size.z), new Vector3(0, size.y, 0), Vector3.right, fz, fy, sides);
            Quad(new Vector3(-h.x, size.y, -h.z), new Vector3(0, 0, size.z), new Vector3(size.x, 0, 0), Vector3.up, 1, 1, caps);
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = 2;
            m.SetTriangles(sides, 0); m.SetTriangles(caps, 1);
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        // Okluzní flagy jsou v 6.7 zastaralé (GPU Occlusion Culling – fáze 9), navigaci řeší NavMeshSurface.
        const StaticEditorFlags StaticFlags = StaticEditorFlags.BatchingStatic;

        static GameObject Box(string name, Vector3 center, Vector3 size, Material mat, Transform parent = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : _root, false);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            return go;
        }

        static float R(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        static int RI(int a, int bInclusive) => _rng.Next(a, bInclusive + 1);

        // ---------- čtvrť ----------

        static readonly float[] StreetsX = { -100f, -30f, 40f, 110f };
        static readonly float[] StreetsZ = { -70f, 0f, 70f };
        const float StreetW = 10f, Walk = 3f, MinX = -150f, MaxX = 150f, MinZ = -88f, MaxZ = 150f;

        static void BuildGroundAndStreets()
        {
            var g = new GameObject("Ground").transform; g.SetParent(_root);
            var asphalt = Mat("Asphalt", new Color(0.17f, 0.17f, 0.18f), 0.25f);
            var pavement = Mat("Pavement", new Color(0.46f, 0.45f, 0.43f), 0.15f);
            var courtyard = Mat("Courtyard", new Color(0.33f, 0.32f, 0.29f), 0.1f);
            Box("Base", new Vector3(0, -0.5f, (MinZ + MaxZ) / 2f), new Vector3(MaxX - MinX + 60, 1f, MaxZ - MinZ), courtyard, g);
            float midZ = (MinZ + MaxZ) / 2f, lenZ = MaxZ - MinZ;
            foreach (float x in StreetsX)
            {
                Box($"Street_X{x}", new Vector3(x, 0.01f, midZ), new Vector3(StreetW, 0.02f, lenZ), asphalt, g, false);
                Box($"Walk_X{x}_W", new Vector3(x - StreetW / 2 - Walk / 2, 0.075f, midZ), new Vector3(Walk, 0.15f, lenZ), pavement, g);
                Box($"Walk_X{x}_E", new Vector3(x + StreetW / 2 + Walk / 2, 0.075f, midZ), new Vector3(Walk, 0.15f, lenZ), pavement, g);
            }
            foreach (float z in StreetsZ)
            {
                Box($"Street_Z{z}", new Vector3(0, 0.015f, z), new Vector3(MaxX - MinX, 0.02f, StreetW), asphalt, g, false);
                Box($"Walk_Z{z}_S", new Vector3(0, 0.08f, z - StreetW / 2 - Walk / 2), new Vector3(MaxX - MinX, 0.16f, Walk), pavement, g);
                Box($"Walk_Z{z}_N", new Vector3(0, 0.08f, z + StreetW / 2 + Walk / 2), new Vector3(MaxX - MinX, 0.16f, Walk), pavement, g);
            }
        }

        static int BuildCityBlocks()
        {
            var parent = new GameObject("Buildings").transform; parent.SetParent(_root);
            var facadeTex = FacadeTexture();
            var walls = new[]
            {
                Mat("Facade_Brick", new Color(0.55f, 0.33f, 0.26f), 0.1f, facadeTex),
                Mat("Facade_Ochre", new Color(0.74f, 0.62f, 0.44f), 0.12f, facadeTex),
                Mat("Facade_Grey", new Color(0.62f, 0.62f, 0.6f), 0.12f, facadeTex),
                Mat("Facade_Green", new Color(0.45f, 0.52f, 0.47f), 0.1f, facadeTex),
                Mat("Facade_White", new Color(0.82f, 0.8f, 0.76f), 0.12f, facadeTex),
            };
            var roof = Mat("Roof", new Color(0.24f, 0.24f, 0.25f), 0.2f);

            // hranice bloků (mezi chodníky)
            var xs = new List<float> { MinX };
            foreach (var x in StreetsX) { xs.Add(x - StreetW / 2 - Walk); xs.Add(x + StreetW / 2 + Walk); }
            xs.Add(MaxX);
            var zs = new List<float>();
            foreach (var z in StreetsZ) { zs.Add(z - StreetW / 2 - Walk); zs.Add(z + StreetW / 2 + Walk); }
            zs.Add(MaxZ);
            zs.RemoveAt(0); // pás jižně od Harbor Lane (z < -78) patří přístavu – BuildHarbor

            int count = 0;
            for (int i = 0; i + 1 < xs.Count; i += 2)
            for (int j = 0; j + 1 < zs.Count; j += 2)
            {
                float x0 = xs[i], x1 = xs[i + 1], z0 = zs[j], z1 = zs[j + 1];
                if (x1 - x0 < 12f || z1 - z0 < 12f) continue;
                count += FillBlockPerimeter(parent, x0, x1, z0, z1, walls, roof, avoidWorkshop: i == 4 && j == 0);
            }
            return count;
        }

        /// <summary>Řadová zástavba po obvodu bloku (dvůr uprostřed), jak je typické pro přístavní čtvrti.</summary>
        static int FillBlockPerimeter(Transform parent, float x0, float x1, float z0, float z1, Material[] walls, Material roof, bool avoidWorkshop)
        {
            int count = 0;
            float depth = Mathf.Min(12f, (z1 - z0) / 2.2f);
            foreach (bool north in new[] { false, true })
            {
                float x = x0;
                while (x < x1 - 4f)
                {
                    float w = Mathf.Min(RI(0, 2) == 0 ? R(6f, 8.5f) : R(9f, 18f), x1 - x); // úzké kanálové domy i široké sklady
                    if (x1 - (x + w) < 5f) w = x1 - x;
                    float zc = north ? z1 - depth / 2 : z0 + depth / 2;
                    // Místo pro dílnu Okaforových (startovní lokace, BuildInteractables)
                    bool clash = avoidWorkshop && !north && x + w > -17.5f && x < -2.5f;
                    if (!clash)
                        StyledBuilding(parent, new Vector3(x + w / 2, 0, zc), new Vector3(w - 0.05f, RI(3, 6) * Floor, depth), north ? Vector3.forward : Vector3.back);
                    x += w; count += clash ? 0 : 1;
                }
            }
            float innerZ0 = z0 + depth, innerZ1 = z1 - depth;
            if (innerZ1 - innerZ0 > 6f)
            {
                foreach (bool east in new[] { false, true })
                {
                    float z = innerZ0;
                    while (z < innerZ1 - 4f)
                    {
                        float w = Mathf.Min(R(9f, 16f), innerZ1 - z);
                        if (innerZ1 - (z + w) < 5f) w = innerZ1 - z;
                        float d = Mathf.Min(11f, (x1 - x0) / 2.5f);
                        float xc = east ? x1 - d / 2 : x0 + d / 2;
                        StyledBuilding(parent, new Vector3(xc, 0, z + w / 2), new Vector3(d, RI(3, 5) * Floor, w - 0.05f), east ? Vector3.right : Vector3.left);
                        z += w; count++;
                    }
                }
            }
            return count;
        }

        static GameObject Building(Transform parent, Vector3 basePos, Vector3 size, Material wall, Material roof)
        {
            var go = new GameObject("Building");
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;
            go.AddComponent<MeshFilter>().sharedMesh = FacadeBox(size, 3.6f);
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { wall, roof };
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, size.y / 2, 0); bc.size = size;
            GameObjectUtility.SetStaticEditorFlags(go, StaticFlags);
            Box("Parapet", basePos + new Vector3(0, size.y + 0.4f, 0), new Vector3(size.x + 0.3f, 0.8f, size.z + 0.3f), roof, go.transform, false);
            return go;
        }

        static void BuildHarbor()
        {
            var h = new GameObject("Harbor").transform; h.SetParent(_root);
            var concrete = Mat("QuayConcrete", new Color(0.5f, 0.49f, 0.46f), 0.15f);
            var water = Mat("Water", new Color(0.06f, 0.12f, 0.14f), 0.93f);
            var rust = Mat("Rust", new Color(0.42f, 0.24f, 0.15f), 0.25f, null, 0.3f);
            var steel = Mat("CraneYellow", new Color(0.72f, 0.56f, 0.18f), 0.35f, null, 0.4f);
            var wood = Mat("Wood", new Color(0.36f, 0.27f, 0.19f), 0.1f);
            var ware = Mat("Warehouse", new Color(0.52f, 0.54f, 0.55f), 0.3f, null, 0.5f);
            var boatWhite = Mat("BoatWhite", new Color(0.8f, 0.8f, 0.78f), 0.4f);
            var containerMats = new[]
            {
                Mat("Container_Blue", new Color(0.16f, 0.27f, 0.42f), 0.3f, null, 0.4f),
                Mat("Container_Red", new Color(0.5f, 0.16f, 0.12f), 0.3f, null, 0.4f),
                Mat("Container_Green", new Color(0.2f, 0.36f, 0.27f), 0.3f, null, 0.4f),
                rust,
            };

            Box("Water", new Vector3(0, -1.6f, -160f), new Vector3(600f, 0.1f, 140f), water, h, false);
            Box("QuayEdge", new Vector3(0, -0.8f, -89.25f), new Vector3(MaxX - MinX + 60, 1.8f, 1.5f), concrete, h);
            for (float x = -140f; x <= 140f; x += 12f)
                Box("Bollard", new Vector3(x, 0.35f, -87.6f), new Vector3(0.4f, 0.7f, 0.4f), rust, h);
            foreach (float px in new[] { -95f, -20f, 70f })
            {
                Box("Pier", new Vector3(px, -0.3f, -112f), new Vector3(8f, 0.6f, 44f), wood, h);
                for (float z = -94f; z >= -132f; z -= 6f)
                {
                    Box("Pile", new Vector3(px - 3.6f, -2f, z), new Vector3(0.4f, 3.4f, 0.4f), wood, h, false);
                    Box("Pile", new Vector3(px + 3.6f, -2f, z), new Vector3(0.4f, 3.4f, 0.4f), wood, h, false);
                }
                Box("Boat_Hull", new Vector3(px + 9f, -1.0f, -118f), new Vector3(5f, 2.4f, 16f), containerMats[RI(0, 2)], h);
                Box("Boat_Cabin", new Vector3(px + 9f, 1.2f, -122f), new Vector3(3.5f, 2.2f, 4f), boatWhite, h);
            }
            // skladiště v pásu mezi Harbor Lane a nábřežím
            foreach (float wx in new[] { -125f, -65f, 20f, 80f, 135f })
                Box("Warehouse", new Vector3(wx, 4.5f, -80.5f), new Vector3(R(24f, 34f), 9f, 9f), ware, h);
            for (int i = 0; i < 30; i++)
            {
                float x = R(-140f, 140f), z = R(-87f, -85.5f);
                if (Mathf.Abs(x - (-10f)) < 14f) continue; // výhled na moře ze startu
                int stack = RI(1, 3);
                for (int s = 0; s < stack; s++)
                    Box("Container", new Vector3(x, 1.3f + s * 2.6f, z - 0.5f), new Vector3(6.1f, 2.6f, 2.45f), containerMats[RI(0, 3)], h);
            }
            foreach (float cx in new[] { -60f, 100f })
            {
                var c = new GameObject("Crane").transform; c.SetParent(h);
                foreach (var o in new[] { new Vector2(-6, -86), new Vector2(6, -86), new Vector2(-6, -94), new Vector2(6, -94) })
                    Box("Leg", new Vector3(cx + o.x, 12, o.y), new Vector3(1.2f, 24, 1.2f), steel, c);
                Box("Beam", new Vector3(cx, 22, -86), new Vector3(13.2f, 1.4f, 1.4f), steel, c);
                Box("Beam", new Vector3(cx, 22, -94), new Vector3(13.2f, 1.4f, 1.4f), steel, c);
                Box("Boom", new Vector3(cx, 25, -104), new Vector3(2.2f, 2.2f, 52f), steel, c);
                Box("Cab", new Vector3(cx, 22.5f, -98), new Vector3(4, 3, 4), steel, c);
            }
        }

        static void BuildStreetProps()
        {
            var p = new GameObject("StreetProps").transform; p.SetParent(_root);
            var pole = Mat("LampPole", new Color(0.12f, 0.13f, 0.13f), 0.4f, null, 0.6f);
            var carMats = new[]
            {
                Mat("Car_Grey", new Color(0.35f, 0.36f, 0.37f), 0.6f, null, 0.5f),
                Mat("Car_Navy", new Color(0.1f, 0.14f, 0.24f), 0.6f, null, 0.5f),
                Mat("Car_White", new Color(0.78f, 0.78f, 0.76f), 0.6f, null, 0.5f),
                Mat("Car_Red", new Color(0.45f, 0.1f, 0.09f), 0.6f, null, 0.5f),
            };
            var glass = Mat("CarGlass", new Color(0.08f, 0.1f, 0.12f), 0.9f);
            var bin = Mat("Bin", new Color(0.18f, 0.28f, 0.2f), 0.3f);
            var trash = Mat("TrashBag", new Color(0.05f, 0.05f, 0.05f), 0.5f);

            // Pouliční lampy – v blackoutu nesvítí (Story Bible: síť je mimo provoz)
            foreach (float z in StreetsZ)
                for (float x = MinX + 8f; x < MaxX; x += 22f)
                {
                    Box("StreetLamp", new Vector3(x, 3f, z - StreetW / 2 - 0.6f), new Vector3(0.18f, 6f, 0.18f), pole, p);
                    Box("StreetLampArm", new Vector3(x, 5.9f, z - StreetW / 2 + 0.4f), new Vector3(0.12f, 0.12f, 2f), pole, p, false);
                }
            for (int i = 0; i < 46; i++)
            {
                bool alongX = _rng.NextDouble() < 0.6;
                Vector3 pos;
                if (alongX)
                {
                    float z = StreetsZ[RI(0, StreetsZ.Length - 1)] + (RI(0, 1) == 0 ? -3.4f : 3.4f);
                    pos = new Vector3(R(MinX + 5, MaxX - 5), 0, z);
                }
                else
                {
                    float x = StreetsX[RI(0, StreetsX.Length - 1)] + (RI(0, 1) == 0 ? -3.4f : 3.4f);
                    pos = new Vector3(x, 0, R(-60f, MaxZ - 5));
                }
                bool skip = false;
                foreach (float sx in StreetsX) if (alongX && Mathf.Abs(pos.x - sx) < 9f) skip = true;
                foreach (float sz in StreetsZ) if (!alongX && Mathf.Abs(pos.z - sz) < 9f) skip = true;
                if (alongX && Mathf.Abs(pos.x + 10f) < 8f && pos.z < -60f) skip = true; // start hráče
                if (skip) continue;
                var car = new GameObject("Car").transform; car.SetParent(p);
                car.SetPositionAndRotation(pos, Quaternion.Euler(0, (alongX ? 90f : 0f) + R(-6f, 6f), 0));
                var m = carMats[RI(0, carMats.Length - 1)];
                var body = Box("Body", Vector3.zero, new Vector3(1.8f, 0.8f, 4.4f), m, car);
                body.transform.localPosition = new Vector3(0, 0.6f, 0); body.transform.localRotation = Quaternion.identity;
                var cab = Box("Cabin", Vector3.zero, new Vector3(1.6f, 0.6f, 2.3f), glass, car);
                cab.transform.localPosition = new Vector3(0, 1.3f, -0.2f); cab.transform.localRotation = Quaternion.identity;
            }
            for (int i = 0; i < 60; i++)
            {
                float z = StreetsZ[RI(0, StreetsZ.Length - 1)] + (RI(0, 1) == 0 ? -1 : 1) * (StreetW / 2 + Walk - 0.6f);
                var b = Box("Bin", new Vector3(R(MinX + 4, MaxX - 4), 0.65f, z), new Vector3(0.7f, 1.1f, 0.7f), bin, p);
                if (_rng.NextDouble() < 0.6)
                    Box("TrashBag", b.transform.position + new Vector3(R(-1f, 1f), -0.35f, R(-0.4f, 0.4f)), new Vector3(0.6f, 0.5f, 0.5f), trash, p, false);
            }
        }

        static int BuildInteractables()
        {
            var parent = new GameObject("Interactables").transform; parent.SetParent(_root);
            var doorMat = Mat("Door", new Color(0.28f, 0.2f, 0.14f), 0.3f);
            var crateMat = Mat("Crate", new Color(0.48f, 0.38f, 0.24f), 0.15f);
            var bottleMat = Mat("Bottle", new Color(0.55f, 0.75f, 0.85f), 0.85f);
            int n = 0;

            // Startovní situace: hráč stojí na Harbor Lane; dílna Okaforových má zamčené dveře,
            // klíč je v bedně u skladiště, voda leží v okolí.
            const float shopZ = -57.5f, shopD = 9f, doorW = 1.2f;
            var shop = Building(parent, new Vector3(-10f, 0, shopZ), new Vector3(12f, 2 * Floor, shopD), Mats["Facade_Brick"], Mats["Roof"]);
            shop.name = "Workshop_Okafor";
            Object.DestroyImmediate(shop.GetComponent<BoxCollider>());
            // dutá budova: obvodové zdi s otvorem pro dveře uprostřed jižní stěny
            float hw = 6f, hd = shopD / 2f, hgt = 2 * Floor, t = 0.3f;
            void Wall(Vector3 c, Vector3 s) { var bc = shop.AddComponent<BoxCollider>(); bc.center = c; bc.size = s; }
            float side = (12f - doorW) / 2f;
            Wall(new Vector3(-hw + side / 2, hgt / 2, -hd + t / 2), new Vector3(side, hgt, t));
            Wall(new Vector3(hw - side / 2, hgt / 2, -hd + t / 2), new Vector3(side, hgt, t));
            Wall(new Vector3(0, (hgt + 2.2f) / 2, -hd + t / 2), new Vector3(doorW, hgt - 2.2f, t));
            Wall(new Vector3(0, hgt / 2, hd - t / 2), new Vector3(12f, hgt, t));
            Wall(new Vector3(-hw + t / 2, hgt / 2, 0), new Vector3(t, hgt, shopD));
            Wall(new Vector3(hw - t / 2, hgt / 2, 0), new Vector3(t, hgt, shopD));
            Wall(new Vector3(0, hgt - t / 2, 0), new Vector3(12f, t, shopD));
            // vnitřek: tmavá podlaha a stínění oken uvnitř (jinak by byla vidět fasádní textura zevnitř jen ze strany)
            Box("Workshop_Floor", new Vector3(-10f, 0.02f, shopZ), new Vector3(11.4f, 0.04f, shopD - 0.6f), Mat("WorkshopFloor", new Color(0.25f, 0.23f, 0.2f), 0.2f), parent, false);

            var hinge = new GameObject("Door_Workshop").transform;
            hinge.SetParent(parent);
            hinge.position = new Vector3(-10f - doorW / 2f, 0f, shopZ - hd - 0.02f);
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf"; leaf.transform.SetParent(hinge, false);
            leaf.transform.localScale = new Vector3(doorW, 2.15f, 0.06f);
            leaf.transform.localPosition = new Vector3(doorW / 2f, 1.075f, 0f);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = doorMat;
            hinge.gameObject.AddComponent<Door>().Configure(true, "key_workshop", "door.workshop");
            n++;
            // proříznutí fasády v místě dveří: tmavý „otvor“ za dveřmi
            Box("DoorOpening", new Vector3(-10f, 1.1f, shopZ - hd + 0.01f), new Vector3(doorW, 2.2f, 0.02f), Mat("DarkOpening", new Color(0.03f, 0.03f, 0.03f), 0f), parent, false);

            var crate = Box("Crate_Searchable", new Vector3(-4f, 0.6f, -76.5f), new Vector3(1.2f, 0.9f, 0.8f), crateMat, parent);
            crate.AddComponent<Searchable>().Configure("Bedna s nářadím",
                new Searchable.Entry { itemId = "key_workshop", displayName = "Klíč od dílny", amount = 1, unitWeightKg = 0.05f },
                new Searchable.Entry { itemId = "bandage", displayName = "Obvaz", amount = 2, unitWeightKg = 0.05f });
            crate.GetComponent<Searchable>().SetSaveId("container.quay_crate");
            n++;

            Vector3[] bottles = { new Vector3(-15f, 0.16f, -63.5f), new Vector3(-6.5f, 0.16f, -64.2f), new Vector3(-13f, 0.04f, -55f) };
            int bi = 0;
            foreach (var b in bottles)
            {
                var bottle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bottle.name = "Pickup_WaterBottle";
                bottle.transform.SetParent(parent);
                bottle.transform.position = b + Vector3.up * 0.14f;
                bottle.transform.localScale = new Vector3(0.08f, 0.14f, 0.08f);
                bottle.GetComponent<MeshRenderer>().sharedMaterial = bottleMat;
                bottle.AddComponent<PickupItem>().Configure("water_bottle", "Láhev vody", 1, 0.55f, "pickup.water_" + bi++);
                n++;
            }
            var cabinet = Box("Cabinet_Searchable", new Vector3(-14.5f, 0.9f, shopZ + 3.5f), new Vector3(1.2f, 1.8f, 0.5f), crateMat, parent);
            cabinet.AddComponent<Searchable>().Configure("Skříňka",
                new Searchable.Entry { itemId = "canned_food", displayName = "Konzerva", amount = 2, unitWeightKg = 0.4f },
                new Searchable.Entry { itemId = "batteries_aa", displayName = "Baterie AA", amount = 4, unitWeightKg = 0.025f },
                new Searchable.Entry { itemId = "key_pharmacy", displayName = "Klíč od lékárny", amount = 1, unitWeightKg = 0f });
            cabinet.GetComponent<Searchable>().SetSaveId("container.workshop_cabinet");
            n++;
            var lamp = new GameObject("Workshop_Lantern").AddComponent<Light>(); // svítilna na baterie uvnitř
            lamp.transform.SetParent(parent); lamp.transform.position = new Vector3(-8f, 1.6f, shopZ + 2f);
            lamp.type = LightType.Point; lamp.range = 7f; lamp.intensity = 1.5f; lamp.color = new Color(1f, 0.78f, 0.55f);
            return n;
        }

        static GameObject BuildWorldSystems()
        {
            var world = new GameObject("WorldSystems");
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(world.transform);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.2f;
            RenderSettings.sun = sun;

            var time = world.AddComponent<WorldTimeDriver>();
            SetFloat(time, "startHour", 15.5f); // odpoledne 20. 10. 2034
            var weather = world.AddComponent<WeatherController>();
            SetEnum(weather, "initialWeather", (int)WeatherType.Overcast);
            var dnc = world.AddComponent<DayNightCycle>();
            dnc.TimeDriver = time; dnc.SunLight = sun; dnc.Weather = weather;
            var rain = world.AddComponent<RainController>();
            rain.Weather = weather;
            world.AddComponent<Eclipse.World.Streaming.CellStreamer>(); // buňky světa kolem hráčů (fáze 5)

            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Sky_Eclipse.mat");
            if (sky != null) RenderSettings.skybox = sky;
            else Debug.LogWarning("Sky_Eclipse.mat nenalezen");
            RenderSettings.fog = true;

            var volumeGo = new GameObject("GlobalVolume");
            volumeGo.transform.SetParent(world.transform);
            var vol = volumeGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            return world;
        }

        static GameObject BuildPlayer(Vector3 pos, float yaw)
        {
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            player.tag = "Player";
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.35f;
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Placeholder";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0, 0.9f, 0);
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            body.GetComponent<MeshRenderer>().sharedMaterial = Mat("Player", new Color(0.24f, 0.3f, 0.36f), 0.3f);
            var pack = GameObject.CreatePrimitive(PrimitiveType.Cube); // kurýrní batoh – ukazuje i směr postavy
            pack.name = "Backpack_Placeholder";
            Object.DestroyImmediate(pack.GetComponent<Collider>());
            pack.transform.SetParent(player.transform, false);
            pack.transform.localPosition = new Vector3(0, 1.2f, -0.32f);
            pack.transform.localScale = new Vector3(0.42f, 0.5f, 0.2f);
            pack.GetComponent<MeshRenderer>().sharedMaterial = Mat("Backpack", new Color(0.32f, 0.28f, 0.2f), 0.2f);

            var reader = player.AddComponent<PlayerInputReader>();
            var controller = player.AddComponent<PlayerController>();
            var inv = player.AddComponent<PlayerInventory>();
            var interactor = player.AddComponent<Interactor>();
            var hud = player.AddComponent<InteractionHud>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 1200f; cam.fieldOfView = 62f;
            camGo.AddComponent<AudioListener>();
            var urp = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            var rig = camGo.AddComponent<PlayerCameraRig>();
            SetRef(rig, "target", player.transform);
            SetRef(rig, "input", reader);
            SetRef(rig, "cam", cam);
            var so = new SerializedObject(rig);
            var arr = so.FindProperty("hideInFirstPerson");
            var rends = player.GetComponentsInChildren<Renderer>();
            arr.arraySize = rends.Length;
            for (int i = 0; i < rends.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = rends[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            camGo.transform.SetPositionAndRotation(pos + new Vector3(0.5f, 1.8f, -3f), Quaternion.Euler(8, yaw, 0));

            SetRef(controller, "input", reader);
            SetRef(controller, "cameraRig", rig);
            SetRef(interactor, "input", reader);
            SetRef(interactor, "cameraRig", rig);
            SetRef(interactor, "inventory", inv);
            SetRef(hud, "interactor", interactor);

            var rain = Object.FindAnyObjectByType<RainController>();
            if (rain != null) rain.Target = camGo.transform;
            return player;
        }

        static void BakeNavMesh()
        {
            var go = new GameObject("NavMesh");
            go.transform.SetParent(_root);
            var surf = go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.All;
            surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surf.BuildNavMesh();
            string path = "Assets/_Project/Scenes/World/HarborLane/NavMesh_HarborLane.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surf.navMeshData, path);
        }

        static int BuildNpcs(WorldTimeDriver clock)
        {
            var parent = new GameObject("NPCs").transform; parent.SetParent(_root);
            var places = new[]
            {
                new NpcScheduleAgent.Place { id = "quay", point = Marker(parent, "Place_Quay", new Vector3(-5f, 0, -84.5f)), wanderRadius = 6f },
                new NpcScheduleAgent.Place { id = "corner", point = Marker(parent, "Place_Corner", new Vector3(-34f, 0, -64f)), wanderRadius = 4f },
                new NpcScheduleAgent.Place { id = "workshop", point = Marker(parent, "Place_Workshop", new Vector3(-10f, 0, -63.5f)), wanderRadius = 3f },
                new NpcScheduleAgent.Place { id = "home_a", point = Marker(parent, "Place_HomeA", new Vector3(-48f, 0, -64f)), wanderRadius = 1f },
                new NpcScheduleAgent.Place { id = "home_b", point = Marker(parent, "Place_HomeB", new Vector3(8f, 0, -64f)), wanderRadius = 1f },
            };
            var npcs = new (string name, Color col, Vector3 pos, ScheduleEntry[] sched)[]
            {
                ("Dokař Tomas", new Color(0.35f, 0.3f, 0.22f), new Vector3(-10f, 0, -84f), new[] { new ScheduleEntry(6f, "práce", "quay"), new ScheduleEntry(17.5f, "hovor", "corner"), new ScheduleEntry(20f, "spánek", "home_a") }),
                ("Sousedka Irena", new Color(0.4f, 0.22f, 0.25f), new Vector3(-36f, 0, -63f), new[] { new ScheduleEntry(8f, "fronta na vodu", "corner"), new ScheduleEntry(15f, "u dílny", "workshop"), new ScheduleEntry(19f, "doma", "home_b") }),
                ("Kluk Felix", new Color(0.22f, 0.32f, 0.4f), new Vector3(-6f, 0, -63.5f), new[] { new ScheduleEntry(9f, "toulá se", "quay"), new ScheduleEntry(16f, "toulá se", "corner"), new ScheduleEntry(19.5f, "doma", "home_a") }),
            };
            int n = 0;
            foreach (var d in npcs)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "NPC_" + d.name.Split(' ')[^1];
                go.transform.SetParent(parent);
                go.transform.position = d.pos + Vector3.up * 1f;
                go.GetComponent<MeshRenderer>().sharedMaterial = Mat("NPC_" + n, d.col, 0.25f);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                var agent = go.AddComponent<NavMeshAgent>();
                agent.speed = 1.3f; agent.angularSpeed = 240f; agent.radius = 0.3f; agent.height = 1.8f; agent.baseOffset = 1f;
                go.AddComponent<NpcScheduleAgent>().Configure(d.name, clock, d.sched, places);
                n++;
            }
            return n;
        }

        static Transform Marker(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform; t.SetParent(parent); t.position = pos; return t;
        }

        static SerializedProperty Prop(Object target, string field, out SerializedObject so)
        {
            so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) Debug.LogError($"Pole {field} na {target.GetType().Name} neexistuje");
            return p;
        }

        static void SetRef(Object target, string field, Object value)
        {
            var p = Prop(target, field, out var so); if (p == null) return;
            p.objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string field, float value)
        {
            var p = Prop(target, field, out var so); if (p == null) return;
            p.floatValue = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string field, int value)
        {
            var p = Prop(target, field, out var so); if (p == null) return;
            p.enumValueIndex = value; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path || s.path.EndsWith("SampleScene.unity"));
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
