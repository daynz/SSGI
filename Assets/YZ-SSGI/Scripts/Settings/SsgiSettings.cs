using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI核心配置类<br/>
    /// 管理渲染时机、光照范围、采样质量、高级算法及调试开关
    /// </summary>
    [Serializable]
    public class SsgiSettings
    {
        [Tooltip("仅编辑器生效：强制使用延迟渲染路径。\n默认跟随相机实际渲染路径；开启后无视平台限制，始终使用延迟渲染。")]
        public bool useDeferredRendering;

        [Tooltip("SSGI 渲染注入时机，建议默认值：渲染不透明物体后、渲染透明物体前")]
        public RenderPassEvent renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;

        [Space(10)] [Header("核心范围设置")] [Tooltip("SSGI 有效作用距离最小值 （世界单位）必须小于最大值")]
        public float ssgiRangeMin = 10f;

        [Tooltip("SSGI 有效作用距离最大值 （世界单位）必须大于最小值")]
        public float ssgiRangeMax = 25f;

        [Tooltip("阴影计算最小距离 （世界单位）值越小性能消耗越高")] public float shadowMinDistance = 2.5f;

        [Tooltip("阴影计算最大距离 （世界单位） 建议保持较小值提升性能")]
        public float shadowMaxDistance = 10f;

        [Tooltip("2D深度扫描范围系数×SSGI最大范围 = 固定聚焦区域\n超出区域后采样范围自动缩小，提升大型场景稳定性")] [Range(0.01f, 0.5f)]
        public float scanDepth2DRangeFactor = 0.15f;

        [Tooltip("正交模式下像素采样屏幕占比\n受高级设置中的2D搜索噪声影响 会额外扩大采样范围")] [Range(0.01f, 1f)]
        public float orthographic2DRangeFactor = 0.15f;

        [Space(10)] [Header("质量与光照设置")] [Tooltip("SSGI画质预设")]
        public SsgiQualitySettings quality;

        [Tooltip("光照参数：强度、颜色、衰减、反射等光照相关配置")] public SsgiLightingSettings lighting;

        [Space(10)] [Header("高级算法设置")] [Tooltip("高级效果")]
        public SsgiAdvancedSettings advanced;

        [Tooltip("光线步进：步进次数、精度、加速结构、遮挡计算")] public SsgiRayMarchSettings rayMarch;

        [Tooltip("回退方案：低配设备、不支持效果时的降级策略")] public SsgiFallbackSettings fallback;

        [Space(10)] [Header("运行时调试")] [Tooltip("调试画面显示占比，0=关闭调试，1=全屏显示")] [Range(0f, 1f)]
        public float debugScreenCoverage = 1f;

        [Tooltip("显示运动矢量调试图（用于时序降噪/重投影）")] public bool debugMotionVectors;

        [Tooltip("显示重投影调试图（历史帧像素重投影误差可视化）")] public bool debugReprojection;

        [Tooltip("显示反照率调试图（采样反照率纹理可视化）")] public bool debugAlbedo;
    }
}