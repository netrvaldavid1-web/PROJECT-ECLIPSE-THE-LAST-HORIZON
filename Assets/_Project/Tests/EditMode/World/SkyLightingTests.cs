
using NUnit.Framework;

namespace Eclipse.World.Tests
{
    public class SkyLightingTests
    {
        [Test]
        public void CloudCover_GrowsWithWorseWeather()
        {
            Assert.Less(SkyLighting.CloudCover(WeatherType.Clear), SkyLighting.CloudCover(WeatherType.Overcast));
            Assert.Less(SkyLighting.CloudCover(WeatherType.Overcast), SkyLighting.CloudCover(WeatherType.Rain));
            Assert.Less(SkyLighting.CloudDark(WeatherType.Rain), SkyLighting.CloudDark(WeatherType.Storm));
        }

        [Test]
        public void Wetness_SoaksFasterThanItDries()
        {
            float wet = SkyLighting.StepWetness(0f, 1f, 10f);
            float dried = 1f - SkyLighting.StepWetness(1f, 0f, 10f);
            Assert.Greater(wet, dried * 3f);
            Assert.AreEqual(1f, SkyLighting.StepWetness(.9f, 1f, 1000f), 1e-4f);
            Assert.AreEqual(0f, SkyLighting.StepWetness(.1f, 0f, 1000f), 1e-4f);
        }

        [Test]
        public void NoonSun_MatchesArtBibleTemperature()
            => Assert.That(SunMath.SunColorTemperature(12.75f), Is.InRange(5800f, 6300f));
    }
}
