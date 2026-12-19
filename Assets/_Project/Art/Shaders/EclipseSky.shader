// Procedurální obloha hry Eclipse: gradient, slunce s jemným prstencem "Eclipse", hvězdy, opar u obzoru.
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

            // Globály (Shader.SetGlobal*), mimo material CBUFFER.
            float4 _EclipseSunDir;
            float _EclipseDayFactor;
            float _EclipseRingStrength;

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
                float3 dir = normalize(IN.dirWS);
                float3 sunDir = normalize(_EclipseSunDir.xyz + float3(0, 1e-5, 0));
                float day = saturate(_EclipseDayFactor);
                float h = dir.y;

                // Vertikální gradient
                float t = pow(saturate(h), _GradientExponent);
                float3 dayCol = lerp(_DayHorizon.rgb, _DayZenith.rgb, t);
                float3 nightCol = lerp(_NightHorizon.rgb, _NightZenith.rgb, t);
                float3 sky = lerp(nightCol, dayCol, day);

                // Jemně chladnější / méně sytá
                float luma = dot(sky, float3(0.299, 0.587, 0.114));
                sky = lerp(sky, luma.xxx * float3(0.94, 1.0, 1.08), _Desaturation);

                // Pod obzorem plynule do barvy země
                float3 ground = _GroundColor.rgb * lerp(0.08, 1.0, day) ;
                sky = lerp(sky, ground, smoothstep(0.0, -0.25, h));

                // Opar u obzoru
                float haze = exp(-abs(h) * _HazeFalloff) * _HazeStrength;
                sky = lerp(sky, _HazeColor.rgb * lerp(0.06, 1.0, day), haze);

                // Soumrak / svítání – teplá záře směrem ke slunci
                float cosA = dot(dir, sunDir);
                float ang = degrees(acos(clamp(cosA, -1.0, 1.0)));
                float lowSun = saturate(1.0 - abs(sunDir.y) / 0.35);
                float twi = lowSun * pow(saturate(cosA * 0.5 + 0.5), 5.0) * exp(-max(h, 0.0) * 3.0);
                sky += _TwilightColor.rgb * twi * _TwilightStrength;

                float aboveHorizon = smoothstep(-0.03, 0.03, h);
                float sunUp = smoothstep(-0.12, 0.05, sunDir.y);
                float ringK = saturate(_EclipseRingStrength);

                // Prstenec Eclipse: mírně ztmavený anulus kolem slunce + tenký světlý okraj
                float innerR = _RingInnerDeg;
                float outerR = _RingInnerDeg + _RingWidthDeg;
                float ring = smoothstep(innerR - _RingSoftDeg, innerR, ang) * (1.0 - smoothstep(outerR, outerR + _RingSoftDeg, ang));
                float rimX = (ang - outerR) / max(_RingRimWidthDeg, 0.01);
                float rim = exp(-rimX * rimX);
                float ringMask = sunUp * ringK;
                sky *= 1.0 - _RingDarkening * ring * ringMask;
                sky += _SunColor.rgb * rim * _RingRimStrength * 0.25 * ringMask * day;

                // Halo
                float halo = exp(-ang / max(_HaloSizeDeg, 0.1)) * _HaloIntensity;
                sky += _SunColor.rgb * halo * sunUp * aboveHorizon * lerp(0.4, 1.0, day);

                // Disk slunce (zřetelně utlumený, aby ho prstenec nepřebil neonem)
                float disk = 1.0 - smoothstep(_SunSizeDeg * 0.85, _SunSizeDeg, ang);
                sky += _SunColor.rgb * disk * _SunIntensity * sunUp * aboveHorizon;

                // Hvězdy (hash na buňkách směrového vektoru)
                float3 sp = dir * _StarDensity;
                float3 id = floor(sp);
                float3 f = frac(sp) - 0.5;
                float r = Hash13(id);
                float starMask = step(1.0 - _StarAmount, r);
                float d = length(f + (float3(Hash13(id + 7.1), Hash13(id + 13.7), Hash13(id + 3.3)) - 0.5) * 0.5);
                float star = starMask * (1.0 - smoothstep(0.02, 0.13, d)) * (0.4 + 0.6 * frac(r * 91.7));
                float night = pow(1.0 - day, 2.0);
                sky += star * _StarBrightness * night * smoothstep(0.02, 0.25, h);

                return half4(max(sky, 0.0), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
