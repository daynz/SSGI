using System;

namespace Diagnostics
{
    public class MetricData
    {
        private static readonly Lazy<MetricData> Instance = new(() => new MetricData());

        public static MetricData Data => Instance.Value;

        private MetricData()
        {
        }


        #region 性能指标

        // 瞬时总帧时间（单帧）
        public float CurrentFrameTimeMs;
        public float CurrentFPS;

        // 平均总帧时间
        public float AverageFrameTimeMs;
        public float AverageFPS;

        // 1% Low帧
        public float Current1PercentLowMs;
        public float Current1PercentLowFrame;
        
        // 目标帧数
        public const int TargetFPS = 60;

        #endregion

    }
}