using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Eclipse.World.Streaming;

namespace Eclipse.Tests.World
{
    public class WorldGridTests
    {
        [Test]
        public void FromWorldMapsPositiveCoordinates()
        {
            Assert.AreEqual(new CellCoord(2, 3), WorldGrid.FromWorld(new Vector3(512f, 0f, 768f)));
        }

        [Test]
        public void FromWorldMapsNegativeCoordinatesUsingFloor()
        {
            Assert.AreEqual(new CellCoord(-1, -1), WorldGrid.FromWorld(new Vector3(-0.1f, 0f, -0.1f)));
        }

        [Test]
        public void FromWorldMapsExactBoundaryToNextCell()
        {
            Assert.AreEqual(1, WorldGrid.FromWorld(new Vector3(256f, 0f, 0f)).X);
        }

        [Test]
        public void FromWorldMapsJustBelowBoundaryToPreviousCell()
        {
            Assert.AreEqual(0, WorldGrid.FromWorld(new Vector3(255.9f, 0f, 0f)).X);
        }

        [Test]
        public void FromWorldMapsSmallNegativeCoordinateToNegativeOne()
        {
            Assert.AreEqual(-1, WorldGrid.FromWorld(new Vector3(-0.01f, 0f, 0f)).X);
        }

        [Test]
        public void SceneNameAndTryParseRoundTripPositiveCoordinates()
        {
            var cell = new CellCoord(12, 34);

            Assert.AreEqual("Cell_12_34", cell.SceneName);
            Assert.AreEqual(cell.SceneName, cell.ToString());
            Assert.IsTrue(CellCoord.TryParse(cell.SceneName, out CellCoord parsed));
            Assert.AreEqual(cell, parsed);
        }

        [Test]
        public void SceneNameAndTryParseRoundTripNegativeCoordinates()
        {
            var cell = new CellCoord(-1, 2);

            Assert.AreEqual("Cell_-1_2", cell.SceneName);
            Assert.IsTrue(CellCoord.TryParse(cell.SceneName, out CellCoord parsed));
            Assert.AreEqual(cell, parsed);
        }

        [TestCase("Cell_1")]
        [TestCase("Foo_1_2")]
        [TestCase("Cell_a_2")]
        [TestCase("Cell_1_2_extra")]
        public void TryParseRejectsInvalidSceneNames(string sceneName)
        {
            Assert.IsFalse(CellCoord.TryParse(sceneName, out _));
        }

        [Test]
        public void DistanceUsesChebyshevMetric()
        {
            Assert.AreEqual(4, WorldGrid.Distance(new CellCoord(1, 2), new CellCoord(5, 4)));
        }

        [Test]
        public void CellsInRadiusZeroContainsOnlyCenter()
        {
            var cells = new HashSet<CellCoord>();

            WorldGrid.CellsInRadius(new CellCoord(3, -2), 0, cells);

            Assert.AreEqual(1, cells.Count);
            CollectionAssert.Contains(cells, new CellCoord(3, -2));
        }

        [Test]
        public void CellsInRadiusOneContainsNineCells()
        {
            var cells = new HashSet<CellCoord>();

            WorldGrid.CellsInRadius(new CellCoord(0, 0), 1, cells);

            Assert.AreEqual(9, cells.Count);
        }

        [Test]
        public void CellsInRadiusTwoContainsTwentyFiveCells()
        {
            var cells = new HashSet<CellCoord>();

            WorldGrid.CellsInRadius(new CellCoord(0, 0), 2, cells);

            Assert.AreEqual(25, cells.Count);
        }

        [Test]
        public void CellsInRadiusRejectsNegativeRadius()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => WorldGrid.CellsInRadius(new CellCoord(0, 0), -1, new List<CellCoord>()));
        }

        [Test]
        public void PlanStreamingLoadsNineCellsNearestFirst()
        {
            var targets = new[] { Vector3.zero };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(targets, 1, 1, new HashSet<CellCoord>(), toLoad, toUnload);

            Assert.AreEqual(9, toLoad.Count);
            Assert.AreEqual(new CellCoord(0, 0), toLoad[0]);
        }

        [Test]
        public void PlanStreamingExcludesAlreadyLoadedCells()
        {
            var loaded = new HashSet<CellCoord> { new CellCoord(0, 0), new CellCoord(1, 0) };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(new[] { Vector3.zero }, 1, 1, loaded, toLoad, toUnload);

            Assert.AreEqual(7, toLoad.Count);
            CollectionAssert.DoesNotContain(toLoad, new CellCoord(0, 0));
            CollectionAssert.DoesNotContain(toLoad, new CellCoord(1, 0));
        }

        [Test]
        public void PlanStreamingKeepsCellAtUnloadRadius()
        {
            var loaded = new HashSet<CellCoord> { new CellCoord(2, 0) };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(new[] { Vector3.zero }, 1, 2, loaded, toLoad, toUnload);

            CollectionAssert.DoesNotContain(toUnload, new CellCoord(2, 0));
        }

        [Test]
        public void PlanStreamingUnloadsCellBeyondUnloadRadius()
        {
            var loaded = new HashSet<CellCoord> { new CellCoord(3, 0) };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(new[] { Vector3.zero }, 1, 2, loaded, toLoad, toUnload);

            CollectionAssert.Contains(toUnload, new CellCoord(3, 0));
        }

        [Test]
        public void PlanStreamingUsesUnionOfDistantTargetRadii()
        {
            var targets = new[]
            {
                Vector3.zero,
                new Vector3(10 * WorldGrid.CellSize, 0f, 0f)
            };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(targets, 1, 1, new HashSet<CellCoord>(), toLoad, toUnload);

            Assert.AreEqual(18, toLoad.Count);
            CollectionAssert.Contains(toLoad, new CellCoord(0, 0));
            CollectionAssert.Contains(toLoad, new CellCoord(10, 0));
        }

        [Test]
        public void PlanStreamingWithNoTargetsUnloadsAllLoadedCellsInOrder()
        {
            var loaded = new HashSet<CellCoord>
            {
                new CellCoord(2, 0),
                new CellCoord(-1, 3),
                new CellCoord(0, -2)
            };
            var toLoad = new List<CellCoord>();
            var toUnload = new List<CellCoord>();

            WorldGrid.PlanStreaming(new Vector3[0], 1, 2, loaded, toLoad, toUnload);

            Assert.AreEqual(0, toLoad.Count);
            CollectionAssert.AreEqual(
                new[] { new CellCoord(-1, 3), new CellCoord(0, -2), new CellCoord(2, 0) },
                toUnload);
        }

        [Test]
        public void PlanStreamingRejectsUnloadRadiusSmallerThanLoadRadius()
        {
            Assert.Throws<System.ArgumentException>(() =>
                WorldGrid.PlanStreaming(
                    new[] { Vector3.zero }, 2, 1, new HashSet<CellCoord>(),
                    new List<CellCoord>(), new List<CellCoord>()));
        }

        [Test]
        public void PlanStreamingClearsOutputsBetweenCalls()
        {
            var toLoad = new List<CellCoord> { new CellCoord(99, 99) };
            var toUnload = new List<CellCoord> { new CellCoord(88, 88) };

            WorldGrid.PlanStreaming(
                new[] { Vector3.zero }, 0, 0, new HashSet<CellCoord>(), toLoad, toUnload);

            Assert.AreEqual(1, toLoad.Count);
            Assert.AreEqual(new CellCoord(0, 0), toLoad[0]);
            Assert.AreEqual(0, toUnload.Count);
        }
    }
}
