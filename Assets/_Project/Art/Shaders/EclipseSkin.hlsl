#ifndef ECLIPSE_SKIN_INCLUDED
#define ECLIPSE_SKIN_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
TEXTURE2D(_SkinDetail); SAMPLER(sampler_SkinDetail);
TEXTURE2D(_SkinDetailN); SAMPLER(sampler_SkinDetailN);

static half3 g_smoothN; // hladká normála sítě – rozptyl světla v kůži nevidí póry
static half g_skin;

void EclipseSkinSurface(float2 uv, half3 geoN, out SurfaceData o)
{
    o = (SurfaceData)0;
    half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uv);
    half skin = mask.r;
    float2 duv = uv * _DetailAlbedoMap_ST.xy;
    half4 d = SAMPLE_TEXTURE2D(_SkinDetail, sampler_SkinDetail, duv);
    half3 dn = UnpackNormalScale(SAMPLE_TEXTURE2D(_SkinDetailN, sampler_SkinDetailN, duv), _DetailNormalMapScale * skin);

    half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
    o.albedo = albedo * lerp(1.0h, d.rgb * 2.0h, skin * _DetailAlbedoMapScale);
    half3 n = SampleNormal(uv, TEXTURE2D_ARGS(_BumpMap, sampler_BumpMap), _BumpScale);
    o.normalTS = normalize(half3(n.xy + dn.xy, n.z * dn.z));
    o.smoothness = saturate(mask.a * _Smoothness * lerp(1.0h, .55h + .9h * d.a, skin));
    o.occlusion = mask.b;
    o.alpha = 1;
    g_smoothN = normalize(geoN);
    g_skin = skin;
}

// Rozdíl mezi „obaleným“ a běžným difúzním světlem: červená se rozptyluje nejdál, proto teplý přechod do stínu.
half3 EclipseScatter(Light light, half3 n)
{
    half nl = dot(g_smoothN, light.direction);
    half3 w = _SpecColor.rgb * .55h;
    half3 wrap = saturate((nl + w) / (1.0h + w));
    wrap *= wrap;
    half3 extra = max(0.0h, wrap - saturate(nl) * saturate(nl));
    return extra * light.color * light.distanceAttenuation * lerp(.12h, 1.0h, light.shadowAttenuation);
}

URP_LIGHT_ACCUM4 EclipseSkinLighting(InputData inputData, SurfaceData surfaceData, bool isSpecularSetup, bool useSpecularHighlights,
    bool useAlphaPremultiply, bool useClearCoat, bool receiveShadows, bool isSurfaceTypeTransparent, bool useEnvironmentReflections)
{
    URP_LIGHT_ACCUM4 color = UniversalFragmentPBR(inputData, surfaceData, isSpecularSetup, useSpecularHighlights,
        useAlphaPremultiply, false, receiveShadows, isSurfaceTypeTransparent, useEnvironmentReflections);
    half k = g_skin * _ClearCoatMask;
    if (k > .01h)
    {
        half4 shadowMask = CalculateShadowMask(inputData);
        AmbientOcclusionFactor ao = CreateAmbientOcclusionFactor(inputData, surfaceData, isSurfaceTypeTransparent);
        half3 sum = EclipseScatter(GetMainLight(inputData, shadowMask, ao, receiveShadows, isSurfaceTypeTransparent), inputData.normalWS);
        #if defined(_ADDITIONAL_LIGHTS)
        uint pixelLightCount = GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(pixelLightCount)
            sum += EclipseScatter(GetAdditionalLight(lightIndex, inputData, shadowMask, ao, receiveShadows, isSurfaceTypeTransparent), inputData.normalWS);
        LIGHT_LOOP_END
        #endif
        color.rgb += sum * surfaceData.albedo * k;
    }
    return color;
}
#endif
