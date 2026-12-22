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
        public void SetWeatherImmediate(WeatherType type) => State.SetImmediate(type);

        void Awake() { _state = CreateState(); }

        void Update()
        {
            State.TransitionSeconds = transitionSeconds;
            State.Tick(Time.deltaTime);
        }
    }
}
