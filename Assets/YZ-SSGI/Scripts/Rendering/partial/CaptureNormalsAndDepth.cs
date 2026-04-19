using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Data;
using YZ_SSGI.Scripts.Enums;
using YZ_SSGI.Scripts.Utilities;

namespace YZ_SSGI.Scripts.Rendering.partial
{
    public partial class SsgiPassPart
    {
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
            descriptor.mipCount = Mathf.Max((int)1, (int)_settings.rayMarch.rayMarchNormalDepthMipLevel);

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
    }
}