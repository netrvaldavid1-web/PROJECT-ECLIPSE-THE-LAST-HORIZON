using UnityEngine;

namespace Eclipse.World
{
    /// <summary>
    /// Déšť jako ParticleSystem vytvořený v kódu; sleduje cíl (kameru). Intenzita 0–1 řídí emisi.
    /// Pokud je přiřazen WeatherController, intenzita se přebírá z něj.
    /// </summary>
    public sealed class RainController : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] WeatherController weather;
        [SerializeField, Range(0f, 1f)] float intensity;
        [SerializeField, Min(0f)] float maxEmissionRate = 3500f;
        [SerializeField] ParticleSystem rainSystem;
        [SerializeField, Tooltip("Asset, ne Shader.Find: jinak se shader do sestavené hry nedostane.")] Material material;
        [SerializeField] Vector3 areaSize = new Vector3(30f, 1f, 30f);
        [SerializeField] float spawnHeight = 14f;

        public float Intensity { get => intensity; set => intensity = Mathf.Clamp01(value); }
        public Material Material { get => material; set => material = value; }
        public Transform Target { get => target; set => target = value; }
        public WeatherController Weather { get => weather; set => weather = value; }
        /// <summary>Intenzita, která se právě vykresluje (0 uvnitř objemu IndoorVolume).</summary>
        public float EffectiveIntensity { get; private set; }

        void Awake()
        {
            if (rainSystem == null) rainSystem = BuildRainSystem();
            ApplyIntensity(weather != null ? weather.RainIntensity : intensity);
        }

        void LateUpdate()
        {
            if (target == null && Camera.main != null) target = Camera.main.transform;
            if (target != null) transform.position = target.position;
            if (weather != null) intensity = weather.RainIntensity;
            // Uvnitř (úkryt, interiér) neprší – fáze 5: zóny „uvnitř“.
            bool indoors = target != null && IndoorVolume.IsIndoors(target.position);
            ApplyIntensity(indoors ? 0f : intensity);
        }

        void ApplyIntensity(float value)
        {
            EffectiveIntensity = Mathf.Clamp01(value);
            if (rainSystem == null) return;
            var emission = rainSystem.emission;
            emission.rateOverTime = Mathf.Clamp01(value) * maxEmissionRate;
            if (value > 0.005f) { if (!rainSystem.isPlaying) rainSystem.Play(); }
            else if (rainSystem.isPlaying) rainSystem.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        ParticleSystem BuildRainSystem()
        {
            var go = new GameObject("RainParticles");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, spawnHeight, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // emise dolů

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.9f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(22f, 28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f, 0.009f);
            main.startColor = new Color(0.75f, 0.82f, 0.9f, 0.35f);
            main.maxParticles = 8000;
            // Kapky vznikají nad kamerou mimo záběr; automatické uspání by déšť v sestavené hře nikdy nespustilo.
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(areaSize.x, areaSize.z, areaSize.y); // objekt je otočený dolů: jeho Y je ve světě Z

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.04f;
            renderer.lengthScale = 2f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (material == null) Debug.LogError("[RainController] Chybí materiál deště.");
            renderer.sharedMaterial = material;
            return ps;
        }
    }
}
