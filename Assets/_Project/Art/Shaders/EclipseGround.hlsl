// Povrch ulic a střech: maska (R kov, G AO, B výška, A hladkost), velkoplošná variace, rozbití dlaždic, mokro a louže.
// Zapojuje se do průchodů URP Lit, takže SSR, mlha, expozice i Forward+ zůstávají v režii Unity.
// Konstanty materiálu sdílejí rozložení s Lit (kvůli SRP Batcheru), proto dva parametry používají jeho jména:
//   _DetailAlbedoMapScale = rozbití opakování dlaždic (0/1), _DetailNormalMapScale = množství louží (0..1).
#ifndef ECLIPSE_GROUND_INCLUDED
#define ECLIPSE_GROUND_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

float _EclipseWetness; // 0 sucho .. 1 promočeno (SkyLighting)
float _EclipseRain;    // 0..1 okamžitý déšť

struct EclipseSurf { half3 albedo; half metallic, ao, smoothness; half3 normalTS; };

float EHash(float2 p)
{
    float3 q = frac(p.xyx * .1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float ENoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(EHash(i), EHash(i + float2(1, 0)), f.x), lerp(EHash(i + float2(0, 1)), EHash(i + 1.0), f.x), f.y);
}

half2 Ripples(float2 p)
{
    float2 g = 0;
    for (int k = 0; k < 2; k++)
    {
        p = p * 1.37 + 17.3;
        float2 id = floor(p);
        float t = _Time.y * 1.3 + EHash(id + k * 7.0) * 9.0;
        float2 o = frac(p) - .5 - (float2(EHash(id + floor(t)), EHash(id + floor(t) + 5.3)) - .5) * .5;
        t = frac(t);
        float d = max(length(o), 1e-3), x = (d - t * .45) * 14.0;
        g += o / d * sin(x * 3.0) * exp(-x * x) * (1.0 - t);
    }
    return half2(g);
}

EclipseSurf EclipseGround(float2 uv, float3 posWS, half3 geoN)
{
    EclipseSurf s;
    bool vertical = abs(geoN.y) < .5;
    float2 wp = vertical ? float2(posWS.x + posWS.z, posWS.y) : posWS.xz; // rovina plochy v metrech
    half3 bc = SampleBaseMap(uv).rgb;
    half4 mask = SampleMetallicGlossMap(uv);
    half3 n = UnpackNormalScale(SampleBumpMap(uv), _BumpScale);
    if (_DetailAlbedoMapScale > .5)
    {
        float2 uv2 = float2(-uv.y, uv.x) * .73 + .37;
        half4 mask2 = SampleMetallicGlossMap(uv2);
        half w = smoothstep(.38, .62, ENoise(wp * .31) + (mask2.b - mask.b) * .3);
        half3 n2 = UnpackNormalScale(SampleBumpMap(uv2), _BumpScale);
        bc = lerp(bc, SampleBaseMap(uv2).rgb, w);
        n = normalize(lerp(n, half3(n2.y, -n2.x, n2.z), w));
        mask = lerp(mask, mask2, w);
    }
    half macro = ENoise(wp / 7.0) * .5 + ENoise(wp / 31.0 + 9.1) * .5 - .5;
    s.albedo = bc * _BaseColor.rgb * (1.0 + macro * .36);
    if (vertical)
    {
        // zatékání shora dolů a odstřik špíny u země
        half streak = smoothstep(.55, .95, ENoise(float2(wp.x * 2.3, wp.y * .16)) * .7 + ENoise(float2(wp.x * 9.0, wp.y * .3)) * .3);
        half splash = saturate(1.0 - posWS.y / (.5 + ENoise(float2(wp.x * 1.7, 3.1)) * .9)) * step(0.0, posWS.y);
        s.albedo *= 1.0 - streak * .22 - splash * .32;
    }
    s.metallic = mask.r;
    s.ao = mask.g;
    s.smoothness = saturate(mask.a * _Smoothness + macro * .08);
    s.normalTS = n;

    float wet = saturate(_EclipseWetness) * smoothstep(.45, .8, geoN.y);
    if (wet > .001)
    {
        half porosity = 1.0 - s.smoothness;
        s.albedo *= lerp(1.0, lerp(.8, .5, porosity), wet);
        s.smoothness = lerp(s.smoothness, max(s.smoothness, .68), wet);
        float field = ENoise(posWS.xz / 4.3) * .65 + ENoise(posWS.xz / 1.3 + 3.7) * .35;
        half puddle = smoothstep(0.0, .1, wet * _DetailNormalMapScale - field * .8 - mask.b * .16);
        s.albedo *= lerp(1.0, .75, puddle);
        s.smoothness = lerp(s.smoothness, .96, puddle);
        s.ao = lerp(s.ao, 1.0, puddle);
        half3 water = half3(0, 0, 1);
        if (_EclipseRain > .01) water = normalize(half3(Ripples(posWS.xz * 3.2) * .22 * _EclipseRain, 1));
        s.normalTS = normalize(lerp(s.normalTS, water, puddle));
    }
    return s;
}

void EclipseSurfaceData(float2 uv, float3 posWS, half3 geoN, out SurfaceData o)
{
    EclipseSurf s = EclipseGround(uv, posWS, geoN);
    o = (SurfaceData)0;
    o.albedo = s.albedo; o.metallic = s.metallic; o.smoothness = s.smoothness;
    o.normalTS = s.normalTS; o.occlusion = s.ao; o.alpha = 1;
}

#endif
