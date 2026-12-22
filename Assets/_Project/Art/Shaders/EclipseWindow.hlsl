// Okenní sklo s hloubkou: paprsek pohledu se protne s místností (stěny, strop, podlaha, závěsy, roleta).
// UV: celá část = číslo okna (náhoda), zlomek = poloha v poli fasády. Zapojení do průchodů Lit viz EclipseWindow.shader.
#ifndef ECLIPSE_WINDOW_INCLUDED
#define ECLIPSE_WINDOW_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

struct EclipseSurf { half3 albedo; half metallic, ao, smoothness; half3 normalTS; };

float WHash(float2 p)
{
    float3 q = frac(p.xyx * .1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float WNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(WHash(i), WHash(i + float2(1, 0)), f.x), lerp(WHash(i + float2(0, 1)), WHash(i + 1.0), f.x), f.y);
}

EclipseSurf EclipseGround(float2 uv, float3 posWS, half3 geoN)
{
    EclipseSurf s;
    float2 wp = float2(posWS.x + posWS.z, posWS.y);
    half dust = WNoise(wp * 1.7) * .6 + WNoise(wp * 6.3) * .4;
    // odrazivost dvojskla kolem 9 %: částečný kov s tmavým základem
    s.albedo = .13;
    s.metallic = .6;
    s.ao = 1;
    s.smoothness = .965 - .10 * dust * dust;
    // mírné zvlnění tabule a natočení každého křídla
    float2 pane = floor(uv) * 2.0 + step(.5, frac(uv));
    half2 tilt = half2(WHash(pane), WHash(pane + 7.7)) - .5;
    half2 wave = half2(WNoise(wp * 1.1 + 3.0), WNoise(wp * 1.3 + 11.0)) - .5;
    s.normalTS = normalize(half3(tilt * .022 + wave * .016, 1));
    return s;
}

half3 EclipseRoom(float2 uv, float3 posWS, half3 geoN)
{
    const float3 room = float3(3.6, 3.2, 4.2); // metry
    float2 id = floor(uv);
    float r0 = WHash(id + .5), r1 = WHash(id * 1.7 + 3.1), r2 = WHash(id * 2.3 + 8.9);
    float3 right = normalize(cross(geoN, float3(0, 1, 0)));
    float3 v = -GetWorldSpaceNormalizeViewDir(posWS);
    float3 d = float3(dot(v, right), v.y, max(-dot(v, geoN), .02));
    float3 p = float3(frac(uv) * room.xy, 0);

    float3 e = float3(d.x > 0 ? room.x - p.x : -p.x, d.y > 0 ? room.y - p.y : -p.y, room.z);
    float3 t = e / (abs(d) < 1e-4 ? 1e-4 : d);
    float k = min(t.x, min(t.y, t.z));
    float3 h = p + d * k;
    half3 wall = lerp(half3(.52, .49, .43), lerp(half3(.40, .44, .42), half3(.55, .44, .36), r1), .6);
    half3 c = k == t.y ? (d.y > 0 ? half3(.68, .67, .64) : half3(.20, .13, .085)) : wall;
    if (k == t.z) // zadní stěna: dveře, nebo skříň
    {
        float2 q = abs(h.xy - float2(lerp(.8, 2.8, r2), 1.0)) - float2(.45, 1.0);
        if (max(q.x, q.y) < 0) c *= r0 > .5 ? half3(.42, .32, .25) : half3(.30, .27, .25);
    }
    half falloff = 1.0 / (1.0 + h.z * h.z * .55);
    half corner = saturate(min(min(h.x, room.x - h.x), min(h.y, room.y - h.y)) * 2.0 + .45);
    c *= falloff * (k == t.z ? corner : 1.0) * .42;

    // závěsy a rolety visí 14 cm za sklem, takže se při pohybu posouvají proti rámu
    float3 cp = p + d * (.14 / d.z);
    float x = cp.x / room.x - .5, side = lerp(.10, .20, r1);
    float fold = .62 + .38 * sin(cp.x * 42.0 + 2.5 * sin(cp.x * 9.0 + r0 * 6.0));
    half3 cloth = lerp(half3(.62, .58, .50), lerp(half3(.42, .22, .17), half3(.30, .36, .40), r2), step(.55, r1));
    float cover = 0; half shade = fold;
    if (r0 < .38) cover = smoothstep(.27 - side, .275 - side, abs(x));                        // stažené závěsy
    else if (r0 < .55) { cover = .72; cloth = half3(.70, .70, .67); }                         // záclona
    else if (r0 < .72) { cover = step(lerp(1.2, 2.4, r2), cp.y); shade = .9; cloth = half3(.66, .63, .55); } // roleta
    c = lerp(c, cloth * shade * .55, cover);

    half3 sky = max(SampleSH(half3(geoN.x * .8, .6, geoN.z * .8)), 0);
    half sun = saturate(dot(geoN, _MainLightPosition.xyz)) * .22;
    return c * (sky + _MainLightColor.rgb * sun);
}

void EclipseSurfaceData(float2 uv, float3 posWS, half3 geoN, out SurfaceData o)
{
    EclipseSurf s = EclipseGround(uv, posWS, geoN);
    o = (SurfaceData)0;
    o.albedo = s.albedo; o.metallic = s.metallic; o.smoothness = s.smoothness;
    o.normalTS = s.normalTS; o.occlusion = s.ao; o.alpha = 1;
    o.emission = EclipseRoom(uv, posWS, geoN) * .8;
}

#endif
