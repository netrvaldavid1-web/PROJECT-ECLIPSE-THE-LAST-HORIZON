using Eclipse.Core;
using UnityEngine;

namespace Eclipse.World
{
    /// <summary>Komponenta počasí: drží <see cref="WeatherState"/> a tickuje ho. Ostatní systémy ji čtou volitelně.</summary>
    public sealed class WeatherController : MonoBehaviour, IRainProvider
    {
        [SerializeField] WeatherType initialWeather = WeatherType.Clear;
        [SerializeField, Min(0.1f)] float transitionSeconds = 20f;

        WeatherState _state;

        public WeatherState State => _state ??= CreateState();

        /// <summary>Průměrný vítr u země (m/s) pro dané počasí.</summary>
        public static float WindSpeedFor(WeatherType type) => type switch { WeatherType.Clear => 2f, WeatherType.Overcast => 3.5f, WeatherType.Rain => 5.5f, _ => 11f };

        public float RainIntensity => State.RainIntensity;
        public float FogMultiplier => State.FogMultiplier;
        public float LightMultiplier => State.LightMultiplier;
        public float RingVisibility => State.RingVisibility;
        public WeatherType Target => State.Target;

        WeatherState CreateState()
        {
            return new WeatherState(initialWeather) { TransitionSeconds = transitionSeconds };
        }

        /// <summary>Plynule přejde na dané počasí.</summary>
        public void SetWeather(WeatherType type) => State.SetTarget(type);

        /// <summary>Okamžitě nastaví počasí.</summary>
        public void SetWeatherImmediate(WeatherType type) { State.SetImmediate(type); Wind.Speed = WindSpeedFor(type); }

        void Awake() { _state = CreateState(); Wind.Speed = WindSpeedFor(_state.Target); }

        void Update()
        {
            State.TransitionSeconds = transitionSeconds;
            State.Tick(Time.deltaTime);
            Wind.Speed = Mathf.MoveTowards(Wind.Speed, WindSpeedFor(State.Target), 9f / Mathf.Max(0.1f, transitionSeconds) * Time.deltaTime);
        }
    }
}
