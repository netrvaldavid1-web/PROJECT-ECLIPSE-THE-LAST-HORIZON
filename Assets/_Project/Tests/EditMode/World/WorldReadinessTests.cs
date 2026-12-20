using Eclipse.Core;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditMode.World
{
    public sealed class WorldReadinessTests
    {
        System.Func<Vector3, bool> _saved;

        [SetUp] public void SetUp() { _saved = WorldReadiness.Provider; WorldReadiness.Provider = null; }
        [TearDown] public void TearDown() => WorldReadiness.Provider = _saved;

        [Test]
        public void WithoutStreaming_WorldIsAlwaysReady()
        {
            Assert.IsTrue(WorldReadiness.IsReadyAt(new Vector3(0f, 0f, 600f)));
        }

        [Test]
        public void Provider_DecidesPerPosition()
        {
            WorldReadiness.Provider = p => p.z < 512f; // jen buňky na jih od z 512 jsou načtené
            Assert.IsTrue(WorldReadiness.IsReadyAt(new Vector3(5f, 0f, 400f)));
            Assert.IsFalse(WorldReadiness.IsReadyAt(new Vector3(5f, 0f, 600f)));
        }
    }
}
