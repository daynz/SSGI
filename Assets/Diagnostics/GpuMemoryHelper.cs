using Unity.Profiling;
using UnityEngine;

namespace Diagnostics
{
    public static class GpuMemoryHelper
    {
        /// <summary>
        /// 获取GPU显存信息
        /// </summary>
        public static string GetGpuMemory()
        {
            try
            {
                var totalVRamMb = SystemInfo.graphicsMemorySize;

                var usedVRamMb = Application.platform switch
                {
                    RuntimePlatform.Android => GetAndroidUsedVRamMb(),
                    RuntimePlatform.IPhonePlayer => GetIOSUsedVRamEstimateMb(totalVRamMb),
                    _ => -1f
                };

                return usedVRamMb < 0
                    ? $"GPU VMRam: total {totalVRamMb}MB | occupy: Not support"
                    : $"GPU VMRam: total {totalVRamMb}MB | occupy {usedVRamMb:F1}MB ({usedVRamMb / totalVRamMb * 100:F1}%)";
            }
            catch
            {
                return "GPU VMRam: Failed to fetch";
            }
        }

        #region Android 显存占用

        private static float GetAndroidUsedVRamMb()
        {
            try
            {
                // Android用ProfilerRecorder获取GPU内存
                using var recorder = ProfilerRecorder.StartNew(
                    ProfilerCategory.Internal,
                    "GPU Used Memory",
                    1,
                    ProfilerRecorderOptions.GpuRecorder
                );

                if (!recorder.Valid || recorder.Count == 0) return -1f;

                var usedBytes = recorder.LastValue;
                return usedBytes / (1024f * 1024f);
            }
            catch
            {
                return -1f;
            }
        }

        #endregion

        #region iOS 显存估算

        private static float GetIOSUsedVRamEstimateMb(int totalVRamMb)
        {
            try
            {
                // iOS无公开VRam占用API，用Unity内存估算 + 总显存比例
                // 获取Unity总预留内存（含纹理/渲染目标）
                using var memRecorder = ProfilerRecorder.StartNew(
                    ProfilerCategory.Memory,
                    "Total Reserved Memory"
                );

                if (!memRecorder.Valid) return -1f;

                var totalReservedBytes = memRecorder.LastValue;
                var unityUsedMb = totalReservedBytes / (1024f * 1024f);

                // 估算VRam占用（Unity图形内存 ≈ 70% VRam，经验值）
                var estimatedVRamMb = Mathf.Min(unityUsedMb * 0.7f, totalVRamMb);
                return estimatedVRamMb;
            }
            catch
            {
                return -1f;
            }
        }

        #endregion
    }
}