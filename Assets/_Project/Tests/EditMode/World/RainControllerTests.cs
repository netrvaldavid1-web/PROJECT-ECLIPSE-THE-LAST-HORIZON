using System.Reflection;
using Eclipse.World;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.World
{
    public class RainControllerTests
    {
        [Test]
        public void RainArea_CoversGroundAroundCamera_AndIsNeverCulled()
        {
            var go = new GameObject("rain");
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            try
            {
                var rain = go.AddComponent<RainController>();
                rain.Material = mat;
                var ps = (ParticleSystem)typeof(RainController).GetMethod("BuildRainSystem", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(rain, null);
                Vector3 world = ps.transform.rotation * ps.shape.scale;
                Assert.Greater(Mathf.Abs(world.x), 20f);
                Assert.Greater(Mathf.Abs(world.z), 20f, "déšť padá jen v úzké cloně");
                Assert.Less(Mathf.Abs(world.y), 5f);
                Assert.AreEqual(ParticleSystemCullingMode.AlwaysSimulate, ps.main.cullingMode);
                Assert.AreSame(mat, ps.GetComponent<ParticleSystemRenderer>().sharedMaterial);
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(mat); }
        }
    }
}
