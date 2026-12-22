using NUnit.Framework;
using UnityEngine;
using Eclipse.Gameplay;

namespace Eclipse.Tests
{
    public sealed class CharacterAnimatorTests
    {
        [Test]
        public void AimDirection_OmeziOtoceniHlavy()
        {
            Assert.That(Vector3.Angle(Vector3.forward, CharacterAnimator.AimDirection(Vector3.forward, new Vector3(5f, 0f, -1f), 60f)), Is.EqualTo(60f).Within(.1f));
            Assert.That(Vector3.Angle(new Vector3(1f, 0f, 2f), CharacterAnimator.AimDirection(Vector3.forward, new Vector3(1f, 0f, 2f), 60f)), Is.LessThan(.1f));
        }

        [Test]
        public void HorizontalSpeed_IgnorujeSvislyPohyb()
        {
            // 1,5 m vodorovně a velká výška za 0,5 s = 3 m/s.
            float v = CharacterAnimator.HorizontalSpeed(Vector3.zero, new Vector3(0.9f, 40f, 1.2f), 0.5f);
            Assert.AreEqual(3f, v, 1e-4f);
        }

        [Test]
        public void HorizontalSpeed_TeleportJeNula()
        {
            float v = CharacterAnimator.HorizontalSpeed(Vector3.zero, new Vector3(3.01f, 0f, 0f), 0.016f);
            Assert.AreEqual(0f, v, 0f);
        }

        [Test]
        public void HorizontalSpeed_NuloveNeboZaporneDtJeNula()
        {
            Assert.AreEqual(0f, CharacterAnimator.HorizontalSpeed(Vector3.zero, new Vector3(1f, 2f, 1f), 0f), 0f);
            Assert.AreEqual(0f, CharacterAnimator.HorizontalSpeed(Vector3.zero, new Vector3(1f, 0f, 0f), -0.2f), 0f);
        }

        [Test]
        public void SmoothSpeed_KonvergujeKCili()
        {
            float v = 0f;
            for (int i = 0; i < 200; i++)
                v = CharacterAnimator.SmoothSpeed(v, 4f, 0.05f, 0.1f);
            Assert.AreEqual(4f, v, 0.001f);
        }

        [Test]
        public void SmoothSpeed_NezavisiNaFrekvenciDoJednohoProcenta()
        {
            const float target = 6f;
            const float tau = 0.1f;

            float high = 0f;
            float dtHigh = 1f / 120f;
            for (int i = 0; i < 30; i++)
                high = CharacterAnimator.SmoothSpeed(high, target, dtHigh, tau);

            float low = 0f;
            float dtLow = 1f / 40f;
            for (int i = 0; i < 10; i++)
                low = CharacterAnimator.SmoothSpeed(low, target, dtLow, tau);

            float denom = Mathf.Max(Mathf.Abs(high), 1e-4f);
            Assert.LessOrEqual(Mathf.Abs(high - low) / denom, 0.01f);

            // Stejné okno vůči spojité exponenciále.
            double expected = target * (1.0 - System.Math.Exp(-30.0 * dtHigh / tau));
            double rel = System.Math.Abs(high - expected) / expected;
            Assert.LessOrEqual(rel, 0.01);
        }
    }
}
