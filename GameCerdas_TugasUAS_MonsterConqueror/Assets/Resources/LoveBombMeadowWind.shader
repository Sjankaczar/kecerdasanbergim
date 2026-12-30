Shader "MonsterConqueror/Love Bomb Meadow Wind"
{
    Properties
    {
        [MainTexture] _BaseMap("Meadow Palette", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        float3 MeadowPositionWS(float3 positionOS, float windWeight)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float gust = sin(dot(positionWS.xz, float2(1.10, 0.64)) - _Time.y * 2.2);
            float ripple = sin(dot(positionWS.xz, float2(-1.78, 1.35)) - _Time.y * 3.9);
            positionWS.xz += windWeight *
                (float2(0.079, 0.044) * gust + float2(0.025, -0.029) * ripple);
            return positionWS;
        }

        struct Attributes
        {
            float3 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float2 wind : TEXCOORD1;
        };
        ENDHLSL

        Pass
        {
            Name "MeadowForward"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = MeadowPositionWS(input.positionOS, input.wind.x);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half diffuse = saturate(dot(normal, sun.direction) * 0.7h + 0.3h);
                half3 lighting = max(EvaluateAmbientProbeSRGB(normal), 0.27h)
                    + sun.color * diffuse * sun.distanceAttenuation * sun.shadowAttenuation;
                half3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                return half4(MixFog(color * lighting, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "MeadowDepthNormals"
            Tags { "LightMode" = "DepthNormalsOnly" }

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
            };

            DepthVaryings DepthVert(Attributes input)
            {
                DepthVaryings output;
                output.positionCS = TransformWorldToHClip(MeadowPositionWS(input.positionOS, input.wind.x));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 DepthFrag(DepthVaryings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 octNormal = PackNormalOctQuadEncode(normal);
                    return half4(PackFloat2To888(saturate(octNormal * 0.5 + 0.5)), 0);
                #else
                    return half4(normal, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
