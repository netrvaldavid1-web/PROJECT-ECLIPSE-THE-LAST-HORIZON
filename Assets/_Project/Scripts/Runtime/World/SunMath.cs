using UnityEngine;

namespace Eclipse.World
{
    /// <summary>
    /// Čistá matematika slunce a denního světla (bez závislosti na scéně, testovatelné).
    /// Model: pozdní říjen, východ ~06:45, západ ~18:45, maximální výška ~28° (střední šířka).
    /// Denní světlo je o ~10 % slabší a chladnější (pole Eclipse, Art Bible 3.1).
    /// Azimut: stupně od severu po směru hodin (90 = východ, 180 = jih, 270 = západ).
    /// </summary>
    public static class SunMath
    {
        public const float SunriseHour = 6.75f;
        public const float SunsetHour = 18.75f;
        public const float MaxElevationDeg = 28f;
        public const float MinElevationDeg = -28f;

        /// <summary>Násobek denní intenzity slunce (eclipse field ≈ -10 %).</summary>
        public const float EclipseDaylightScale = 0.9f;
        public const float MaxSunIntensity = 2.6f;
        public const float MaxMoonIntensity = 0.05f;

        static float Phase(float hour)
        {
            // 0 při východu, π při západu; pokračuje zápornou větví v noci.
            float h = Mathf.Repeat(hour - SunriseHour, 24f);
            return h / (SunsetHour - SunriseHour) * Mathf.PI;
        }

        /// <summary>Výška slunce nad obzorem ve stupních (záporná = pod obzorem).</summary>
        public static float SunElevationDeg(float hour)
        {
            float s = Mathf.Sin(Phase(hour));
            return s >= 0f ? s * MaxElevationDeg : s * -MinElevationDeg;
        }

        /// <summary>Azimut slunce ve stupních 0–360 (východ při východu, jih v poledne).</summary>
        public static float SunAzimuthDeg(float hour)
        {
            float h = Mathf.Repeat(hour - SunriseHour, 24f);
            return Mathf.Repeat(90f + h / (SunsetHour - SunriseHour) * 180f, 360f);
        }

        /// <summary>Jednotkový vektor ze scény ke slunci (x = východ, y = nahoru, z = sever).</summary>
        public static Vector3 DirectionToSun(float hour)
        {
            return DirectionFromAngles(SunElevationDeg(hour), SunAzimuthDeg(hour));
        }

        public static Vector3 DirectionFromAngles(float elevationDeg, float azimuthDeg)
        {
            float el = elevationDeg * Mathf.Deg2Rad;
            float az = azimuthDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(el);
            return new Vector3(c * Mathf.Sin(az), Mathf.Sin(el), c * Mathf.Cos(az));
        }

        /// <summary>Směr měsíce (protilehlý slunci).</summary>
        public static Vector3 DirectionToMoon(float hour) => -DirectionToSun(hour);

        /// <summary>0 = noc, 1 = den; hladký přechod kolem obzoru (včetně soumraku).</summary>
        public static float DayFactor(float hour)
        {
            return Smooth(-6f, 8f, SunElevationDeg(hour));
        }

        /// <summary>Intenzita slunečního světla (0 pod obzorem).</summary>
        public static float SunIntensity(float hour)
        {
            float el = SunElevationDeg(hour);
            float rise = Smooth(-3f, 12f, el);
            return rise * MaxSunIntensity * EclipseDaylightScale;
        }

        /// <summary>Intenzita měsíčního (studeného) doplňkového světla; jen když slunce zapadlo.</summary>
        public static float MoonIntensity(float hour)
        {
            float el = SunElevationDeg(hour);
            return MaxMoonIntensity * Smooth(-3f, -9f, el);
        }

        /// <summary>Barevná teplota slunce v Kelvinech: nízké slunce teplé, poledne ~6100 K (Art Bible 2.1: 5 800–6 300 K).</summary>
        public static float SunColorTemperature(float hour)
        {
            float t = Smooth(0f, 25f, SunElevationDeg(hour));
            return Mathf.Lerp(3400f, 6100f, t);
        }

        public const float MoonColorTemperature = 10500f;

        /// <summary>
        /// Je v dané hodině hlavní světlo měsíc? (Přepnutí probíhá, když jsou obě intenzity téměř nulové.)
        /// </summary>
        public static bool UseMoon(float hour) => SunElevationDeg(hour) < -3f;

        /// <summary>Směr šíření světla (od zdroje do scény) pro hlavní direkční světlo.</summary>
        public static Vector3 LightDirection(float hour)
        {
            return UseMoon(hour) ? -DirectionToMoon(hour) : -DirectionToSun(hour);
        }

        /// <summary>Intenzita hlavního direkčního světla (slunce nebo měsíc).</summary>
        public static float MainLightIntensity(float hour)
        {
            return UseMoon(hour) ? MoonIntensity(hour) : SunIntensity(hour);
        }

        /// <summary>Barva hlavního světla.</summary>
        public static Color MainLightColor(float hour)
        {
            return KelvinToColor(UseMoon(hour) ? MoonColorTemperature : SunColorTemperature(hour));
        }

        /// <summary>Aproximace barvy černého tělesa (Tanner Helland), lineárně v gamma prostoru sRGB.</summary>
        public static Color KelvinToColor(float kelvin)
        {
            float t = Mathf.Clamp(kelvin, 1000f, 15000f) / 100f;
            float r, g, b;
            if (t <= 66f) r = 255f;
            else r = 329.698727446f * Mathf.Pow(t - 60f, -0.1332047592f);
            if (t <= 66f) g = 99.4708025861f * Mathf.Log(t) - 161.1195681661f;
            else g = 288.1221695283f * Mathf.Pow(t - 60f, -0.0755148492f);
            if (t >= 66f) b = 255f;
            else if (t <= 19f) b = 0f;
            else b = 138.5177312231f * Mathf.Log(t - 10f) - 305.0447927307f;
            return new Color(Mathf.Clamp01(r / 255f), Mathf.Clamp01(g / 255f), Mathf.Clamp01(b / 255f), 1f);
        }

        /// <summary>Hladký přechod 0..1 mezi a a b (funguje i pro a &gt; b).</summary>
        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
