using Eclipse.Core;
using Eclipse.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests
{
    public sealed class HairPhysicsTests
    {
        const float L = 0.2f;

        static Vector3 Settle(Vector3 rest, Vector3 away, Vector3 wind, Vector3 anchorVel = default)
        {
            Vector3 anchor = Vector3.zero, tip = rest * L, vel = anchorVel;
            var s = HairPhysics.Settings.Default;
            for (int i = 0; i < 400; i++)
            {
                anchor += anchorVel / 90f;
                HairPhysics.Step(ref tip, ref vel, anchor, anchorVel, rest, away, L, wind, 1f / 90f, s);
                Assert.AreEqual(L, (tip - anchor).magnitude, 1e-3f, "pramen se nesmí natahovat");
            }
            return (tip - anchor) / L;
        }

        [Test] public void Calm_HangsDown() => Assert.Greater(Vector3.Dot(Settle(Vector3.down, Vector3.forward, Vector3.zero), Vector3.down), 0.999f);

        [Test]
        public void Wind_PushesDownwind_AndStrongerWindMore()
        {
            float weak = Settle(Vector3.down, Vector3.right, Vector3.right * 3f).x, strong = Settle(Vector3.down, Vector3.right, Vector3.right * 11f).x;
            Assert.Greater(weak, 0.1f); Assert.Greater(strong, weak + 0.2f); Assert.Less(strong, 0.9f);
        }

        [Test]
        public void Running_SweepsHairBack() => Assert.Less(Settle(Vector3.down, Vector3.back, Vector3.zero, Vector3.forward * 5.6f).z, -0.2f);

        [Test]
        public void HeadTilt_HairFallsTowardsGround()
        {
            Vector3 rest = Quaternion.Euler(60f, 0f, 0f) * Vector3.down;
            var d = Settle(rest, Vector3.right, Vector3.zero);
            Assert.Less(Vector3.Angle(d, Vector3.down), Vector3.Angle(rest, Vector3.down) - 15f);
        }

        [Test]
        public void Wind_DoesNotPushHairThroughHead()
            => Assert.Greater(Settle(Vector3.down, Vector3.right, Vector3.left * 14f).x, -0.1f);

        [Test]
        public void WindField_ScalesWithSpeed_AndBlowsDownwind()
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 200; i++) sum += Wind.At(new Vector3(3f, 0f, 8f), i * 0.37f, 5f);
            sum /= 200f;
            Assert.Greater(Vector3.Dot(sum, Wind.Direction), 2f); Assert.Less(sum.magnitude, 8f);
            Assert.AreEqual(0f, Wind.At(Vector3.one, 4f, 0f).magnitude, 1e-5f);
        }

        [Test]
        public void Blink_ClosesAndOpens()
        {
            Assert.AreEqual(0f, CharacterFace.BlinkCurve(0f)); Assert.AreEqual(1f, CharacterFace.BlinkCurve(0.08f)); Assert.AreEqual(0f, CharacterFace.BlinkCurve(0.3f));
        }
    }
}
