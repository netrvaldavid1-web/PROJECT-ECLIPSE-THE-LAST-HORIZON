using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.World
{
    /// <summary>
    /// Řídí slunce/měsíc, ambient, mlhu a globální shader proměnné oblohy podle herního času a (volitelně) počasí.
    /// Globály: _EclipseSunDir (xyz = směr ke slunci, w = výška v radiánech), _EclipseDayFactor, _EclipseRingStrength.
    /// </summary>
    public sealed class DayNightCycle : MonoBehaviour
    {
        static readonly int SunDirId = Shader.PropertyToID("_EclipseSunDir");
        static readonly int DayFactorId = Shader.PropertyToID("_EclipseDayFactor");
        static readonly int RingStrengthId = Shader.PropertyToID("_EclipseRingStrength");

        [Header("Reference")]
        [SerializeField] WorldTimeDriver timeDriver;
        [SerializeField] Light sunLight;
        [Tooltip("Volitelné: počasí ovlivňuje světlo, mlhu a prstenec.")]
        [SerializeField] WeatherController weather;

        [Header("Ambient (Trilight)")]
        [SerializeField] Color daySky = new Color(0.46f, 0.55f, 0.66f);
        [SerializeField] Color dayEquator = new Color(0.42f, 0.46f, 0.50f);
        [SerializeField] Color dayGround = new Color(0.20f, 0.20f, 0.19f);
        [SerializeField] Color nightSky = new Color(0.025f, 0.035f, 0.07f);
        [SerializeField] Color nightEquator = new Color(0.02f, 0.025f, 0.045f);
        [SerializeField] Color nightGround = new Color(0.008f, 0.008f, 0.012f);

        [Header("Mlha (exp2, jemná)")]
        [SerializeField] Color dayFog = new Color(0.62f, 0.68f, 0.74f);
        [SerializeField] Color nightFog = new Color(0.03f, 0.04f, 0.07f);
        [SerializeField, Min(0f)] float baseFogDensity = 0.003f;

        [Header("Světlo")]
        [SerializeField, Range(0f, 1f)] float shadowStrength = 0.85f;
        [Tooltip("Základní sytost prstence 0–1 (při počasí se násobí viditelností).")]
        [SerializeField, Range(0f, 1f)] float ringStrength = 1f;

        public WorldTimeDriver TimeDriver { get => timeDriver; set => timeDriver = value; }
        public Light SunLight { get => sunLight; set => sunLight = value; }
        public WeatherController Weather { get => weather; set => weather = value; }

        void Start()
        {
            if (sunLight == null) sunLight = RenderSettings.sun;
            Apply();
        }

        void Update() => Apply();

        /// <summary>Aplikuje stav podle aktuálního času (volatelné i ručně).</summary>
        public void Apply()
        {
            if (timeDriver == null) return;
            float hour = timeDriver.Clock.HourOfDay;
            float day = SunMath.DayFactor(hour);
            float lightMul = weather != null ? weather.LightMultiplier : 1f;
            float fogMul = weather != null ? weather.FogMultiplier : 1f;
            float ring = ringStrength * (weather != null ? weather.RingVisibility : 1f);

            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.LookRotation(SunMath.LightDirection(hour));
                sunLight.color = SunMath.MainLightColor(hour);
                sunLight.intensity = SunMath.MainLightIntensity(hour) * lightMul;
                sunLight.shadowStrength = shadowStrength;
                if (RenderSettings.sun != sunLight) RenderSettings.sun = sunLight;
            }

            float ambMul = Mathf.Lerp(1f, 0.6f, 1f - lightMul) ;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(nightSky, daySky, day) * (day > 0f ? ambMul : 1f);
            RenderSettings.ambientEquatorColor = Color.Lerp(nightEquator, dayEquator, day) * (day > 0f ? ambMul : 1f);
            RenderSettings.ambientGroundColor = Color.Lerp(nightGround, dayGround, day);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(nightFog, dayFog, day) * Mathf.Lerp(1f, 0.75f, 1f - lightMul);
            RenderSettings.fogDensity = baseFogDensity * fogMul;

            Vector3 dir = SunMath.DirectionToSun(hour);
            Shader.SetGlobalVector(SunDirId, new Vector4(dir.x, dir.y, dir.z, SunMath.SunElevationDeg(hour) * Mathf.Deg2Rad));
            Shader.SetGlobalFloat(DayFactorId, day);
            Shader.SetGlobalFloat(RingStrengthId, ring);
        }
    }
}
