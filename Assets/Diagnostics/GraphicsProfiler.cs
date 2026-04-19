using System;
using System.IO;
using TMPro;
using UnityEngine;

namespace Diagnostics
{
    /// <summary>
    /// 移动端图形性能分析器
    /// </summary>
    public class GraphicsProfiler : MonoBehaviour
    {
        [Header("UI 文本组件（需在Inspector赋值）")] [Tooltip("瞬时帧时间显示")] [SerializeField]
        private TMP_Text txtFrameTime;

        [Tooltip("平均帧时间显示")] [SerializeField] private TMP_Text txtAvgFrameTime;

        [Tooltip("1% Low 帧时间显示")] [SerializeField]
        private TMP_Text txt1PercentLow;

        [Tooltip("GPU占用率显示")] [SerializeField] private TMP_Text txtGpuUsage;

        [Tooltip("GPU显存信息显示")] [SerializeField]
        private TMP_Text txtGpuMemory;

        [Tooltip("设备功耗估算显示")] [SerializeField] private TMP_Text txtPowerEstimate;

        [Header("配置项")] [Tooltip("UI更新频率（秒），0=每帧更新")] [SerializeField]
        private float updateInterval = 0.1f;

        [Header("导出配置")] [Tooltip("是否在导出后打印文件路径（调试用）")] [SerializeField]
        private bool logExportPath = true;

        // 帧时间监控器实例
        private FrameTimeMonitor _frameTimeMonitor;

        // 时间累计器（控制更新频率）
        private float _updateTimer;

        private void Start()
        {
            // 初始化帧时间监控器
            _frameTimeMonitor = new FrameTimeMonitor();
            _frameTimeMonitor.Start();

            // 初始更新一次UI
            UpdateUIText();
        }

        private void Update()
        {
            // 控制UI更新频率，避免过度刷新
            _updateTimer += Time.deltaTime;
            if (!(_updateTimer >= updateInterval)) return;

            // 更新性能指标数据
            _frameTimeMonitor.Update();

            // 更新UI显示
            UpdateUIText();

            // 重置计时器
            _updateTimer = 0f;
        }

        /// <summary>
        /// 更新UI文本显示
        /// </summary>
        private void UpdateUIText()
        {
            try
            {
                // 帧时间相关
                if (txtFrameTime)
                    txtFrameTime.text = $"FPS: {MetricData.Data.CurrentFPS:F1} " +
                                        $"| {MetricData.Data.CurrentFrameTimeMs:F1} ms";

                if (txtAvgFrameTime)
                    txtAvgFrameTime.text = $"Avg Frame: {MetricData.Data.AverageFPS:F1} " +
                                           $"| {MetricData.Data.AverageFrameTimeMs:F1} ms";

                if (txt1PercentLow)
                    txt1PercentLow.text = $"1% Low Frame: {MetricData.Data.Current1PercentLowFrame:F1} " +
                                          $"| {MetricData.Data.Current1PercentLowMs:F1} ms";

                // GPU相关
                if (txtGpuUsage)
                    txtGpuUsage.text = GpuUsageHelper.GetGPUUsageString();

                if (txtGpuMemory)
                    txtGpuMemory.text = GpuMemoryHelper.GetGpuMemory();

                // 功耗估算
                if (txtPowerEstimate)
                    txtPowerEstimate.text = PowerEstimator.GetPowerEstimate();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GraphicsProfiler] UI update error: {e.Message}");
            }
        }

        #region JSON 导出核心功能

        /// <summary>
        /// 导出性能数据为JSON文件（移动端通用路径）
        /// </summary>
        /// <returns>导出的文件路径（失败返回空）</returns>
        [ContextMenu("导出性能数据为JSON")] // 编辑器右键可直接触发
        public string ExportToJson()
        {
            try
            {
                // 构建JSON模型
                var jsonModel = BuildJsonModel();

                // 序列化JSON（Unity内置JsonUtility）
                var jsonString = JsonUtility.ToJson(jsonModel, true); // true=格式化输出

                // 区分平台设置导出路径
                string exportDir;
                if (Application.platform == RuntimePlatform.WindowsEditor)
                {
                    // Windows编辑器调试路径（项目根目录下的GraphicsProfilerDebug文件夹，方便查找）
                    exportDir = Path.Combine(Application.dataPath, "../GraphicsProfilerDebug/");
                    // 统一路径分隔符（Windows下转为\）
                    exportDir = Path.GetFullPath(exportDir);
                }
                else
                {
                    // 移动端合法存储路径
                    // Android: /Android/data/包名/files
                    // iOS: /var/mobile/Containers/Data/Application/XXX/Documents
                    exportDir = Path.Combine(Application.persistentDataPath, "GraphicsProfiler/");
                }

                // 创建目录（如果不存在）
                if (!Directory.Exists(exportDir))
                {
                    Directory.CreateDirectory(exportDir);
                }

                // 生成唯一文件名（时间戳避免覆盖）
                var timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var fileName = $"graphics_profile_{timeStamp}.json";
                var fullPath = Path.Combine(exportDir, fileName);

                // 写入文件
                File.WriteAllText(fullPath, jsonString);

                // 调试日志
                if (logExportPath)
                {
                    Debug.Log($"[GraphicsProfiler] JSON导出成功！路径: {fullPath}");
                }

                return fullPath;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GraphicsProfiler] JSON导出失败: {e.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// 构建JSON序列化模型
        /// </summary>
        private GraphicsProfilerJsonModel BuildJsonModel()
        {
            var model = new GraphicsProfilerJsonModel
            {
                exportTimeUtc = DateTime.UtcNow.ToString("o"), // ISO 8601 时间戳
                deviceInfo = new DeviceInfo(),
                frameTime = new FrameTimeMetrics
                {
                    currentFrameTimeMs = MetricData.Data.CurrentFrameTimeMs,
                    averageFrameTimeMs = MetricData.Data.AverageFrameTimeMs,
                    onePercentLowMs = MetricData.Data.Current1PercentLowMs
                },
                gpu = new GpuMetrics
                {
                    gpuUsage = GpuUsageHelper.GetGPUUsageString(),
                    gpuUsagePercent = ParseGpuUsagePercent(GpuUsageHelper.GetGPUUsageString()),
                    gpuMemoryInfo = GpuMemoryHelper.GetGpuMemory(),
                    gpuUsedMemoryMb = ParseGpuUsedMemoryMb(GpuMemoryHelper.GetGpuMemory())
                },
                mobile = new MobileMetrics
                {
                    thermalState = "未实现", // 可结合Adaptive Performance扩展
                    throttlingActive = "未实现", // 可结合Adaptive Performance扩展
                    screenBrightness = Screen.brightness
                },
                ssgi = new SsgiMetricsJson
                {
                    renderScale = 1f, // 需结合SSGI实际逻辑赋值
                    effectivePixelRatio = 1f, // 需结合SSGI实际逻辑赋值
                    noiseLevel = 0f // 需结合SSGI实际逻辑赋值
                },
                power = new PowerMetrics
                {
                    estimatedPowerMw = PowerEstimator.EstimatePowerMw(),
                    powerUsagePercent = Mathf.Clamp01(PowerEstimator.EstimatePowerMw() / 4500f) * 100f
                }
            };

            return model;
        }

        /// <summary>
        /// 从GPU占用率字符串中解析纯数值
        /// </summary>
        private static float ParseGpuUsagePercent(string gpuUsageStr)
        {
            if (string.IsNullOrEmpty(gpuUsageStr) || gpuUsageStr.Contains("不支持"))
                return -1f;

            var percentIndex = gpuUsageStr.IndexOf('%');
            if (percentIndex <= 0) return -1f;

            var numStr = gpuUsageStr.Substring(gpuUsageStr.LastIndexOf(' ') + 1,
                percentIndex - gpuUsageStr.LastIndexOf(' ') - 1);
            if (float.TryParse(numStr, out var value))
                return value;

            return -1f;
        }

        /// <summary>
        /// 从GPU显存字符串中解析已用显存数值
        /// </summary>
        private float ParseGpuUsedMemoryMb(string gpuMemoryStr)
        {
            if (string.IsNullOrEmpty(gpuMemoryStr) || gpuMemoryStr.Contains("不支持") || gpuMemoryStr.Contains("失败"))
                return -1f;

            var mbIndex = gpuMemoryStr.IndexOf("占用", StringComparison.Ordinal) + 2;
            if (mbIndex <= 2) return -1f;

            var numEndIndex = gpuMemoryStr.IndexOf("MB", mbIndex, StringComparison.Ordinal);
            if (numEndIndex <= mbIndex) return -1f;

            var numStr = gpuMemoryStr.Substring(mbIndex, numEndIndex - mbIndex).Trim();
            if (float.TryParse(numStr, out var value))
                return value;

            return -1f;
        }

        #endregion
    }
}