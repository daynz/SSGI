Shader "YZ_SSGI/YZ-Denoise"
{
    Properties
    {
        _MainTex("MainTex", 2D) = "white" {}
    }

    SubShader
    {
        ZTest Always
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SsgiTool.hlsl"

            // 材质属性
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;

                int _do_edge_detect;
                int _do_encode_lightDir;
                int _ssgi_samples;
                float2 _oneOver_denoise_res;
                float2 _ssgi_res;

                float _denoise_max_depth_diff;
                float _denoise_min_dot_match;
                float _denoise_max_dot_match;

                float _denoise_energy_compensation;
                float _denoise_shadow_compensation;
                int _denoise_min_color_hit_count;
                int _denoise_min_shadows_hit_count;
                float _denoise_pixel_size;

                float _denoise_color_normal_contribution;
                float _denoise_shadow_normal_contribution;
            CBUFFER_END

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.vertex = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            void SampleEnvironment(
                inout float3 resultColor,
                inout float3 resultLightDir,
                inout float resultShadow,
                float2 uv,
                float falloff,
                float localDepth,
                float depthDiffBias,
                float3 localNormal,
                inout float colorContribution,
                inout float shadowContribution,
                inout int shadowPixelsFound)
            {
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return;

                float4 envNormalsAndDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv);
                if (abs(envNormalsAndDepth.a - localDepth) > depthDiffBias)
                    return;

                float dotMatch = dot(envNormalsAndDepth.xyz, localNormal);
                float normalMatch = saturate(
                    (dotMatch - _denoise_min_dot_match) / (_denoise_max_dot_match - _denoise_min_dot_match));
                colorContribution += falloff * lerp(normalMatch, 1.0, _denoise_color_normal_contribution);
                shadowContribution += falloff * lerp(normalMatch, 1.0, _denoise_shadow_normal_contribution);

                if (dotMatch > _denoise_min_dot_match)
                {
                    float intensity = falloff * normalMatch * _denoise_energy_compensation;
                    float4 value = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                    if (_do_encode_lightDir == 1)
                    {
                        resultColor += DecodeFloat2ToColor(value.rg) * intensity;
                        resultLightDir += DecodeFloatToNormal(value.b) * intensity;
                    }
                    else
                    {
                        resultColor += value.rgb * intensity;
                    }

                    resultShadow = min(2.0, resultShadow + (value.a * falloff * _denoise_shadow_compensation));
                    if (value.a > 0.0)
                        shadowPixelsFound++;
                }
            }

            void SampleEnvironmentSimple(
                inout float3 resultColor,
                inout float3 resultLightDir,
                inout float resultShadow,
                float2 uv,
                inout int shadowPixelsFound)
            {
                if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0)
                    return;

                float4 value = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                if (_do_encode_lightDir == 1)
                {
                    resultColor += DecodeFloat2ToColor(value.rg) * _denoise_energy_compensation;
                    resultLightDir += DecodeFloatToNormal(value.b);
                }
                else
                {
                    resultColor += value.rgb * _denoise_energy_compensation;
                }

                resultShadow += min(2.0, resultShadow + (value.a * _denoise_shadow_compensation));
                if (value.a > 0.0)
                    shadowPixelsFound++;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 resultColor = 0.0;
                float3 resultLightDir = 0.0;
                float resultShadow = 0.0;

                float4 normalsAndDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, i.uv);
                float3 localNormal = normalsAndDepth.xyz;
                float localDepth = normalsAndDepth.a;
                
                if (localDepth > _ProjectionParams.z * 0.95)
                    return 0.0;

                float depthDiffBias = localDepth * _denoise_max_depth_diff;
                float2 offset = float2(
                    _oneOver_denoise_res.x * _denoise_pixel_size,
                    _oneOver_denoise_res.y * _denoise_pixel_size
                );

                float2 offset0 = float2(-offset.x, -offset.y);
                float2 offset1 = float2(-offset.x, offset.y);
                float2 offset2 = float2(offset.x, -offset.y);
                float2 offset3 = float2(offset.x, offset.y);
                float2 offset4 = float2(-offset.x, 0.0);
                float2 offset5 = float2(offset.x, 0.0);
                float2 offset6 = float2(0.0, -offset.y);
                float2 offset7 = float2(0.0, offset.y);

                int totalShadowPixelsFound = 0;
                float colorContribution = 1.0;
                float shadowContribution = 1.0;

                SampleEnvironmentSimple(resultColor, resultLightDir, resultShadow, i.uv, totalShadowPixelsFound);
                
                float falloff = 0.65f;
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset0, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset1, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset2, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset3, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );

                falloff = 1.0;
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset4, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset5, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset6, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );
                SampleEnvironment(
                    resultColor, resultLightDir, resultShadow,
                    i.uv + offset7, falloff,
                    localDepth, depthDiffBias,
                    localNormal, colorContribution,
                    shadowContribution, totalShadowPixelsFound
                );

                resultColor /= colorContribution;
                resultShadow /= shadowContribution;

                if (totalShadowPixelsFound < _denoise_min_shadows_hit_count)
                    resultShadow = 0.0;

                if (_do_encode_lightDir == 1)
                {
                    return float4(
                        EncodeColorToFloat2(resultColor),
                        EncodeNormalToFloat(normalize(resultLightDir)),
                        resultShadow
                    );
                }

                return float4(resultColor, resultShadow);
            }
            ENDHLSL
        }
    }
}