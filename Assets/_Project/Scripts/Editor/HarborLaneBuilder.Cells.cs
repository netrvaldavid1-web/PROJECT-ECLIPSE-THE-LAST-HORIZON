using System.Collections.Generic;
using System.IO;
using Eclipse.World.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eclipse.EditorTools
{
    // Buňky světa pro streamování (fáze 5). Návrh: GPT (Codex) přes OmniRoute; revize a opravy Claude.
    public static partial class HarborLaneBuilder
    {
        [MenuItem("Eclipse/Build World Cells")]
        public static string BuildCells()
        {
            var results = new List<string>();
            results.Add(BuildCell(new CellCoord(-1, 0), "Harbor", 150f, 256f));
            results.Add(BuildCell(new CellCoord(0, 0), "Harbor", 150f, 256f));
            results.Add(BuildCell(new CellCoord(-1, 1), "OldQuarter", 256f, 470f));
            results.Add(BuildCell(new CellCoord(0, 1), "OldQuarter", 256f, 470f));
            return string.Join("\n", results);
        }

        static string BuildCell(CellCoord coord, string district, float zContentMin, float zContentMax)
        {
            Scene previousScene = EditorSceneManager.GetActiveScene();
            Transform previousRoot = _root;
            string previousDistrict = _district;
            System.Random previousRng = _rng;
            Scene newScene = default;
            bool sceneCreated = false;

            try
            {
                newScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                sceneCreated = true;
                SceneManager.SetActiveScene(newScene);

                string sceneName = coord.SceneName;
                Vector3 cellMin = WorldGrid.CellMin(coord);
                float xMin = Mathf.Max(-150f, cellMin.x);
                float xMax = Mathf.Min(150f, cellMin.x + WorldGrid.CellSize);
                float zMin = Mathf.Max(zContentMin, cellMin.z);
                float zMax = Mathf.Min(zContentMax, cellMin.z + WorldGrid.CellSize);

                _rng = new System.Random(7000 + coord.X * 131 + coord.Z * 17);
                _district = district;
                _root = new GameObject(sceneName).transform;

                bool oldQuarter = district == "OldQuarter";
                // stejné hodnoty jako Harbor Lane – Mat() zapisuje barvu do sdíleného assetu
                Material asphalt = Mat("Asphalt", new Color(0.17f, 0.17f, 0.18f), 0.25f);
                Material pavement = oldQuarter
                    ? Mat("StonePaving", new Color(.55f, .53f, .49f), .15f)
                    : Mat("Pavement", new Color(0.46f, 0.45f, 0.43f), 0.15f);
                Material ground = Mat("Courtyard", new Color(0.33f, 0.32f, 0.29f), 0.1f);
                Material streetMat = oldQuarter
                    ? Mat("Cobble", new Color(.4f, .38f, .35f))
                    : asphalt;

                Box("Cell_Ground", new Vector3((xMin + xMax) * .5f, -.5f, (zMin + zMax) * .5f),
                    new Vector3(xMax - xMin, 1f, zMax - zMin), ground);

                foreach (float sx in StreetsX)
                {
                    AddClippedBox("NorthSouth_Asphalt", sx, .01f, (zMin + zMax) * .5f,
                        StreetW, .02f, zMax - zMin, streetMat, false, xMin, xMax, zMin, zMax);
                    AddClippedBox("NorthSidewalk", sx - StreetW * .5f - Walk * .5f, .075f,
                        (zMin + zMax) * .5f, Walk, .15f, zMax - zMin, pavement, true, xMin, xMax, zMin, zMax);
                    AddClippedBox("SouthSidewalk", sx + StreetW * .5f + Walk * .5f, .075f,
                        (zMin + zMax) * .5f, Walk, .15f, zMax - zMin, pavement, true, xMin, xMax, zMin, zMax);
                }

                float[] crossStreets = oldQuarter
                    ? new[] { 300f, 370f, 440f }
                    : new[] { 210f };
                float crossWidth = oldQuarter ? 7f : 10f;
                float crossWalk = oldQuarter ? 2.5f : Walk;
                foreach (float sz in crossStreets)
                {
                    AddClippedBox("EastWest_Asphalt", (xMin + xMax) * .5f, .01f, sz,
                        xMax - xMin, .02f, crossWidth, streetMat, false, xMin, xMax, zMin, zMax);
                    AddClippedBox("NorthSidewalk", (xMin + xMax) * .5f, .075f,
                        sz - crossWidth * .5f - crossWalk * .5f, xMax - xMin, .15f, crossWalk,
                        pavement, true, xMin, xMax, zMin, zMax);
                    AddClippedBox("SouthSidewalk", (xMin + xMax) * .5f, .075f,
                        sz + crossWidth * .5f + crossWalk * .5f, xMax - xMin, .15f, crossWalk,
                        pavement, true, xMin, xMax, zMin, zMax);
                }

                Transform buildings = new GameObject("Buildings").transform;
                buildings.SetParent(_root, false);
                var xIntervals = new List<Vector2>();
                var zIntervals = new List<Vector2>();
                BuildIntervals(xMin, xMax, StreetsX, StreetW * .5f + Walk, xIntervals);
                BuildIntervals(zMin, zMax, crossStreets, crossWidth * .5f + crossWalk, zIntervals);

                bool hasSquare = oldQuarter && xMin <= 5f && xMax > 5f && zMin <= 400f && zMax > 400f;
                int buildingCount = 0;
                foreach (Vector2 xi in xIntervals)
                foreach (Vector2 zi in zIntervals)
                {
                    if (oldQuarter) // náměstí zasahuje do dvou buněk – vynech ho všude
                        buildingCount += AddBlockWithoutSquare(buildings, xi.x, xi.y, zi.x, zi.y);
                    else
                        buildingCount += AddBlock(buildings, xi.x, xi.y, zi.x, zi.y);
                }

                if (hasSquare)
                    BuildCathedralSquare(pavement);

                if (oldQuarter)
                    BuildOldQuarterLamps(xMin, xMax, zMin, zMax);

                string meshFolder = $"Assets/_Project/Scenes/World/Cells/CombinedMeshes/{sceneName}";
                Directory.CreateDirectory(meshFolder);
                var report = BlockoutMeshCombiner.Combine(_root, 64f, meshFolder);

                string sceneFolder = "Assets/_Project/Scenes/World/Cells";
                Directory.CreateDirectory(sceneFolder);
                string scenePath = $"{sceneFolder}/{sceneName}.unity";
                EditorSceneManager.SaveScene(newScene, scenePath);
                AppendBuildScene(scenePath);

                return $"{sceneName}: {buildingCount} buildings; {report}";
            }
            finally
            {
                _root = previousRoot;
                _district = previousDistrict;
                _rng = previousRng;
                if (previousScene.IsValid())
                    SceneManager.SetActiveScene(previousScene);
                if (sceneCreated && newScene.IsValid() && newScene.isLoaded)
                    EditorSceneManager.CloseScene(newScene, true);
            }
        }

        static void AppendBuildScene(string path)
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene scene in scenes)
                if (scene.path == path)
                    return;

            var appended = new EditorBuildSettingsScene[scenes.Length + 1];
            for (int i = 0; i < scenes.Length; i++)
                appended[i] = scenes[i];
            appended[scenes.Length] = new EditorBuildSettingsScene(path, true);
            EditorBuildSettings.scenes = appended;
        }

        static void AddClippedBox(string name, float cx, float cy, float cz,
            float sx, float sy, float sz, Material material, bool collider,
            float xMin, float xMax, float zMin, float zMax)
        {
            float left = Mathf.Max(cx - sx * .5f, xMin);
            float right = Mathf.Min(cx + sx * .5f, xMax);
            float south = Mathf.Max(cz - sz * .5f, zMin);
            float north = Mathf.Min(cz + sz * .5f, zMax);
            if (right <= left || north <= south)
                return;
            Box(name, new Vector3((left + right) * .5f, cy, (south + north) * .5f),
                new Vector3(right - left, sy, north - south), material, null, collider);
        }

        static void BuildIntervals(float min, float max, float[] streets, float extent, List<Vector2> result)
        {
            float cursor = min;
            foreach (float street in streets)
            {
                float start = Mathf.Max(min, street - extent);
                float end = Mathf.Min(max, street + extent);
                if (start > cursor)
                    result.Add(new Vector2(cursor, start));
                cursor = Mathf.Max(cursor, end);
            }
            if (cursor < max)
                result.Add(new Vector2(cursor, max));
        }

        static int AddBlock(Transform parent, float x0, float x1, float z0, float z1)
        {
            if (x1 - x0 < 12f || z1 - z0 < 12f)
                return 0;
            return FillBlockPerimeter(parent, x0, x1, z0, z1, null, null, false);
        }

        static int AddBlockWithoutSquare(Transform parent, float x0, float x1, float z0, float z1)
        {
            const float sx0 = -25f, sx1 = 35f, sz0 = 377f, sz1 = 433f;
            float ix0 = Mathf.Max(x0, sx0), ix1 = Mathf.Min(x1, sx1);
            float iz0 = Mathf.Max(z0, sz0), iz1 = Mathf.Min(z1, sz1);
            if (ix0 >= ix1 || iz0 >= iz1)
                return AddBlock(parent, x0, x1, z0, z1);

            int count = 0;
            count += AddBlock(parent, x0, x1, z0, iz0);
            count += AddBlock(parent, x0, x1, iz1, z1);
            count += AddBlock(parent, x0, ix0, iz0, iz1);
            count += AddBlock(parent, ix1, x1, iz0, iz1);
            return count;
        }

        static void BuildCathedralSquare(Material paving)
        {
            Box("Cathedral_Square_Paving", new Vector3(5f, .015f, 405f),
                new Vector3(60f, .03f, 56f), paving, null, false);

            Material stone = Mat("CathedralStone", new Color(.66f, .63f, .56f));
            Material slate = Mat("Roof_Slate", new Color(.24f, .25f, .27f));
            Material darkGlass = Mat("Cathedral_DarkGlass", new Color(.08f, .12f, .15f), .7f);
            Material darkWood = Mat("Cathedral_DarkWood", new Color(.18f, .1f, .06f));

            Box("Cathedral_Nave", new Vector3(5f, 10f, 422f), new Vector3(18f, 20f, 22f), stone);
            MakeGable(_root.gameObject, new Vector3(5f, 20f, 422f), new Vector3(18f, 7f, 22f), false, slate, 7f);

            foreach (float x in new[] { -4f, 14f })
            {
                Box("Cathedral_FrontTower", new Vector3(x, 17f, 413f), new Vector3(7f, 34f, 7f), stone);
                MakeGable(_root.gameObject, new Vector3(x, 34f, 413f), new Vector3(7f, 7f, 7f), true, slate, 12f);
                MakeGable(_root.gameObject, new Vector3(x, 34f, 413f), new Vector3(7f, 7f, 7f), false, slate, 12f);
            }

            Box("Cathedral_RoseWindow", new Vector3(5f, 13f, 410.9f), new Vector3(5f, 5f, .2f), darkGlass);
            Box("Cathedral_MainPortal", new Vector3(5f, 3.5f, 410.8f), new Vector3(4f, 7f, .6f), darkWood);

            Material fountain = Mat("Square_Fountain", new Color(.42f, .44f, .43f));
            Box("Square_Fountain_Base", new Vector3(5f, .35f, 390f), new Vector3(5f, .7f, 5f), fountain);
            Box("Square_Fountain_Basin", new Vector3(5f, 1.1f, 390f), new Vector3(3.5f, .8f, 3.5f), fountain);
            Material bench = Mat("Square_Bench", new Color(.24f, .16f, .1f));
            for (int i = 0; i < 6; i++)
            {
                float x = -17f + (i % 3) * 22f;
                float z = 383f + (i / 3) * 42f;
                Box("Square_Bench", new Vector3(x, .55f, z), new Vector3(4f, .3f, 1f), bench);
            }

            var entry = new GameObject("Cathedral_EntryPoint").transform;
            entry.SetParent(_root, false);
            entry.position = new Vector3(5f, 0f, 408f);
        }

        static void BuildOldQuarterLamps(float xMin, float xMax, float zMin, float zMax)
        {
            Material iron = Mat("LampIron", new Color(.15f, .15f, .15f), .4f, null, .6f);
            float[] crossStreets = { 300f, 370f, 440f };
            foreach (float sx in StreetsX)
            {
                for (float z = zMin + 12.5f; z < zMax; z += 25f)
                foreach (float side in new[] { -1f, 1f })
                    AddLamp(sx + side * (StreetW * .5f + 1.5f), z, iron, xMin, xMax, zMin, zMax);
            }

            foreach (float sz in crossStreets)
            {
                for (float x = xMin + 12.5f; x < xMax; x += 25f)
                foreach (float side in new[] { -1f, 1f })
                {
                    bool onCrossing = false;
                    foreach (float sx in StreetsX) if (Mathf.Abs(x - sx) < StreetW * .5f + Walk) onCrossing = true;
                    if (!onCrossing) AddLamp(x, sz + side * (3.5f + 1.25f), iron, xMin, xMax, zMin, zMax);
                }
            }
        }

        static void AddLamp(float x, float z, Material iron, float xMin, float xMax, float zMin, float zMax)
        {
            if (x < xMin || x >= xMax || z < zMin || z >= zMax) return; // jen uvnitř vlastní buňky
            if (x > -25f && x < 35f && z > 377f && z < 433f) return;    // ne uprostřed náměstí
            Box("StreetLamp_Pole", new Vector3(x, 2f, z), new Vector3(.15f, 4f, .15f), iron);
            Box("StreetLamp_Head", new Vector3(x, 4.05f, z), new Vector3(.5f, .3f, .5f), iron, null, false);
        }
    }
}