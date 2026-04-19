using UnityEngine;

namespace YZ_SSGI.Scripts.Settings
{
    /// <summary>
    /// SSGI 光照计算核心设置<br/>
    /// 控制光线投射、GI接收、软硬混合光照、能量限制、前向/延迟渲染混合表现
    /// </summary>
    [CreateAssetMenu(fileName = "SSGI Lighting Settings", menuName = "YZ-SSGI/Lighting Settings")]
    public class SsgiLightingSettings : ScriptableObject
    {
        [Space(10)]
        [Header("光线投射（聚光灯效果）")]
        [Tooltip("光照投射最小点积：类似聚光灯内/外角度，负值允许光线穿透物体背面，消除硬切边")]
        [Range(-1f, 1f)]
        public float lightCastDotMin = 0.1f;

        [Tooltip("光照投射最大点积：控制光线投射的范围与衰减")]
        [Range(-1f, 1f)]
        public float lightCastDotMax = 1f;

        [Header("GI 光照接收（兰伯特光照行为）")]
        [Tooltip("光照接收最小点积：大于0更风格化，可强化光照；值接近时呈现卡通阴影效果")]
        [Range(-1f, 1f)]
        public float lightReceiveDotMin = 0.3f;

        [Tooltip("光照接收最大点积：小于1更风格化，可强化光照；值接近时呈现卡通阴影效果")]
        [Range(-1f, 1f)]
        public float lightReceiveDotMax = 0.8f;

        [Space(10)]
        [Header("编码光照方向（双层兰伯特混合）")]
        [Tooltip("柔和光照最小点积：控制柔和光照的接收范围")]
        [Range(-1f, 1f)]
        public float lightDirectionDotMinSoft = -0.25f;

        [Tooltip("柔和光照最大点积：控制柔和光照的接收范围")]
        [Range(-1f, 1f)]
        public float lightDirectionDotMaxSoft = 1f;

        [Tooltip("柔和光照强度：叠加到最终光照的强度系数")]
        [Range(0f, 1f)]
        public float lightDirectionIntensitySoft = 0.5f;

        [Space]
        [Tooltip("硬朗光照最小点积：控制硬朗光照的接收范围")]
        [Range(0f, 1f)]
        public float lightDirectionDotMinHard = 0.65f;

        [Tooltip("硬朗光照最大点积：控制硬朗光照的接收范围")]
        [Range(0f, 1f)]
        public float lightDirectionDotMaxHard = 1f;

        [Tooltip("硬朗光照强度：叠加到最终光照的强度系数")]
        [Range(0f, 2f)]
        public float lightDirectionIntensityHard = 1.25f;

        [Space(10)]
        [Header("阴影与兰伯特影响")]
        [Tooltip("阴影对兰伯特光照的影响权重")]
        [Range(0f, 1f)]
        public float shadowsLambertInfluence = 0.25f;

        [Space(10)]
        [Header("光照能量限制")]
        [Tooltip("最大光照衰减：限制光照计算的能量上限，避免近距离物体产生超高能量闪烁")]
        public float maxLightAttenuation = 10f;

        [Tooltip("最大输入能量：限制单像素贡献能量，降低可解决反射/边缘闪烁")]
        public float maxInputEnergy = 5f;

        [Tooltip("最大输出能量：限制最终合成的光照总能量，提高可增强泛光效果")]
        public float maxOutputEnergy = 50f;

        [Tooltip("距离能量增强：物体远离相机时补偿光照能量，1=默认，更高值强化补偿")]
        [Range(0f, 2f)]
        public float distanceEnergyBoost = 0.25f;

        [Space(10)]
        [Header("混合合成（通用）")]
        [Tooltip("基础反照率白度：将反照率与白色混合，提升色彩眩光效果")]
        [Range(0f, 1f)]
        public float minimumAlbedoWhiteness = 0.25f;

        [Space(10)]
        [Header("混合合成（延迟渲染专用）")]
        [Tooltip("高光色调：延迟渲染下的高光颜色（HDR）")]
        [ColorUsage(showAlpha: false, hdr: true)]
        public Color specularTint = new Color(0.2f, 0.24f, 0.3f);

        [Space(10)]
        [Header("混合合成（前向渲染专用）")]
        [Tooltip("反照率细节增强：提升前向渲染下反照率的细节表现")]
        [Range(0f, 1f)]
        public float albedoDetailBoost = 0.25f;

        [Tooltip("反照率细节增强 Mip 层级")]
        [Range(1, 6)]
        public int albedoDetailBoostMipLevle = 2;

        [Tooltip("雾色扣除：前向渲染无反照率GBuffer，需扣除雾色避免异常染色")]
        [Range(0f, 2f)]
        public float albedoSubtractFogColor = 0.1f;

        [Tooltip("天空色扣除：前向渲染扣除天空色，让反照率更自然")]
        [Range(0f, 2f)]
        public float albedoSubtractSkyColor = 1f;

        [Tooltip("反照率对比度：调整前向渲染反照率的对比度")]
        [Range(0f, 1f)]
        public float albedoContrast = 0.5f;
    }

}