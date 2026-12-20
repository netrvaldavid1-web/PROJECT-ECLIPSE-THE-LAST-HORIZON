using System.Collections.Generic;
using Eclipse.World.Streaming;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Eclipse.EditorTools
{
    // Navigace v buňkách světa (fáze 5h): každá buňka má vlastní NavMesh (načítá se a uvolňuje se se scénou)
    // a na svých hranicích NavMeshLinky, které ji spojí se sousední buňkou, když je ta načtená.
    public static partial class HarborLaneBuilder
    {
        const float NavSampleStep = 2f;      // krok vzorkování hranice
        const float NavLinkHalf = 0.75f;     // jak daleko na každou stranu hranice link sahá
        const float NavMaxGroundY = 0.6f;    // výš už je budova / překážka, ne chodník ani ulice

        /// <summary>Upeče NavMesh buňky (jen z jejích vlastních kolizí) a přidá linky přes hranice.
        /// Vrací počet linků.</summary>
        static int BuildCellNavigation(Transform root, CellCoord coord, string sceneName)
        {
            Physics.SyncTransforms();
            var surface = root.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            string path = $"Assets/_Project/Scenes/World/Cells/NavMesh_{sceneName}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);

            Vector3 min = WorldGrid.CellMin(coord);
            float size = WorldGrid.CellSize;
            var links = new GameObject("NavLinks").transform;
            links.SetParent(root, false);

            int count = 0;
            // +X a +Z hrana (každou hranici mezi buňkami tak propojuje jen jedna strana) …
            count += LinkBorder(root, links, alongX: false, fixedCoord: min.x + size, from: min.z, to: min.z + size, ownSide: -1f);
            count += LinkBorder(root, links, alongX: true, fixedCoord: min.z + size, from: min.x, to: min.x + size, ownSide: -1f);
            // … a švy k sousedům, které +X/+Z pravidlo nepokryje: −X a −Z hrana, když soused není buňka se stejným pravidlem
            count += LinkBorder(root, links, alongX: false, fixedCoord: min.x, from: min.z, to: min.z + size, ownSide: +1f, onlyIfNoCellAt: new CellCoord(coord.X - 1, coord.Z));
            count += LinkBorder(root, links, alongX: true, fixedCoord: min.z, from: min.x, to: min.x + size, ownSide: +1f, onlyIfNoCellAt: new CellCoord(coord.X, coord.Z - 1));
            // šev k hlavní scéně Harbor Lane (její zem končí na z = MaxZ)
            if (coord.Z == 0)
                count += LinkBorder(root, links, alongX: true, fixedCoord: MaxZ, from: min.x, to: min.x + size, ownSide: +1f);
            return count;
        }

        static readonly HashSet<CellCoord> BuiltCellCoords = new HashSet<CellCoord>
        {
            new CellCoord(-1, 0), new CellCoord(0, 0), new CellCoord(1, 0),
            new CellCoord(-1, 1), new CellCoord(0, 1), new CellCoord(1, 1),
            new CellCoord(-1, 2), new CellCoord(0, 2),
        };

        /// <summary>Projde hranici po krocích, najde pochozí úseky na vlastní straně a na každý dá jeden link.</summary>
        static int LinkBorder(Transform root, Transform parent, bool alongX, float fixedCoord, float from, float to,
            float ownSide, CellCoord? onlyIfNoCellAt = null)
        {
            if (onlyIfNoCellAt.HasValue && BuiltCellCoords.Contains(onlyIfNoCellAt.Value)) return 0;
            var scene = root.gameObject.scene.GetPhysicsScene();
            int count = 0;
            float segStart = float.NaN, segY = 0f;
            for (float t = from + NavSampleStep * .5f; t <= to; t += NavSampleStep)
            {
                bool walkable = SampleWalkable(scene, alongX, fixedCoord, t, ownSide, out float y);
                if (walkable)
                {
                    if (float.IsNaN(segStart)) { segStart = t; segY = y; }
                    else segY = Mathf.Max(segY, y);
                    continue;
                }
                if (!float.IsNaN(segStart))
                {
                    AddLink(parent, alongX, fixedCoord, segStart - NavSampleStep * .5f, t - NavSampleStep * .5f, segY);
                    count++;
                    segStart = float.NaN;
                }
            }
            if (!float.IsNaN(segStart)) { AddLink(parent, alongX, fixedCoord, segStart - NavSampleStep * .5f, to, segY); count++; }
            return count;
        }

        static bool SampleWalkable(PhysicsScene scene, bool alongX, float fixedCoord, float t, float ownSide, out float y)
        {
            float offset = ownSide * NavLinkHalf;
            Vector3 p = alongX ? new Vector3(t, 50f, fixedCoord + offset) : new Vector3(fixedCoord + offset, 50f, t);
            y = 0f;
            if (!scene.Raycast(p, Vector3.down, out RaycastHit hit, 100f)) return false;
            y = hit.point.y;
            return y < NavMaxGroundY;
        }

        static void AddLink(Transform parent, bool alongX, float fixedCoord, float a, float b, float y)
        {
            float width = b - a;
            if (width < 1f) return;
            float mid = (a + b) * .5f;
            var go = new GameObject("NavLink");
            go.transform.SetParent(parent, false);
            // lokální Z míří přes hranici, šířka linku běží podél ní
            go.transform.position = alongX ? new Vector3(mid, y, fixedCoord) : new Vector3(fixedCoord, y, mid);
            go.transform.rotation = alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);
            var link = go.AddComponent<NavMeshLink>();
            link.startPoint = new Vector3(0f, 0f, -NavLinkHalf);
            link.endPoint = new Vector3(0f, 0f, NavLinkHalf);
            link.width = width;
            link.bidirectional = true;
            link.autoUpdate = false;
        }
    }
}
