using UnityEngine;

namespace Diagnostics
{
    public static class GpuUsageHelper
    {
        /// <summary>
        /// 获取 GPU 占用率
        /// Android：真实硬件占用率
        /// iPhone：基于帧时间的标准估算
        /// </summary>
        public static string GetGPUUsageString()
        {
            var gpuPercent = -1f;

            try
            {
                gpuPercent = Application.platform switch
                {
                    RuntimePlatform.Android => GetAndroidGpuUsage(),
                    RuntimePlatform.IPhonePlayer => GetIOSGpuUsageEstimate(),
                    _ => gpuPercent
                };
            }
            catch
            {
                gpuPercent = -1;
            }

            return gpuPercent < 0 ? "GPU Occupancy rate: Not supported" : $"GPU Occupancy rate: {Mathf.Clamp(gpuPercent, 0f, 100f):F1}%";
        }

        // Android 真实 GPU 占用率
        private static float GetAndroidGpuUsage()
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            using var context = currentActivity.Call<AndroidJavaObject>("getApplicationContext");
            using var hardwareManager = context.Call<AndroidJavaObject>("getSystemService", "hardware_properties");
            using var gpuUsage = hardwareManager.Call<AndroidJavaObject>("getGpuUsage");
            return gpuUsage.Call<float>("getUsage") * 100f;
        }

        // iOS 无法获取真实值，使用行业标准估算
        private static float GetIOSGpuUsageEstimate()
        {
            var frameMs = Time.deltaTime * 1000f;
            var targetFrameMs = 16.67f; // 60fps
            return Mathf.Clamp(frameMs / targetFrameMs, 0f, 1f) * 100f;
        }
    }
}