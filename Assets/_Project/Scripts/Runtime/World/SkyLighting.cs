using UnityEngine;
using UnityEngine.Rendering;

namespace Eclipse.World
{
    /// <summary>
    /// Globály mraků a mokra a realtime odraz oblohy podle herního času a počasí.
    /// Nemění ambient, slunce ani mlhu (<see cref="DayNightCycle"/>).
    /// </summary>
    public sealed class SkyLighting : MonoBehaviour
    {
        static readonly int CloudCoverId = Shader.PropertyToID("_EclipseCloudCover");
        static readonly int CloudDarkId = Shader.PropertyToID("_EclipseCloudDark");
        static readonly int CloudOffsetId = Shader.PropertyToID("_EclipseCloudOffset");
        static readonly int WetnessId = Shader.PropertyToID("_EclipseWetness");
        static readonly int RainId = Shader.PropertyToID("_EclipseRain");

        const float CoverTransitionSeconds = 20f;
        const float WetSeconds = 40f;
        const float DrySeconds = 240f;
        const float WindX = 2.4f; // m/s na úrovni mraků (shader dělí 340)
        const float WindY = 1f;
        const float RefreshSeconds = 20f;
        const float RefreshGameMinutes = 4f;
        const float RefreshCoverDelta = 0.05f;
        const float ProbeExtent = 5000f;

        [Header("Reference")]
        [SerializeField] WorldTimeDriver timeDriver;
        [SerializeField] WeatherController weather;

        ReflectionProbe _probe;
        Vector4 _offset;

        float _cover;
        float _dark;
        float _wet;
        bool _snapped;

        int _renderId;
        bool _probeBusy;
        bool _renderQueued;

        float _markRealtime;
        float _markCover;
        int _markDay;
        float _markHour;
        bool _hasMark;

        DefaultReflectionMode _savedMode;
        Texture _savedReflection;
        bool _savedSettings;

        /// <summary>Nastaví reference na čas a počasí.</summary>
        public void Configure(WorldTimeDriver t, WeatherController w)
        {
            timeDriver = t;
            weather = w;
        }

        /// <summary>Pokrytí mraky 0–1 pro daný typ počasí.</summary>
        public static float CloudCover(WeatherType t)
        {
            switch (t)
            {
                case WeatherType.Clear:    return 0.2f;
                case WeatherType.Overcast: return 0.75f;
                case WeatherType.Rain:     return 0.9f;
                case WeatherType.Storm:    return 1f;
                default:                   return 0f;
            }
        }

        /// <summary>Ztmavení mraků 0–1 pro daný typ počasí.</summary>
        public static float CloudDark(WeatherType t)
        {
            switch (t)
            {
                case WeatherType.Clear:    return 0f;
                case WeatherType.Overcast: return 0.4f;
                case WeatherType.Rain:     return 0.65f;
                case WeatherType.Storm:    return 0.85f;
                default:                   return 0f;
            }
        }

        /// <summary>Krok mokra: plný déšť nasákne za ~40 s, bez deště schne ~240 s.</summary>
        public static float StepWetness(float wet, float rain, float dt)
        {
            wet = Mathf.Clamp01(wet);
            rain = Mathf.Clamp01(rain);
            if (dt <= 0f) return wet;
            float rate = wet < rain ? (1f / WetSeconds) : (1f / DrySeconds);
            return Mathf.MoveTowards(wet, rain, rate * dt);
        }

        void Awake()
        {
            _savedMode = RenderSettings.defaultReflectionMode;
            _savedReflection = RenderSettings.customReflectionTexture;
            _savedSettings = true;

            var go = new GameObject("SkyReflectionProbe");
            go.transform.SetParent(transform, false);
            _probe = go.AddComponent<ReflectionProbe>();
            _probe.mode = ReflectionProbeMode.Realtime;
            _probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            _probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            _probe.hdr = true;
            _probe.resolution = 128;
            _probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            _probe.cullingMask = 0;
            _probe.size = new Vector3(ProbeExtent, ProbeExtent, ProbeExtent);
            _probe.importance = 0;
            _probe.boxProjection = false;
        }

        void OnEnable() => _renderQueued = true;

        void Start() => _renderQueued = true;

        /// <summary>Vrátí původní režim a texturu odrazů.</summary>
        void OnDisable()
        {
            if (!_savedSettings) return;
            RenderSettings.defaultReflectionMode = _savedMode;
            RenderSettings.customReflectionTexture = _savedReflection;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            WeatherType type = WeatherType.Clear;
            float rain = 0f;
            if (weather != null)
            {
                type = weather.Target;
                rain = weather.RainIntensity;
            }

            float targetCover = CloudCover(type);
            float targetDark = CloudDark(type);
            if (!_snapped)
            {
                _cover = targetCover;
                _dark = targetDark;
                _snapped = true;
            }
            else
            {
                float step = dt / CoverTransitionSeconds;
                _cover = Mathf.MoveTowards(_cover, targetCover, step);
                _dark = Mathf.MoveTowards(_dark, targetDark, step);
            }

            _wet = StepWetness(_wet, rain * 1.6f, dt); // i běžný déšť (0,6) ulice časem promočí

            float time = Time.time;
            _offset.x = time * WindX;
            _offset.y = time * WindY;

            PushGlobals(rain);
            TickProbe();
        }

        void PushGlobals(float rain)
        {
            Shader.SetGlobalFloat(CloudCoverId, _cover);
            Shader.SetGlobalFloat(CloudDarkId, _dark);
            Shader.SetGlobalVector(CloudOffsetId, _offset);
            Shader.SetGlobalFloat(WetnessId, _wet);
            Shader.SetGlobalFloat(RainId, rain);
        }

        /// <summary>Okamžitě nastaví vzhled daného počasí (náhledy v editoru, testy).</summary>
        public void ApplyImmediate(WeatherType type, float wetness, float rain)
        {
            _cover = CloudCover(type); _dark = CloudDark(type); _wet = wetness; _snapped = true;
            PushGlobals(rain);
        }

        /// <summary>
        /// Obnoví sondu po startu, po čtyřech herních minutách, při změně pokrytí nad 0,05, nebo nejpozději za 20 s.
        /// Nespouští render, dokud předchozí neskončil; hotovou texturu dá do výchozího odrazu.
        /// </summary>
        void TickProbe()
        {
            // bez živých sond (úroveň kvality Mobile) by render nikdy neskončil; zůstává odraz uložený ve scéně
            if (_probe == null || !QualitySettings.realtimeReflectionProbes) return;

            if (_probeBusy)
            {
                if (!_probe.IsFinishedRendering(_renderId)) return;
                Texture tex = _probe.realtimeTexture;
                if (tex != null)
                {
                    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                    RenderSettings.customReflectionTexture = tex;
                }
                _probeBusy = false;
            }

            if (!ShouldRefresh()) return;

            _renderId = _probe.RenderProbe();
            _probeBusy = true;
            _renderQueued = false;
            _markRealtime = Time.time;
            _markCover = _cover;
            if (timeDriver != null)
            {
                var clock = timeDriver.Clock;
                _markDay = clock.Day;
                _markHour = clock.HourOfDay;
            }
            _hasMark = true;
        }

        bool ShouldRefresh()
        {
            if (_renderQueued || !_hasMark) return true;
            if (Time.time - _markRealtime >= RefreshSeconds) return true;
            if (Mathf.Abs(_cover - _markCover) > RefreshCoverDelta) return true;
            if (timeDriver == null) return false;

            var clock = timeDriver.Clock;
            float minutes = ((clock.Day - _markDay) * 24f + (clock.HourOfDay - _markHour)) * 60f;
            return Mathf.Abs(minutes) > RefreshGameMinutes;
        }
    }
}