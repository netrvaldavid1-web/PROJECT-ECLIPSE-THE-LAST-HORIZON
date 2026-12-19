using UnityEngine;

namespace Eclipse.World
{
    public enum WeatherType { Clear, Overcast, Rain, Storm }

    /// <summary>
    /// Čistý stav počasí s plynulými přechody (bez závislosti na scéně).
    /// Hodnoty: intenzita deště 0–1, násobek hustoty mlhy, násobek světla, viditelnost prstence 0–1.
    /// </summary>
    public sealed class WeatherState
    {
        public readonly struct Preset
        {
            public readonly float Rain, Fog, Light, Ring;
            public Preset(float rain, float fog, float light, float ring)
            { Rain = rain; Fog = fog; Light = light; Ring = ring; }
        }

        public static Preset GetPreset(WeatherType type)
        {
            switch (type)
            {
                case WeatherType.Overcast: return new Preset(0f, 1.5f, 0.55f, 0.55f);
                case WeatherType.Rain:     return new Preset(0.6f, 2.2f, 0.4f, 0.4f);
                case WeatherType.Storm:    return new Preset(1f, 3.0f, 0.25f, 0.3f);
                default:                   return new Preset(0f, 1f, 1f, 1f);
            }
        }

        public WeatherType Target { get; private set; }
        public float RainIntensity { get; private set; }
        public float FogMultiplier { get; private set; } = 1f;
        public float LightMultiplier { get; private set; } = 1f;
        /// <summary>Viditelnost prstence kolem slunce; nikdy zcela 0 (Art Bible 3.1).</summary>
        public float RingVisibility { get; private set; } = 1f;
        /// <summary>Délka přechodu v sekundách.</summary>
        public float TransitionSeconds { get; set; } = 20f;

        public WeatherState(WeatherType initial = WeatherType.Clear)
        {
            SetImmediate(initial);
        }

        public void SetImmediate(WeatherType type)
        {
            Target = type;
            var p = GetPreset(type);
            RainIntensity = p.Rain; FogMultiplier = p.Fog; LightMultiplier = p.Light; RingVisibility = p.Ring;
        }

        public void SetTarget(WeatherType type) => Target = type;

        /// <summary>Posune aktuální hodnoty k cíli; úplný přechod trvá ~TransitionSeconds.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            var p = GetPreset(Target);
            float step = dt / Mathf.Max(0.01f, TransitionSeconds);
            RainIntensity = Mathf.MoveTowards(RainIntensity, p.Rain, step * 1f);
            FogMultiplier = Mathf.MoveTowards(FogMultiplier, p.Fog, step * 2f);
            LightMultiplier = Mathf.MoveTowards(LightMultiplier, p.Light, step * 0.75f);
            RingVisibility = Mathf.Max(0.25f, Mathf.MoveTowards(RingVisibility, p.Ring, step * 0.75f));
        }

        /// <summary>True, pokud jsou aktuální hodnoty (téměř) na cílových.</summary>
        public bool IsSettled
        {
            get
            {
                var p = GetPreset(Target);
                return Mathf.Abs(RainIntensity - p.Rain) < 1e-3f && Mathf.Abs(FogMultiplier - p.Fog) < 1e-3f
                    && Mathf.Abs(LightMultiplier - p.Light) < 1e-3f && Mathf.Abs(RingVisibility - p.Ring) < 1e-3f;
            }
        }
    }
}
