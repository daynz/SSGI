#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// 【模块1：相机深度/法线纹理】
TEXTURE2D(_CameraNormalsTexture);
SAMPLER(sampler_CameraNormalsTexture);
float4 _CameraNormalsTexture_ST;

// 【模块2：SSGI 屏幕捕获纹理】
TEXTURE2D(_YZ_SSGI_ScreenCapture);
SAMPLER(sampler_YZ_SSGI_ScreenCapture);
float4 _YZ_SSGI_ScreenCapture_ST;

TEXTURE2D(_YZ_SSGI_ThicknessMask);
SAMPLER(sampler_YZ_SSGI_ThicknessMask);
float4 _YZ_SSGI_ThicknessMask_ST;

// 【模块3：GBuffer 延迟渲染纹理】
TEXTURE2D(_GBuffer0);
SAMPLER(sampler_GBuffer0);
float4 _GBuffer0_ST;

TEXTURE2D(_GBuffer1);
SAMPLER(sampler_GBuffer1);
float4 _GBuffer1_ST;

// 【模块4：SSGI 法线纹理（高低级）】
TEXTURE2D(_YZ_SSGI_Normals_HQ);
SAMPLER(sampler_YZ_SSGI_Normals_HQ);
float4 _YZ_SSGI_Normals_HQ_ST;

TEXTURE2D(_YZ_SSGI_Normals_LQ);
SAMPLER(sampler_YZ_SSGI_Normals_LQ);
float4 _YZ_SSGI_Normals_LQ_ST;

// 【模块5：渲染路径开关】
int _use_deferred; // 是否使用延迟渲染

// 【模块6：正向渲染 反照率(Albedo) 增强】
float _forward_albedo_contrast; // 对比度
float _forward_albedo_subtract_fog; // 雾色扣除
float _forward_albedo_subtract_sky; // 天空色扣除
float3 _deferred_specular_tint; // 延迟渲染高光颜色

float _albedo_min_whiteness; // 反照率最小白度
float _albedo_boost; // 反照率增强强度
float _albedo_boost_mipLevel; // 增强使用的Mip层级

// 【模块7：反射探针 全局参数】
int _ssgi_refProbe_count; // 反射探针数量
float _ssgi_refProbe_mip; // 探针Mip
float _ssgi_refProbe_falloff; // 探针边缘衰减
float _ssgi_refProbe_realtime_intensity; // 实时探针强度
float _ssgi_refProbe_realtime_saturation; // 实时探针饱和度
float _ssgi_refProbe_realtime_power; // 实时探针伽马
float _ssgi_refProbe_rayMarch_samples; // 探针遮挡 march 步数

// 【模块8：光线步进 公共参数】
float _rayMarch_cubic_distance_falloff; // 距离曲线
float _rayMarch_shorten; // 步进距离缩短
int _rayMarch_min_hit_count; // 最小遮挡计数
float _rayMarch_surface_depth_bias_min; // 深度偏移最小
float _rayMarch_surface_depth_bias_max; // 深度偏移最大

// 【模块9：最多支持 8 个反射探针 数据】
TEXTURECUBE(_ssgi_refProbe_texture_0);
SAMPLER(sampler_ssgi_refProbe_texture_0);
float4 _ssgi_refProbe_texture_0_ST;
float3 _ssgi_refProbe_center_0;
float3 _ssgi_refProbe_source_0;
float3 _ssgi_refProbe_extents_0;
float4 _ssgi_refProbe_params_0;
float4 _ssgi_refProbe_rayInfo_0;

TEXTURECUBE(_ssgi_refProbe_texture_1);
SAMPLER(sampler_ssgi_refProbe_texture_1);
float4 _ssgi_refProbe_texture_1_ST;
float3 _ssgi_refProbe_center_1;
float3 _ssgi_refProbe_source_1;
float3 _ssgi_refProbe_extents_1;
float4 _ssgi_refProbe_params_1;
float4 _ssgi_refProbe_rayInfo_1;

TEXTURECUBE(_ssgi_refProbe_texture_2);
SAMPLER(sampler_ssgi_refProbe_texture_2);
float4 _ssgi_refProbe_texture_2_ST;
float3 _ssgi_refProbe_center_2;
float3 _ssgi_refProbe_source_2;
float3 _ssgi_refProbe_extents_2;
float4 _ssgi_refProbe_params_2;
float4 _ssgi_refProbe_rayInfo_2;

TEXTURECUBE(_ssgi_refProbe_texture_3);
SAMPLER(sampler_ssgi_refProbe_texture_3);
float4 _ssgi_refProbe_texture_3_ST;
float3 _ssgi_refProbe_center_3;
float3 _ssgi_refProbe_source_3;
float3 _ssgi_refProbe_extents_3;
float4 _ssgi_refProbe_params_3;
float4 _ssgi_refProbe_rayInfo_3;

TEXTURECUBE(_ssgi_refProbe_texture_4);
SAMPLER(sampler_ssgi_refProbe_texture_4);
float4 _ssgi_refProbe_texture_4_ST;
float3 _ssgi_refProbe_center_4;
float3 _ssgi_refProbe_source_4;
float3 _ssgi_refProbe_extents_4;
float4 _ssgi_refProbe_params_4;
float4 _ssgi_refProbe_rayInfo_4;

TEXTURECUBE(_ssgi_refProbe_texture_5);
SAMPLER(sampler_ssgi_refProbe_texture_5);
float4 _ssgi_refProbe_texture_5_ST;
float3 _ssgi_refProbe_center_5;
float3 _ssgi_refProbe_source_5;
float3 _ssgi_refProbe_extents_5;
float4 _ssgi_refProbe_params_5;
float4 _ssgi_refProbe_rayInfo_5;

TEXTURECUBE(_ssgi_refProbe_texture_6);
SAMPLER(sampler_ssgi_refProbe_texture_6);
float4 _ssgi_refProbe_texture_6_ST;
float3 _ssgi_refProbe_center_6;
float3 _ssgi_refProbe_source_6;
float3 _ssgi_refProbe_extents_6;
float4 _ssgi_refProbe_params_6;
float4 _ssgi_refProbe_rayInfo_6;

TEXTURECUBE(_ssgi_refProbe_texture_7);
SAMPLER(sampler_ssgi_refProbe_texture_7);
float4 _ssgi_refProbe_texture_7_ST;
float3 _ssgi_refProbe_center_7;
float3 _ssgi_refProbe_source_7;
float3 _ssgi_refProbe_extents_7;
float4 _ssgi_refProbe_params_7;
float4 _ssgi_refProbe_rayInfo_7;

// ======================================================
// 【工具函数】符号判断
// 解决内置 sign(0) 返回 0 的问题，确保永远返回 1 或 -1
// ======================================================
float SignBinary(float value)
{
    return value >= 0.0 ? 1.0 : -1.0;
}

// ======================================================
// 【URP 法线采样】从相机法线纹理采样并解包世界空间法线
// ======================================================
half3 SampleCameraNormalsTexture(float2 uv)
{
    // URP14 标准采样
    float4 normals = SAMPLE_TEXTURE2D(_CameraNormalsTexture, sampler_CameraNormalsTexture, uv);

    #if defined(_GBUFFER_NORMALS_OCT)
    // URP 延迟渲染使用 OCT 法线压缩
    half2 remappedOctNormalWS = Unpack888ToFloat2(normals.xyz);
    half2 octNormalWS = remappedOctNormalWS.xy * 2.0h - 1.0h;
    return half3(UnpackNormalOctQuadEncode(octNormalWS));
    #else
    // 正向渲染直接返回法线
    return normals.rgb;
    #endif
}

// ======================================================
// 【色彩空间】RGB 转 HSV
// ======================================================
float3 RGBToHSV(float3 c)
{
    float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
    float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
    float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
    float d = q.x - min(q.w, q.y);
    float e = 1.0e-10;
    return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
}

// ======================================================
// 【色彩空间】HSV 转 RGB
// ======================================================
float3 HSVToRGB(float3 c)
{
    float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
    float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
    return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
}

// ======================================================
// 【数据压缩】将法线编码为单个 float（用于节省带宽）
// ======================================================
float EncodeNormalToFloat(float3 normal)
{
    if (!any(normal))
        return -1.0;

    float x01 = (normal.x + 1.0) / 2.0;
    float y01 = (normal.y + 1.0) / 2.0;
    float stacked = floor(x01 * 2046.0) + y01 + 1.0;
    return stacked * SignBinary(normal.z);
}

// ======================================================
// 【数据解压缩】从单个 float 还原法线
// ======================================================
float3 DecodeFloatToNormal(float value)
{
    if (value == -1.0)
        return float3(0.0, 0.0, 0.0);

    float absAlpha = abs(value);
    float x01 = floor(absAlpha - 1.0) / 2046.0;
    float y01 = frac(absAlpha);

    float x = (x01 * 2.0) - 1.0;
    float y = (y01 * 2.0) - 1.0;

    float3 normal = normalize(
        float3(x, y, sqrt(abs(1.0 - x * x - y * y)) * SignBinary(value))
    );
    if (!isnan(normal.x) && !isnan(normal.y) && !isnan(normal.z))
        return normal;

    return 0.0;
}

// ======================================================
// 【数据压缩】将颜色编码为 float2（用于节省带宽）
// ======================================================
float2 EncodeColorToFloat2(float3 value)
{
    float lum = length(value);
    if (lum == 0.0f)
        return 0.0f;

    value /= lum;

    // 纯绿色特殊处理，避免解码错误
    if (value.x == 0.0 && value.z == 0.0)
        lum = -lum;

    return float2(floor(value.x * 2046.0) + value.y + 1.0, lum);
}

// ======================================================
// 【数据解压缩】从 float2 还原颜色
// ======================================================
float3 DecodeFloat2ToColor(float2 value)
{
    if (!any(value))
        return 0.0;

    // 纯绿色特殊处理
    if (value.y < 0.0)
        return float3(0.0, -value.y, 0.0);

    float x = floor(value.x - 1.0) / 2046.0;
    float y = frac(value.x);
    return normalize(float3(x, y, sqrt(abs(1.0 - x * x - y * y)))) * value.y;
}

// ======================================================
// 【反射探针】采样单个反射探针（带遮挡、边缘衰减、光线步进）
// ======================================================
void SampleReflectionProbe(
    TEXTURECUBE(refSampler), SAMPLER(sampler_refSampler),
    float3 refCenter, float3 refSource, float3 refExtents,
    float4 refParams, float4 refrayInfo, float2 uv,
    float3 worldPos, float3 worldNormal,
    inout float3 resultColor, inout float3 resultLightDir, inout float contribution
)
{
    // 范围剔除：不在探针盒内直接返回
    float3 diffVecAbs = abs(worldPos - refCenter);
    if (diffVecAbs.x > refExtents.x || diffVecAbs.y > refExtents.y || diffVecAbs.z > refExtents.z)
        return;

    contribution++;

    // 探针边缘衰减
    float maxDistance = min(min(refExtents.x * _ssgi_refProbe_falloff, refExtents.y * _ssgi_refProbe_falloff),
                            refExtents.z * _ssgi_refProbe_falloff);
    float edgeDistance = min(min(refExtents.x - diffVecAbs.x, refExtents.y - diffVecAbs.y),
                             refExtents.z - diffVecAbs.z);
    float fade = saturate(edgeDistance / maxDistance);

    // =========================
    // 光线步进 计算遮挡
    // =========================
    if (_ssgi_refProbe_rayMarch_samples > 0)
    {
        float depthLerpInc = 1.0 / (float)_ssgi_refProbe_rayMarch_samples;
        float depthLerp = depthLerpInc;
        float depthBias = (_rayMarch_surface_depth_bias_min + _rayMarch_surface_depth_bias_max) * 0.5;

        float4 normalsDepth = SAMPLE_TEXTURE2D(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ, uv);
        int blockedCount = 0;

        [loop]
        for (int r = 1; r < _ssgi_refProbe_rayMarch_samples; r++)
        {
            float lerpExp = lerp(depthLerp, depthLerp * depthLerp * depthLerp, _rayMarch_cubic_distance_falloff);
            lerpExp *= _rayMarch_shorten;

            float depthToTest = lerp(normalsDepth.a, refrayInfo.z, lerpExp);
            float2 depthTestUV = lerp(uv, refrayInfo.xy, lerpExp);

            // 厚度图 + 深度测试
            float4 thicknessMask = SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_ThicknessMask, sampler_YZ_SSGI_ThicknessMask,
                                                        depthTestUV, 0);
            if (thicknessMask.g != 0.0)
            {
                float4 rayMarchNormalsDepth = SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_Normals_LQ, sampler_YZ_SSGI_Normals_LQ,
                                                                   depthTestUV, 0);
                if (rayMarchNormalsDepth.a < depthToTest && rayMarchNormalsDepth.a > depthToTest - thicknessMask.r)
                {
                    blockedCount++;
                    if (blockedCount >= _rayMarch_min_hit_count)
                        return;
                }
            }
            depthLerp += depthLerpInc;
        }
    }

    // =========================
    // 采样探针颜色（URP14 标准）
    // =========================
    float3 color = SAMPLE_TEXTURECUBE_LOD(refSampler, sampler_refSampler, worldNormal, _ssgi_refProbe_mip * fade).rgb;

    // 实时探针颜色调整
    if (refParams.z == 0.0)
    {
        color = pow(color, _ssgi_refProbe_realtime_power);
        color *= _ssgi_refProbe_realtime_intensity;

        float lum = (color.r + color.g + color.b) * 0.33333;
        color = lerp(lum, color, _ssgi_refProbe_realtime_saturation);
    }

    resultColor += color * fade * refParams.x;
    resultLightDir += normalize(worldPos - refSource);
}

// ======================================================
// 【反射探针】批量采样最多 8 个反射探针
// ======================================================
void SampleReflectionProbes(
    out float3 resultColor,
    out float3 resultLightDir,
    float3 worldPos,
    float3 worldNormal,
    float2 uv,
    float intensity,
    float saturation,
    float exp
)
{
    resultColor = 0.0;
    resultLightDir = 0.0;
    float contribution = 0.0;

    if (_ssgi_refProbe_count > 0)
        SampleReflectionProbe(_ssgi_refProbe_texture_0, sampler_ssgi_refProbe_texture_0, _ssgi_refProbe_center_0,
                              _ssgi_refProbe_source_0, _ssgi_refProbe_extents_0, _ssgi_refProbe_params_0,
                              _ssgi_refProbe_rayInfo_0, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 1)
        SampleReflectionProbe(_ssgi_refProbe_texture_1, sampler_ssgi_refProbe_texture_1, _ssgi_refProbe_center_1,
                              _ssgi_refProbe_source_1, _ssgi_refProbe_extents_1, _ssgi_refProbe_params_1,
                              _ssgi_refProbe_rayInfo_1, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 2)
        SampleReflectionProbe(_ssgi_refProbe_texture_2, sampler_ssgi_refProbe_texture_2, _ssgi_refProbe_center_2,
                              _ssgi_refProbe_source_2, _ssgi_refProbe_extents_2, _ssgi_refProbe_params_2,
                              _ssgi_refProbe_rayInfo_2, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 3)
        SampleReflectionProbe(_ssgi_refProbe_texture_3, sampler_ssgi_refProbe_texture_3, _ssgi_refProbe_center_3,
                              _ssgi_refProbe_source_3, _ssgi_refProbe_extents_3, _ssgi_refProbe_params_3,
                              _ssgi_refProbe_rayInfo_3, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 4)
        SampleReflectionProbe(_ssgi_refProbe_texture_4, sampler_ssgi_refProbe_texture_4, _ssgi_refProbe_center_4,
                              _ssgi_refProbe_source_4, _ssgi_refProbe_extents_4, _ssgi_refProbe_params_4,
                              _ssgi_refProbe_rayInfo_4, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 5)
        SampleReflectionProbe(_ssgi_refProbe_texture_5, sampler_ssgi_refProbe_texture_5, _ssgi_refProbe_center_5,
                              _ssgi_refProbe_source_5, _ssgi_refProbe_extents_5, _ssgi_refProbe_params_5,
                              _ssgi_refProbe_rayInfo_5, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 6)
        SampleReflectionProbe(_ssgi_refProbe_texture_6, sampler_ssgi_refProbe_texture_6, _ssgi_refProbe_center_6,
                              _ssgi_refProbe_source_6, _ssgi_refProbe_extents_6, _ssgi_refProbe_params_6,
                              _ssgi_refProbe_rayInfo_6, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);
    if (_ssgi_refProbe_count > 7)
        SampleReflectionProbe(_ssgi_refProbe_texture_7, sampler_ssgi_refProbe_texture_7, _ssgi_refProbe_center_7,
                              _ssgi_refProbe_source_7, _ssgi_refProbe_extents_7, _ssgi_refProbe_params_7,
                              _ssgi_refProbe_rayInfo_7, uv, worldPos, worldNormal, resultColor, resultLightDir,
                              contribution);

    // 安全除零
    if (contribution > 0)
        resultColor /= contribution;

    // 颜色输出
    float lum = (resultColor.r + resultColor.g + resultColor.b) * 0.33333;
    resultColor = pow(lerp(lum, resultColor, saturation), exp);
    resultColor = max(float3(0.0, 0.0, 0.0), resultColor * intensity);
    resultLightDir = normalize(resultLightDir) * intensity;
}

// ======================================================
// 【核心】获取反照率 Albedo（支持 正向/延迟 渲染）
// ======================================================
float3 GetAlbedo(float2 uv, float3 screenNormal, float3 screenColor, float aaMask, out float occlusion)
{
    float3 albedo;

    if (_use_deferred)
    {
        // 延迟渲染：从 GBuffer 直接采样
        albedo = SAMPLE_TEXTURE2D(_GBuffer0, sampler_GBuffer0, uv).rgb;
        float lum = albedo.r + albedo.g + albedo.b;
        float4 g1 = SAMPLE_TEXTURE2D(_GBuffer1, sampler_GBuffer1, uv);
        occlusion = g1.a;
        albedo = lerp(albedo, (albedo / max(lum, 0.001)) * _deferred_specular_tint, g1.r);
    }
    else
    {
        // 正向渲染：从屏幕颜色重建反照率
        occlusion = 1.0;
        float screenLum = saturate((screenColor.r + screenColor.g + screenColor.b) * 0.33333);
        albedo = lerp(saturate(screenColor), normalize(screenColor), screenLum * screenLum);

        float invScreenLum = 1.0 - screenLum;
        invScreenLum *= invScreenLum * invScreenLum;
        albedo = lerp(albedo, albedo * (1.0 - invScreenLum), _forward_albedo_contrast);

        // TODO：雾色
        if (_forward_albedo_subtract_fog > 0.0)
        {
            albedo = max(0.0, albedo - float3(0.5, 0.5, 0.5) * _forward_albedo_subtract_fog * screenLum);
        }

        // TODO：天空色
        if (_forward_albedo_subtract_sky > 0.0)
        {
            albedo = max(0.0, albedo - float3(0.5, 0.5, 0.5) * _forward_albedo_subtract_sky * screenLum);
        }

        // 反照率增强
        if (_albedo_boost > 0.0)
        {
            float4 mippedScreenColor = SAMPLE_TEXTURE2D_LOD(_YZ_SSGI_ScreenCapture, sampler_YZ_SSGI_ScreenCapture, uv,
                                                            _albedo_boost_mipLevel);
            albedo = lerp(
                albedo, albedo / (max(mippedScreenColor.r, max(mippedScreenColor.g, mippedScreenColor.b)) * 3.0),
                _albedo_boost * aaMask);
        }
    }

    // 最小白度
    if (_albedo_min_whiteness > 0.0)
    {
        albedo = lerp(albedo, 1.0, _albedo_min_whiteness);
    }

    return albedo;
}
