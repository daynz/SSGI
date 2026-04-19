using UnityEngine;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI 高级设置<br/>
    /// 负责环境扫描、2D搜索、相机裁剪、多帧重投影、对象扩展、去噪、抗锯齿等核心算法参数
    /// </summary>
    [CreateAssetMenu(fileName = "SSGI Quality settings", menuName = "YZ-SSGI/Advanced Settings")]
    public class SsgiAdvancedSettings : ScriptableObject
    {
        [Header("环境扫描")] [Tooltip("深度阈值系数：仅深度 < 目标像素深度 × 系数的像素会参与光照计算，防止远距离像素（天空盒）造成闪烁")]
        public float scanDepthThresholdFactor = 10f;

        [Tooltip("采样缩减系数：0 = 最大优化（剔除中心采样），1 = 100% 采样（无优化）；中心采样会被去噪模糊，可安全缩减提升性能")] [Range(0f, 1f)]
        public float ssgiSamplesReduction = 0.25f;

        [Space] [Header("2D 屏幕空间搜索")] [Tooltip("2D 搜索范围：固定搜索的屏幕区域比例，范围越大性能消耗越高")] [Range(0f, 1f)]
        public float search2DRange = 0.5f;

        [Tooltip("2D 搜索噪声：UV 坐标扰动强度，用于打破采样重复图案")] [Range(0f, 1f)]
        public float search2DNoise = 0.5f;

        [Tooltip("边缘暗角：降低屏幕边缘像素的光照贡献，防止边缘光源突然闪烁/消失")] [Range(0f, 0.5f)]
        public float searchEdgeVignette = 0.1f;

        [Space] [Header("近相机裁剪（防闪烁）")] [Tooltip("近裁剪距离：剔除相机极近物体的光照贡献，防止闪烁；光照强度在 Near~Far 之间渐变衰减")]
        public float camCutoffNear = 0.25f;

        [Tooltip("远裁剪距离：建议值 ≈ 近裁剪值 × 2~3，与 camCutoffNear 配合使用")]
        public float camCutoffFar = 0.75f;

        [Space] [Header("多帧重投影（时序优化）")] [Tooltip("启用多帧多重采样：累积历史帧数据提升画质，降低每帧采样数")]
        public bool multiFrameApplyMultiSample = true;

        [Tooltip("距离阈值：重投影位置误差小于此值时，复用历史帧光照，不重新计算")] [Range(0f, 0.2f)]
        public float multiFrameDistanceThreshold = 0.1f;

        [Tooltip("阴影补偿：增强重投影阴影区域强度，修复阴影拖影/重影")] [Range(1f, 4f)]
        public float multiFrameShadowCompensate = 2f;

        [Space] [Header("SSGI 对象渲染通道")] [Tooltip("启用 SSGI 对象覆盖：关闭可节省一个渲染通道，对象将不参与自定义 SSGI 计算")]
        public bool useSsgiObjectOverrides = true;

        [Tooltip("对象扩展最小系数：控制顶点扩展开始生效的深度距离，避免相机近处物体拉伸异常")] [Range(0f, 1f)]
        public float expandObjectsRangeFactorMin = 0.01f;

        [Tooltip("对象扩展最大系数：与最小值配合，控制顶点扩展范围")] [Range(0f, 1f)]
        public float expandObjectsRangeFactorMax = 0.025f;

        [Space] [Header("去噪滤波设置")] [Tooltip("法线点积最小值：去噪时法线相似度下限")] [Range(0f, 1f)]
        public float denoiseNormalDotMin = 0.5f;

        [Tooltip("法线点积最大值：去噪时法线相似度上限")] [Range(0f, 1f)]
        public float denoiseNormalDotMax = 1f;

        [Tooltip("深度差异阈值：超过该阈值视为不同表面，不参与去噪混合")] [Range(0f, 0.5f)]
        public float denoiseDepthDiffTheshold = 0.15f;

        [Tooltip("阴影-法线贡献度：控制法线对阴影区域去噪的影响权重")] [Range(0f, 1f)]
        public float denoiseShadowNormalContribution = 0.15f;

        [Tooltip("颜色-法线贡献度：控制法线对颜色区域去噪的影响权重")] [Range(0f, 1f)]
        public float denoiseColorNormalContribution = 0.1f;

        [Tooltip("多采样法线距离：采样相邻像素法线进行混合，降低法线贴图高强度物体的闪烁抖动")] [Range(0f, 5f)]
        public float multiSampleNormalsDistance = 2f;

        [Space] [Header("物体厚度 & 深度排序")] [Tooltip("默认裁剪深度偏移：防止深度冲突，修正对象厚度计算错误")] [Range(0f, 0.2f)]
        public float defaultClipDepthBias = 0.01f;

        [Space] [Header("抗锯齿 - 边缘检测")] [Tooltip("调试边缘检测：红色像素 = 边缘区域，会执行高质量采样")]
        public bool debugAAEdgeDetect = false;

        [Tooltip("深度阈值：值越高，判定为边缘的像素越少，性能越高；配合调试模式使用")] [Range(0f, 1f)]
        public float aaEdgeDetectDepthThreshold = 0.15f;

        [Tooltip("法线点积阈值：值越低，判定为边缘的像素越少，性能越高；配合调试模式使用")] [Range(0f, 1f)]
        public float aaEdgeDetectDotThreshold = 0.5f;

        [Space] [Header("抗锯齿 - 边缘重建")] [Tooltip("法线贴图匹配阈值：边缘区域需要高低法线贴图达到该相似度才会填充像素")] [Range(0f, 1f)]
        public float aaNormalMapMatchThreshold = 0.85f;

        [Tooltip("最终合成抗锯齿范围：边缘搜索填充的最大距离")] [Range(0f, 10f)]
        public float finalCompositeAARange = 2f;
    }
}