using UnityEngine;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI 光线步进设置
    /// 控制对象厚度、深度偏移、降噪、表面检测、接触阴影等核心光线追踪参数
    /// </summary>
    [CreateAssetMenu(fileName = "SSGI RayMarch Settings", menuName = "YZ-SSGI/RayMarch Settings")]
    public class SsgiRayMarchSettings : ScriptableObject
    {
        [Header("对象厚度计算")] [Tooltip("厚度检测层遮罩：指定参与厚度计算的物体层")]
        public LayerMask thicknessMaskLayers;

        [Tooltip("对象最小厚度：防止过薄物体产生异常阴影")] [Range(0f, 0.5f)]
        public float objectMinimalThickness = 0.1f;

        [Tooltip("对象外扩距离：扩展对象检测范围")] [Range(0f, 0.5f)]
        public float objectExpand;

        [Tooltip("对象轴心朝向法线偏移：修正模型轴心偏移导致的厚度错误")] [Range(0f, 1f)]
        public float objectPivotToNormal = 0.25f;

        [Space] [Header("降噪与深度偏移")] [Tooltip("光线步进深度偏移：缩短光线起始深度，避免小物体/法线贴图闪烁")] [Range(0.85f, 1f)]
        public float rayMarchDepthBias = 0.99f;

        [Tooltip("法线深度 Mip 层级：降低可过滤微小边缘，减少阴影闪烁")]
        public int rayMarchNormalDepthMipLevel = 2;

        [Tooltip("表面深度偏移最小值：法线匹配时所需的最小抬升距离")] [Range(0f, 1f)]
        public float rayMarchSurfaceDepthBiasMin = 0.05f;

        [Tooltip("表面深度偏移最大值：法线垂直时所需的最大抬升距离")] [Range(0f, 1f)]
        public float rayMarchSurfaceDepthBiasMax = 0.25f;

        [Space] [Header("光线检测阈值")] [Tooltip("光线最小命中次数：低于此次数不视为有效遮挡")] [Range(0, 5)]
        public int rayMarchMinimumHitCount = 2;

        [Tooltip("阴影去噪最小命中次数：过滤噪声阴影")] [Range(0, 16)]
        public int denoiseShadowsMinHitCount = 2;

        [Tooltip("接触阴影最小检测距离：近距离阴影精度")] public float rayMarchContactMinDistance = 0.01f;

        [Tooltip("投射阴影最小检测距离：远距离阴影精度")] public float rayMarchCastedMinDistance = 0.5f;
    }
}