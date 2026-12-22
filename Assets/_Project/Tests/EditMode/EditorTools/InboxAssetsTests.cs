using System.Collections.Generic;
using System.Linq;
using Eclipse.EditorTools;
using NUnit.Framework;
using UnityEngine;

namespace Eclipse.Tests.EditorTools
{
    public class InboxAssetsTests
    {
        private static readonly string[] Vehicles =
        {
            "AuricE2",
            "VellmanC4",
            "Kestrel90",
            "Kestrel96",
            "Kestrel98",
            "Northline92",
            "Northline99"
        };

        private static readonly string[] Props =
        {
            "Container20ft",
            "FishCrate_600",
            "FuelCan_20L",
            "Pallet_1200",
            "PetrolGenerator"
        };

        private static IEnumerable<string> AllPrefabs => Vehicles.Concat(Props);

        private static IEnumerable<int> InvalidPaintIndices
        {
            get
            {
                yield return -1;
                yield return InboxAssets.PaintCount;
            }
        }

        [TestCaseSource(nameof(AllPrefabs))]
        public void Prefab_HasValidLodsMaterialsAndCollider(string name)
        {
            var prefab = InboxAssets.Prefab(name);
            Assert.That(prefab != null, Is.True, $"Chybí prefab {name}.");

            var lods = GetLods(prefab);
            int previousVertexCount = int.MaxValue;

            for (int i = 0; i < lods.Length; i++)
            {
                int vertexCount = 0;

                // Sečteme vrcholy všech rendererů dané úrovně detailu.
                foreach (var renderer in lods[i].renderers)
                {
                    var filter = renderer.GetComponent<MeshFilter>();
                    Assert.That(filter != null, Is.True,
                        $"{name} LOD{i}: chybí MeshFilter.");
                    Assert.That(filter.sharedMesh != null, Is.True,
                        $"{name} LOD{i}: chybí sdílený mesh.");

                    vertexCount += filter.sharedMesh.vertexCount;

                    var materials = renderer.sharedMaterials;
                    Assert.That(materials, Is.Not.Empty,
                        $"{name} LOD{i}: chybí materiály.");

                    for (int j = 0; j < materials.Length; j++)
                    {
                        var material = materials[j];
                        Assert.That(material != null, Is.True,
                            $"{name} LOD{i}: chybí materiál na pozici {j}.");
                        Assert.That(material.shader != null, Is.True,
                            $"{name} LOD{i}: materiálu {material.name} chybí shader.");
                        Assert.That(material.shader.name,
                            Is.Not.EqualTo("Hidden/InternalErrorShader"),
                            $"{name} LOD{i}: materiál {material.name} má chybový shader.");
                    }
                }

                Assert.That(vertexCount, Is.GreaterThan(0),
                    $"{name} LOD{i}: mesh nemá žádné vrcholy.");

                if (i > 0)
                {
                    Assert.That(vertexCount, Is.LessThanOrEqualTo(previousVertexCount),
                        $"{name}: LOD{i} má více vrcholů než LOD{i - 1}.");
                }

                previousVertexCount = vertexCount;
            }

            // Spodní hrana kolize musí ležet v úrovni země.
            var box = prefab.GetComponent<BoxCollider>();
            Assert.That(box != null, Is.True, $"{name}: chybí BoxCollider.");

            float bottom = box.center.y - box.size.y / 2f;
            Assert.That(bottom, Is.EqualTo(0f).Within(0.02f),
                $"{name}: spodní hrana kolize neleží v úrovni země.");
        }

        [TestCaseSource(nameof(Vehicles))]
        public void Size_VehicleHasExpectedDimensions(string name)
        {
            Vector3 size = InboxAssets.Size(name);

            // Délka vozidla je na ose Z, šířka na X a výška na Y.
            Assert.That(size.z, Is.InRange(3.5f, 5.5f),
                $"{name}: neočekávaná délka vozidla.");
            Assert.That(size.x, Is.InRange(1.8f, 2.5f),
                $"{name}: neočekávaná šířka vozidla.");
            Assert.That(size.y, Is.InRange(1.3f, 2.1f),
                $"{name}: neočekávaná výška vozidla.");
        }

        [Test]
        public void Repaint_ChangesEveryLodAndPreservesSmokedGlass()
        {
            var instance = CreateKestrel90();

            try
            {
                var lods = GetLods(instance);
                var before = SnapshotMaterials(instance);
                int glassCount = 0;

                Assert.That(InboxAssets.PaintCount, Is.GreaterThan(0));
                InboxAssets.Repaint(instance, 0);

                for (int i = 0; i < lods.Length; i++)
                {
                    bool changed = false;

                    foreach (var renderer in lods[i].renderers)
                    {
                        var original = before[renderer];
                        var current = renderer.sharedMaterials;

                        Assert.That(current.Length, Is.EqualTo(original.Length),
                            $"LOD{i}: změnil se počet materiálů.");

                        for (int j = 0; j < original.Length; j++)
                        {
                            Assert.That(original[j] != null, Is.True,
                                $"LOD{i}: chybí původní materiál na pozici {j}.");
                            Assert.That(current[j] != null, Is.True,
                                $"LOD{i}: po přebarvení chybí materiál na pozici {j}.");

                            if (original[j].name.Contains("SmokedGlass"))
                            {
                                glassCount++;
                                Assert.That(current[j], Is.SameAs(original[j]),
                                    $"LOD{i}: přebarvení změnilo sklo na pozici {j}.");
                            }
                            else if (current[j] != original[j])
                            {
                                changed = true;
                            }
                        }
                    }

                    Assert.That(changed, Is.True,
                        $"LOD{i}: přebarvení nezměnilo žádný materiál laku.");
                }

                // Ověříme, že kontrola skla skutečně proběhla.
                Assert.That(glassCount, Is.GreaterThan(0),
                    "Kestrel90 neobsahuje žádný materiál SmokedGlass.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [TestCaseSource(nameof(InvalidPaintIndices))]
        public void Repaint_InvalidIndexLeavesAllMaterialsUnchanged(int paint)
        {
            var instance = CreateKestrel90();

            try
            {
                var before = SnapshotMaterials(instance);

                InboxAssets.Repaint(instance, paint);

                foreach (var pair in before)
                {
                    var renderer = pair.Key;
                    var original = pair.Value;
                    var current = renderer.sharedMaterials;

                    Assert.That(current.Length, Is.EqualTo(original.Length),
                        $"{renderer.name}: index {paint} změnil počet materiálů.");

                    for (int i = 0; i < original.Length; i++)
                    {
                        Assert.That(current[i], Is.SameAs(original[i]),
                            $"{renderer.name}: index {paint} změnil materiál na pozici {i}.");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static GameObject CreateKestrel90()
        {
            var prefab = InboxAssets.Prefab("Kestrel90");
            Assert.That(prefab != null, Is.True, "Chybí prefab Kestrel90.");

            // Přebarvujeme pouze dočasnou instanci prefabu.
            return Object.Instantiate(prefab);
        }

        private static LOD[] GetLods(GameObject root)
        {
            var group = root.GetComponent<LODGroup>();
            Assert.That(group != null, Is.True, $"{root.name}: chybí LODGroup.");

            var lods = group.GetLODs();
            Assert.That(lods.Length, Is.EqualTo(3),
                $"{root.name}: očekávány přesně tři úrovně detailu.");

            for (int i = 0; i < lods.Length; i++)
            {
                Assert.That(lods[i].renderers, Is.Not.Null.And.Not.Empty,
                    $"{root.name} LOD{i}: chybí renderery.");

                foreach (var renderer in lods[i].renderers)
                {
                    Assert.That(renderer != null, Is.True,
                        $"{root.name} LOD{i}: neplatný odkaz na renderer.");
                }
            }

            return lods;
        }

        private static Dictionary<Renderer, Material[]> SnapshotMaterials(GameObject root)
        {
            // sharedMaterials vrací kopii pole bez vytváření instancí materiálů.
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            Assert.That(renderers, Is.Not.Empty,
                $"{root.name}: nebyl nalezen žádný renderer.");

            return renderers.ToDictionary(
                renderer => renderer,
                renderer => renderer.sharedMaterials);
        }
    }
}