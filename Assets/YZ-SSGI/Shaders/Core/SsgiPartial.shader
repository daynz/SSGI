Shader "YZ_SSGI/YZ-SSGIPartial"
{
    Properties
    {
        _WorldPositions("_WorldPositions", 2D) = "white" {}
        _PrevWorldPositions("_PrevWorldPositions", 2D) = "black" {}
        _PrevSSGI("_PrevSSGI", 2D) = "black" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"
        }
        ZWrite Off
        ZTest Always
        Blend Off
        Cull Off
        LOD 100

        Pass
        {
            Name "MainGiCalculation"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "YZ-Ssgi.hlsl"

            CBUFFER_START(UnityPerMaterial)
                int _debug_reprojection;

                float _multiframe_cell_size;
                float _multiframe_energy_falloff;
                float _multiframe_dist;
                float _multiframe_shadow_compensate;
                int _multiframe_apply_multisample;
                float2 _rnd_pixel;
                float _ssgi_samples_hq;
                float _ssgi_samples_backfill;
                float _ssgi_samples_reduction;
                float2 _ssgi_res;

                float _edge_vignette;
                int _do_encode_lightDir;
                float _multi_sample_normal_distance;

                float _scan_base_range;
                float _scan_ratio_y;
                float _scan_noise;

                float _ssgi_range_max;
                float _scan_depth_threshold_factor;
                float _ssgi_intensity;

                float _max_light_attenuation;
                float _max_input_energy;
                float _frustum_pixel_size;
                float _light_falloff_distance;

                float _shadow_intensity;

                float _contact_shadow_range;
                float _casted_shadow_range;
                float _casted_shadow_intensity;
                float _casted_shadow_omni_dir;
                float _result_shadows_contrast;
                float _contact_shadow_soft_knee;
                float _casted_shadow_soft_knee;

                float _rayMarch_depth_bias;
                int _rayMarch_normal_depth_mipLevel;
                float _rayMarch_min_distance;
                float _rayMarch_max_distance;

                float _rayMarch_samples_hq;
                float _rayMarch_samples_backfill;

                float _rayMarch_contact_min_dist;
                float _rayMarch_casted_min_dist;

                float _skybox_influence;
                float _light_cast_dot_min;
                float _light_cast_dot_max;
                float _light_receive_dot_min;
                float _light_receive_dot_max;
                float _light_viewdir_boost;
                float3 _cam_world_forward;

                float _depth_cutoff_near;
                float _depth_cutoff_far;

                float _scanSize_distance_threshold;
                float _scanSize_distance_base_size;
                float _scanSize_distance_multiplier;
                float _scanSize_ortho;

                float _ssgi_fallback_direct_intensity;
                float _ssgi_fallback_direct_saturation;
                float _ssgi_fallback_direct_power;

                float4 _YZ_SSGI_LightCapture_ST;

            CBUFFER_END

            TEXTURE2D(_WorldPositions);
            TEXTURE2D(_PrevWorldPositions);
            TEXTURE2D(_PrevSSGI);
            TEXTURE2D(_YZ_SSGI_LightCapture);
            TEXTURE2D(_MotionVectorTexture);
            SAMPLER(sampler_PointClamp);

            // 光线步进：采样深度 & 厚度图，检测遮挡
            bool rayMarch(
                int samples,
                float2 uv,
                float lightDistance,
                float3 localWorldPos,
                float3 localWorldNormal,
                float localDepth,
                float3 envUVMipped,
                float envDepth,
                float depthBias,
                inout float3 blockedAtWorldPos,
                inout float blockedAtLerp
            )
            {
                int rayMarchSamples = clamp((int)(envUVMipped.z * samples), 2, 64);
                int blockedCount = 0;
                localDepth *= _rayMarch_depth_bias;

                // 步进增量预计算
                float depthLerpInc = rcp((float)rayMarchSamples);
                float depthLerpIncThird = depthLerpInc * 0.333333;
                float depthLerp = depthLerpInc;

                float2 nextThickness = 0.0;
                float2 prevUV = -1.0;

                [loop]
                for (int r = 1; r < rayMarchSamples; r++)
                {
                    // 距离曲线： cubic 衰减
                    float lerpCubic = depthLerp * depthLerp * depthLerp;
                    float lerpExp = lerp(depthLerp, lerpCubic, _rayMarch_cubic_distance_falloff);
                    lerpExp *= _rayMarch_shorten;

                    // 目标深度 + UV 计算
                    float depthToTest = lerp(localDepth, envDepth, lerpExp);
                    float2 rayUV = lerp(uv, envUVMipped.xy, lerpExp);

                    // 像素对齐（抗闪烁）
                    rayUV = round(rayUV * _ssgi_res) * rcp(_ssgi_res);

                    // UV 去重：跳过重复像素（性能优化）
                    if (abs(rayUV.x - prevUV.x) < 1e-6 && abs(rayUV.y - prevUV.y) < 1e-6)
                    {
                        depthLerp += depthLerpInc;
                        continue;
                    }
                    prevUV = rayUV;

                    // 下一阶段 UV
                    float2 nextUV = lerp(uv, envUVMipped.xy, lerpExp + depthLerpIncThird);

                    // 厚度图
                    float2 currentThickness = nextThickness;
                    nextThickness = SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_ThicknessMask, sampler_PointClamp, nextUV, 0).rg;

                    bool isHit = false;

                    // 厚度有效才进行深度检测（性能核心优化）
                    if (currentThickness.g > 0.0 && nextThickness.g > 0.0)
                    {
                        float thickness = min(currentThickness.r, nextThickness.r);

                        // 世界位置纹理
                        float4 wpSample = SAMPLE_TEXTURE2D_LOD(_WorldPositions, sampler_PointClamp, rayUV, 0);
                        float sampleDepth = wpSample.a;

                        // 深度区间判断
                        bool depthPass = (sampleDepth < depthToTest) && (thickness < 1e-6 || sampleDepth > depthToTest -
                            thickness);
                        if (depthPass)
                        {
                            // 法线方向距离判断
                            float normalDist = abs(dot(wpSample.xyz - localWorldPos, localWorldNormal));
                            if (normalDist > depthBias)
                            {
                                blockedCount++;
                                isHit = true;

                                // 满足最小命中数 → 快速返回
                                if (blockedCount >= _rayMarch_min_hit_count)
                                {
                                    blockedAtWorldPos = wpSample.xyz;
                                    blockedAtLerp = lerpExp;
                                    return true;
                                }
                            }
                        }
                    }

                    // 未命中 → 重置连续计数
                    blockedCount = isHit ? blockedCount : 0;
                    depthLerp += depthLerpInc;
                }

                return false;
            }

            // 最终GI结果编码函数：根据配置将颜色、方向、阴影编码为RGBA输出
            // color: 最终间接光照颜色
            // lightDir: 主入射方向
            // shadow: 最终阴影遮挡值
            float4 EncodeResult(float3 color, float3 lightDir, float shadow)
            {
                // 开启光照方向编码模式（节省带宽，将光照方向压缩进1个通道）
                if (_do_encode_lightDir == 1)
                {
                    return float4(
                        EncodeColorToFloat2(color), // RG: 压缩编码后的GI颜色（2通道存储RGB）
                        EncodeNormalToFloat(normalize(lightDir)), // B: 压缩编码后的光照方向（1通道存储3D法线）
                        max(0.0, shadow) // A: 阴影遮挡值（确保非负）
                    );
                }

                // 不编码方向：直接输出原始颜色 + 阴影（RGBA = RGB颜色 + A阴影）
                return float4(color, max(0.0, shadow));
            }

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _YZ_SSGI_LightCapture);
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                // 采样低精度法线与深度纹理
                float4 local_normal_and_depth = SAMPLE_TEXTURE2D_LOD(
                    _YZ_SSGI_Normals_LQ,
                    sampler_PointClamp,
                    uv,
                    _rayMarch_normal_depth_mipLevel
                );
                float local_depth = local_normal_and_depth.a;
                float3 local_world_normal = local_normal_and_depth.xyz;

                if (_multi_sample_normal_distance > 0)
                {
                    float2 pixel_size = rcp(_ssgi_res);
                    float2 pixel_size2 = pixel_size * _multi_sample_normal_distance;

                    local_world_normal += SAMPLE_TEXTURE2D_LOD(
                            _YZ_SSGI_Normals_LQ,
                            sampler_PointClamp,
                            uv + float2(-pixel_size2.x, pixel_size2.y),
                            _rayMarch_normal_depth_mipLevel)
                    .rgb;
                    local_world_normal += SAMPLE_TEXTURE2D_LOD(
                            _YZ_SSGI_Normals_LQ,
                            sampler_PointClamp,
                            uv + float2(pixel_size2.x, pixel_size2.y),
                            _rayMarch_normal_depth_mipLevel)
                    .rgb;
                    local_world_normal += SAMPLE_TEXTURE2D_LOD(
                            _YZ_SSGI_Normals_LQ,
                            sampler_PointClamp,
                            uv + float2(-pixel_size2.x, -pixel_size2.y),
                            _rayMarch_normal_depth_mipLevel)
                    .rgb;
                    local_world_normal += SAMPLE_TEXTURE2D_LOD(
                            _YZ_SSGI_Normals_LQ,
                            sampler_PointClamp,
                            uv + float2(pixel_size2.x, -pixel_size2.y),
                            _rayMarch_normal_depth_mipLevel)
                    .rgb;
                    local_world_normal = normalize(local_world_normal);
                }

                // 跳过天空盒与远景：深度超过最大有效范围直接返回空
                if (local_depth > min(_ProjectionParams.z * 0.95, _ssgi_range_max))
                    return 0.0;

                // 获取当前像素世界空间位置
                float3 localWorldPos = SAMPLE_TEXTURE2D(_WorldPositions, sampler_PointClamp, uv).rgb;

                bool requires_backfill = false;
                float2 pixel_size = rcp(_ssgi_res);

                // 预计算光照范围参数
                float lightCastRange = _light_cast_dot_max - _light_cast_dot_min;
                float lightReceiveRange = _light_receive_dot_max - _light_receive_dot_min;
                float nearCamRange = _depth_cutoff_far - _depth_cutoff_near;
                float maxEnergySqr = _max_input_energy * _max_input_energy;

                // 输出结果初始化
                float3 resultColor = 0;
                float3 resultLightDir = 0;
                float totalContribution = 0;
                float contactShadows = 0;
                float lightWithShadows = 0;
                float lightNoShadows = 0;

                // 根据深度动态调整采样范围
                float depthScale = 1.0;
                if (unity_OrthoParams.w == 0)
                {
                    if (local_depth > _scanSize_distance_threshold)
                        depthScale = _scanSize_distance_base_size / (local_depth * _scanSize_distance_multiplier);
                }
                else
                {
                    depthScale = _scanSize_ortho;
                }

                // 根据是否需要回填，选择采样数量
                float samples = requires_backfill ? _ssgi_samples_backfill : _ssgi_samples_hq;
                if (_debug_reprojection && requires_backfill)
                    return EncodeResult(float3(1, 0, 0), 0, 0);

                // 主采样循环：对周围区域进行采样
                [loop]
                for (float y = 0; y < samples; y++)
                {
                    float gaussY = sin(y / samples * PI);
                    float offsetY = (y * 2 - samples) / samples * _scan_ratio_y * _scan_base_range;

                    [loop]
                    for (float x = 0; x < samples; x++)
                    {
                        float gaussX = sin(x / samples * PI);
                        float uvLerp = 1 - min(gaussX, gaussY);
                        float3 envUV = float3(
                            (x * 2 - samples) / samples * _scan_base_range,
                            offsetY, uvLerp
                        );

                        // 随机抖动：减少噪点与摩尔纹
                        float2 noiseUV = uv + envUV.xy;
                        float2 noise = float2(
                            (frac(sin(dot(noiseUV, float2(-67.3634, 78.233))) * 4758.7896) - 0.5) * 2,
                            (frac(sin(dot(noiseUV, float2(12.9898, -78.233))) * 3758.123) - 0.5) * 2
                        ) * _scan_noise;
                        envUV.xy += noise;
                        envUV.xy *= depthScale;
                        envUV.xy += uv;

                        // 跳过屏幕外的UV
                        if (any(envUV.xy < 0) || any(envUV.xy > 1)) continue;

                        // 像素对齐：避免亚像素偏移造成闪烁
                        envUV.xy = round(envUV.xy * _ssgi_res) * rcp(_ssgi_res);
                        float2 sampleUV = envUV.xy;

                        // 采样场景颜色捕获纹理
                        float4 capColor = SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_LightCapture, sampler_PointClamp, sampleUV, 0);
                        float3 color = capColor.rgb;
                        if (!any(color)) continue;

                        // 判断是否为全向光源（负数标记）
                        bool omni = color.r < 0 || color.g < 0 || color.b < 0;
                        if (omni) color = -color;

                        // 当前采样贡献值
                        float contrib = 1.0 - uvLerp * uvLerp * uvLerp * depthScale;
                        totalContribution += contrib;

                        // 采样环境像素的法线与深度
                        float4 envNormalDepth =
                            SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_Normals_LQ, sampler_PointClamp, sampleUV, 0);
                        float3 envNrm = envNormalDepth.xyz;
                        float envDpt = envNormalDepth.a;

                        // 环境深度过远，判定为天空盒，只叠加环境光
                        if (envDpt > local_depth * _scan_depth_threshold_factor)
                        {
                            resultColor += color * (_skybox_influence / (samples * samples));
                            continue;
                        }

                        // 近相机深度遮罩：避免过近像素产生错误光照
                        float nearMask = 1.0;
                        if (envDpt < _depth_cutoff_far)
                        {
                            nearMask = saturate((envDpt - _depth_cutoff_near) / nearCamRange);
                            totalContribution -= contrib * (1 - nearMask) * 0.5;
                            if (nearMask < 0.001) continue;
                        }

                        // 计算光线方向：环境像素 → 当前像素
                        float3 envPos = SAMPLE_TEXTURE2D_LOD(_WorldPositions, sampler_PointClamp, sampleUV, 0).rgb;
                        float3 lightVec = localWorldPos - envPos;
                        float dist = length(lightVec);
                        if (dist < 0.01) continue;
                        float3 lightDir = lightVec / dist;

                        // 同向平面跳过：避免自发光
                        if (!omni && _light_cast_dot_min <= 0 && dot(envNrm, local_world_normal) > 0.9)
                            continue;

                        // 光照接收：兰伯特模型
                        float receiveDot = -dot(lightDir, local_world_normal);
                        float lambert = saturate((receiveDot - _light_receive_dot_min) / lightReceiveRange);
                        if (lambert < 0.001) continue;

                        // 光线发射方向遮罩
                        float castMask = 1.0;
                        if (!omni)
                            castMask = saturate((dot(lightDir, envNrm) - _light_cast_dot_min) / lightCastRange);

                        // 边缘渐晕：边缘区域光照衰减
                        float vignette = 1.0;
                        if (_edge_vignette > 0)
                        {
                            vignette = min(vignette, sampleUV.x / _edge_vignette);
                            vignette = min(vignette, sampleUV.y / _edge_vignette);
                            vignette = min(vignette, (1 - sampleUV.x) / _edge_vignette);
                            vignette = min(vignette, (1 - sampleUV.y) / _edge_vignette);
                        }

                        // 像素强度：透视相机需要根据深度修正
                        float pixelIntensity = unity_OrthoParams.w == 0 ? (1 + envDpt * _frustum_pixel_size) : 1.0;

                        // 光线步进：检测遮挡（阴影）
                        bool blocked = false;
                        float hitLerp = 0.0;
                        bool skipRM = omni && dot(lightDir, envNrm) < 0.1;

                        if (!skipRM && _shadow_intensity > 0 && local_depth < _rayMarch_max_distance)
                        {
                            float depthBias = lerp(
                                _rayMarch_surface_depth_bias_min,
                                _rayMarch_surface_depth_bias_max,
                                saturate(receiveDot)
                            );
                            int rmSamples = requires_backfill
                                                ? (int)_rayMarch_samples_backfill
                                                : (int)_rayMarch_samples_hq;
                            float3 hitPos = 0;

                            // 执行光线步进
                            if (rayMarch(
                                rmSamples, uv, dist, localWorldPos,
                                local_world_normal, local_depth, envUV,
                                envDpt, depthBias, hitPos, hitLerp))
                            {
                                float rayDist = length(hitPos - localWorldPos);
                                if (dist > _rayMarch_casted_min_dist)
                                {
                                    blocked = true;

                                    // 计算接触阴影
                                    if (rayDist > _rayMarch_contact_min_dist && rayDist < _contact_shadow_range)
                                    {
                                        float cShadow = 1 - saturate(rayDist / _contact_shadow_range);
                                        contactShadows = max(contactShadows, cShadow * cShadow);
                                    }
                                }
                            }
                        }

                        // 光照混合与阴影计算
                        float mask = contrib * vignette * nearMask * castMask;
                        if (mask > 0.001)
                        {
                            // 能量钳制：防止颜色过亮
                            float magSqr = dot(color, color);
                            if (magSqr > maxEnergySqr)
                                color = color * rsqrt(magSqr) * _max_input_energy;

                            // 光照衰减
                            float attenuation = min(_max_light_attenuation, _light_falloff_distance / dist);
                            float intensity = pixelIntensity * mask * lambert * attenuation;
                            float shadowIntensity = intensity;

                            lightNoShadows += intensity;

                            // 被遮挡，计算阴影衰减
                            if (blocked)
                            {
                                float falloff = 1 - pow(saturate(dist / _casted_shadow_range), 5);
                                float lum = saturate(max(max(color.r, color.g), color.b));
                                lum = lerp(lum, 1, _casted_shadow_omni_dir);
                                shadowIntensity -= (1 - hitLerp) * intensity * lum * falloff;
                                intensity *= 1 - min(1.0, _shadow_intensity);
                            }

                            lightWithShadows += shadowIntensity;
                            resultColor += color * intensity;
                            resultLightDir += lightDir;
                        }
                    }
                }

                // 阴影合并与后处理
                float castShadow = saturate(lightNoShadows - lightWithShadows);
                if (totalContribution > 0.1)
                {
                    resultColor /= totalContribution;
                    castShadow /= totalContribution;
                }
                else
                {
                    resultColor = 0.0;
                }
                return float4(resultColor, castShadow);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Reprojection"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "YZ-Ssgi.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _multiframe_dist;
                float2 _ssgi_res;
                int _do_encode_lightDir;
            CBUFFER_END

            TEXTURE2D(_PrevSSGI);
            TEXTURE2D(_PrevWorldPositions);
            TEXTURE2D(_MotionVectorTexture);
            TEXTURE2D(_WorldPositions);
            SAMPLER(sampler_PointClamp);

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                return o;
            }

            // 采样上一帧的重投影 GI（多帧累积）
            void SampleReprojectedGI(
                float2 uv,
                float3 localWorldPos,
                float localDepth,
                inout float3 color,
                inout float3 lightDir,
                inout float shadow,
                inout bool didFindGI,
                float falloff
            )
            {
                // 高效 UV 范围判断（分支优化，GPU 更友好）
                if (any(uv < 0.0) || any(uv > 1.0))
                    return;

                // 上一帧世界位置
                float3 prevWorldPos = SAMPLE_TEXTURE2D(_PrevWorldPositions, sampler_PointClamp, uv).rgb;
                float3 diffVec = prevWorldPos - localWorldPos;

                // 距离判断优化：平方比较，避免开方
                float distSqr = dot(diffVec, diffVec);
                float distThreshold = _multiframe_dist * localDepth;
                float distThresholdSqr = distThreshold * distThreshold;

                if (distSqr < distThresholdSqr)
                {
                    // 上一帧 GI 结果
                    float4 giSample = SAMPLE_TEXTURE2D(_PrevSSGI, sampler_PointClamp, uv);
                    didFindGI = true;

                    float3 decodedColor;
                    float3 decodedDir = 0.0;

                    // 分支优化：静态分支 [branch] 提升性能
                    [branch]
                    if (_do_encode_lightDir == 1)
                    {
                        decodedColor = DecodeFloat2ToColor(giSample.rg) * falloff;
                        decodedDir = DecodeFloatToNormal(giSample.b) * falloff;
                    }
                    else
                    {
                        decodedColor = giSample.rgb * falloff;
                    }

                    // 亮度比较：只保留更亮的 GI（原逻辑）
                    if (dot(decodedColor, 1.0) > dot(color, 1.0))
                    {
                        color = decodedColor;
                        lightDir = decodedDir;
                    }

                    // 阴影取最大值（原逻辑）
                    shadow = max(shadow, giSample.a * falloff);
                }
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float3 worldPos = SAMPLE_TEXTURE2D(_WorldPositions, sampler_PointClamp, uv).rgb;
                float depth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_PointClamp, uv).a;
                float2 motionUV = uv - SAMPLE_TEXTURE2D(_MotionVectorTexture, sampler_PointClamp, uv).xy;

                float3 color = 0;
                float3 dir = 0;
                float shadow = 0;
                bool found = false;

                SampleReprojectedGI(motionUV, worldPos, depth, color, dir, shadow, found, 1.0);
                return float4(color, shadow);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowProcess"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "YZ-Ssgi.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _result_shadows_contrast;
                float _contact_shadow_soft_knee;
                float _casted_shadow_soft_knee;
                float _rayMarch_min_distance;
                float _rayMarch_max_distance;
                float _casted_shadow_intensity;
                float2 _ssgi_res;
            CBUFFER_END

            TEXTURE2D(_MainGI);
            TEXTURE2D(_WorldPositions);
            SAMPLER(sampler_PointClamp);

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float4 main = SAMPLE_TEXTURE2D(_MainGI, sampler_PointClamp, uv);
                float depth = SAMPLE_TEXTURE2D(_WorldPositions, sampler_PointClamp, uv).a;

                float shadow = main.a;
                shadow = saturate(shadow * (1 + _result_shadows_contrast) - _result_shadows_contrast);
                shadow = min(shadow, 1 - _casted_shadow_soft_knee);

                float distNorm = saturate(
                    (depth - _rayMarch_min_distance) / (_rayMarch_max_distance - _rayMarch_min_distance));
                shadow *= saturate(1 - distNorm);

                return float4(main.rgb, shadow);
            }
            ENDHLSL
        }

        Pass
        {
            Name "FinalComposite"
            ZWrite Off
            ZTest Always
            Blend Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "YZ-Ssgi.hlsl"

            CBUFFER_START(UnityPerMaterial)
                int _debug_reprojection;
                int _do_encode_lightDir;
                float _ssgi_intensity;
                float _multiframe_energy_falloff;
                float _multiframe_cell_size;
                float2 _rnd_pixel;
                float2 _ssgi_res;
                float _multiframe_dist;
                int _multiframe_apply_multisample;
                float _ssgi_fallback_direct_intensity;
                float _ssgi_fallback_direct_saturation;
                float _ssgi_fallback_direct_power;
            CBUFFER_END

            TEXTURE2D(_ProcessedGI);
            TEXTURE2D(_ReprojectedGI);
            TEXTURE2D(_WorldPositions);
            TEXTURE2D(_MotionVectorTexture);
            TEXTURE2D(_PrevWorldPositions);
            TEXTURE2D(_PrevSSGI);
            SAMPLER(sampler_PointClamp);

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            // 采样上一帧的重投影 GI（多帧累积）
            void SampleReprojectedGI(
                float2 uv,
                float3 localWorldPos,
                float localDepth,
                inout float3 color,
                inout float3 lightDir,
                inout float shadow,
                inout bool didFindGI,
                float falloff
            )
            {
                // 高效 UV 范围判断（分支优化，GPU 更友好）
                if (any(uv < 0.0) || any(uv > 1.0))
                    return;

                // 上一帧世界位置
                float3 prevWorldPos = SAMPLE_TEXTURE2D(_PrevWorldPositions, sampler_PointClamp, uv).rgb;
                float3 diffVec = prevWorldPos - localWorldPos;

                // 距离判断优化：平方比较，避免开方
                float distSqr = dot(diffVec, diffVec);
                float distThreshold = _multiframe_dist * localDepth;
                float distThresholdSqr = distThreshold * distThreshold;

                if (distSqr < distThresholdSqr)
                {
                    // 上一帧 GI 结果
                    float4 giSample = SAMPLE_TEXTURE2D(_PrevSSGI, sampler_PointClamp, uv);
                    didFindGI = true;

                    float3 decodedColor;
                    float3 decodedDir = 0.0;

                    // 分支优化：静态分支 [branch] 提升性能
                    [branch]
                    if (_do_encode_lightDir == 1)
                    {
                        decodedColor = DecodeFloat2ToColor(giSample.rg) * falloff;
                        decodedDir = DecodeFloatToNormal(giSample.b) * falloff;
                    }
                    else
                    {
                        decodedColor = giSample.rgb * falloff;
                    }

                    // 亮度比较：只保留更亮的 GI（原逻辑）
                    if (dot(decodedColor, 1.0) > dot(color, 1.0))
                    {
                        color = decodedColor;
                        lightDir = decodedDir;
                    }

                    // 阴影取最大值（原逻辑）
                    shadow = max(shadow, giSample.a * falloff);
                }
            }

            // 最终GI结果编码函数：根据配置将颜色、方向、阴影编码为RGBA输出
            // color: 最终间接光照颜色
            // lightDir: 主入射方向
            // shadow: 最终阴影遮挡值
            float4 EncodeResult(float3 color, float3 lightDir, float shadow)
            {
                // 开启光照方向编码模式（节省带宽，将光照方向压缩进1个通道）
                if (_do_encode_lightDir == 1)
                {
                    return float4(
                        EncodeColorToFloat2(color), // RG: 压缩编码后的GI颜色（2通道存储RGB）
                        EncodeNormalToFloat(normalize(lightDir)), // B: 压缩编码后的光照方向（1通道存储3D法线）
                        max(0.0, shadow) // A: 阴影遮挡值（确保非负）
                    );
                }

                // 不编码方向：直接输出原始颜色 + 阴影（RGBA = RGB颜色 + A阴影）
                return float4(color, max(0.0, shadow));
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float local_depth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_PointClamp, uv).a;
                float3 localWorldPos = SAMPLE_TEXTURE2D(_WorldPositions, sampler_PointClamp, uv).rgb;
                float2 pixel_size = rcp(_ssgi_res);
                bool requires_backfill = false;

                if (_multiframe_cell_size > 0)
                {
                    float pixelX = round(uv.x * _ssgi_res.x);
                    float pixelY = round(uv.y * _ssgi_res.y);

                    bool cycleX = fmod(pixelX + _rnd_pixel.x, _multiframe_cell_size) != 0.0;
                    bool cycleY = fmod(pixelY + _rnd_pixel.y, _multiframe_cell_size) != 0.0;

                    if (cycleX || cycleY)
                    {
                        requires_backfill = true;
                        float2 motionUV = uv - SAMPLE_TEXTURE2D(_MotionVectorTexture, sampler_PointClamp, uv).xy;

                        float3 reprojected_color = 0.0;
                        float3 reprojected_dir = 0.0;
                        float reprojected_shadow = 0.0;
                        bool did_find_gi = false;

                        SampleReprojectedGI(
                            motionUV, localWorldPos,
                            local_depth, reprojected_color,
                            reprojected_dir, reprojected_shadow,
                            did_find_gi, 1.0
                        );

                        if (_multiframe_apply_multisample == 1 && did_find_gi)
                        {
                            #define SAMPLE_REPROJ(offset, fall) SampleReprojectedGI(motionUV + offset, localWorldPos, local_depth, reprojected_color, reprojected_dir, reprojected_shadow, did_find_gi, fall)
                            SAMPLE_REPROJ(float2(pixel_size.x, pixel_size.y), 0.4);
                            SAMPLE_REPROJ(float2(-pixel_size.x, pixel_size.y), 0.4);
                            SAMPLE_REPROJ(float2(pixel_size.x, -pixel_size.y), 0.4);
                            SAMPLE_REPROJ(float2(-pixel_size.x, -pixel_size.y), 0.4);
                            SAMPLE_REPROJ(float2(-pixel_size.x, 0), 0.6);
                            SAMPLE_REPROJ(float2(pixel_size.x, 0), 0.6);
                            SAMPLE_REPROJ(float2(0, -pixel_size.y), 0.6);
                            SAMPLE_REPROJ(float2(0, pixel_size.y), 0.6);
                            #undef SAMPLE_REPROJ
                        }

                        if (did_find_gi)
                        {
                            return EncodeResult(
                                reprojected_color * _multiframe_energy_falloff,
                                reprojected_dir,
                                reprojected_shadow * _multiframe_energy_falloff
                            );
                        }
                    }
                }
                
                float4 main = SAMPLE_TEXTURE2D(_ProcessedGI, sampler_PointClamp, uv);
                float4 repro = SAMPLE_TEXTURE2D(_ReprojectedGI, sampler_PointClamp, uv);

                float3 finalColor = main.rgb * _ssgi_intensity;
                float finalShadow = max(main.a, repro.a);

                // 反射探针补光
                if (_ssgi_fallback_direct_intensity > 0)
                {
                    float3 nrm = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_PointClamp, uv).rgb;
                    float3 refColor, refDir;
                    SampleReflectionProbes(refColor, refDir, localWorldPos, nrm, uv,
                                           _ssgi_fallback_direct_intensity, _ssgi_fallback_direct_saturation,
                                           _ssgi_fallback_direct_power);
                    refColor *= saturate(1 - finalShadow);
                    finalColor = max(finalColor, refColor);
                }

                return EncodeResult(finalColor, 0, finalShadow);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}