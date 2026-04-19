using UnityEngine;

namespace YZ_SSGI.Scripts.Data
{
    public static class ShaderIDs
    {
        #region 阶段 1：重建世界空间位置，法线，深度
        
        public static readonly int UseDeferred = Shader.PropertyToID("_use_deferred");
        public static readonly int CamWorldForward = Shader.PropertyToID("_cam_world_forward");
        public static readonly int CamWorldPosition = Shader.PropertyToID("_cam_world_position");
        public static readonly int WorldPositions = Shader.PropertyToID("_WorldPositions");
        public static readonly int YZSsgiNormalsHq = Shader.PropertyToID("_YZ_SSGI_Normals_HQ");
        public static readonly int YZSsgiNormalsLq = Shader.PropertyToID("_YZ_SSGI_Normals_LQ");
        public static readonly int DefaultClipDepthBias = Shader.PropertyToID("_default_clip_depth_bias");
        public static readonly int UseSsgiObjects = Shader.PropertyToID("_use_ssgi_objects");
        public static readonly int YZSsgiSsgiObjects = Shader.PropertyToID("_YZ_SSGI_SSGIObjects");
        #endregion

        #region 阶段 3：反射探针 & 环境捕获
        
        public static readonly int ObjectThicknessPivotVSNormal = Shader.PropertyToID("_object_thickness_pivot_vs_normal");
        public static readonly int ObjectMinThickness = Shader.PropertyToID("_object_min_thickness");
        public static readonly int ThicknessMaskExpand = Shader.PropertyToID("_thickness_mask_expand");
        public static readonly int SsgiRefProbeRayMarchSamples = Shader.PropertyToID("_ssgi_refProbe_rayMarch_samples");
        public static readonly int AlbedoBoost = Shader.PropertyToID("_albedo_boost");
        public static readonly int AlbedoBoostMipLevel = Shader.PropertyToID("_albedo_boost_mipLevel");
        public static readonly int OneOverScreenResX = Shader.PropertyToID("_OneOverScreenResX");
        public static readonly int OneOverScreenResY = Shader.PropertyToID("_OneOverScreenResY");
        public static readonly int ExpandRangeMin = Shader.PropertyToID("_ExpandRangeMin");
        public static readonly int ExpandRangeMax = Shader.PropertyToID("_ExpandRangeMax");
        
        #endregion

        #region 阶段 4：SSGI核心计算 & 后处理

        public static readonly int DebugReprojection = Shader.PropertyToID("_debug_reprojection");
        public static readonly int MultiframeCellSize = Shader.PropertyToID("_multiframe_cell_size");
        public static readonly int MultiframeEnergyFalloff = Shader.PropertyToID("_multiframe_energy_falloff");
        public static readonly int MultiframeDist = Shader.PropertyToID("_multiframe_dist");
        public static readonly int MultiframeShadowCompensate = Shader.PropertyToID("_multiframe_shadow_compensate");
        public static readonly int MultiframeApplyMultisample = Shader.PropertyToID("_multiframe_apply_multisample");
        public static readonly int RndPixel = Shader.PropertyToID("_rnd_pixel");
        public static readonly int SsgiSamplesHq = Shader.PropertyToID("_ssgi_samples_hq");
        public static readonly int SsgiSamplesBackfill = Shader.PropertyToID("_ssgi_samples_backfill");
        public static readonly int SsgiSamplesReduction = Shader.PropertyToID("_ssgi_samples_reduction");
        public static readonly int SsgiRes = Shader.PropertyToID("_ssgi_res");
        public static readonly int EdgeVignette = Shader.PropertyToID("_edge_vignette");
        public static readonly int DoEncodeLightDir = Shader.PropertyToID("_do_encode_lightDir");
        public static readonly int MultiSampleNormalDistance = Shader.PropertyToID("_multi_sample_normal_distance");
        public static readonly int ScanBaseRange = Shader.PropertyToID("_scan_base_range");
        public static readonly int ScanRatioY = Shader.PropertyToID("_scan_ratio_y");
        public static readonly int ScanNoise = Shader.PropertyToID("_scan_noise");
        public static readonly int ScanDepthThresholdFactor = Shader.PropertyToID("_scan_depth_threshold_factor");
        public static readonly int SsgiRangeMax = Shader.PropertyToID("_ssgi_range_max");
        public static readonly int SsgiRangeMin = Shader.PropertyToID("_ssgi_range_min");
        public static readonly int MaxLightAttenuation = Shader.PropertyToID("_max_light_attenuation");
        public static readonly int MaxInputEnergy = Shader.PropertyToID("_max_input_energy");
        public static readonly int FrustumPixelSize = Shader.PropertyToID("_frustum_pixel_size");
        public static readonly int SsgiIntensity = Shader.PropertyToID("_ssgi_intensity");
        public static readonly int LightFalloffDistance = Shader.PropertyToID("_light_falloff_distance");
        public static readonly int SkyboxInfluence = Shader.PropertyToID("_skybox_influence");
        public static readonly int LightCastDotMin = Shader.PropertyToID("_light_cast_dot_min");
        public static readonly int LightCastDotMax = Shader.PropertyToID("_light_cast_dot_max");
        public static readonly int LightReceiveDotMin = Shader.PropertyToID("_light_receive_dot_min");
        public static readonly int LightReceiveDotMax = Shader.PropertyToID("_light_receive_dot_max");
        public static readonly int DepthCutoffNear = Shader.PropertyToID("_depth_cutoff_near");
        public static readonly int DepthCutoffFar = Shader.PropertyToID("_depth_cutoff_far");
        public static readonly int ScanSizeDistanceMultiplier = Shader.PropertyToID("_scanSize_distance_multiplier");
        public static readonly int ScanSizeDistanceThreshold = Shader.PropertyToID("_scanSize_distance_threshold");
        public static readonly int ScanSizeDistanceBaseSize = Shader.PropertyToID("_scanSize_distance_base_size");
        public static readonly int ScanSizeOrtho = Shader.PropertyToID("_scanSize_ortho");
        public static readonly int ShadowIntensity = Shader.PropertyToID("_shadow_intensity");
        public static readonly int ContactShadowRange = Shader.PropertyToID("_contact_shadow_range");
        public static readonly int CastedShadowRange = Shader.PropertyToID("_casted_shadow_range");
        public static readonly int CastedShadowIntensity = Shader.PropertyToID("_casted_shadow_intensity");
        public static readonly int ResultShadowsContrast = Shader.PropertyToID("_result_shadows_contrast");
        public static readonly int CastedShadowOmniDir = Shader.PropertyToID("_casted_shadow_omni_dir");
        public static readonly int ContactShadowSoftKnee = Shader.PropertyToID("_contact_shadow_soft_knee");
        public static readonly int CastedShadowSoftKnee = Shader.PropertyToID("_casted_shadow_soft_knee");
        public static readonly int RayMarchMinDistance = Shader.PropertyToID("_rayMarch_min_distance");
        public static readonly int RayMarchMaxDistance = Shader.PropertyToID("_rayMarch_max_distance");
        public static readonly int RayMarchSamplesHq = Shader.PropertyToID("_rayMarch_samples_hq");
        public static readonly int RayMarchSamplesBackfill = Shader.PropertyToID("_rayMarch_samples_backfill");
        public static readonly int RayMarchCubicDistanceFalloff = Shader.PropertyToID("_rayMarch_cubic_distance_falloff");
        public static readonly int RayMarchDepthBias = Shader.PropertyToID("_rayMarch_depth_bias");
        public static readonly int RayMarchNormalDepthMipLevel = Shader.PropertyToID("_rayMarch_normal_depth_mipLevel");
        public static readonly int RayMarchSurfaceDepthBiasMin = Shader.PropertyToID("_rayMarch_surface_depth_bias_min");
        public static readonly int RayMarchSurfaceDepthBiasMax = Shader.PropertyToID("_rayMarch_surface_depth_bias_max");
        public static readonly int RayMarchMinHitCount = Shader.PropertyToID("_rayMarch_min_hit_count");
        public static readonly int RayMarchContactMinDist = Shader.PropertyToID("_rayMarch_contact_min_dist");
        public static readonly int RayMarchCastedMinDist = Shader.PropertyToID("_rayMarch_casted_min_dist");
        public static readonly int RayMarchShorten = Shader.PropertyToID("_rayMarch_shorten");
        public static readonly int PrevWorldPositions = Shader.PropertyToID("_PrevWorldPositions");
        public static readonly int PrevSsgi = Shader.PropertyToID("_PrevSSGI");
        public static readonly int DenoiseMinDotMatch = Shader.PropertyToID("_denoise_min_dot_match");
        public static readonly int DenoiseMaxDotMatch = Shader.PropertyToID("_denoise_max_dot_match");
        public static readonly int DenoiseMaxDepthDiff = Shader.PropertyToID("_denoise_max_depth_diff");
        public static readonly int DenoiseColorNormalContribution = Shader.PropertyToID("_denoise_color_normal_contribution");
        public static readonly int DenoiseShadowNormalContribution = Shader.PropertyToID("_denoise_shadow_normal_contribution");
        public static readonly int DenoiseMinShadowsHitCount = Shader.PropertyToID("_denoise_min_shadows_hit_count");
        public static readonly int OneOverDenoiseRes = Shader.PropertyToID("_oneOver_denoise_res");
        public static readonly int DenoiseEnergyCompensation = Shader.PropertyToID("_denoise_energy_compensation");
        public static readonly int DenoiseShadowCompensation = Shader.PropertyToID("_denoise_shadow_compensation");
        
        #endregion
        
        #region 阶段 5：最终合成（FinalBlit）输出到屏幕

        public static readonly int DebugScreenCoverage = Shader.PropertyToID("_debug_screen_coverage");
        public static readonly int DebugMotionVectors = Shader.PropertyToID("_debug_motion_vectors");
        public static readonly int DebugAlbedo = Shader.PropertyToID("_debug_albedo");
        public static readonly int MaxOutputEnergy = Shader.PropertyToID("_max_output_energy");
        public static readonly int CompositeLightDirInfluence = Shader.PropertyToID("_composite_lightDir_influence");
        public static readonly int CompositeLightDirNormalBoost = Shader.PropertyToID("_composite_lightDir_normal_boost");
        public static readonly int CompositeFinalContrast = Shader.PropertyToID("_composite_final_contrast");
        public static readonly int CompositeFinalIntensity = Shader.PropertyToID("_composite_final_intensity");
        public static readonly int CompositeOcclusionIntensity = Shader.PropertyToID("_composite_occlusion_intensity");
        public static readonly int CompositeColor = Shader.PropertyToID("_composite_color");
        public static readonly int CompositeGIContrast = Shader.PropertyToID("_composite_gi_contrast");
        public static readonly int CompositeGISaturate = Shader.PropertyToID("_composite_gi_saturate");
        public static readonly int CompositeGIVibrance = Shader.PropertyToID("_composite_gi_vibrance");
        public static readonly int ShadowBoostTint = Shader.PropertyToID("_shadow_boost_tint");
        public static readonly int ShadowBoostExp = Shader.PropertyToID("_shadow_boost_exp");
        public static readonly int ShadowLambertInfluence = Shader.PropertyToID("_shadow_lambert_influence");
        public static readonly int LightDirectionInfoA = Shader.PropertyToID("_light_direction_info_a");
        public static readonly int LightDirectionInfoB = Shader.PropertyToID("_light_direction_info_b");
        public static readonly int DeferredSpecularTint = Shader.PropertyToID("_deferred_specular_tint");
        public static readonly int AlbedoMinWhiteness = Shader.PropertyToID("_albedo_min_whiteness");
        public static readonly int ForwardAlbedoContrast = Shader.PropertyToID("_forward_albedo_contrast");
        public static readonly int ForwardAlbedoSubtractFog = Shader.PropertyToID("_forward_albedo_subtract_fog");
        public static readonly int ForwardAlbedoSubtractSky = Shader.PropertyToID("_forward_albedo_subtract_sky");
        public static readonly int AAQualityLevel = Shader.PropertyToID("_aa_quality_level");
        public static readonly int AADebugEdgeDetect = Shader.PropertyToID("_aa_debug_edge_detect");
        public static readonly int AAEdgeDetectDepthThreshold = Shader.PropertyToID("_aa_edge_detect_depth_threshold");
        public static readonly int AAEdgeDetectDotThreshold = Shader.PropertyToID("_aa_edge_detect_dot_threshold");
        public static readonly int AANormalMatchThreshold = Shader.PropertyToID("_aa_normal_match_threshold");
        public static readonly int AASampleDistance = Shader.PropertyToID("_aa_sample_distance");
        public static readonly int SsgiFallbackDirectIntensity = Shader.PropertyToID("_ssgi_fallback_direct_intensity");
        public static readonly int SsgiFallbackIndirectIntensity = Shader.PropertyToID("_ssgi_fallback_indirect_intensity");
        public static readonly int SsgiRefProbeCount = Shader.PropertyToID("_ssgi_refProbe_count");
        public static readonly int SsgiRefProbeMip = Shader.PropertyToID("_ssgi_refProbe_mip");
        public static readonly int SsgiRefProbeFalloff = Shader.PropertyToID("_ssgi_refProbe_falloff");
        public static readonly int SsgiRefProbeRealtimeIntensity = Shader.PropertyToID("_ssgi_refProbe_realtime_intensity");
        public static readonly int SsgiRefProbeRealtimeSaturation = Shader.PropertyToID("_ssgi_refProbe_realtime_saturation");
        public static readonly int SsgiRefProbeRealtimePower = Shader.PropertyToID("_ssgi_refProbe_realtime_power");
        public static readonly int SsgiFallbackDirectSaturation = Shader.PropertyToID("_ssgi_fallback_direct_saturation");
        public static readonly int SsgiFallbackDirectPower = Shader.PropertyToID("_ssgi_fallback_direct_power");
        public static readonly int SsgiFallbackIndirectSaturation = Shader.PropertyToID("_ssgi_fallback_indirect_saturation");
        public static readonly int SsgiFallbackIndirectPower = Shader.PropertyToID("_ssgi_fallback_indirect_power");
        public static readonly int DebugColorMask = Shader.PropertyToID("_debug_color_mask");
        public static readonly int DebugMode = Shader.PropertyToID("_debug_mode");
        public static readonly int DebugRange = Shader.PropertyToID("_debug_range");
        public static readonly int DenoisePixelSize = Shader.PropertyToID("_denoise_pixel_size");
        
        public static readonly int SsgiOmniDirectional = Shader.PropertyToID("_SSGIOmniDirectional");
        public static readonly int SsgiCastShadows = Shader.PropertyToID("_SSGICastShadows");
        public static readonly int SsgiEmitIntensity = Shader.PropertyToID("_SSGIEmitIntensity");
        public static readonly int SsgiLightReceiveIntensity = Shader.PropertyToID("_SSGILightReceiveIntensity");
        public static readonly int SsgiShadowReceiveIntensity = Shader.PropertyToID("_SSGIShadowReceiveIntensity");
        public static readonly int SsgiAdditionalThickness = Shader.PropertyToID("_SSGIAdditionalThickness");
        public static readonly int SsgiVertexExpand = Shader.PropertyToID("_SSGIVertexExpand");
        public static readonly int SsgiVertexOffset = Shader.PropertyToID("_SSGIVertexOffset");
        public static readonly int ExpandNormalVsVertexPos = Shader.PropertyToID("_ExpandNormalVsVertexPos");
        public static readonly int ClipDepthBias = Shader.PropertyToID("_ClipDepthBias");
        public static readonly int AlphaTestCutoff = Shader.PropertyToID("_AlphaTestCutoff");
        public static readonly int AlphaTestTexture = Shader.PropertyToID("_AlphaTestTexture");
        
        #endregion
    }
}