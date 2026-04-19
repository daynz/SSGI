using System;
using UnityEngine;

namespace Diagnostics
{
    /// <summary>
    /// 性能指标 JSON 序列化模型
    /// </summary>
    [Serializable]
    public class GraphicsProfilerJsonModel
    {
        /// <summary>
        /// 导出时间戳（UTC）
        /// </summary>
        public string exportTimeUtc;

        /// <summary>
        /// 设备信息
        /// </summary>
        public DeviceInfo deviceInfo;

        /// <summary>
        /// 帧时间指标
        /// </summary>
        public FrameTimeMetrics frameTime;

        /// <summary>
        /// GPU 相关指标
        /// </summary>
        public GpuMetrics gpu;

        /// <summary>
        /// 移动端专项指标
        /// </summary>
        public MobileMetrics mobile;

        /// <summary>
        /// SSGI 专项指标（预留）
        /// </summary>
        public SsgiMetricsJson ssgi;

        /// <summary>
        /// 功耗估算
        /// </summary>
        public PowerMetrics power;
    }

    [Serializable]
    public class DeviceInfo
    {
        public string deviceModel = SystemInfo.deviceModel;
        public string operatingSystem = SystemInfo.operatingSystem;
        public string unityVersion = Application.unityVersion;
        public int screenWidth = Screen.width;
        public int screenHeight = Screen.height;
        public string graphicsDeviceName = SystemInfo.graphicsDeviceName;
        public int graphicsMemorySizeMb = SystemInfo.graphicsMemorySize;
    }

    [Serializable]
    public class FrameTimeMetrics
    {
        public float currentFrameTimeMs;
        public float averageFrameTimeMs;
        public float onePercentLowMs;
        public int targetFps = MetricData.TargetFPS;
    }

    [Serializable]
    public class GpuMetrics
    {
        public string gpuUsage;
        public float gpuUsagePercent; // 纯数值（-1 表示不支持）
        public string gpuMemoryInfo;
        public float gpuUsedMemoryMb; // 纯数值（-1 表示不支持）
    }

    [Serializable]
    public class MobileMetrics
    {
        public string thermalState; // 热状态（预留）
        public string throttlingActive; // 降频状态（预留）
        public float screenBrightness = Screen.brightness;
        public string platform = Application.platform.ToString();
    }

    [Serializable]
    public class SsgiMetricsJson
    {
        public float renderScale; // SSGI 渲染分辨率倍率（预留）
        public float effectivePixelRatio; // 有效像素占比（预留）
        public float noiseLevel; // 噪点等级（预留）
    }

    [Serializable]
    public class PowerMetrics
    {
        public float estimatedPowerMw;
        public float powerUsagePercent;
    }
}