#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Ssr = UnityEngine.Rendering.Universal.ScreenSpaceReflectionVolumeSettings;

namespace Eclipse.EditorTools
{
    /// <summary>
    /// Nastavení obrazu pro PC: odrazy v obraze (SSR), SSAO, stíny a neutrální post-processing (Art Bible 1.1 a 3.5).
    /// Opakované spuštění nic nezdvojí.
    /// </summary>
    public static class RenderQualitySetup
    {
        public const string ProfilePath = "Assets/_Project/Settings/Volume_World.asset";
        const string RendererPath = "Assets/Settings/PC_Renderer.asset", PipelinePath = "Assets/Settings/PC_RPAsset.asset";

        [MenuItem("Eclipse/Rendering/Apply PC Quality")]
        public static string Apply()
        {
            SetupRenderer();
            SetupPipeline();
            WorldProfile();
            AssetDatabase.SaveAssets();
            return "PC kvalita nastavena";
        }

        static void SetupRenderer()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!data.TryGetRendererFeature<ScreenSpaceReflectionRendererFeature>(out _))
            {
                var ssr = ScriptableObject.CreateInstance<ScreenSpaceReflectionRendererFeature>();
                ssr.name = "ScreenSpaceReflection";
                AssetDatabase.AddObjectToAsset(ssr, data);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssr, out _, out long id);
                var so = new SerializedObject(data);
                Append(so.FindProperty("m_RendererFeatures")).objectReferenceValue = ssr;
                Append(so.FindProperty("m_RendererFeatureMap")).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
            }
            foreach (var f in data.rendererFeatures)
            {
                if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(f);
                so.FindProperty("m_Settings.Intensity").floatValue = 1.1f;
                so.FindProperty("m_Settings.Radius").floatValue = .55f;
                so.FindProperty("m_Settings.DirectLightingStrength").floatValue = .15f;
                so.FindProperty("m_Settings.Falloff").floatValue = 120f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static SerializedProperty Append(SerializedProperty list)
        {
            list.arraySize++;
            return list.GetArrayElementAtIndex(list.arraySize - 1);
        }

        static void SetupPipeline()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath));
            so.FindProperty("m_ShadowDistance").floatValue = 130f;
            so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096;
            so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(.07f, .2f, .48f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Globální profil světa; hodnoty se při každém volání přepíšou na ty v kódu.</summary>
        public static VolumeProfile WorldProfile()
        {
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (p == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ProfilePath));
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, ProfilePath);
            }
            Get<Tonemapping>(p).mode.Override(TonemappingMode.Neutral);
            var color = Get<ColorAdjustments>(p);
            color.postExposure.Override(.6f);
            color.contrast.Override(14f);
            var bloom = Get<Bloom>(p);
            bloom.threshold.Override(1.1f);
            bloom.intensity.Override(.12f);
            bloom.scatter.Override(.6f);
            bloom.highQualityFiltering.Override(true);
            var ssr = Get<Ssr>(p);
            ssr.mode.Override(Ssr.ReflectionMode.OpaquesOnly);
            ssr.resolution.Override(Ssr.Resolution.Half);
            ssr.marchingMethod.Override(Ssr.MarchingMethod.Hierarchical);
            ssr.maxRayLength.Override(60f);
            ssr.minimumSmoothness.Override(.55f);
            ssr.smoothnessFadeStart.Override(.8f);
            ssr.temporalFiltering.Override(true);
            EditorUtility.SetDirty(p);
            return p;
        }

        static T Get<T>(VolumeProfile p) where T : VolumeComponent
        {
            if (p.TryGet(out T c)) return c;
            c = p.Add<T>();
            c.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(c, p);
            return c;
        }
    }
}
#endif
