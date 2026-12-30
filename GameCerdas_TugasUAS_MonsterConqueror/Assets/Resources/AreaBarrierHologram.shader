Shader "MonsterConqueror/Area Barrier Hologram"
{
    Properties
    {
        [HDR] _BaseColor("Hologram Color", Color) = (0.30, 0.92, 1.0, 1.0)
        _Intensity("Emission Intensity", Range(0.25, 5)) = 1.5
        _BodyAlpha("Body Opacity", Range(0, 1)) = 0.16
        _LineIntensity("Line Intensity", Range(0, 4)) = 1.3
        _ScanlineDensity("Scanline Density", Range(0.1, 12)) = 1.8
        _ScanlineSpeed("Scanline Speed", Range(-6, 6)) = 0.9
        _NoiseScale("Noise Scale", Range(0.05, 6)) = 0.9
        _NoiseSpeed("Noise Drift Speed", Range(0, 4)) = 0.35
        _FresnelPower("Fresnel Power", Range(0.5, 8)) = 2.6
        _FresnelStrength("Fresnel Strength", Range(0, 3)) = 1.0
        _PulseSpeed("Pulse Speed", Range(0, 5)) = 1.1
        _TopFadeStart("Top Fade Start", Range(0.1, 1)) = 0.62
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        LOD 100
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        ZTest LEqual

        Pass
        {
            Name "AreaBarrierHologram"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Intensity;
                float _BodyAlpha;
                float _LineIntensity;
                float _ScanlineDensity;
                float _ScanlineSpeed;
                float _NoiseScale;
                float _NoiseSpeed;
                float _FresnelPower;
                float _FresnelStrength;
                float _PulseSpeed;
                float _TopFadeStart;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = _Time.y;

                // uv.x = tinggi ternormalisasi (0 di dasar dinding, 1 di puncak)
                float height01 = saturate(input.uv.x);
                float worldY = input.positionWS.y;

                // Noise dunia bergerak lambat untuk tekstur energi hologram
                float2 noiseUV = input.positionWS.xz * _NoiseScale +
                    float2(time * _NoiseSpeed, -time * _NoiseSpeed * 0.7);
                float noiseA = ValueNoise(noiseUV);
                float noiseB = ValueNoise(noiseUV * 2.63 + 19.7);
                float shimmer = lerp(noiseA, noiseB, 0.45);

                // Garis scan horizontal yang merambat naik
                float scanCoord = worldY * _ScanlineDensity - time * _ScanlineSpeed;
                float scanLine = smoothstep(0.72, 1.0, frac(scanCoord));
                float scanGlow = pow(saturate(sin(scanCoord * 3.14159265)), 10.0);

                // Kilau fresnel di tepi/ sudut (efek kaca hologram)
                float3 viewDir = normalize(GetCameraPositionWS() - input.positionWS);
                float fresnel = pow(1.0 - saturate(abs(dot(normalize(input.normalWS), viewDir))),
                    _FresnelPower);

                // Pilar-pilar energi vertikal yang bergerak
                float streak = pow(ValueNoise(float2(
                    dot(input.positionWS.xz, float2(0.85, 0.53)) * 2.4, time * 0.55)), 3.0);

                // Memudar halus di puncak, dengan garis tepi terang di ujung atas
                float topFade = 1.0 - smoothstep(_TopFadeStart, 1.0, height01);
                float topRim = smoothstep(0.90, 0.98, height01) *
                    (1.0 - smoothstep(0.98, 1.0, height01));
                float bottomFade = smoothstep(0.0, 0.045, height01);

                float pulse = 0.85 + 0.15 * sin(time * _PulseSpeed * 3.14159265);

                float body = _BodyAlpha * (0.65 + shimmer * 0.7) * pulse;
                float lines = scanLine * _LineIntensity * 0.45 + scanGlow * 0.18 + streak * 0.22;
                float rim = fresnel * _FresnelStrength + topRim * 1.35;

                float alpha = saturate((body + lines + rim) * topFade * bottomFade);

                float3 color = _BaseColor.rgb * _Intensity;
                color += _BaseColor.rgb * (scanLine * 0.9 + topRim * 2.2 + streak * 0.5) * _Intensity;

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
