using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Core;

namespace YZ_SSGI.Scripts.Rendering.partial
{
    public partial class SsgiPassPart
    {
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
            // if (doShadows)
            // {
            //     WriteThicknessMask(context, renderingData, limitedResScale);
            // }

            #endregion

            #region 阶段3：反射探针

            // 收集场景中所有反射探针
            // CollectReflectionProbes(renderingData.cameraData.camera);
            // 过滤出当前相机有效探针
            // FilterActiveReflectionProbes(renderingData.cameraData.camera, ssgiComp);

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
            CommandBufferPool.Release(cmd);

            #endregion
        }
    }
}