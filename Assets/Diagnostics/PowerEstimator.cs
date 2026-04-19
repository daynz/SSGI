using System.Collections.Generic;
using UnityEngine;

namespace Diagnostics
{
    public static class PowerEstimator
    {
        // 缓存最近帧时间，用于计算稳定性 & 热降频
        private static readonly Queue<float> FrameTimeQueue = new Queue<float>();
        private const int FrameHistoryCount = 30;

        // 典型手机功耗基准（60fps 空载）
        private const float BasePowerMw = 800f;
        private const float MaxPowerMw = 4500f;

        public static string GetPowerEstimate()
        {
            var power = EstimatePowerMw();
            var percent = Mathf.Clamp01(power / MaxPowerMw) * 100f;

            return $"Power Estimator: {power:F0} mW ({percent:F1}%)";
        }

        /// <summary>
        /// 功耗估算（毫瓦 mW）
        /// </summary>
        public static float EstimatePowerMw()
        {
            try
            {
                UpdateFrameTimeHistory(Time.deltaTime);

                // 帧负载 = 当前帧时间 / 目标帧时间
                var frameMs = Time.deltaTime * 1000f;
                var load60FPS = Mathf.Clamp01(frameMs / 16.67f);

                // 热降频系数（帧波动越大，发热越严重）
                var instability = GetFrameTimeInstability();
                var heatFactor = 1f + instability * 1.5f;

                // 估算功耗
                var estimated = BasePowerMw + (MaxPowerMw - BasePowerMw) * load60FPS * heatFactor;

                return Mathf.Clamp(estimated, BasePowerMw, MaxPowerMw);
            }
            catch
            {
                return -1;
            }
        }

        // 帧时间波动 = 发热/功耗的重要指标
        private static float GetFrameTimeInstability()
        {
            if (FrameTimeQueue.Count < 5) return 0f;

            var sum = 0f;
            var sum2 = 0f;
            var n = 0;

            foreach (var f in FrameTimeQueue)
            {
                sum += f;
                sum2 += f * f;
                n++;
            }

            var avg = sum / n;
            var var = sum2 / n - avg * avg;
            return Mathf.Sqrt(var); // 标准差
        }

        private static void UpdateFrameTimeHistory(float deltaTime)
        {
            FrameTimeQueue.Enqueue(deltaTime);
            if (FrameTimeQueue.Count > FrameHistoryCount)
                FrameTimeQueue.Dequeue();
        }
    }
}