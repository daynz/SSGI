Shader "YZ_SSGI/YZ-CaptureLight"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _WorldPositions("_WorldPositions", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent+0"
        }

        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "YZ_SSGI_CaptureLight"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5

            #include "SsgiTool.hlsl"

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 positionHCS : SV_POSITION;
            };


            TEXTURE2D(_MainTex);
            TEXTURE2D(_WorldPositions);
            TEXTURE2D(_YZ_SSGI_SSGIObjects);

            SAMPLER(sampler_MainTex);
            SAMPLER(sampler_WorldPositions);
            SAMPLER(sampler_YZ_SSGI_SSGIObjects);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _WorldPositions_ST;
                float4 _YZ_SSGI_SSGIObjects_ST;

                int _use_ssgi_objects;
                float _ssgi_fallback_indirect_intensity;
                float _ssgi_fallback_indirect_saturation;
                float _ssgi_fallback_indirect_power;
                int _enable_reflection_probes;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionHCS = TransformObjectToHClip(input.vertex.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // 采样屏幕原始颜色
                half4 resultColor = max(0.0h, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv));

                // 反射探针回退光，则计算间接光
                if (_ssgi_fallback_indirect_intensity > 0.0)
                {
                    float3 refColor;
                    float3 refLightDir;
                    float occlusion;

                    // 获取世界位置 & 法线
                    float3 worldPos = SAMPLE_TEXTURE2D(_WorldPositions, sampler_WorldPositions, input.uv).rgb;
                    float3 normalWS = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, input.uv).rgb;

                    // if (_enable_reflection_probes)
                    if (true)
                    {
                        // 采样反射探针
                        SampleReflectionProbes(
                            refColor,
                            refLightDir,
                            worldPos,
                            normalWS,
                            input.uv,
                            _ssgi_fallback_indirect_intensity,
                            _ssgi_fallback_indirect_saturation,
                            _ssgi_fallback_indirect_power
                        );
                    }

                    // 获取反照率
                    float3 albedo = GetAlbedo(input.uv, normalWS, resultColor.rgb, 1.0, occlusion);

                    // 混合屏幕光与探针光
                    resultColor.rgb = max(resultColor.rgb, refColor.rgb * albedo * occlusion);
                }

                // 开启 SSGI 物体，则应用物体自发光
                if (_use_ssgi_objects == 1)
                {
                    resultColor.rgb *= SAMPLE_TEXTURE2D(_YZ_SSGI_SSGIObjects, sampler_YZ_SSGI_SSGIObjects, input.uv).r;
                }

                return resultColor;
            }
            ENDHLSL
        }
    }
    FallBack Off
}