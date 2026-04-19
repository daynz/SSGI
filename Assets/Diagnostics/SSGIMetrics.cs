namespace Diagnostics
{
    /// <summary>
    /// SSGI 移动端性能与质量分析器指标常量定义
    /// </summary>
    public static class SsgiMetrics
    {
        // ==================== 性能指标 (Performance) ====================

        /// <summary>
        /// 总帧时间 (ms) | 实现: Time.unscaledDeltaTime * 1000f
        /// </summary>
        public const string FrameTime = "perf_frame_time_ms";

        /// <summary>
        /// SSGI 渲染通道 GPU 耗时 (ms) | 实现: Profiler.BeginSample 包裹渲染逻辑 + ProfilerRecorder 读取
        /// </summary>
        public const string SsgiGpuTime = "perf_ssgi_gpu_ms";

        /// <summary>
        /// 渲染线程耗时 (ms) | 实现: FrameTimingManager.GetLatestTimings().cpuRenderThreadFrameTime
        /// </summary>
        public const string RenderThreadTime = "perf_render_thread_ms";

        /// <summary>
        /// GPU 占用率估算 (%) | 实现: (gpuFrameTime / (1000f / targetFrameRate)) * 100f (估算值)
        /// </summary>
        public const string GPUUsagePercent = "perf_gpu_usage_est";

        // ==================== 质量指标 (Quality) ====================

        /// <summary>
        /// 时域方差 (RMS) | 实现: 保存上一帧 SSGI 结果，ComputeShader 计算像素亮度差异的 RMS
        /// </summary>
        public const string TemporalVariance = "quality_temporal_var_rms";

        /// <summary>
        /// 噪点等级 | 实现: 在纯色区域采样 8x8 像素，计算变异系数 CV = StdDev / Mean
        /// </summary>
        public const string NoiseLevel = "quality_noise_level";

        /// <summary>
        /// 响应延迟 (帧数) | 实现: 光源突变后采样 ROI 亮度，记录达到稳态所需帧数
        /// </summary>
        public const string ConvergenceLagFrames = "quality_convergence_lag_frames";

        // ==================== 移动端专项指标 - 依赖平台 API 或 Adaptive Performance ====================

        /// <summary>
        /// SSGI 内部渲染分辨率倍率 | 实现: ssgiRT.width / Screen.width
        /// </summary>
        public const string SsgiRenderScale = "mobile_ssgi_render_scale";

        /// <summary>
        /// 有效像素占比 (%) | 实现: (ssgiRT.width * ssgiRT.height) / (Screen.width * Screen.height) (未考虑像素剔除)
        /// </summary>
        public const string EffectivePixelRatio = "mobile_effective_pixel_ratio";

        /// <summary>
        /// 设备热状态 | 实现: 推荐 Unity Adaptive Performance 包 (iOS: Device.ThermalState; Android: 需适配)
        /// </summary>
        public const string ThermalState = "mobile_thermal_state";

        /// <summary>
        /// 当前设备降频状态 | 实现: 推荐 Adaptive Performance 包 PerformanceBottleneck 事件
        /// </summary>
        public const string ThrottlingActive = "mobile_throttling_active";

        /// <summary>
        /// 屏幕亮度 (0~1) | 实现: Android: Screen.brightness; iOS: 需原生插件
        /// </summary>
        public const string ScreenBrightness = "mobile_screen_brightness";

        // ==================== 半可行性指标（非实时）====================

        /// <summary>
        /// 每像素纹理采样次数 | 实现: Shader 静态定义常量，运行时通过 Material.GetFloat 读取
        /// </summary>
        public const string TextureSamplesPerPixel = "perf_tex_samples_per_pixel";

        /// <summary>
        /// 显存带宽估算 (GB/s) | 实现: 静态估算公式 (RT 读写总量 * 帧率)，非精确硬件测量
        /// </summary>
        public const string MemoryBandwidthEstimate = "perf_mem_bandwidth_est_gbps";

        /// <summary>
        /// 功耗增量 (mW) | 实现: 需外接功率计离线测量，Unity 运行时无法获取精确值
        /// </summary>
        public const string PowerIncrement = "perf_power_increment_mw";
    }
}