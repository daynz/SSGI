using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using YZ_SSGI.Scripts.Core;
using YZ_SSGI.Scripts.Data;
using YZ_SSGI.Scripts.Enums;
using YZ_SSGI.Scripts.Settings;
using YZ_SSGI.Scripts.Utilities;
using YZ_SSGI.Scripts.Wrapper;
using Object = UnityEngine.Object;

namespace YZ_SSGI.Scripts.Rendering
{
    public class SsgiPass : ScriptableRenderPass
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
        //private static readonly List<RTWrapper> RTWrappers = new();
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

        public SsgiPass(SsgiSettings settings)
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
        /// SSGI主渲染入口方法
        /// <para>负责执行完整的屏幕空间全局光照渲染流程：条件检查 → 资源准备 → 多阶段渲染 → 最终输出</para>
        /// </summary>
        /// <param name="context">渲染上下文，用于提交SRP渲染指令</param>
        /// <param name="renderingData">当前帧渲染数据（相机、灯光、渲染状态）</param>
        private void RenderSsgi(ScriptableRenderContext context, RenderingData renderingData)
        {
            // 全局开关：SSGI未激活则直接退出
            if (!SsgiFeature.SsgiActive) return;
            var isSceneCam = false;
#if UNITY_EDITOR
            // 编辑器环境：判断是否为场景视图相机，控制是否在编辑器预览中渲染SSGI
            if (Array.IndexOf(Camera.allCameras, renderingData.cameraData.camera) == -1)
            {
                isSceneCam = renderingData.cameraData.camera.name != "SceneCamera";

                // 关闭场景视图显示 或 当前是场景相机 → 不执行SSGI
                if (!SsgiFeature.ShowInSceneView || isSceneCam)
                {
                    return;
                }
            }
#endif

            // 运行时相机必须挂载并启用SsgiCamera组件才生效
            if (renderingData.cameraData.camera.name != "SceneCamera")
            {
                var camComp = renderingData.cameraData.camera.GetComponent<SsgiCamera>();
                if (!camComp || !camComp.enabled)
                {
                    return;
                }
            }

            // 获取体积效果组件（SSGI配置）
            SsgiVolumeComponent ssgiComp = null;
            if (VolumeManager.instance != null)
            {
                ssgiComp = VolumeManager.instance.stack.GetComponent<SsgiVolumeComponent>();
            }

            // 体积组件未启用则退出
            if (!ssgiComp || !ssgiComp.active)
            {
                return;
            }

            #region 渲染分辨率限制（性能控制）

            // todo:分析
            // 根据设置限制最大GI渲染分辨率，降低性能开销
            var limitedResScale = 1f;
            var maxPixel = Mathf.Min(_currentCamTexDescriptor.width, _currentCamTexDescriptor.height);
            if (maxPixel > _settings.quality.maxGIResolution)
            {
                limitedResScale = _settings.quality.maxGIResolution / (float)maxPixel;
            }

            #endregion

            #region 功能开关计算

            // todo:分析
            // 光线步进阴影（需开启光线步进 + 阴影强度>0）
            var doShadows = _settings.quality.useRayMarchedShadows && _settings.rayMarch &&
                            ssgiComp.ShadowIntensity.value > 0;

            // 编码光照方向（需开启编码 + 光向影响>0）
            var doEncodeLightDir =
                _settings.quality.useEncodedLightDirections && ssgiComp.LightDirInfluence.value > 0.0f;

            #endregion

            #region 阶段1：重建世界空间位置，法线，深度

            // 从深度纹理重建世界坐标
            CaptureWorldPositionsAndDepth(context, renderingData, limitedResScale);
            // 捕获法线纹理
            CaptureNormalsAndDepth(context, renderingData, limitedResScale);

            #endregion

            #region 阶段2：渲染 SSGI 物体遮罩（SSGIObjects）和厚度遮罩

            // 备份相机投影矩阵，防止渲染流程中被修改
            _backupProjectionMatrix = renderingData.cameraData.camera.projectionMatrix;

            // todo: 渲染SSGI物体 似乎有问题
            // 渲染SSGI物体
            WriteSsgiObjects(context, renderingData, limitedResScale);

            // 开启阴影时才渲染厚度遮罩
            if (doShadows)
            {
                WriteThicknessMask(context, renderingData, limitedResScale);
            }

            #endregion

            #region 阶段3：反射探针

            // 收集场景中所有反射探针
            CollectReflectionProbes(renderingData.cameraData.camera);
            // 过滤出当前相机有效探针
            FilterActiveReflectionProbes(renderingData.cameraData.camera, ssgiComp);

            #endregion

            #region 阶段4：环境捕获 & SSGI核心计算 & 后处理

            // 捕获屏幕图像与光照数据
            CaptureScreenAndLight(context, renderingData, limitedResScale);

            // 执行主SSGI光线步进/采样计算
            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            GatherSsgi(isSceneCam, context, renderingData, limitedResScale, doShadows, ssgiComp, doEncodeLightDir);

            // 调试RT捕获
            // CaptureDebugRtSsgi(context, renderingData, doEncodeLightDir);

            // 降噪
            Denoise(context, renderingData, limitedResScale, doEncodeLightDir);

            // 最终混合到屏幕
            BlitToScreen(context, renderingData, limitedResScale, ssgiComp);

            // 其余调试RT输出
            // CaptureDebugRTOthers(context, renderingData, doEncodeLightDir);

            #endregion

            #region 释放临时渲染纹理（避免内存泄漏）

            var cmd = CommandBufferPool.Get("YZ_SSGI_ReleaseRTs");

            // 释放本帧所有临时RT
            foreach (var nameID in _rtsToRelease)
            {
                cmd.ReleaseTemporaryRT(nameID);
            }

            _rtsToRelease.Clear();

            // 提交释放指令
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            CommandBufferPool.Release(cmd);

            #endregion
        }

        #endregion

        #region 阶段 1：重建世界空间位置，法线，深度

        /// <summary>
        /// 捕获世界位置与深度信息
        /// <para>通过深度纹理重建世界坐标，并将结果存储到渲染目标中</para>
        /// </summary>
        /// <param name="context">渲染上下文，用于提交渲染指令</param>
        /// <param name="renderingData">渲染数据（包含相机、光源、批次等信息）</param>
        /// <param name="limitedResScale">限制分辨率的缩放比例，用于调整渲染目标尺寸</param>
        private void CaptureWorldPositionsAndDepth(ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale)
        {
            // 获取渲染纹理描述符（使用半精度HDR格式）
            var descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, limitedResScale);
            var cam = renderingData.cameraData.camera;
            var camPos = cam.transform.position;
            if (cam.orthographic && cam.nearClipPlane < 0f)
                camPos += cam.transform.forward * cam.nearClipPlane;
            
            // 深度转世界坐标材质
            if (!_worldPosMaterial)
            {
                _worldPosMaterial = new Material(Shader.Find("YZ_SSGI/YZ-DepthToWorldPos"));
            }

            Shader.SetGlobalVector(ShaderIDs.CamWorldPosition, camPos);
            Shader.SetGlobalVector(ShaderIDs.CamWorldForward, cam.transform.forward);

            // 获取命令缓冲区并命名
            var cmd = CommandBufferPool.Get("YZ_SSGI_WorldPositions");

            // 生成/复用缓冲RT，用于存储世界坐标结果
            var target = SsgiUtility.GenBufferedRTHandle(RTHandleWrappers, SsgiPassType.WorldPositions,
                renderingData.cameraData.camera, descriptor, FilterMode.Point);
            
            // 执行Shader：从深度纹理重建世界坐标并写入目标
            cmd.Blit(renderingData.cameraData.renderer.cameraDepthTargetHandle, target, _worldPosMaterial);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        /// <summary>
        /// 捕获法线与深度信息
        /// <para>生成高分辨率和低分辨率两个版本的法线纹理，低分辨率版本支持 Mipmap 生成</para>
        /// </summary>
        /// <param name="context">渲染上下文，用于提交渲染指令</param>
        /// <param name="renderingData">渲染数据，包含相机、设置等渲染相关信息</param>
        /// <param name="limitedResScale">限制分辨率的缩放比例，用于调整低分辨率法线纹理尺寸</param>
        private void CaptureNormalsAndDepth(ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale)
        {
            Shader.SetGlobalInt(ShaderIDs.UseDeferred, _settings.useDeferredRendering ? 1 : 0);

            var cam = renderingData.cameraData.camera;

            var cmd = CommandBufferPool.Get("YZ_SSGI_DepthNormals");

            if (!_captureNormalsMaterial)
            {
                _captureNormalsMaterial = new Material(Shader.Find("YZ_SSGI/YZ-CaptureNormals"));
            }

            RenderTextureDescriptor descriptor;

            // 高分辨率法线（开关控制）
            if (_settings.quality.useGenHighQualityNormals)
            {
                descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, limitedResScale);
                cmd.GetTemporaryRT(ShaderIDs.YZSsgiNormalsHq, descriptor, FilterMode.Point);

                _captureNormalsMaterial.SetTexture(
                    ShaderIDs.WorldPositions,
                    SsgiUtility.FetchBufferedRTHandleWrapper(RTHandleWrappers, SsgiPassType.WorldPositions, cam).RT1
                );

                cmd.Blit(null, ShaderIDs.YZSsgiNormalsHq, _captureNormalsMaterial);
                _rtsToRelease.Add(ShaderIDs.YZSsgiNormalsHq);
            }

            // 低分辨率法线（始终生成）
            var lqRenderScale = _settings.quality.ssgiRenderScale * limitedResScale;
            descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, lqRenderScale);
            descriptor.mipCount = Mathf.Max(1, _settings.rayMarch.rayMarchNormalDepthMipLevel);

            cmd.GetTemporaryRT(ShaderIDs.YZSsgiNormalsLq, descriptor, FilterMode.Point);

            // 根据是否开启HQ，选择正确的源纹理，避免材质丢失报错
            if (_settings.quality.useGenHighQualityNormals)
            {
                // 有HQ：从HQ降采样到LQ
                cmd.Blit(ShaderIDs.YZSsgiNormalsHq, ShaderIDs.YZSsgiNormalsLq);
            }
            else
            {
                // 无HQ：直接渲染法线到LQ（最安全、不依赖任何RT）
                cmd.Blit(null, ShaderIDs.YZSsgiNormalsLq, _captureNormalsMaterial);
            }

            _rtsToRelease.Add(ShaderIDs.YZSsgiNormalsLq);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        #endregion

        #region 阶段 2：物体遮罩(SSGIObjects)和厚度遮罩(生成厚度掩码)

        private void WriteSsgiObjects(ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale)
        {
            if (!_ssgiObjectMaterial)
            {
                _ssgiObjectMaterial = new Material(Shader.Find("YZ_SSGI/SSGIObjects"));
            }

            var requiresSsgiObjectsRendering =
                _settings.advanced.useSsgiObjectOverrides &&
                RequestedObjects.Count(item => item && item.RequiresSsgiMaskRendering) > 0;

            Shader.SetGlobalFloat(ShaderIDs.DefaultClipDepthBias, _settings.advanced.defaultClipDepthBias);
            Shader.SetGlobalInt(ShaderIDs.UseSsgiObjects, requiresSsgiObjectsRendering ? 1 : 0);

            var cmd = CommandBufferPool.Get("YZ_SSGI_SSGIObjects");
            var descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, limitedResScale, true);
            SsgiUtility.SetTempRTActive(context, cmd, descriptor, ShaderIDs.YZSsgiSsgiObjects, Color.white);
            SsgiUtility.LimitFarClipPlane(renderingData, cmd, _settings.ssgiRangeMax);
            _rtsToRelease.Add(ShaderIDs.YZSsgiSsgiObjects);

            GeometryUtility.CalculateFrustumPlanes(renderingData.cameraData.camera, _frustumPlanes);
            foreach (var obj in RequestedObjects.Where(obj => obj.RequiresSsgiMaskRendering))
            {
                for (var i = 0; i < obj.AffectedRenderers.Count; i++)
                {
                    var renderer = obj.AffectedRenderers[i];
                    if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                        !GeometryUtility.TestPlanesAABB(_frustumPlanes, renderer.bounds))
                    {
                        continue;
                    }

                    for (var j = 0; j < obj.SubMeshCounts[i]; j++)
                    {
                        cmd.DrawRenderer(renderer, _ssgiObjectMaterial, j, 0);
                    }
                }
            }

            cmd.SetProjectionMatrix(renderingData.cameraData.GetProjectionMatrix());
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        private void WriteThicknessMask(ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale)
        {
            if (!_thicknessMaskMaterialBack)
            {
                _thicknessMaskMaterialBack = new Material(Shader.Find("YZ_SSGI/ThicknessMaskBack"));
            }

            if (!_thicknessMaskMaterialFront)
            {
                _thicknessMaskMaterialFront = new Material(Shader.Find("YZ_SSGI/ThicknessMaskFront"));
            }

            var cmd = CommandBufferPool.Get("YZ_SSGI_ThicknessMask");

            var sortingCriteria = renderingData.cameraData.defaultOpaqueSortFlags;
            var drawingSettings =
                CreateDrawingSettings(_thicknessShaderTagIDList, ref renderingData, sortingCriteria);
            var descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, RenderTextureFormat.RFloat,
                _settings.quality.ssgiRenderScale * limitedResScale, true);

            drawingSettings.overrideMaterialPassIndex = 0;
            drawingSettings.enableDynamicBatching = true;
            drawingSettings.enableInstancing = true;

            _thicknessFilterSettings = FilteringSettings.defaultValue;
            _thicknessFilterSettings.layerMask = _settings.rayMarch.thicknessMaskLayers;

            //Set pivot-vs-normal: How to 'grow' the mesh when rendering the mask
            Shader.SetGlobalFloat(ShaderIDs.ObjectThicknessPivotVSNormal, _settings.rayMarch.objectPivotToNormal);
            Shader.SetGlobalFloat(ShaderIDs.ObjectMinThickness, _settings.rayMarch.objectMinimalThickness);

            void RenderGeo()
            {
                //Expand and render
                if (_settings.rayMarch.objectExpand > 0.0f)
                {
                    SsgiUtility.LimitFarClipPlane(renderingData, cmd, _settings.shadowMaxDistance);
                    cmd.SetGlobalFloat(ShaderIDs.ThicknessMaskExpand, _settings.rayMarch.objectExpand);
                    context.ExecuteCommandBuffer(cmd);
                    context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref _thicknessFilterSettings);
                }

                //Normal size and re-render
                SsgiUtility.LimitFarClipPlane(renderingData, cmd, _settings.shadowMaxDistance);
                cmd.SetGlobalFloat(ShaderIDs.ThicknessMaskExpand, 0.0f);
                context.ExecuteCommandBuffer(cmd);
                context.DrawRenderers(renderingData.cullResults, ref drawingSettings, ref _thicknessFilterSettings);
            }

            //Pre-render custom depth-pass as Unity's depth in Orthographic messes up everything
            //Pass 1: Setup rendertarget
            descriptor.colorFormat = RenderTextureFormat.RHalf;
            var nameIDPrePass = Shader.PropertyToID("_YZ_SSGI_ThicknessMask_Prepass");
            SsgiUtility.SetTempRTActive(context, cmd, descriptor, nameIDPrePass);

            //Pass 1: Start drawing
            drawingSettings.overrideMaterial = _thicknessMaskMaterialBack;
            drawingSettings.overrideMaterialPassIndex = 0;
            RenderGeo();
            _rtsToRelease.Add(nameIDPrePass);

            //Pass 2: Setup render target
            descriptor.colorFormat = RenderTextureFormat.RGHalf;
            var nameIDPostPass = Shader.PropertyToID("_YZ_SSGI_ThicknessMask");
            SsgiUtility.SetTempRTActive(context, cmd, descriptor, nameIDPostPass, Color.green);

            //Pass 2: Ortho & slipping Depth-issue work-around
            drawingSettings.overrideMaterialPassIndex = 0;
            drawingSettings.overrideMaterial = _thicknessMaskMaterialFront;
            RenderGeo();
            _rtsToRelease.Add(nameIDPostPass);

            //Done
            CommandBufferPool.Release(cmd);
        }

        #endregion

        #region 阶段 3：反射探针

        private void CollectReflectionProbes(Camera cam)
        {
            if (!ReflectionProbeWrappers.ContainsKey(cam))
            {
                ReflectionProbeWrappers.Add(cam, new List<ReflectionProbeWrapper>());
            }

            var time = SsgiUtility.GetTime();
            if (_allProbes == null ||
                time - _probesLastCollectTimestamp > _settings.fallback.collectReflectionProbesInterval)
            {
                _allProbes = Object.FindObjectsOfType<ReflectionProbe>();

                //更新所有相机的包装件
                foreach (var pair in ReflectionProbeWrappers)
                {
                    foreach (var probe in _allProbes)
                    {
                        if (pair.Value.FindIndex(item => item.Probe == probe) == -1)
                        {
                            pair.Value.Add(new ReflectionProbeWrapper(probe));
                        }
                    }
                }
            }

            _probesLastCollectTimestamp = time;
        }

        private void FilterActiveReflectionProbes(Camera camera, SsgiVolumeComponent ssgiComp)
        {
            //默认情况下该功能处于禁用状态，仅当检测到此摄像头存在有效探测设备时才启用
            Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackDirectIntensity, 0f);
            Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackIndirectIntensity, 0f);

            //Early return when disabled
            if (_allProbes == null)
            {
                return;
            }

            if (_settings.quality.maxProbesPerPixel == 0)
            {
                return;
            }

            //Setup cheap non-alloc data
            GeometryUtility.CalculateFrustumPlanes(camera, _frustumPlanes);
            _filteredProbes.Clear();
            foreach (var probe in _allProbes)
            {
                if (!probe || !probe.texture || !probe.enabled || !probe.gameObject.activeInHierarchy ||
                    !GeometryUtility.TestPlanesAABB(_frustumPlanes, probe.bounds))
                {
                    continue;
                }

                _filteredProbes.Add(probe);
            }

            //Sort probes - Highest score wins
            var center = camera.transform.position;
            var forward = camera.transform.forward;
            _filteredProbes.Sort((a, b) =>
                GetProbeSortingValue(b, center, forward).CompareTo(GetProbeSortingValue(a, center, forward)));

            //Get correct delta-time
            var deltaTime = Time.deltaTime; // GetDeltaTime();

            //Populate a new list based on Fade-status
            if (ReflectionProbeWrappers.TryGetValue(camera, out var wrappers))
            {
                _activeProbes.Clear();
                foreach (var wrapper in wrappers)
                {
                    var idx = _filteredProbes.IndexOf(wrapper.Probe);
                    var target = (idx != -1 && idx < _settings.quality.maxProbesPerPixel) ? 1f : 0f;
                    wrapper.Fade = Mathf.MoveTowards(wrapper.Fade, target,
                        deltaTime / _settings.fallback.enterExitFadeDuration);
                    if (wrapper.Fade > 0f && wrapper.Probe)
                    {
                        _activeProbes.Add(wrapper.Probe);
                    }
                }

                if (_activeProbes.Count > 0)
                {
                    _activeProbes.Sort((a, b) => _filteredProbes.IndexOf(a).CompareTo(_filteredProbes.IndexOf(b)));

                    Shader.SetGlobalInt(ShaderIDs.SsgiRefProbeCount, _activeProbes.Count);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiRefProbeMip, _settings.fallback.probeSampleMipLevel);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiRefProbeFalloff, _settings.fallback.probeVolumeFalloffDistance);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiRefProbeRealtimeIntensity,
                        _settings.fallback.probeRealtimeIntensity);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiRefProbeRealtimeSaturation,
                        _settings.fallback.probeRealtimeSaturation);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiRefProbeRealtimePower, _settings.fallback.probeRealtimeExp);

                    for (var i = 0; i < _activeProbes.Count; i++)
                    {
                        var wrapper = wrappers.Find(item => item.Probe == _activeProbes[i]);
                        Shader.SetGlobalTexture("_ssgi_refProbe_texture_" + i, _activeProbes[i].texture);
                        Shader.SetGlobalVector("_ssgi_refProbe_center_" + i, _activeProbes[i].bounds.center);
                        Shader.SetGlobalVector("_ssgi_refProbe_source_" + i, _activeProbes[i].transform.position);
                        Shader.SetGlobalVector("_ssgi_refProbe_extents_" + i, _activeProbes[i].bounds.extents);
                        Shader.SetGlobalVector("_ssgi_refProbe_rayInfo_" + i,
                            SsgiUtility.GetRefProbeRayMarchParams(camera, _activeProbes[i].transform.position));

                        //Intensity
                        var intensity = _activeProbes[i].intensity * wrapper.Fade;
                        if (wrapper.Override)
                        {
                            intensity *= wrapper.Override.intensityMultiplier;
                        }

                        Shader.SetGlobalVector("_ssgi_refProbe_params_" + i,
                            new Vector4(intensity, _activeProbes[i].textureHDRDecodeValues.y,
                                _activeProbes[i].textureHDRDecodeValues.w, 0f));
                    }

                    //Pass composition-settings
                    Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackDirectIntensity,
                        ssgiComp.FallbackDirectIntensity.value);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackDirectSaturation,
                        ssgiComp.FallbackDirectSaturation.value);
                    Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackDirectPower, ssgiComp.FallbackDirectPower.value);

                    if (_settings.quality.applyIndirectReflectionProbes)
                    {
                        Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackIndirectIntensity,
                            ssgiComp.FallbackDirectIntensity.value *
                            _settings.fallback.fallbackIndirectIntensityMultiplier);
                        Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackIndirectSaturation,
                            ssgiComp.FallbackDirectSaturation.value *
                            _settings.fallback.fallbackIndirectSaturationMultiplier);
                        Shader.SetGlobalFloat(ShaderIDs.SsgiFallbackIndirectPower,
                            ssgiComp.FallbackDirectPower.value * _settings.fallback.fallbackIndirectPowerMultiplier);
                    }
                }
            }
        }

        #endregion

        #region 阶段 4：环境捕获 & SSGI核心计算 & 后处理

        private void CaptureScreenAndLight(ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale)
        {
            // 安全获取相机
            var cameraData = renderingData.cameraData;

            // 初始化材质（懒加载）
            if (!_captureLightMaterial)
            {
                // 生成光照图
                var lightShader = Shader.Find("YZ_SSGI/YZ-CaptureLight");
                if (!lightShader)
                    return;

                _captureLightMaterial = new Material(lightShader)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            if (!_ssgiExpandVerticesMaterial)
            {
                // 绘制膨胀物体
                var expandShader = Shader.Find("YZ_SSGI/YZ-ExpandVertices");
                if (!expandShader)
                    return;

                _ssgiExpandVerticesMaterial = new Material(expandShader)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
            }

            // 命令池获取
            var cmd = CommandBufferPool.Get("YZ_SSGI_ScreenLightCapture");

            // 全屏截图 (ScreenCapture)
            var descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, limitedResScale);

            // 仅需要时开启Mipmap
            var needMip = !_settings.useDeferredRendering && _settings.lighting.albedoDetailBoost > 0f;
            descriptor.useMipMap = needMip;
            descriptor.autoGenerateMips = needMip;
            if (needMip)
            {
                descriptor.mipCount = Mathf.Max(1, Mathf.CeilToInt(_settings.lighting.albedoDetailBoostMipLevle));
            }

            var screenCaptureID = Shader.PropertyToID("_YZ_SSGI_ScreenCapture");
            cmd.GetTemporaryRT(screenCaptureID, descriptor, FilterMode.Trilinear);
            cmd.Blit(renderingData.cameraData.renderer.cameraColorTargetHandle, screenCaptureID);
            _rtsToRelease.Add(screenCaptureID);

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            // 2. 设置世界位置纹理
            var worldPosWrapper = SsgiUtility.FetchBufferedRTHandleWrapper(
                RTHandleWrappers,
                SsgiPassType.WorldPositions,
                cameraData.camera
            );

            if (worldPosWrapper is { RT1: not null })
            {
                _captureLightMaterial.SetTexture(ShaderIDs.WorldPositions, worldPosWrapper.RT1);
            }

            // 3. 反射探针阴影配置
            var refProbeSamples = _settings.quality.reflectionProbeFallbackIndirectShadows
                ? _settings.quality.reflectionProbeFallbackRayMarchSamples
                : 0;

            cmd.SetGlobalInt(ShaderIDs.SsgiRefProbeRayMarchSamples, refProbeSamples);

            // 4. 光照捕获 RT
            var renderScale = _settings.quality.ssgiRenderScale * limitedResScale;
            descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, _halfHDR, renderScale);
            descriptor.useMipMap = false;
            descriptor.autoGenerateMips = false;

            var lightCaptureID = Shader.PropertyToID("_YZ_SSGI_LightCapture");
            cmd.GetTemporaryRT(lightCaptureID, descriptor, FilterMode.Point);
            cmd.Blit(renderingData.cameraData.renderer.cameraColorTargetHandle, lightCaptureID, _captureLightMaterial);
            _rtsToRelease.Add(lightCaptureID);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();

            Shader.SetGlobalFloat(ShaderIDs.AlbedoBoost, _settings.lighting.albedoDetailBoost);
            Shader.SetGlobalFloat(ShaderIDs.AlbedoBoostMipLevel, _settings.lighting.albedoDetailBoostMipLevle);

            _ssgiExpandVerticesMaterial.SetFloat(ShaderIDs.OneOverScreenResX, 1f / descriptor.width);
            _ssgiExpandVerticesMaterial.SetFloat(ShaderIDs.OneOverScreenResY, 1f / descriptor.height);

            var rangeMax = _settings.ssgiRangeMax;
            _ssgiExpandVerticesMaterial.SetFloat(ShaderIDs.ExpandRangeMin,
                rangeMax * _settings.advanced.expandObjectsRangeFactorMin);
            _ssgiExpandVerticesMaterial.SetFloat(ShaderIDs.ExpandRangeMax,
                rangeMax * _settings.advanced.expandObjectsRangeFactorMax);

            // 6. 绘制扩展顶点对象
            cmd.SetRenderTarget(lightCaptureID);
            SsgiUtility.LimitFarClipPlane(renderingData, cmd, rangeMax);
            GeometryUtility.CalculateFrustumPlanes(cameraData.camera, _frustumPlanes);

            // 缓存相机剔除掩码，减少遍历判断
            var cameraCullingMask = cameraData.camera.cullingMask;

            foreach (var obj in RequestedObjects.Where(obj => obj && obj.RequiresVertexExpandRendering))
            {
                for (var i = 0; i < obj.AffectedRenderers.Count; i++)
                {
                    var renderer = obj.AffectedRenderers[i];
                    if (!renderer
                        || !renderer.enabled
                        || !renderer.gameObject.activeInHierarchy
                        || (cameraCullingMask & (1 << renderer.gameObject.layer)) == 0
                        || !GeometryUtility.TestPlanesAABB(_frustumPlanes, renderer.bounds))
                    {
                        continue;
                    }

                    var subMeshCount = obj.SubMeshCounts[i];
                    for (var j = 0; j < subMeshCount; j++)
                    {
                        cmd.DrawRenderer(renderer, _ssgiExpandVerticesMaterial, j, 0);
                    }
                }
            }

            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
            CommandBufferPool.Release(cmd);
        }

        private void GatherSsgi(bool isSceneCam, ScriptableRenderContext context, RenderingData renderingData,
            float limitedResScale, bool doShadows, SsgiVolumeComponent ssgiComp, bool doEncodeLightDir)
        {
            if (!_scanEnvironmentMaterial)
            {
                _scanEnvironmentMaterial = new Material(Shader.Find("YZ_SSGI/YZ-SSGICore"));
            }

            // 多帧采样尺寸警告（2会产生浮点误差）
            if (_settings.quality.multiFrameCellSize == 2)
            {
                Debug.LogWarning("多帧单元尺寸设为2，会引发舍入误差。请将其设为0以禁用该功能，或在质量设置中设为3及以上数值。");
            }

            var cam = renderingData.cameraData.camera;

            // 多帧重投影（时间性抗锯齿）
            Shader.SetGlobalInt(
                ShaderIDs.DebugReprojection,
                _settings.debugReprojection ? 1 : 0
            );
            Shader.SetGlobalFloat(
                ShaderIDs.MultiframeCellSize,
                isSceneCam || !Application.isPlaying ? 0 : _settings.quality.multiFrameCellSize
            );
            Shader.SetGlobalFloat(
                ShaderIDs.MultiframeEnergyFalloff,
                _settings.quality.multiFrameEnergyFalloff
            );
            Shader.SetGlobalFloat(
                ShaderIDs.MultiframeDist,
                _settings.advanced.multiFrameDistanceThreshold
            );
            Shader.SetGlobalFloat(
                ShaderIDs.MultiframeShadowCompensate,
                _settings.advanced.multiFrameShadowCompensate
            );
            Shader.SetGlobalInt(
                ShaderIDs.MultiframeApplyMultisample,
                _settings.advanced.multiFrameApplyMultiSample ? 1 : 0
            );

            if (_settings.quality.multiFrameCellSize > 0)
            {
                var cellSqr = _settings.quality.multiFrameCellSize * _settings.quality.multiFrameCellSize;
                if (_rndNumbers == null || _rndNumbers.Length != cellSqr)
                {
                    _rndNumbers = new Vector2Int[cellSqr];
                    var i = 0;
                    for (var x = 0; x < _settings.quality.multiFrameCellSize; x++)
                    {
                        for (var y = 0; y < _settings.quality.multiFrameCellSize; y++)
                        {
                            _rndNumbers[i++] = new Vector2Int(x, y);
                        }
                    }

                    SsgiUtility.Shuffle(_rndNumbers);
                }

                // 帧计数管理
                FrameCountTable.TryAdd(cam, 0);

                FrameCountTable[cam]++;
                Shader.SetGlobalVector(ShaderIDs.RndPixel, (Vector2)_rndNumbers[FrameCountTable[cam] % cellSqr]);
            }

            // 渲染目标描述符
            var descriptor = SsgiUtility.GetDescriptor(
                _currentCamTexDescriptor,
                doEncodeLightDir ? _fullHDR : _halfHDR,
                _settings.quality.ssgiRenderScale * limitedResScale
            );

            // 基础采样参数
            Shader.SetGlobalInt(ShaderIDs.SsgiSamplesHq, _settings.quality.ssgiSamplesHq);
            Shader.SetGlobalInt(ShaderIDs.SsgiSamplesBackfill, _settings.quality.ssgiSamplesBackfill);
            Shader.SetGlobalFloat(ShaderIDs.SsgiSamplesReduction, _settings.advanced.ssgiSamplesReduction);
            Shader.SetGlobalVector(ShaderIDs.SsgiRes, new Vector4(descriptor.width, descriptor.height, 0f, 0f));
            Shader.SetGlobalFloat(ShaderIDs.EdgeVignette, _settings.advanced.searchEdgeVignette);
            Shader.SetGlobalInt(ShaderIDs.DoEncodeLightDir, doEncodeLightDir ? 1 : 0);
            Shader.SetGlobalFloat(ShaderIDs.MultiSampleNormalDistance, _settings.advanced.multiSampleNormalsDistance);
            Shader.SetGlobalFloat(ShaderIDs.ScanBaseRange, _settings.advanced.search2DRange);
            Shader.SetGlobalFloat(ShaderIDs.ScanRatioY, descriptor.height / (float)descriptor.width);
            Shader.SetGlobalFloat(ShaderIDs.ScanNoise, _settings.advanced.search2DNoise);

            // 屏幕空间搜索范围
            Shader.SetGlobalFloat(ShaderIDs.ScanDepthThresholdFactor, _settings.advanced.scanDepthThresholdFactor);
            Shader.SetGlobalFloat(ShaderIDs.SsgiRangeMax, _settings.ssgiRangeMax);
            Shader.SetGlobalFloat(ShaderIDs.SsgiRangeMin, _settings.ssgiRangeMin);

            // 光照能量
            Shader.SetGlobalFloat(ShaderIDs.MaxLightAttenuation, _settings.lighting.maxLightAttenuation);
            Shader.SetGlobalFloat(ShaderIDs.MaxInputEnergy, _settings.lighting.maxInputEnergy);
            Shader.SetGlobalFloat(ShaderIDs.FrustumPixelSize,
                2f * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2f) * _settings.lighting.distanceEnergyBoost);

            // SSGI 体积参数
            Shader.SetGlobalFloat(ShaderIDs.SsgiIntensity, ssgiComp.LightIntensity.value * 100f);
            Shader.SetGlobalFloat(ShaderIDs.LightFalloffDistance, ssgiComp.LightFalloffDistance.value);
            Shader.SetGlobalFloat(ShaderIDs.SkyboxInfluence, ssgiComp.SkyboxInfluence.value);

            // 光照投射/接收范围
            Shader.SetGlobalFloat(ShaderIDs.LightCastDotMin, _settings.lighting.lightCastDotMin);
            Shader.SetGlobalFloat(ShaderIDs.LightCastDotMax, _settings.lighting.lightCastDotMax);
            Shader.SetGlobalFloat(ShaderIDs.LightReceiveDotMin, _settings.lighting.lightReceiveDotMin);

            // 根据是否编码光照方向自动修正接收上限
            Shader.SetGlobalFloat(ShaderIDs.LightReceiveDotMax,
                _settings.quality.useEncodedLightDirections
                    ? _settings.lighting.lightReceiveDotMax
                    : Mathf.Min(1f, _settings.lighting.lightReceiveDotMax * 2f)
            );

            // 相机深度截断
            Shader.SetGlobalFloat(ShaderIDs.DepthCutoffNear, _settings.advanced.camCutoffNear);
            Shader.SetGlobalFloat(ShaderIDs.DepthCutoffFar, _settings.advanced.camCutoffFar);

            // 基于距离的扫描范围
            var distance = _settings.ssgiRangeMax * _settings.scanDepth2DRangeFactor *
                           _settings.quality.scanDepthMultiplier;
            Shader.SetGlobalFloat(
                ShaderIDs.ScanSizeDistanceMultiplier,
                Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)
            );
            Shader.SetGlobalFloat(
                ShaderIDs.ScanSizeDistanceThreshold,
                distance
            );
            Shader.SetGlobalFloat(
                ShaderIDs.ScanSizeDistanceBaseSize,
                distance * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)
            );
            Shader.SetGlobalFloat(
                ShaderIDs.ScanSizeOrtho,
                _settings.orthographic2DRangeFactor * _settings.quality.scanDepthMultiplier
            );

            // 阴影相关（开关控制）
            if (doShadows)
            {
                Shader.SetGlobalFloat(ShaderIDs.ShadowIntensity, ssgiComp.ShadowIntensity.value);

                // 阴影范围与强度
                Shader.SetGlobalFloat(ShaderIDs.ContactShadowRange, ssgiComp.ContactShadowsRange.value);
                Shader.SetGlobalFloat(ShaderIDs.CastedShadowRange, ssgiComp.CastedShadowsRange.value);
                Shader.SetGlobalFloat(ShaderIDs.CastedShadowIntensity, ssgiComp.CastedShadowsIntensity.value);
                Shader.SetGlobalFloat(ShaderIDs.CastedShadowOmniDir, ssgiComp.CastedShadowsOmniDirectional.value);
                Shader.SetGlobalFloat(ShaderIDs.ResultShadowsContrast, ssgiComp.ShadowContrast.value);
                Shader.SetGlobalFloat(ShaderIDs.ContactShadowSoftKnee, ssgiComp.ContactShadowsSoftKnee.value);
                Shader.SetGlobalFloat(ShaderIDs.CastedShadowSoftKnee, ssgiComp.CastedShadowsSoftKnee.value);

                // 光线步进
                Shader.SetGlobalFloat(ShaderIDs.RayMarchMinDistance, _settings.shadowMinDistance);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchMaxDistance, _settings.shadowMaxDistance);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchSamplesHq, _settings.quality.rayMarchSamplesHq);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchSamplesBackfill, _settings.quality.rayMarchSamplesBackfill);
                Shader.SetGlobalFloat(
                    ShaderIDs.RayMarchCubicDistanceFalloff,
                    _settings.quality.rayMarchCubicDistanceFalloff
                );
                Shader.SetGlobalFloat(
                    ShaderIDs.RayMarchDepthBias,
                    _settings.rayMarch.rayMarchDepthBias
                );
                Shader.SetGlobalInt(
                    ShaderIDs.RayMarchNormalDepthMipLevel,
                    _settings.rayMarch.rayMarchNormalDepthMipLevel
                );
                Shader.SetGlobalFloat(
                    ShaderIDs.RayMarchSurfaceDepthBiasMin,
                    _settings.rayMarch.rayMarchSurfaceDepthBiasMin
                );
                Shader.SetGlobalFloat(
                    ShaderIDs.RayMarchSurfaceDepthBiasMax,
                    _settings.rayMarch.rayMarchSurfaceDepthBiasMax
                );
                Shader.SetGlobalFloat(ShaderIDs.RayMarchMinHitCount, _settings.rayMarch.rayMarchMinimumHitCount);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchContactMinDist, _settings.rayMarch.rayMarchContactMinDistance);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchCastedMinDist, _settings.rayMarch.rayMarchCastedMinDistance);
                Shader.SetGlobalFloat(ShaderIDs.RayMarchShorten, _settings.quality.rayMarchMaxRangeFactor);
            }
            else
            {
                Shader.SetGlobalFloat(ShaderIDs.ShadowIntensity, 0f);
            }

            // 命令缓冲区渲染
            var cmd = CommandBufferPool.Get("YZ_SSGI_SSGI");

            // 恢复投影矩阵
            cmd.SetProjectionMatrix(_backupProjectionMatrix);

            // 反射探针阴影
            cmd.SetGlobalInt(
                ShaderIDs.SsgiRefProbeRayMarchSamples,
                _settings.quality.reflectionProbeFallbackDirectShadows
                    ? _settings.quality.reflectionProbeFallbackRayMarchSamples
                    : 0
            );

            // 获取RT
            RenderTargetIdentifier target = SsgiUtility.GenBufferedRTHandle(
                RTHandleWrappers,
                SsgiPassType.SsgiColor,
                cam,
                descriptor, FilterMode.Point
            );

            var worldPosWrapper =
                SsgiUtility.FetchBufferedRTHandleWrapper(RTHandleWrappers, SsgiPassType.WorldPositions, cam);
            var ssgiWrapper =
                SsgiUtility.FetchBufferedRTHandleWrapper(RTHandleWrappers, SsgiPassType.SsgiColor, cam);

            // 设置材质纹理
            _scanEnvironmentMaterial.SetTexture(ShaderIDs.WorldPositions, worldPosWrapper.RT1);
            _scanEnvironmentMaterial.SetTexture(ShaderIDs.PrevWorldPositions, worldPosWrapper.RT2);
            _scanEnvironmentMaterial.SetTexture(ShaderIDs.PrevSsgi, ssgiWrapper.RT2);

            // 执行渲染
            cmd.Blit(null, target, _scanEnvironmentMaterial);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        private void Denoise(ScriptableRenderContext context, RenderingData renderingData, float limitedResScale,
            bool doEncodeLightDir)
        {
            if (!_denoiseImageMaterial)
            {
                _denoiseImageMaterial = new Material(Shader.Find("YZ_SSGI/YZ-Denoise"));
            }

            //Setup variables
            Shader.SetGlobalFloat(ShaderIDs.DenoiseMinDotMatch, _settings.advanced.denoiseNormalDotMin);
            Shader.SetGlobalFloat(ShaderIDs.DenoiseMaxDotMatch, _settings.advanced.denoiseNormalDotMax);
            Shader.SetGlobalFloat(ShaderIDs.DenoiseMaxDepthDiff, _settings.advanced.denoiseDepthDiffTheshold);
            Shader.SetGlobalFloat(ShaderIDs.DenoiseColorNormalContribution,
                _settings.advanced.denoiseColorNormalContribution);
            Shader.SetGlobalFloat(ShaderIDs.DenoiseShadowNormalContribution,
                _settings.advanced.denoiseShadowNormalContribution);
            Shader.SetGlobalInt(ShaderIDs.DenoiseMinShadowsHitCount, _settings.rayMarch.denoiseShadowsMinHitCount);

            //Setup pre-denoise
            var cmd = CommandBufferPool.Get("YZ_SSGI_Denoise");

            // 预降噪
            var descriptor = SsgiUtility.GetDescriptor(_currentCamTexDescriptor, doEncodeLightDir ? _fullHDR : _halfHDR,
                _settings.quality.ssgiRenderScale * limitedResScale);
            cmd.SetGlobalVector(ShaderIDs.OneOverDenoiseRes,
                new Vector4(1f / descriptor.width, 1f / descriptor.height, 0f, 0f));
            Shader.SetGlobalFloat(ShaderIDs.DenoiseEnergyCompensation, _settings.quality.intensityCompensation);
            Shader.SetGlobalFloat(ShaderIDs.DenoiseShadowCompensation, _settings.quality.shadowCompensation);

            var filterMode = doEncodeLightDir ? FilterMode.Point : FilterMode.Trilinear;
            var nameID1 = Shader.PropertyToID("_YZ_SSGI_Pre_Denoised_1");
            var nameID2 = Shader.PropertyToID("_YZ_SSGI_Pre_Denoised_2");
            var nameIDFinal = Shader.PropertyToID("_YZ_SSGI_Denoised_Final");
            cmd.GetTemporaryRT(nameID1, descriptor, filterMode);
            cmd.GetTemporaryRT(nameID2, descriptor, filterMode);
            cmd.GetTemporaryRT(nameIDFinal, descriptor, filterMode);

            for (var i = 0; i < _settings.quality.denoisePasses; i++)
            {
                //Decrement added result foreach new pass
                var pixelSize = _settings.quality.denoisePasses > 1
                    ? Mathf.Lerp(_settings.quality.preDenoisePixelSize, 1f,
                        i / (float)(_settings.quality.denoisePasses - 1))
                    : _settings.quality.preDenoisePixelSize;

                cmd.SetGlobalFloat(ShaderIDs.DenoisePixelSize, pixelSize);

                //Blit multiple passes
                if (i == 0)
                {
                    cmd.Blit(
                        SsgiUtility.FetchBufferedRTHandleWrapper(
                            RTHandleWrappers,
                            SsgiPassType.SsgiColor,
                            renderingData.cameraData.camera
                        ).RT1,
                        nameID1,
                        _denoiseImageMaterial
                    );
                }
                else if (i % 2 != 0)
                {
                    cmd.Blit(
                        nameID1,
                        i == _settings.quality.denoisePasses - 1 ? nameIDFinal : nameID2,
                        _denoiseImageMaterial
                    );
                }
                else
                {
                    cmd.Blit(
                        nameID2,
                        i == _settings.quality.denoisePasses - 1 ? nameIDFinal : nameID1,
                        _denoiseImageMaterial
                    );
                }
            }

            _rtsToRelease.Add(nameID1);
            _rtsToRelease.Add(nameID2);
            _rtsToRelease.Add(nameIDFinal);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        #endregion

        #region 阶段 5：最终合成（FinalBlit）输出到屏幕

        private void BlitToScreen(ScriptableRenderContext context, RenderingData renderingData, float limitedResScale,
            SsgiVolumeComponent ssgiComp)
        {
            if (!_blitFinalImageMaterial)
            {
                _blitFinalImageMaterial = new Material(Shader.Find("YZ_SSGI/YZ-FinalBlit"));
            }

            #region 传递到着色器

            Shader.SetGlobalFloat(ShaderIDs.DebugScreenCoverage, _settings.debugScreenCoverage);
            Shader.SetGlobalInt(ShaderIDs.DebugMotionVectors, _settings.debugMotionVectors ? 1 : 0);
            Shader.SetGlobalInt(ShaderIDs.DebugAlbedo, _settings.debugAlbedo ? 1 : 0);
            Shader.SetGlobalFloat(ShaderIDs.MaxOutputEnergy, _settings.lighting.maxOutputEnergy);
            Shader.SetGlobalFloat(ShaderIDs.CompositeLightDirInfluence,
                _settings.quality.useEncodedLightDirections ? ssgiComp.LightDirInfluence.value : 0f);
            Shader.SetGlobalFloat(ShaderIDs.CompositeLightDirNormalBoost, ssgiComp.NormalmapBoost.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeFinalContrast, ssgiComp.FinalContrast.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeFinalIntensity, ssgiComp.FinalIntensity.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeOcclusionIntensity, ssgiComp.PreMultiply.value);
            Shader.SetGlobalColor(ShaderIDs.CompositeColor, ssgiComp.GITint.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeGIContrast, ssgiComp.GIContrast.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeGISaturate, ssgiComp.GISaturation.value);
            Shader.SetGlobalFloat(ShaderIDs.CompositeGIVibrance, ssgiComp.GIVibrance.value);
            Shader.SetGlobalVector(ShaderIDs.ShadowBoostTint, ssgiComp.ShadowTint.value);
            Shader.SetGlobalFloat(ShaderIDs.ShadowBoostExp, ssgiComp.ShadowExponential.value);

            Shader.SetGlobalFloat(ShaderIDs.ShadowLambertInfluence, _settings.lighting.shadowsLambertInfluence);
            Shader.SetGlobalVector(ShaderIDs.LightDirectionInfoA,
                new Vector4(_settings.lighting.lightDirectionDotMinSoft, _settings.lighting.lightDirectionDotMaxSoft,
                    _settings.lighting.lightDirectionIntensitySoft));
            Shader.SetGlobalVector(ShaderIDs.LightDirectionInfoB,
                new Vector4(_settings.lighting.lightDirectionDotMinHard, _settings.lighting.lightDirectionDotMaxHard,
                    _settings.lighting.lightDirectionIntensityHard));

            Shader.SetGlobalColor(ShaderIDs.DeferredSpecularTint, _settings.lighting.specularTint);
            Shader.SetGlobalFloat(ShaderIDs.AlbedoMinWhiteness, _settings.lighting.minimumAlbedoWhiteness);

            Shader.SetGlobalFloat(ShaderIDs.ForwardAlbedoContrast, _settings.lighting.albedoContrast);
            Shader.SetGlobalFloat(ShaderIDs.ForwardAlbedoSubtractFog,
                RenderSettings.fog ? _settings.lighting.albedoSubtractFogColor : 0f);
            Shader.SetGlobalFloat(ShaderIDs.ForwardAlbedoSubtractSky, _settings.lighting.albedoSubtractSkyColor);

            Shader.SetGlobalInt(ShaderIDs.AAQualityLevel, (int)_settings.quality.aaQuality);
            Shader.SetGlobalInt(ShaderIDs.AADebugEdgeDetect, _settings.advanced.debugAAEdgeDetect ? 1 : 0);
            Shader.SetGlobalFloat(ShaderIDs.AAEdgeDetectDepthThreshold, _settings.advanced.aaEdgeDetectDepthThreshold);
            Shader.SetGlobalFloat(ShaderIDs.AAEdgeDetectDotThreshold, _settings.advanced.aaEdgeDetectDotThreshold);
            Shader.SetGlobalFloat(ShaderIDs.AANormalMatchThreshold, _settings.advanced.aaNormalMapMatchThreshold);
            Shader.SetGlobalVector(ShaderIDs.AASampleDistance, new Vector4(
                (1f / _currentCamTexDescriptor.width) * _settings.quality.ssgiRenderScale * limitedResScale *
                _settings.advanced.finalCompositeAARange,
                (1f / _currentCamTexDescriptor.height) * _settings.quality.ssgiRenderScale * limitedResScale *
                _settings.advanced.finalCompositeAARange,
                0f, 0f));

            #endregion

            var cmd = CommandBufferPool.Get("YZ_SSGI_FinalBlit");

            cmd.SetRenderTarget(_renderer.cameraColorTargetHandle, _renderer.cameraDepthTargetHandle);
            cmd.Blit(null, _renderer.cameraColorTargetHandle, _blitFinalImageMaterial);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }

        #endregion

        #region Debug

        private void CaptureDebugRtSsgi(ScriptableRenderContext context, RenderingData renderingData,
            bool doEncodeLightDir)
        {
#if UNITY_EDITOR
            if (DebugRenderTextures is not { Count: > 0 }) return;
            var colorMode = doEncodeLightDir ? 2 : 0;
            var cmd = CommandBufferPool.Get("YZ_SSGI_DebugCapture");
            foreach (var pair in DebugRenderTextures)
            {
                if (pair.Value.WasHandled)
                {
                    continue;
                }

                if (pair.Value.Camera != renderingData.cameraData.camera) continue;
                var rt = SsgiUtility
                    .FetchBufferedRTHandleWrapper(RTHandleWrappers, SsgiPassType.SsgiColor, pair.Value.Camera).RT1;
                if (rt == null || !rt.rt) continue;
                switch (pair.Value.Type)
                {
                    case SsgiPassType.SsgiColor:
                        cmd.Blit(rt, pair.Key, SetupDebugMaterial(cmd, colorMode, 10f));
                        pair.Value.WasHandled = true;
                        break;
                    case SsgiPassType.SsgiShadow:
                        cmd.Blit(rt, pair.Key, SetupDebugMaterial(cmd, 1, 2f));
                        pair.Value.WasHandled = true;
                        break;
                    case SsgiPassType.SsgiLightDir:
                        cmd.Blit(rt, pair.Key, SetupDebugMaterial(cmd, 3, 2f));
                        pair.Value.WasHandled = true;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
#endif
        }

        private void CaptureDebugRTOthers(ScriptableRenderContext context, RenderingData renderingData,
            bool doEncodeLightDir)
        {
#if UNITY_EDITOR
            if (DebugRenderTextures is not { Count: > 0 }) return;
            var cmd = CommandBufferPool.Get("YZ_SSGI_DebugCapture");
            var colorMode = doEncodeLightDir ? 2 : 0;

            foreach (var pair in DebugRenderTextures)
            {
                if (pair.Value.Camera == renderingData.cameraData.camera)
                {
                    var fp = _settings.ssgiRangeMax; //renderingData.cameraData.camera.farClipPlane;
                    if (pair.Value.WasHandled)
                    {
                        continue;
                    }

                    var worldPos =
                        SsgiUtility.FetchBufferedRTHandleWrapper(RTHandleWrappers, SsgiPassType.WorldPositions,
                                pair.Value.Camera)
                            .RT1;
                    switch (pair.Value.Type)
                    {
                        case SsgiPassType.ThicknessMaskPrePass:
                            cmd.Blit("_YZ_SSGI_ThicknessMask_Prepass", pair.Key, SetupDebugMaterial(cmd, 0, 10f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.ThicknessMask:
                            cmd.Blit("_YZ_SSGI_ThicknessMask", pair.Key, SetupDebugMaterial(cmd, 0, 10f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.SsgiObjects:
                            cmd.Blit("_YZ_SSGI_SsgiObjects", pair.Key, SetupDebugMaterial(cmd, 0, 10f, 1f, 1f, 0f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.ScreenCapture:
                            cmd.Blit("_YZ_SSGI_ScreenCapture", pair.Key, SetupDebugMaterial(cmd, 0, 10f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.LightCapture:
                            cmd.Blit("_YZ_SSGI_LightCapture", pair.Key, SetupDebugMaterial(cmd, 0, 10f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.WorldPositions:
                            cmd.Blit(worldPos, pair.Key, SetupDebugMaterial(cmd, 0, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.WorldPosDepth:
                            cmd.Blit(worldPos, pair.Key, SetupDebugMaterial(cmd, 1, fp));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.Normals:
                            cmd.Blit("_YZ_SSGI_Normals_HQ", pair.Key, SetupDebugMaterial(cmd, 0, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.NormalsDepth:
                            cmd.Blit("_YZ_SSGI_Normals_HQ", pair.Key, SetupDebugMaterial(cmd, 1, fp));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised1Color:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_1", pair.Key, SetupDebugMaterial(cmd, colorMode, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised1Shadow:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_1", pair.Key, SetupDebugMaterial(cmd, 1, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised1LightDir:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_1", pair.Key, SetupDebugMaterial(cmd, 3, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised2Color:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_2", pair.Key, SetupDebugMaterial(cmd, colorMode, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised2Shadow:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_2", pair.Key, SetupDebugMaterial(cmd, 1, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.PreDenoised2LightDir:
                            cmd.Blit("_YZ_SSGI_Pre_Denoised_2", pair.Key, SetupDebugMaterial(cmd, 3, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.FinalDenoisedColor:
                            cmd.Blit("_YZ_SSGI_Denoised_Final", pair.Key, SetupDebugMaterial(cmd, colorMode, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.FinalDenoisedShadow:
                            cmd.Blit("_YZ_SSGI_Denoised_Final", pair.Key, SetupDebugMaterial(cmd, 1, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        case SsgiPassType.FinalDenoisedLightDir:
                            cmd.Blit("_YZ_SSGI_Denoised_Final", pair.Key, SetupDebugMaterial(cmd, 3, 1f));
                            pair.Value.WasHandled = true;
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
            }

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
#endif
        }

        private Material SetupDebugMaterial(CommandBuffer cmd, int mode, float range, float maskR = 1f,
            float maskG = 1f, float maskB = 1f)
        {
            if (!_debugBlitMaterial)
            {
                _debugBlitMaterial = new Material(Shader.Find("YZ_SSGI/DebugBlit"));
            }

            cmd.SetGlobalVector(ShaderIDs.DebugColorMask, new Vector4(maskR, maskG, maskB));
            cmd.SetGlobalInt(ShaderIDs.DebugMode, mode);
            cmd.SetGlobalFloat(ShaderIDs.DebugRange, range);
            return _debugBlitMaterial;
        }

        public static void SetDebugRT(RenderTexture rt, Camera cam, SsgiPassType type)
        {
            if (DebugRenderTextures.ContainsKey(rt))
            {
                DebugRenderTextures[rt].Camera = cam;
                DebugRenderTextures[rt].Type = type;
                DebugRenderTextures[rt].WasHandled = false;
            }
            else
            {
                DebugRenderTextures.Add(rt, new DebugRTData()
                {
                    Camera = cam,
                    Type = type
                });
            }
        }

        public static void RemoveDebugRT(RenderTexture rt)
        {
            if (!rt || DebugRenderTextures == null)
            {
                return;
            }

            DebugRenderTextures.Remove(rt);
        }

        #endregion

        #region 内部工具

        private float GetProbeSortingValue(ReflectionProbe probe, Vector3 center, Vector3 forward)
        {
            var distance = (probe.center - center).magnitude;

            //Favor bounds enveloping the camera, salted by importance and distance
            if (probe.bounds.Contains(center))
            {
                return 1000000f + (probe.importance * 1000) - distance;
            }

            //Favor bounds inside expanded proximity 
            var proximitySqr = _settings.fallback.expandCenterProximityFactor * _settings.ssgiRangeMax;
            proximitySqr *= proximitySqr;
            if ((probe.bounds.ClosestPoint(center) - center).sqrMagnitude < proximitySqr)
            {
                return 10000f + (probe.importance * 10) - distance;
            }

            //Probes outside of bounds, but still biased by distance
            return -distance;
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