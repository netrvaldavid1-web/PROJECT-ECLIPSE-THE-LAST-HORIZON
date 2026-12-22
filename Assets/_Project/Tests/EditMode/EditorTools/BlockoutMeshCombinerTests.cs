using System.Linq;
using Eclipse.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Eclipse.Tests.EditorTools
{
    public class BlockoutMeshCombinerTests
    {
        GameObject _root;
        Material _matA, _matB;
        GameObject _interactive;

        [SetUp]
        public void SetUp()
        {
            // NewScene(Additive) selže při neuložené untitled scéně, CreateScene nejde v edit módu -> objekty žijí v aktivní scéně a TearDown je zničí.
            _matA = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "MatA" };
            _matB = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "MatB" };

            _root = new GameObject("Root");
            // 40 kostek: 3 buňky (x ~ 10, 80, 150 při cellSize 64), 2 materiály (střídavě)
            float[] xs = { 10f, 80f, 150f };
            for (int i = 0; i < 40; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
                c.name = "Cube" + i;
                c.transform.SetParent(_root.transform, false);
                c.transform.position = new Vector3(xs[i % 3] + (i % 5), 0.5f, 3f);
                c.GetComponent<MeshRenderer>().sharedMaterial = (i % 2 == 0) ? _matA : _matB;
            }
            // Cube i: buňka = i%3, materiál = i%2 -> všech 6 kombinací existuje (40 >= 6)

            _interactive = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _interactive.name = "Door";
            _interactive.transform.SetParent(_root.transform, false);
            _interactive.transform.position = new Vector3(10f, 0.5f, 6f);
            _interactive.GetComponent<MeshRenderer>().sharedMaterial = _matA;
            _interactive.AddComponent<BoxCollider>();
            _interactive.AddComponent<Light>();

            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "LeafDoor";
            leaf.transform.SetParent(_root.transform, false);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = _matA;
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_matA);
            Object.DestroyImmediate(_matB);
        }

        static int CountVerts(Transform t) =>
            t.GetComponentsInChildren<MeshFilter>().Where(m => m.sharedMesh != null).Sum(m => m.sharedMesh.vertexCount);

        [Test]
        public void CombinesPerCellAndMaterial_KeepsCollidersAndInteractive()
        {
            var report = BlockoutMeshCombiner.Combine(_root.transform, 64f);

            Assert.AreEqual(6, report.combinedObjects, report.ToString()); // 3 buňky × 2 materiály
            Assert.AreEqual(40, report.renderersDisabled, report.ToString());
            Assert.AreEqual(1, report.skippedInteractive, report.ToString());

            var combinedRoot = _root.transform.Find("CombinedGeometry");
            Assert.IsNotNull(combinedRoot);
            Assert.AreEqual(6, combinedRoot.childCount);
            foreach (Transform ch in combinedRoot)
            {
                StringAssert.StartsWith("Combined_", ch.name);
                Assert.IsTrue(GameObjectUtility.GetStaticEditorFlags(ch.gameObject).HasFlag(StaticEditorFlags.BatchingStatic));
            }

            // originály: renderer vypnutý, collider zůstal
            for (int i = 0; i < 40; i++)
            {
                var go = _root.transform.Find("Cube" + i).gameObject;
                Assert.IsFalse(go.GetComponent<MeshRenderer>().enabled, go.name);
                Assert.IsNotNull(go.GetComponent<BoxCollider>(), go.name);
            }

            // interaktivní a Leaf* nedotčené
            Assert.IsTrue(_interactive.GetComponent<MeshRenderer>().enabled);
            Assert.IsNotNull(_interactive.GetComponent<BoxCollider>());
            Assert.IsTrue(_root.transform.Find("LeafDoor").GetComponent<MeshRenderer>().enabled);

            // počet vertexů zachován (40 kostek × 24)
            Assert.AreEqual(40 * 24, CountVerts(combinedRoot));
        }

        [Test]
        public void RunningTwice_GivesSameResult()
        {
            var r1 = BlockoutMeshCombiner.Combine(_root.transform, 64f);
            var r2 = BlockoutMeshCombiner.Combine(_root.transform, 64f);

            Assert.AreEqual(r1.combinedObjects, r2.combinedObjects, r2.ToString());
            Assert.AreEqual(r1.renderersDisabled, r2.renderersDisabled, r2.ToString());
            Assert.AreEqual(r1.skippedInteractive, r2.skippedInteractive, r2.ToString());
            Assert.AreEqual(1, _root.transform.Cast<Transform>().Count(t => t.name == "CombinedGeometry"));
            Assert.AreEqual(40 * 24, CountVerts(_root.transform.Find("CombinedGeometry")));
        }

        [Test]
        public void SavesMeshAssets_WhenFolderGiven()
        {
            const string folder = "Assets/_Project/Tests/EditMode/EditorTools/_TmpCombined";
            try
            {
                var report = BlockoutMeshCombiner.Combine(_root.transform, 64f, folder);
                Assert.AreEqual(6, report.combinedObjects);
                Mesh[] Saved() => AssetDatabase.LoadAllAssetsAtPath(folder + "/Meshes.asset").OfType<Mesh>().ToArray();
                var first = Saved();
                Assert.AreEqual(6, first.Length);
                // opakované spuštění přepíše stejné meshe na místě
                BlockoutMeshCombiner.Combine(_root.transform, 64f, folder);
                CollectionAssert.AreEquivalent(first, Saved());
                var used = _root.transform.Find("CombinedGeometry").GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh);
                CollectionAssert.AreEquivalent(first, used, "scéna musí odkazovat na uložené meshe");
            }
            finally
            {
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [Test]
        public void StripSources_RemovesSourceRenderers_KeepsCollidersAndInteractive()
        {
            // kostka bez kolize zmizí celá, kostka s kolizí si nechá jen Transform + Collider
            Object.DestroyImmediate(_root.transform.Find("Cube0").GetComponent<BoxCollider>());
            var report = BlockoutMeshCombiner.Combine(_root.transform, 64f, null, stripSources: true);

            Assert.AreEqual(40, report.renderersDisabled, report.ToString());
            Assert.IsNull(_root.transform.Find("Cube0"), "prázdný zdroj má zmizet");
            var cube1 = _root.transform.Find("Cube1");
            Assert.IsNotNull(cube1);
            Assert.IsNull(cube1.GetComponent<MeshRenderer>());
            Assert.IsNull(cube1.GetComponent<MeshFilter>());
            Assert.IsNotNull(cube1.GetComponent<BoxCollider>());
            Assert.IsTrue(_interactive.GetComponent<MeshRenderer>().enabled);
            Assert.AreEqual(40 * 24, CountVerts(_root.transform.Find("CombinedGeometry")));
        }

        [Test]
        public void WorldUVs_FollowMetres_OnFloorAndSlope()
        {
            // vodorovná deska 4 × 4 m při dlaždici 2 m -> UV rozsah 2
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.localScale = new Vector3(4f, 0.1f, 4f);
            var mesh = Object.Instantiate(floor.GetComponent<MeshFilter>().sharedMesh);
            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i] = Vector3.Scale(verts[i], floor.transform.localScale);
            mesh.vertices = verts;
            BlockoutMeshCombiner.ApplyWorldUVs(mesh, Vector3.zero, 2f);
            float minU = float.MaxValue, maxU = float.MinValue;
            var uv = mesh.uv; var n = mesh.normals;
            for (int i = 0; i < uv.Length; i++)
                if (n[i].y > 0.97f) { minU = Mathf.Min(minU, uv[i].x); maxU = Mathf.Max(maxU, uv[i].x); }
            Assert.AreEqual(2f, maxU - minU, 1e-4f);

            // na šikmé ploše roste v směrem do kopce
            var slope = new Mesh { vertices = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 1) },
                                   normals = Enumerable.Repeat(new Vector3(0, 1, -1).normalized, 3).ToArray() };
            BlockoutMeshCombiner.ApplyWorldUVs(slope, Vector3.zero, 1f);
            Assert.Greater(slope.uv[2].y, slope.uv[0].y);
            Assert.AreEqual(slope.uv[0].y, slope.uv[1].y, 1e-4f);
            Object.DestroyImmediate(floor); Object.DestroyImmediate(mesh); Object.DestroyImmediate(slope);
        }
    }
}
