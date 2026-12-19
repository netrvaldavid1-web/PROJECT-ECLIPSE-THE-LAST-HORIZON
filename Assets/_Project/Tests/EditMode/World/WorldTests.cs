using Eclipse.Core;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.World.Tests
{
    public class SunMathTests
    {
        [Test]
        public void Noon_IsAboveHorizonAndMaximal()
        {
            float noon = SunMath.SunElevationDeg(12.75f);
            Assert.Greater(noon, 20f);
            for (float h = 0f; h < 24f; h += 0.25f)
                Assert.LessOrEqual(SunMath.SunElevationDeg(h), noon + 1e-3f);
            Assert.AreEqual(180f, SunMath.SunAzimuthDeg(12.75f), 0.5f);
        }

        [Test]
        public void Midnight_IsBelowHorizon()
        {
            Assert.Less(SunMath.SunElevationDeg(0f), -10f);
            Assert.Less(SunMath.SunElevationDeg(24f - 0.01f), 0f);
        }

        [Test]
        public void SunriseAndSunset_CrossHorizonNearExpectedHours()
        {
            Assert.AreEqual(0f, SunMath.SunElevationDeg(6.75f), 0.01f);
            Assert.AreEqual(0f, SunMath.SunElevationDeg(18.75f), 0.01f);
            Assert.Less(SunMath.SunElevationDeg(6.0f), 0f);
            Assert.Greater(SunMath.SunElevationDeg(7.5f), 0f);
            Assert.Greater(SunMath.SunElevationDeg(18.0f), 0f);
            Assert.Less(SunMath.SunElevationDeg(19.5f), 0f);
            Assert.AreEqual(90f, SunMath.SunAzimuthDeg(6.75f), 0.5f);
            Assert.AreEqual(270f, SunMath.SunAzimuthDeg(18.75f), 0.5f);
        }

        [Test]
        public void DirectionIsUnitAndLightPointsDownAtNoon()
        {
            Vector3 toSun = SunMath.DirectionToSun(12.75f);
            Assert.AreEqual(1f, toSun.magnitude, 1e-4f);
            Assert.Greater(toSun.y, 0.4f);
            Assert.Less(SunMath.LightDirection(12.75f).y, 0f);
        }

        [Test]
        public void Intensity_NightIsDimColdFill_DayIsWeakerThanBase()
        {
            Assert.AreEqual(0f, SunMath.SunIntensity(0f), 1e-4f);
            float moon = SunMath.MainLightIntensity(0f);
            Assert.Greater(moon, 0f);
            Assert.Less(moon, 0.1f);
            float noon = SunMath.MainLightIntensity(12.75f);
            Assert.Greater(noon, 0.8f);
            Assert.Less(noon, SunMath.MaxSunIntensity);
            // Moonlight is colder than daylight.
            Assert.Greater(SunMath.MainLightColor(0f).b, SunMath.MainLightColor(0f).r);
            Assert.Greater(SunMath.SunColorTemperature(12.75f), SunMath.SunColorTemperature(7f));
        }

        [Test]
        public void DayFactor_IsZeroAtNightAndOneAtNoon()
        {
            Assert.AreEqual(0f, SunMath.DayFactor(0f), 1e-4f);
            Assert.AreEqual(1f, SunMath.DayFactor(12.75f), 1e-4f);
            Assert.That(SunMath.DayFactor(6.75f), Is.InRange(0.05f, 0.95f));
        }
    }

    public class WeatherStateTests
    {
        [Test]
        public void Clear_HasNoRainAndFullLight()
        {
            var w = new WeatherState();
            Assert.AreEqual(0f, w.RainIntensity);
            Assert.AreEqual(1f, w.LightMultiplier);
            Assert.AreEqual(1f, w.FogMultiplier);
        }

        [Test]
        public void TransitionToStorm_IsSmoothAndSettles()
        {
            var w = new WeatherState { TransitionSeconds = 10f };
            w.SetTarget(WeatherType.Storm);
            w.Tick(1f);
            Assert.Greater(w.RainIntensity, 0f);
            Assert.Less(w.RainIntensity, 1f);
            Assert.Less(w.LightMultiplier, 1f);
            Assert.IsFalse(w.IsSettled);
            for (int i = 0; i < 200; i++) w.Tick(0.1f);
            Assert.IsTrue(w.IsSettled);
            Assert.AreEqual(1f, w.RainIntensity, 1e-3f);
            Assert.Greater(w.FogMultiplier, 2f);
            Assert.Less(w.LightMultiplier, 0.5f);
        }

        [Test]
        public void RingVisibility_NeverVanishes()
        {
            var w = new WeatherState(WeatherType.Storm);
            Assert.Greater(w.RingVisibility, 0.2f);
        }

        [Test]
        public void SetImmediate_AppliesPreset()
        {
            var w = new WeatherState();
            w.SetImmediate(WeatherType.Rain);
            Assert.AreEqual(0.6f, w.RainIntensity, 1e-4f);
            Assert.IsTrue(w.IsSettled);
        }
    }

    public class ClockDrivenSunTests
    {
        [Test]
        public void ElevationRisesMorningAndFallsAfternoon()
        {
            var clock = new GameClock(48f, 7.0);
            float prev = SunMath.SunElevationDeg(clock.HourOfDay);
            // 48 min day => 1 game hour = 2 real minutes; step through to ~12:45
            for (int i = 0; i < 11; i++) clock.Advance(30f);
            float mid = SunMath.SunElevationDeg(clock.HourOfDay);
            Assert.Greater(mid, prev);
            clock.SetTime(0, 12.75f);
            float noon = SunMath.SunElevationDeg(clock.HourOfDay);
            clock.SetTime(0, 17f);
            Assert.Less(SunMath.SunElevationDeg(clock.HourOfDay), noon);
        }

        [Test]
        public void FullDayWraps_AndNightMatchesClockIsNightRoughly()
        {
            var clock = new GameClock(24f, 0.0);
            int disagreements = 0, steps = 0;
            for (float s = 0; s < 24f * 60f; s += 10f)
            {
                clock.Advance(10f);
                bool sunDown = SunMath.SunElevationDeg(clock.HourOfDay) < 0f;
                if (sunDown != clock.IsNight) disagreements++;
                steps++;
            }
            // GameClock.IsNight uses 6.5..19; allow ≤ 1 hour mismatch window in total.
            Assert.LessOrEqual(disagreements, steps / 24 * 2);
        }
    }
}
