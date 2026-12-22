// Procedurální obloha hry Eclipse: gradient, slunce s jemným prstencem "Eclipse", hvězdy, opar u obzoru.
// Mraky z fotografií oblohy (_CloudMap, CC0 Poly Haven), střízlivé pozdně říjnové přímořské světlo (Rayleigh / Mie).
// Globály nastavuje DayNightCycle: _EclipseSunDir (xyz = směr ke slunci), _EclipseDayFactor (0 noc..1 den), _EclipseRingStrength (0..1).
Shader "Eclipse/Sky"
{
    Properties
    {
        [Header(Gradient)]
        _DayHorizon("Day Horizon", Color) = (0.66, 0.74, 0.80, 1)
        _DayZenith("Day Zenith", Color) = (0.26, 0.40, 0.58, 1)
        _NightHorizon("Night Horizon", Color) = (0.045, 0.060, 0.095, 1)
        _NightZenith("Night Zenith", Color) = (0.008, 0.012, 0.030, 1)
        _GroundColor("Ground / Below Horizon", Color) = (0.20, 0.22, 0.24, 1)
        _GradientExponent("Gradient Exponent", Range(0.2, 2)) = 0.55
        _Desaturation("Desaturation (cool)", Range(0, 0.5)) = 0.12
        _TwilightColor("Twilight Glow", Color) = (0.90, 0.58, 0.38, 1)
        _TwilightStrength("Twilight Strength", Range(0, 1)) = 0.45

        [Header(Sun)]
        _SunColor("Sun Color", Color) = (1.0, 0.93, 0.80, 1)
        _SunSizeDeg("Sun Radius (deg)", Range(0.2, 4)) = 1.2
        _SunIntensity("Sun Disk Intensity", Range(0, 8)) = 2.2
        _HaloIntensity("Halo Intensity", Range(0, 1)) = 0.16
        _HaloSizeDeg("Halo Size (deg)", Range(2, 40)) = 16

        [Header(Eclipse Ring)]
        _RingInnerDeg("Ring Inner Radius (deg)", Range(2, 15)) = 7.5
        _RingWidthDeg("Ring Width (deg)", Range(1, 10)) = 4
        _RingSoftDeg("Ring Edge Softness (deg)", Range(0.2, 4)) = 1.6
        _RingDarkening("Ring Darkening", Range(0, 0.6)) = 0.22
        _RingRimStrength("Ring Bright Rim", Range(0, 1)) = 0.30
        _RingRimWidthDeg("Ring Rim Width (deg)", Range(0.2, 2)) = 0.6

        [Header(Stars)]
        _StarDensity("Star Density", Range(40, 400)) = 160
        _StarAmount("Star Amount", Range(0, 0.2)) = 0.06
        _StarBrightness("Star Brightness", Range(0, 4)) = 1.4

        [Header(Haze)]
        _HazeColor("Haze Color", Color) = (0.70, 0.76, 0.82, 1)
        _HazeStrength("Haze Strength", Range(0, 1)) = 0.35
        _HazeFalloff("Haze Falloff", Range(2, 30)) = 9

        [Header(Clouds)]
        [NoScaleOffset] _CloudMap("Cloud Map (R density, G shade, B overcast shade)", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "EclipseSky"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DayHorizon, _DayZenith, _NightHorizon, _NightZenith, _GroundColor;
                half _GradientExponent, _Desaturation;
                half4 _TwilightColor; half _TwilightStrength;
                half4 _SunColor; half _SunSizeDeg, _SunIntensity, _HaloIntensity, _HaloSizeDeg;
                half _RingInnerDeg, _RingWidthDeg, _RingSoftDeg, _RingDarkening, _RingRimStrength, _RingRimWidthDeg;
                half _StarDensity, _StarAmount, _StarBrightness;
                half4 _HazeColor; half _HazeStrength, _HazeFalloff;
            CBUFFER_END

            TEXTURE2D(_CloudMap); SAMPLER(sampler_CloudMap);

            // Globály (Shader.SetGlobal*), mimo material CBUFFER.
            float4 _EclipseSunDir;
            float _EclipseDayFactor;
            float _EclipseRingStrength;
            // Mraky: pokrytí (0 jasno..1 zataženo), bouře, posun větrem ve world units.
            float _EclipseCloudCover;
            float _EclipseCloudDark;
            float2 _EclipseCloudOffset;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dirWS : TEXCOORD0; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            float Hash13(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dirRaw = IN.dirWS;
                float dirLen = length(dirRaw);
                float3 dir = dirLen > 1e-4 ? dirRaw / dirLen : float3(0.0, 1.0, 0.0);

                float3 sunRaw = _EclipseSunDir.xyz;
                float sunLen = length(sunRaw);
                float3 sunDir = sunLen > 1e-4 ? sunRaw / sunLen : float3(0.0, 1.0, 0.0);

                float day = saturate(_EclipseDayFactor);
                float ringK = saturate(_EclipseRingStrength);
                float cover = saturate(_EclipseCloudCover);
                float dark = saturate(_EclipseCloudDark);
                float h = dir.y;
                float up = saturate(h);

                float cosA = clamp(dot(dir, sunDir), -1.0, 1.0);
                float ang = degrees(acos(cosA));
                float3 sunCol = _SunColor.rgb;

                // Vertikální gradient (Rayleigh: modrý zenit, bledý obzor)
                float gradExp = max((float)_GradientExponent, 0.05);
                float t = pow(up, gradExp);
                float airMass = 1.0 - exp(-up * 2.6);
                float gT = saturate(t * 0.58 + airMass * 0.42);

                float3 dayHor = (float3)_DayHorizon.rgb * 1.18;
                float3 dayZen = (float3)_DayZenith.rgb * 1.38;
                float3 dayCol = lerp(dayHor, dayZen, gT);

                float rayP = 0.75 * (1.0 + cosA * cosA);
                dayCol *= lerp(1.0, rayP * (1.0 / 0.75), 0.10);
                float3 rayTint = lerp(float3(1.01, 1.005, 0.995), float3(0.93, 0.98, 1.045), gT);
                dayCol *= rayTint;

                float3 nightCol = lerp((float3)_NightHorizon.rgb, (float3)_NightZenith.rgb, gT);
                float3 sky = lerp(nightCol, dayCol, day);

                // Jemně chladnější / méně sytá
                float luma = dot(sky, float3(0.299, 0.587, 0.114));
                sky = lerp(sky, luma.xxx * float3(0.94, 1.0, 1.08), (float)_Desaturation);

                // Pod obzorem plynule do barvy země
                float3 ground = (float3)_GroundColor.rgb;
                float gL = dot(ground, float3(0.299, 0.587, 0.114));
                ground = lerp(ground, gL.xxx, 0.40);
                ground *= lerp(0.08, 1.0, day);
                float groundMask = 1.0 - smoothstep(-0.22, 0.02, h);
                sky = lerp(sky, ground, groundMask);

                // Opar u obzoru
                float haze = exp(-abs(h) * max((float)_HazeFalloff, 0.01)) * (float)_HazeStrength;
                float3 hazeCol = (float3)_HazeColor.rgb * lerp(0.06, 1.12, day);
                sky = lerp(sky, hazeCol, saturate(haze));

                float lowSun = saturate(1.0 - abs(sunDir.y) / 0.35);
                float aboveHorizon = smoothstep(-0.03, 0.03, h);
                float sunUp = smoothstep(-0.12, 0.05, sunDir.y);
                float coverDim = saturate(1.0 - cover * cover * 0.98);

                // Soumrak / svítání – teplá záře směrem ke slunci
                float twi = lowSun * pow(saturate(cosA * 0.5 + 0.5), 5.0) * exp(-max(h, 0.0) * 3.0);
                float3 twiCol = lerp((float3)_TwilightColor.rgb, float3(0.96, 0.90, 0.82), 0.40);
                sky += twiCol * twi * (float)_TwilightStrength * 0.72 * coverDim * aboveHorizon;

                // Mie: dopředný rozptyl kolem slunce, u obzoru mírně teplý
                float gM = 0.76;
                float g2 = gM * gM;
                float mieDen = max(1.0 + g2 - 2.0 * gM * cosA, 1e-3);
                float miePhase = (1.0 - g2) / (mieDen * sqrt(mieDen));
                float mie = miePhase * 0.010 * day * sunUp * coverDim * aboveHorizon;
                float3 mieTint = lerp(float3(0.82, 0.89, 0.96), float3(0.98, 0.88, 0.74), lowSun);
                sky += mieTint * mie;

                // Mraky: tvar a stínování ze skutečných fotografií oblohy (tools/textures/clouds.py), světlo počítáme sami.
                // R hustota polojasných mraků, G jejich stínování, B stínování zatažené oblohy. Vítr mapou pomalu otáčí.
                float2 cuv = float2(atan2(dir.x, dir.z) * (0.5 / PI) + _EclipseCloudOffset.x / 9000.0, asin(clamp(h, 0.0, 1.0)) * (2.0 / PI));
                float3 clouds = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, float2(cuv.x, cuv.y * 0.998 + 0.001), 0).rgb;
                float overcast = smoothstep(0.40, 0.72, cover);
                float dens = lerp(clouds.r * smoothstep(0.0, 0.15, cover), 1.0, overcast);
                float shade = lerp(clouds.g, clouds.b, overcast);
                float cloudHazeFade = lerp(1.0, 0.35, saturate(haze * 2.0));
                float cloudOpacity = saturate(dens * smoothstep(-0.01, 0.06, h) * cloudHazeFade);

                float3 sunWarm = lerp(float3(1.0, 1.0, 1.0), float3(1.08, 0.94, 0.82), lowSun);
                float3 litCol = lerp(float3(1.30, 1.29, 1.27), float3(0.92, 0.94, 0.97), overcast) * sunWarm;
                float3 shdCol = lerp(float3(0.46, 0.51, 0.59), float3(0.44, 0.47, 0.51), overcast);
                float3 body = lerp(shdCol, litCol, smoothstep(0.12, 0.92, shade));
                body *= lerp(1.0, 0.55, dark * overcast * 1.1);
                // prosvícené okraje a místo, kde je za mraky slunce
                float facing = pow(saturate(cosA), 10.0);
                body += lerp(float3(0.90, 0.93, 0.97), sunCol, 0.4) * facing * day * sunUp * (1.0 - dark * 0.8) * lerp(0.9 * (1.0 - dens * 0.75), 0.30, overcast);
                body = lerp(float3(0.008, 0.011, 0.019) * (0.5 + shade), body, saturate(day * 1.15));

                // Prstenec Eclipse: mírně ztmavený anulus kolem slunce + tenký světlý okraj
                float softR = max((float)_RingSoftDeg, 0.05);
                float innerR = max((float)_RingInnerDeg, 0.0);
                float outerR = innerR + max((float)_RingWidthDeg, 0.05);
                float ring = saturate(smoothstep(innerR - softR, innerR, ang) * (1.0 - smoothstep(outerR, outerR + softR, ang)));
                float rimW = max((float)_RingRimWidthDeg, 0.05);
                float rimX = (ang - outerR) / rimW;
                float rim = exp(-rimX * rimX);
                float ringMask = sunUp * ringK * aboveHorizon * coverDim;
                sky *= 1.0 - (float)_RingDarkening * ring * ringMask;

                sky = lerp(sky, body, cloudOpacity);

                float occ = cloudOpacity;
                float sunGate = sunUp * aboveHorizon * coverDim * (1.0 - occ);
                // kánon: prstenec pod mraky zeslábne, ale nikdy úplně nezmizí
                sky *= 1.0 - (float)_RingDarkening * 0.5 * ring * sunUp * ringK * aboveHorizon * occ;

                sky += sunCol * rim * (float)_RingRimStrength * 0.22 * ringMask * day * (1.0 - occ);

                // Halo
                float halo = exp(-ang / max((float)_HaloSizeDeg, 0.1)) * (float)_HaloIntensity;
                sky += sunCol * halo * sunGate * lerp(0.4, 1.0, day);

                // Disk slunce (zřetelně utlumený, aby ho prstenec nepřebil neonem)
                float sunR = max((float)_SunSizeDeg, 0.05);
                float disk = 1.0 - smoothstep(sunR * 0.82, max(sunR, sunR * 0.82 + 0.02), ang);
                sky += sunCol * disk * ((float)_SunIntensity * 6.0) * sunGate;

                // Hvězdy (hash na buňkách směrového vektoru)
                float3 sp = dir * (float)_StarDensity;
                float3 id = floor(sp);
                float3 f = frac(sp) - 0.5;
                float r = Hash13(id);
                float starMask = step(1.0 - (float)_StarAmount, r);
                float dStar = length(f + (float3(Hash13(id + 7.1), Hash13(id + 13.7), Hash13(id + 3.3)) - 0.5) * 0.5);
                float star = starMask * (1.0 - smoothstep(0.02, 0.13, dStar)) * (0.4 + 0.6 * frac(r * 91.7));
                float night = pow(saturate(1.0 - day), 2.0);
                float starVis = (1.0 - cloudOpacity) * smoothstep(0.02, 0.25, h);
                sky += star * (float)_StarBrightness * night * starVis;

                sky = max(sky, 0.0);
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}