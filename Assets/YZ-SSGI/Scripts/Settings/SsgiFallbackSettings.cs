using UnityEngine;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI 回退/降级设置<br/>
    /// 当SSGI无法正常运行时，使用反射探针、光照探针等传统方案提供基础全局光照
    /// 用于兼容低配设备、不支持的平台或效果异常时的保底方案
    /// </summary>
    [CreateAssetMenu(fileName = "SSGI Fallback Settings", menuName = "YZ-SSGI/Fallback Settings")]
    public class SsgiFallbackSettings : ScriptableObject
    {
        [Header("功能更新设置")] [Tooltip("反射探针收集更新间隔（秒）")]
        public float collectReflectionProbesInterval = 0.5f;

        [Space] [Header("间接光照反射探针回退（实验性）")] [Tooltip("间接光照强度系数：基于直接光照强度进行倍增，用于光照捕获通道")] [Range(0f, 2f)]
        public float fallbackIndirectIntensityMultiplier = 0.15f;

        [Tooltip("间接光照饱和度系数：基于直接光照饱和度进行倍增，用于光照捕获通道")] [Range(0f, 2f)]
        public float fallbackIndirectSaturationMultiplier = 1f;

        [Tooltip("间接光照亮度幂次系数：基于直接光照亮度进行倍增，用于光照捕获通道")] [Range(0f, 2f)]
        public float fallbackIndirectPowerMultiplier = 1f;

        [Space] [Header("Shader 探针采样设置")] [Tooltip("探针体积衰减距离：控制探针光照的过渡范围")] [Range(0f, 1f)]
        public float probeVolumeFalloffDistance = 0.5f;

        [Tooltip("探针采样 Mip 层级：值越大越模糊，性能越好")] [Range(0f, 7f)]
        public float probeSampleMipLevel = 5f;

        [Tooltip("实时探针强度")] [Range(0f, 10f)] public float probeRealtimeIntensity = 5f;

        [Tooltip("实时探针饱和度")] [Range(0f, 2f)] public float probeRealtimeSaturation = 1.75f;

        [Tooltip("实时探针指数（对比度）")] [Range(0f, 1f)]
        public float probeRealtimeExp = 0.35f;

        [Space] [Header("排序与扩展")] [Tooltip("中心 proximity 扩展系数：影响探针排序与权重计算")] [Range(0f, 1f)]
        public float expandCenterProximityFactor = 0.2f;

        [Tooltip("进入/退出淡入淡出时长（秒）：效果切换时的平滑过渡时间")]
        public float enterExitFadeDuration = 2f;
    }
}