using UnityEngine;
using YZ_SSGI.Scripts.Enums;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI 基础质量设置<br/>
    /// 控制采样数、渲染分辨率、多帧重投影、光线步进、去噪、抗锯齿、反射探针降级
    /// </summary>
    [CreateAssetMenu(fileName = "SSGI Quality Settings", menuName = "YZ-SSGI/Quality Settings")]
    public class SsgiQualitySettings : ScriptableObject
    {
        [Header("法线")] [Tooltip("启用生成高精度法线")] public bool useGenHighQualityNormals = true;
        
        [Header("光照方向编码")] [Tooltip("启用高精度光照方向计算：关闭可节省10%性能，但光照会更扁平，法线贴图效果减弱")]
        public bool useEncodedLightDirections = true;

        [Space] [Header("采样设置")] [Tooltip("高质量每像素采样数：数值越高画质越好，性能消耗越大")]
        public int ssgiSamplesHq = 10;

        [Tooltip("回填采样数：仅多帧重投影使用，重投影失败/间隙时使用的采样数")]
        public int ssgiSamplesBackfill = 6;

        [Tooltip("SSGI 渲染比例：越低性能越高，画面越模糊")] [Range(0.1f, 1f)]
        public float ssgiRenderScale = 0.5f;

        [Tooltip("GI 最大分辨率：限制最高分辨率，避免超高分辨率下显存瓶颈")]
        public int maxGIResolution = 1024;

        [Tooltip("深度扫描系数：压缩采样范围，提高采样密度，增强阴影清晰度与稳定性")] [Range(0f, 1f)]
        public float scanDepthMultiplier = 1f;

        [Space] [Header("多帧重投影")] [Tooltip("多帧细胞尺寸：控制历史帧复用的像素块大小")]
        public int multiFrameCellSize = 3;

        [Tooltip("多帧能量衰减：历史帧每帧衰减强度，防止发光物体拖影泛白")] [Range(0.8f, 0.999f)]
        public float multiFrameEnergyFalloff = 0.98f;

        [Space] [Header("光线步进阴影")] [Tooltip("启用光线步进阴影：关闭可大幅提升移动端性能，等同于阴影强度设为0")]
        public bool useRayMarchedShadows = true;

        [Tooltip("高质量光线步进采样数：控制接触阴影精度")] [Range(0, 100)]
        public int rayMarchSamplesHq = 40;

        [Tooltip("回填光线步进采样数：重投影失败时使用")] [Range(0, 100)]
        public int rayMarchSamplesBackfill = 20;

        [Tooltip("立方距离衰减：0=平均分布，1=优先目标像素，提升接触阴影质量")] [Range(0f, 1f)]
        public float rayMarchCubicDistanceFalloff = 0.5f;

        [Tooltip("最大范围系数：压缩采样区间，不采样到完整距离，提升效率")] [Range(0f, 1f)]
        public float rayMarchMaxRangeFactor = 0.5f;

        [Space] [Header("去噪预处理")] [Tooltip("去噪 passes 次数：越高越平滑，性能越高")] [Range(1, 10)]
        public int denoisePasses = 7;

        [Tooltip("预去噪像素大小：去噪模糊半径，控制平滑强度")] [Range(0.5f, 32)]
        public float preDenoisePixelSize = 20f;

        [Space] [Header("效果补偿（不同配置统一）")] [Tooltip("阴影补偿：低分辨率时自动提升阴影强度，保证视觉统一")]
        public float shadowCompensation = 1f;

        [Tooltip("强度补偿：整体光照强度补偿")] public float intensityCompensation = 1f;

        [Space] [Header("抗锯齿")] [Tooltip("抗锯齿质量：控制边缘修复采样数，高级设置可微调参数")]
        public AAQualityLevel aaQuality = AAQualityLevel.Medium;

        [Space] [Header("反射探针降级")] [Tooltip("启用反射探针间接光降级：SSGI 失效时自动兜底")]
        public bool applyIndirectReflectionProbes = true;

        [Tooltip("每像素最大探针数：控制探针采样成本")] [Range(0, 6)]
        public int maxProbesPerPixel = 6;

        [Space] [Header("反射探针阴影（实验性）")] [Tooltip("反射探针直接光阴影（实验性）")]
        public bool reflectionProbeFallbackDirectShadows;

        [Tooltip("反射探针间接光阴影（实验性）")] public bool reflectionProbeFallbackIndirectShadows;

        [Tooltip("反射探针降级光线步进采样数")] public int reflectionProbeFallbackRayMarchSamples = 20;
    }
}