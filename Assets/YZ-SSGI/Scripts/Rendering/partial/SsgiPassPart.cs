using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YZ_SSGI.Scripts.Core;
using YZ_SSGI.Scripts.Data;
using YZ_SSGI.Scripts.Settings;
using YZ_SSGI.Scripts.Wrapper;

namespace YZ_SSGI.Scripts.Rendering.partial
{
    public partial class SsgiPassPart : ScriptableRenderPass
    {
        #region 全局静态缓存

        /// <summary>
        /// 全局请求SSGI效果的物体列表
        /// </summary>
        public static readonly List<SsgiObject> RequestedObjects = new();

        /// <summary>
        /// 调试用渲染纹理映射表，存储调试RT与关联数据
        /// </summary>
        private static readonly Dictionary<RenderTexture, DebugRTData> DebugRenderTextures = new();

        /// <summary>
        /// 相机与反射探针包装类的映射字典，按相机管理反射探针
        /// </summary>
        private static readonly Dictionary<Camera, List<ReflectionProbeWrapper>> ReflectionProbeWrappers = new();

        /// <summary>
        /// 渲染纹理包装类实例列表，管理RT生命周期与复用
        /// </summary>
        private static readonly List<RTHandleWrapper> RTHandleWrappers = new();

        /// <summary>
        /// 相机帧计数器，用于多帧渲染时序控制
        /// </summary>
        private static readonly Dictionary<Camera, int> FrameCountTable = new();

        #endregion

        #region 渲染材质

        /// <summary>
        /// 背面厚度遮罩材质
        /// </summary>
        private Material _thicknessMaskMaterialBack;

        /// <summary>
        /// 正面厚度遮罩材质
        /// </summary>
        private Material _thicknessMaskMaterialFront;

        /// <summary>
        /// 顶点扩展材质，用于厚度计算
        /// </summary>
        private Material _ssgiExpandVerticesMaterial;

        /// <summary>
        /// SSGI物体渲染材质
        /// </summary>
        private Material _ssgiObjectMaterial;

        /// <summary>
        /// 光照捕获材质
        /// </summary>
        private Material _captureLightMaterial;

        /// <summary>
        /// 世界坐标重建材质
        /// </summary>
        private Material _worldPosMaterial;

        /// <summary>
        /// 法线捕获材质
        /// </summary>
        private Material _captureNormalsMaterial;

        /// <summary>
        /// 环境扫描材质（SSGI核心计算）
        /// </summary>
        private Material _scanEnvironmentMaterial;

        /// <summary>
        /// 图像降噪材质
        /// </summary>
        private Material _denoiseImageMaterial;

        /// <summary>
        /// 最终图像混合材质
        /// </summary>
        private Material _blitFinalImageMaterial;

        /// <summary>
        /// 调试用Blit材质
        /// </summary>
        private Material _debugBlitMaterial;

        #endregion

        #region 渲染核心引用

        /// <summary>
        /// 当前渲染器实例
        /// </summary>
        private ScriptableRenderer _renderer;

        /// <summary>
        /// SSGI配置设置
        /// </summary>
        private readonly SsgiSettings _settings;

        #endregion

        #region 渲染过滤与通道配置

        /// <summary>
        /// 需要释放的临时渲染纹理ID列表
        /// </summary>
        private readonly List<int> _rtsToRelease = new();

        /// <summary>
        /// 厚度检测渲染过滤设置
        /// </summary>
        private FilteringSettings _thicknessFilterSettings;

        /// <summary>
        /// 厚度检测使用的Shader标签列表
        /// </summary>
        private readonly List<ShaderTagId> _thicknessShaderTagIDList = new();

        #endregion

        #region 渲染格式与调试

        /// <summary>
        /// 半精度HDR渲染纹理格式（ARGBHalf）
        /// </summary>
        private readonly RenderTextureFormat _halfHDR = RenderTextureFormat.ARGBHalf;

        /// <summary>
        /// 全精度HDR渲染纹理格式（ARGBFloat）
        /// </summary>
        private readonly RenderTextureFormat _fullHDR = RenderTextureFormat.ARGBFloat;

        /// <summary>
        /// 场景加载回调是否已注册
        /// </summary>
        private readonly bool _sceneLoadedHooked;

        #endregion

        #region 反射探针管理

        /// <summary>
        /// 场景中所有反射探针数组
        /// </summary>
        private ReflectionProbe[] _allProbes;

        /// <summary>
        /// 过滤后的有效反射探针列表
        /// </summary>
        private readonly List<ReflectionProbe> _filteredProbes = new();

        /// <summary>
        /// 当前帧激活的反射探针列表
        /// </summary>
        private readonly List<ReflectionProbe> _activeProbes = new();

        /// <summary>
        /// 上一次收集探针的时间戳（节流控制）
        /// </summary>
        private float _probesLastCollectTimestamp;

        /// <summary>
        /// 相机视锥体6个平面（用于视锥剔除）
        /// </summary>
        private readonly Plane[] _frustumPlanes = new Plane[6];

        #endregion

        #region 时序控制

        /// <summary>
        /// 随机数数组，用于SSGI采样抖动
        /// </summary>
        private Vector2Int[] _rndNumbers;

        //todo: 优化：采样使用噪声图

        #endregion

        #region 多帧渲染与相机状态

        /// <summary>
        /// 上一帧多帧渲染单元尺寸，用于检测配置变化
        /// </summary>
        private int _prevMultiFrameCellSize;

        /// <summary>
        /// 备份的投影矩阵，用于渲染状态恢复
        /// </summary>
        private Matrix4x4 _backupProjectionMatrix;

        /// <summary>
        /// 当前相机渲染纹理描述符
        /// </summary>
        private RenderTextureDescriptor _currentCamTexDescriptor;

        #endregion

        #region Pass核心

        public SsgiPassPart(SsgiSettings settings)
        {
            _settings = settings;
            if (!SystemInfo.SupportsRenderTextureFormat(_halfHDR))
            {
                _halfHDR = RenderTextureFormat.ARGBFloat;
            }

            if (!_sceneLoadedHooked)
            {
                _sceneLoadedHooked = true;
                SceneManager.sceneUnloaded -= HandleSceneUnloaded;
                SceneManager.sceneUnloaded += HandleSceneUnloaded;
            }
        }

        public void Setup(ScriptableRenderer renderer)
        {
            _renderer = renderer;
        }

        /// <summary>
        /// 配置渲染通道的核心方法
        /// </summary>
        /// <param name="cmd">用于调度渲染指令的命令缓冲区</param>
        /// <param name="cameraTextureDescriptor">相机纹理的描述符，定义纹理格式、尺寸等参数</param>
        public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescriptor)
        {
            _currentCamTexDescriptor = cameraTextureDescriptor;
            RefreshInput();

            _thicknessShaderTagIDList.Clear();
            _thicknessShaderTagIDList.Add(new ShaderTagId("UniversalForward"));
            _thicknessShaderTagIDList.Add(new ShaderTagId("LightweightForward"));
            _thicknessShaderTagIDList.Add(new ShaderTagId("SRPDefaultUnlit"));
            _thicknessShaderTagIDList.Add(new ShaderTagId("Opaque"));
            renderPassEvent = _settings.renderPassEvent;
        }

        /// <summary>
        /// 刷新并配置渲染通道所需的输入资源类型
        /// <para>根据多帧渲染单元尺寸（multiFrameCellSize）动态决定是否需要运动向量（Motion）输入</para>
        /// </summary>
        private void RefreshInput()
        {
            if (_settings.quality.multiFrameCellSize > 0)
            {
                //当多帧渲染单元尺寸 > 0 时，启用 法线 + 深度 + 运动向量 输入，用于多帧采样等效果
                ConfigureInput(ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Depth |
                               ScriptableRenderPassInput.Motion);
            }
            else
            {
                //当多帧渲染单元尺寸 ≤ 0 时，仅启用 法线 + 深度 输入
                ConfigureInput(ScriptableRenderPassInput.Normal | ScriptableRenderPassInput.Depth);
            }
        }

        /// <summary>
        /// 执行渲染通道的核心方法
        /// </summary>
        /// <param name="context">渲染上下文，用于提交渲染指令</param>
        /// <param name="renderingData">渲染数据，包含相机、灯光、设置等渲染相关信息</param>
        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            if (_prevMultiFrameCellSize != _settings.quality.multiFrameCellSize)
            {
                RefreshInput();
                _prevMultiFrameCellSize = _settings.quality.multiFrameCellSize;
            }

            RenderSsgi(context, renderingData);
        }

        /// <summary>
        /// 场景卸载完成后的处理方法
        /// </summary>
        /// <param name="scene">已卸载的场景对象</param>
        private void HandleSceneUnloaded(Scene scene)
        {
            ReflectionProbeWrappers.Clear();
            RequestedObjects.Clear();
            _allProbes = null;
            // _lastEditorUpdateTimestamp = -1f;

            // 处理所有缓冲的实时任务
            foreach (var wrapper in RTHandleWrappers)
            {
                wrapper.Dispose();
            }

            RTHandleWrappers.Clear();
        }

        #endregion
    }
}