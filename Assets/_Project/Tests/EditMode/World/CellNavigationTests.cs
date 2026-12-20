using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Eclipse.Tests.EditMode.World
{
    /// <summary>Navigace mezi buňkami světa: každá buňka má vlastní NavMesh, propojují je NavMeshLinky na hranicích.</summary>
    public sealed class CellNavigationTests
    {
        const string Dir = "Assets/_Project/Scenes/World/Cells/";
        Scene _a, _b;

        [SetUp]
        public void SetUp()
        {
            _a = EditorSceneManager.OpenScene(Dir + "Cell_-1_1.unity", OpenSceneMode.Additive);
            _b = EditorSceneManager.OpenScene(Dir + "Cell_0_1.unity", OpenSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            if (_b.IsValid()) EditorSceneManager.CloseScene(_b, true);
            if (_a.IsValid()) EditorSceneManager.CloseScene(_a, true);
        }

        static NavMeshPathStatus PathAcrossX0()
        {
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(-30f, 0f, 300f), out var a, 12f, NavMesh.AllAreas), "chybí NavMesh v Cell_-1_1");
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(40f, 0f, 300f), out var b, 12f, NavMesh.AllAreas), "chybí NavMesh v Cell_0_1");
            var path = new NavMeshPath();
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            return path.status;
        }

        [Test]
        public void AgentCanWalkAcrossCellBorder()
        {
            Assert.AreEqual(NavMeshPathStatus.PathComplete, PathAcrossX0());
        }

        [Test]
        public void CrossingNeedsTheBorderLinks()
        {
            var links = Object.FindObjectsByType<Unity.AI.Navigation.NavMeshLink>();
            Assert.Greater(links.Length, 0);
            foreach (var l in links) l.enabled = false;
            try { Assert.AreNotEqual(NavMeshPathStatus.PathComplete, PathAcrossX0()); }
            finally { foreach (var l in links) l.enabled = true; }
        }
    }
}
