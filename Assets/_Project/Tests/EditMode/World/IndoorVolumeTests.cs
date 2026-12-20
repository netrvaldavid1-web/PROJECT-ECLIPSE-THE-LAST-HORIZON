using Eclipse.World;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.World
{
    public class IndoorVolumeTests
    {
        GameObject _go;

        [SetUp] public void SetUp()
        {
            _go = new GameObject("Indoor");
            _go.transform.position = new Vector3(10f, -40f, 5f);
            var v = _go.AddComponent<IndoorVolume>();
            v.Size = new Vector3(16f, 4f, 10f);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(_go);

        [Test] public void PointInsideVolume_IsIndoors() => Assert.IsTrue(IndoorVolume.IsIndoors(new Vector3(17f, -39f, 9f)));
        [Test] public void PointOutsideVolume_IsNotIndoors() => Assert.IsFalse(IndoorVolume.IsIndoors(new Vector3(10f, 0f, 5f)));

        [Test] public void DisabledVolume_DoesNotCount()
        {
            _go.GetComponent<IndoorVolume>().enabled = false;
            Assert.IsFalse(IndoorVolume.IsIndoors(new Vector3(10f, -40f, 5f)));
        }

        [Test] public void RotatedVolume_UsesLocalAxes()
        {
            _go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            // po otočení je dlouhá osa (16 m) podél světové Z
            Assert.IsTrue(IndoorVolume.IsIndoors(new Vector3(10f, -40f, 12f)));
            Assert.IsFalse(IndoorVolume.IsIndoors(new Vector3(17f, -40f, 5f)));
        }
    }
}
