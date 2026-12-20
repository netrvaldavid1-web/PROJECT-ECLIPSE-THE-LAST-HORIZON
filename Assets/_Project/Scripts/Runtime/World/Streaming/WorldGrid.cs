// Návrh: GPT (Codex) přes OmniRoute; revize Claude. Čistá logika mřížky buněk světa (TDD §4.2).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Eclipse.World.Streaming
{
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public readonly int X;
        public readonly int Z;

        public CellCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public string SceneName => $"Cell_{X}_{Z}";

        public bool Equals(CellCoord other) => X == other.X && Z == other.Z;

        public override bool Equals(object obj) => obj is CellCoord other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 397) ^ Z;
            }
        }

        public static bool operator ==(CellCoord left, CellCoord right) => left.Equals(right);

        public static bool operator !=(CellCoord left, CellCoord right) => !left.Equals(right);

        public override string ToString() => SceneName;

        public static bool TryParse(string sceneName, out CellCoord c)
        {
            c = default;

            if (sceneName == null || !sceneName.StartsWith("Cell_", StringComparison.Ordinal))
                return false;

            int separator = sceneName.IndexOf('_', 5);
            if (separator < 0 || separator != sceneName.LastIndexOf('_'))
                return false;

            if (!int.TryParse(sceneName.Substring(5, separator - 5), NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out int x) ||
                !int.TryParse(sceneName.Substring(separator + 1), NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture, out int z))
                return false;

            c = new CellCoord(x, z);
            return true;
        }
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // jen znovupoužitelné buffery a bezstavové komparátory
    public static class WorldGrid
    {
        public const float CellSize = 256f;

        // Reusable buffers avoid per-call collection allocations; this class is not thread-safe.
        private static readonly HashSet<CellCoord> CandidateCells = new HashSet<CellCoord>();
        private static readonly HashSet<CellCoord> LoadedCells = new HashSet<CellCoord>();
        private static readonly HashSet<CellCoord> UniqueTargets = new HashSet<CellCoord>();
        private static readonly List<CellCoord> TargetCells = new List<CellCoord>();

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private sealed class LoadOrderComparer : IComparer<CellCoord>
        {
            public static readonly LoadOrderComparer Instance = new LoadOrderComparer();

            public int Compare(CellCoord a, CellCoord b)
            {
                int distanceA = MinimumTargetDistance(a);
                int distanceB = MinimumTargetDistance(b);

                int comparison = distanceA.CompareTo(distanceB);
                if (comparison != 0)
                    return comparison;

                comparison = a.X.CompareTo(b.X);
                return comparison != 0 ? comparison : a.Z.CompareTo(b.Z);
            }
        }

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private sealed class CellOrderComparer : IComparer<CellCoord>
        {
            public static readonly CellOrderComparer Instance = new CellOrderComparer();

            public int Compare(CellCoord a, CellCoord b)
            {
                int comparison = a.X.CompareTo(b.X);
                return comparison != 0 ? comparison : a.Z.CompareTo(b.Z);
            }
        }

        public static CellCoord FromWorld(Vector3 p)
        {
            return new CellCoord(
                (int)Math.Floor(p.x / CellSize),
                (int)Math.Floor(p.z / CellSize));
        }

        public static Vector3 CellMin(CellCoord c)
        {
            return new Vector3(c.X * CellSize, 0f, c.Z * CellSize);
        }

        public static Vector3 CellCenter(CellCoord c)
        {
            return new Vector3((c.X + 0.5f) * CellSize, 0f, (c.Z + 0.5f) * CellSize);
        }

        public static int Distance(CellCoord a, CellCoord b)
        {
            long dx = Math.Abs((long)a.X - b.X);
            long dz = Math.Abs((long)a.Z - b.Z);
            long distance = Math.Max(dx, dz);
            return distance > int.MaxValue ? int.MaxValue : (int)distance;
        }

        public static void CellsInRadius(CellCoord center, int radius, ICollection<CellCoord> into)
        {
            if (radius < 0)
                throw new ArgumentOutOfRangeException(nameof(radius));
            if (into == null)
                throw new ArgumentNullException(nameof(into));

            long minX = (long)center.X - radius;
            long maxX = (long)center.X + radius;
            long minZ = (long)center.Z - radius;
            long maxZ = (long)center.Z + radius;

            for (long x = minX; x <= maxX; x++)
            {
                if (x < int.MinValue || x > int.MaxValue)
                    continue;

                for (long z = minZ; z <= maxZ; z++)
                {
                    if (z < int.MinValue || z > int.MaxValue)
                        continue;

                    var cell = new CellCoord((int)x, (int)z);
                    if (Distance(center, cell) <= radius)
                        into.Add(cell);
                }
            }
        }

        public static void PlanStreaming(
            IReadOnlyList<Vector3> targets,
            int loadRadius,
            int unloadRadius,
            IReadOnlyCollection<CellCoord> loaded,
            List<CellCoord> toLoad,
            List<CellCoord> toUnload)
        {
            if (toLoad == null)
                throw new ArgumentNullException(nameof(toLoad));
            if (toUnload == null)
                throw new ArgumentNullException(nameof(toUnload));

            toLoad.Clear();
            toUnload.Clear();

            if (targets == null)
                throw new ArgumentNullException(nameof(targets));
            if (loaded == null)
                throw new ArgumentNullException(nameof(loaded));
            if (loadRadius < 0 || unloadRadius < loadRadius)
                throw new ArgumentException("Radii must satisfy 0 <= loadRadius <= unloadRadius.");

            CandidateCells.Clear();
            LoadedCells.Clear();
            UniqueTargets.Clear();
            TargetCells.Clear();

            foreach (CellCoord cell in loaded)
                LoadedCells.Add(cell);

            for (int i = 0; i < targets.Count; i++)
            {
                CellCoord targetCell = FromWorld(targets[i]);
                if (UniqueTargets.Add(targetCell))
                    TargetCells.Add(targetCell);
            }

            if (TargetCells.Count == 0)
            {
                foreach (CellCoord cell in LoadedCells)
                    toUnload.Add(cell);
                toUnload.Sort(CellOrderComparer.Instance);
                return;
            }

            for (int i = 0; i < TargetCells.Count; i++)
                CellsInRadius(TargetCells[i], loadRadius, CandidateCells);

            foreach (CellCoord cell in CandidateCells)
            {
                if (!LoadedCells.Contains(cell))
                    toLoad.Add(cell);
            }

            toLoad.Sort(LoadOrderComparer.Instance);

            foreach (CellCoord cell in LoadedCells)
            {
                bool shouldKeep = false;
                for (int i = 0; i < TargetCells.Count; i++)
                {
                    if (Distance(cell, TargetCells[i]) <= unloadRadius)
                    {
                        shouldKeep = true;
                        break;
                    }
                }

                if (!shouldKeep)
                    toUnload.Add(cell);
            }

            toUnload.Sort(CellOrderComparer.Instance);
        }

        private static int MinimumTargetDistance(CellCoord cell)
        {
            int minimum = int.MaxValue;
            for (int i = 0; i < TargetCells.Count; i++)
            {
                int distance = Distance(cell, TargetCells[i]);
                if (distance < minimum)
                    minimum = distance;
            }

            return minimum;
        }
    }
}
