using UnityEngine;

namespace Diagnostics
{
    public class FrameTimeMonitor
    {
        private float _lastFrameTime;

        // 采样配置
        private const int SampleCount = 1000;
        private const float OnePercent = 0.99f;

        // 帧时间采样（1% Low 使用）
        private readonly float[] _frameTimeSamples = new float[SampleCount];
        private int _currentSampleIndex;

        // 全局平均统计
        private int _totalFrameCount;
        private float _totalFrameTimeMs;
        private const int SkipFirstFrames = 30;

        // 平滑参数
        private const float SmoothFactor = 0.2f;

        public void Start()
        {
            Application.targetFrameRate = MetricData.TargetFPS;
            _lastFrameTime = Time.smoothDeltaTime * 1000f;
        }

        public void Update()
        {
            // 1. 计算真实瞬时帧时间
            var rawFrameMs = Time.smoothDeltaTime * 1000f;

            // 瞬时帧时间
            MetricData.Data.CurrentFrameTimeMs = rawFrameMs;
            MetricData.Data.CurrentFPS = 1000f / rawFrameMs;

            // 全局平均
            _totalFrameCount++;
            if (_totalFrameCount <= SkipFirstFrames) return;
            _totalFrameTimeMs += rawFrameMs;
            var avgFrameTimeMs = _totalFrameTimeMs / (_totalFrameCount - SkipFirstFrames);
            MetricData.Data.AverageFrameTimeMs = avgFrameTimeMs;
            MetricData.Data.AverageFPS = 1000f / avgFrameTimeMs;
            // 1% Low
            RecordFrameSample(rawFrameMs);
            var current1PercentLowMs = CalculateOnePercentLow();
            MetricData.Data.Current1PercentLowMs = current1PercentLowMs;
            MetricData.Data.Current1PercentLowFrame = 1000f / current1PercentLowMs;
        }

        // 记录最近 N 帧的帧时间
        private void RecordFrameSample(float frameMs)
        {
            _frameTimeSamples[_currentSampleIndex] = frameMs;
            _currentSampleIndex = (_currentSampleIndex + 1) % SampleCount;
        }

        // 计算 1% Low
        private float CalculateOnePercentLow()
        {
            // 复制数组避免修改原数据
            var tempArray = new float[SampleCount];
            System.Array.Copy(_frameTimeSamples, tempArray, SampleCount);

            // 升序排序（最慢的帧在最后）
            System.Array.Sort(tempArray);

            // 取最慢 1%
            var skipCount = Mathf.CeilToInt(SampleCount * OnePercent);
            var takeCount = SampleCount - skipCount;

            var sum = 0f;
            for (var i = skipCount; i < SampleCount; i++)
            {
                sum += tempArray[i];
            }

            return sum / takeCount;
        }
    }
}