// Sloučené meshe jedné scény v jediném binárním souboru. Jako textové assety měly přes 1 GB a tisíce souborů.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    /// <summary>Obal pro meshe uložené jako podřízené assety (binárně i při textové serializaci projektu).</summary>
    [PreferBinarySerialization]
    public sealed class CombinedMeshSet : ScriptableObject
    {
        /// <summary>Uloží meshe do souboru. Mesh stejného jména přepíše na místě (odkazy ze scén zůstanou platné),
        /// chybějící odstraní. Vrací uložené instance ve stejném pořadí.</summary>
        internal static List<Mesh> Save(string path, List<Mesh> meshes)
        {
            var set = AssetDatabase.LoadAssetAtPath<CombinedMeshSet>(path);
            if (set == null)
            {
                set = CreateInstance<CombinedMeshSet>();
                AssetDatabase.CreateAsset(set, path);
            }
            var old = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
            var result = new List<Mesh>(meshes.Count);
            foreach (var mesh in meshes)
            {
                // Low: poloha i UV zůstanou přesné na zlomky milimetru, soubor je přitom několikrát menší
                MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Low);
                if (old.TryGetValue(mesh.name, out var kept))
                {
                    old.Remove(mesh.name);
                    EditorUtility.CopySerialized(mesh, kept);
                    DestroyImmediate(mesh);
                    result.Add(kept);
                }
                else
                {
                    AssetDatabase.AddObjectToAsset(mesh, set);
                    result.Add(mesh);
                }
            }
            foreach (var stale in old.Values) DestroyImmediate(stale, true);
            EditorUtility.SetDirty(set);
            return result;
        }
    }
}
#endif
