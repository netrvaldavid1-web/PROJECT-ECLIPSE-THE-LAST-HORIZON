using UnityEngine;

namespace Eclipse.Core
{
    /// <summary>Vítr ve světě: směr jako u mraků, síla podle počasí, poryvy z plynulého šumu.</summary>
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public static partial class Wind
    {
        public static readonly Vector3 Direction = new Vector3(2.4f, 0f, 1f).normalized;

        /// <summary>Průměrná rychlost u země v m/s.</summary>
        public static float Speed { get; set; } = 2f;

        public static Vector3 At(Vector3 position, float time) => At(position, time, Speed);

        /// <summary>Vítr v místě a čase; poryv postupuje po směru větru.</summary>
        public static Vector3 At(Vector3 position, float time, float speed)
        {
            float along = Vector3.Dot(position, Direction);
            float gust = Mathf.PerlinNoise(time * 0.45f - along * 0.06f, 3.7f);
            float flutter = Mathf.PerlinNoise(time * 2.7f - along * 0.4f, position.z * 1.3f + 11f) - 0.5f;
            float side = Mathf.PerlinNoise(position.x * 1.1f + 29f, time * 1.7f) - 0.5f;
            float lift = Mathf.PerlinNoise(position.z * 1.1f + 53f, time * 2.1f) - 0.45f;
            var right = new Vector3(Direction.z, 0f, -Direction.x);
            return Direction * (speed * (0.35f + 1.25f * gust * gust + 0.5f * flutter)) + right * (speed * 0.7f * side) + Vector3.up * (speed * 0.35f * lift);
        }
    }
}
