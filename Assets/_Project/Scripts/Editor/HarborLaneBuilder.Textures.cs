// Přiřazení normálové mapy materiálu; textury samy generují skripty v tools/textures.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Eclipse.EditorTools
{
    public static partial class HarborLaneBuilder
    {
        static void ApplyNormalMap(Material m, Texture2D normalMap, float strength = 1f)
        {
            if (m == null || normalMap == null) return;

            m.SetTexture("_BumpMap", normalMap);
            m.SetFloat("_BumpScale", strength);
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
        }
    }
}
#endif