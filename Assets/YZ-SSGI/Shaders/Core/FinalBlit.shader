Shader "YZ_SSGI/YZ-FinalBlit"
{
    SubShader
    {
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "SsgiTool.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _debug_screen_coverage = 1.0;
                int _debug_motion_vectors = 0;
                int _debug_albedo;

                int _use_ssgi_objects = 0;
                float _max_output_energy;
                int _do_encode_lightDir;

                float _ssgi_range_min;
                float _ssgi_range_max;

                float3 _composite_color = 1.0;
                float _composite_gi_contrast = 1.0;
                float _composite_gi_saturate = 0.0;
                float _composite_gi_vibrance = 0.0;

                float _composite_final_contrast = 1.0;
                float _composite_final_intensity = 1.0;
                float _composite_occlusion_intensity = 0.0;
                float _composite_lightDir_influence = 0.5;
                float _composite_lightDir_normal_boost;
                float4 _light_direction_info_a;
                float4 _light_direction_info_b;

                float2 _ssgi_res;
                int _aa_debug_edge_detect = 0;
                int _aa_quality_level = 2;
                float2 _aa_sample_distance;
                float _aa_normal_match_threshold = 0.9;
                float _aa_edge_detect_dot_threshold = 0.25;
                float _aa_edge_detect_depth_threshold = 0.1;

                float _denoise_min_dot_match = 0.6;
                float _denoise_max_dot_match = 0.8;
                float _denoise_max_depth_diff = 0.25;

                float _shadow_intensity = 1;
                float3 _shadow_boost_tint;
                float _shadow_boost_exp;
                float _shadow_lambert_influence = 0.75;
            CBUFFER_END

            TEXTURE2D(_YZ_SSGI_Denoised_Final);
            SAMPLER(sampler_YZ_SSGI_Denoised_Final);
            float4 _YZ_SSGI_Denoised_Final_ST;

            TEXTURE2D(_YZ_SSGI_SSGIObjects);
            SAMPLER(sampler_YZ_SSGI_SSGIObjects);
            float4 _YZ_SSGI_SSGIObjects_ST;

            TEXTURE2D(_MotionVectorTexture);
            SAMPLER(sampler_MotionVectorTexture);
            float4 _MotionVectorTexture_ST;

            struct Attributes
            {
                float2 uv : TEXCOORD0;
                float4 vertex : POSITION;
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
                o.uv = v.uv;
                return o;
            }

            // 采样 SSGI
            void SampleLQvsHQSSGI(
                inout float3 color, inout float3 lightDir, inout float shadow,
                inout float contribution, float3 hqNormal, float2 uv, float falloff)
            {
                float3 lqNormal = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv).xyz;

                if (dot(hqNormal, lqNormal) > _aa_normal_match_threshold)
                {
                    float4 value = SAMPLE_TEXTURE2D(_YZ_SSGI_Denoised_Final, sampler_YZ_SSGI_Denoised_Final, uv);

                    if (_do_encode_lightDir == 1)
                    {
                        color += DecodeFloat2ToColor(value.rg) * falloff;
                        lightDir += DecodeFloatToNormal(value.b) * falloff;
                    }
                    else
                    {
                        color += value.rgb * falloff;
                    }

                    shadow += value.a * falloff;
                    contribution += falloff;
                }
            }

            // 简单采样 SSGI
            void SampleSimpleSSGI(inout float3 color, inout float3 lightDir, inout float shadow, float2 uv)
            {
                float4 value = SAMPLE_TEXTURE2D(_YZ_SSGI_Denoised_Final, sampler_YZ_SSGI_Denoised_Final, uv);

                if (_do_encode_lightDir == 1)
                {
                    color = DecodeFloat2ToColor(value.rg);
                    lightDir = DecodeFloatToNormal(value.b);
                }
                else
                {
                    color = value.rgb;
                }

                shadow = value.a;
            }

            // 片元着色器
            half4 frag(Varyings i) : SV_Target
            {
                float4 normalDepthHQ = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_HQ, sampler_YZ_SSGI_Normals_HQ, i.uv);
                float linearDepth = normalDepthHQ.a;

                // 调试屏幕覆盖范围
                if (_debug_screen_coverage < 1.0)
                {
                    if (i.uv.x > _debug_screen_coverage)
                    {
                        if (i.uv.x > _debug_screen_coverage + 0.005)
                        {
                            return SAMPLE_TEXTURE2D(_YZ_SSGI_ScreenCapture, sampler_YZ_SSGI_ScreenCapture, i.uv);
                        }
                        return half4(0.5, 0.5, 0.5, 1.0);
                    }
                }

                half3 screenColor = max(
                    0.0h, SAMPLE_TEXTURE2D(_YZ_SSGI_ScreenCapture, sampler_YZ_SSGI_ScreenCapture, i.uv).rgb
                );

                // 天空盒直接返回
                if (linearDepth > _ProjectionParams.z * 0.95)
                {
                    return half4(screenColor, 1.0);
                }

                float3 resultColor = 0.0;
                float3 resultLightDir = 0.0;
                float resultShadow = 0.0;
                float3 localNormal = normalDepthHQ.xyz;

                // 抗锯齿边缘采样
                float aaMask = 1.0;
                if (_aa_quality_level != 0)
                {
                    float2 edgeSize = float2(1.0 / _ssgi_res.x, 1.0 / _ssgi_res.y);
                    float4 p0 = SAMPLE_TEXTURE2D(
                        _YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ,
                        i.uv + float2(edgeSize.x, edgeSize.y)
                    );
                    float4 p1 = SAMPLE_TEXTURE2D(
                        _YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ,
                        i.uv + float2(-edgeSize.x, edgeSize.y)
                    );
                    float4 p2 = SAMPLE_TEXTURE2D(
                        _YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ,
                        i.uv + float2(edgeSize.x, -edgeSize.y)
                    );
                    float4 p3 = SAMPLE_TEXTURE2D(
                        _YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ,
                        i.uv + float2(-edgeSize.x, -edgeSize.y)
                    );

                    float dotEdge = 999;
                    if (_aa_edge_detect_dot_threshold != 0.0)
                    {
                        dotEdge = abs(dot(p0.xyz, localNormal));
                        dotEdge = min(dotEdge, abs(dot(p1.xyz, localNormal)));
                        dotEdge = min(dotEdge, abs(dot(p2.xyz, localNormal)));
                        dotEdge = min(dotEdge, abs(dot(p3.xyz, localNormal)));
                    }

                    float maxDepthDiff = abs(p0.a - linearDepth);
                    maxDepthDiff = max(maxDepthDiff, abs(p1.a - linearDepth));
                    maxDepthDiff = max(maxDepthDiff, abs(p2.a - linearDepth));
                    maxDepthDiff = max(maxDepthDiff, abs(p3.a - linearDepth));

                    if (maxDepthDiff > linearDepth * _aa_edge_detect_depth_threshold ||
                        dotEdge < _aa_edge_detect_dot_threshold)
                    {
                        aaMask = 1.0;
                        float3 hqNormal = localNormal;
                        float contribution = 0.0;

                        // 1X
                        float falloff = 0.65;
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(_aa_sample_distance.x, 0.0),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(-_aa_sample_distance.x, 0.0),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(0.0, _aa_sample_distance.y),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(0.0, -_aa_sample_distance.y),
                            falloff
                        );

                        falloff = 0.35;
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(_aa_sample_distance.x, _aa_sample_distance.y),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(-_aa_sample_distance.x, _aa_sample_distance.y),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(_aa_sample_distance.x, -_aa_sample_distance.y),
                            falloff
                        );
                        SampleLQvsHQSSGI(
                            resultColor,
                            resultLightDir,
                            resultShadow,
                            contribution,
                            hqNormal,
                            i.uv + float2(-_aa_sample_distance.x, -_aa_sample_distance.y),
                            falloff
                        );

                        // 2X
                        if (_aa_quality_level > 1)
                        {
                            float2 twoX = _aa_sample_distance * 2.0;
                            falloff = 0.65;
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(twoX.x, 0.0),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(-twoX.x, 0.0),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(0.0, twoX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(0.0, -twoX.y),
                                falloff
                            );

                            falloff = 0.35;
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(twoX.x, twoX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(-twoX.x, twoX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(twoX.x, -twoX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(-twoX.x, -twoX.y),
                                falloff
                            );
                        }

                        // 3X
                        if (_aa_quality_level > 2)
                        {
                            float2 threeX = _aa_sample_distance * 3.0;
                            falloff = 0.65;
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(threeX.x, 0.0),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(-threeX.x, 0.0),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(0.0, threeX.y),
                                falloff);
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(0.0, -threeX.y),
                                falloff);

                            falloff = 0.35;
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(threeX.x, threeX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(resultColor,
                                             resultLightDir,
                                             resultShadow,
                                             contribution,
                                             hqNormal,
                                             i.uv + float2(-threeX.x, threeX.y),
                                             falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(threeX.x, -threeX.y),
                                falloff
                            );
                            SampleLQvsHQSSGI(
                                resultColor,
                                resultLightDir,
                                resultShadow,
                                contribution,
                                hqNormal,
                                i.uv + float2(-threeX.x, -threeX.y),
                                falloff
                            );
                        }

                        if (contribution > 0.1)
                        {
                            resultColor /= contribution;
                            resultShadow /= contribution;
                            resultLightDir /= contribution;
                        }
                        else
                        {
                            SampleSimpleSSGI(resultColor, resultLightDir, resultShadow, i.uv);
                        }

                        if (_aa_debug_edge_detect == 1)
                        {
                            return half4(1.0, 0.0, 0.0, 1.0);
                        }
                    }
                    else
                    {
                        SampleSimpleSSGI(resultColor, resultLightDir, resultShadow, i.uv);
                    }
                }
                else
                {
                    SampleSimpleSSGI(resultColor, resultLightDir, resultShadow, i.uv);
                }

                // 光照方向混合
                float3 ssgiColor = 0.0;
                if (_composite_lightDir_influence > 0.0)
                {
                    float lightReceiveDot = dot(localNormal, -resultLightDir);

                    float lambertA = saturate(
                        (lightReceiveDot - _light_direction_info_a.x)
                        / (_light_direction_info_a.y - _light_direction_info_a.x)
                    );
                    float lambertB = saturate(
                        (lightReceiveDot - _light_direction_info_b.x)
                        / (_light_direction_info_b.y - _light_direction_info_b.x)
                    ) * _light_direction_info_b.z;

                    lambertB *= lambertB;

                    float lambertShading = lerp(
                        lambertA,
                        lambertA * _light_direction_info_a.z + lambertB,
                        _composite_lightDir_normal_boost
                    );

                    ssgiColor = lerp(resultColor, resultColor * lambertShading, _composite_lightDir_influence);
                    lambertShading = lerp(1.0, lambertShading, _shadow_lambert_influence);
                    resultShadow = lerp(
                        resultShadow,
                        resultShadow * lambertShading * (1.0 + _composite_lightDir_influence),
                        _composite_lightDir_influence
                    );
                }
                else
                {
                    ssgiColor = resultColor;
                }

                // SSGI对象遮罩
                float shadowReceiveIntensity = 1.0;
                if (_use_ssgi_objects == 1)
                {
                    half4 ssgiObjectsColors = SAMPLE_TEXTURE2D(_YZ_SSGI_SSGIObjects, sampler_YZ_SSGI_SSGIObjects, i.uv);
                    ssgiColor *= ssgiObjectsColors.g;
                    shadowReceiveIntensity = ssgiObjectsColors.b;
                }

                // 能量限制
                float compMagSqr = dot(ssgiColor, ssgiColor);
                if (compMagSqr > _max_output_energy * _max_output_energy)
                {
                    ssgiColor = ssgiColor / sqrt(compMagSqr) * _max_output_energy;
                }

                // 自然饱和度
                if (_composite_gi_vibrance > 0.0)
                {
                    float lumMax = max(ssgiColor.r, max(ssgiColor.g, ssgiColor.b));
                    float lumMin = min(ssgiColor.r, min(ssgiColor.g, ssgiColor.b));
                    float diffLum = saturate((lumMax - lumMin) / lumMax);
                    ssgiColor = lerp(ssgiColor, ssgiColor * diffLum, _composite_gi_vibrance);
                }

                // 饱和度安全限制
                float ssgiLuminance = (ssgiColor.r + ssgiColor.g + ssgiColor.b) / 3.0;
                ssgiColor = max(ssgiColor * 0.25, lerp(ssgiLuminance, ssgiColor, _composite_gi_saturate));

                // 颜色与对比度
                ssgiColor *= _composite_color;
                ssgiColor = pow(ssgiColor, _composite_gi_contrast);

                // 阴影增强
                float occlusion = 1.0;
                float3 albedo = GetAlbedo(i.uv, localNormal, screenColor, aaMask, occlusion);
                float3 occludedScreenColor = screenColor;
                ssgiColor *= occlusion;

                if (resultShadow > 0.0 && _shadow_intensity > 1.0)
                {
                    float invShadow = resultShadow * shadowReceiveIntensity;
                    float shadow = 1.0 - saturate(pow(invShadow * (_shadow_intensity - 1.0), _shadow_boost_exp));
                    float3 shadowTintMask = lerp(_shadow_boost_tint, 1.0, shadow);
                    occludedScreenColor *= shadowTintMask;
                    albedo *= shadowTintMask;
                    ssgiColor *= shadow;
                }

                // 最终遮挡
                if (_composite_occlusion_intensity != 0.0)
                {
                    float minLum = saturate(min(screenColor.r, min(screenColor.g, screenColor.b)));
                    minLum = minLum * minLum * minLum * minLum * minLum * minLum;
                    occludedScreenColor =
                        lerp(
                            occludedScreenColor,
                            occludedScreenColor * minLum,
                            _composite_occlusion_intensity) * (1.0 + _composite_occlusion_intensity
                        );
                }

                // 最终混合
                float3 addativeScreenColor = max(0.0f, albedo * ssgiColor);
                half3 finalColor =
                    pow(occludedScreenColor + addativeScreenColor, _composite_final_contrast)
                    * _composite_final_intensity;
                float distanceMask = saturate((linearDepth - _ssgi_range_min) / (_ssgi_range_max - _ssgi_range_min));
                finalColor = lerp(finalColor, screenColor, distanceMask);

                // 调试
                if (_debug_motion_vectors == 1)
                {
                    finalColor = SAMPLE_TEXTURE2D(_MotionVectorTexture, sampler_MotionVectorTexture, i.uv).rgb;
                }
                if (_debug_albedo == 1)
                {
                    finalColor = albedo;
                }

                return half4(finalColor, 1.0f);
            }
            ENDHLSL
        }
    }
    FallBack Off
}