using System.Linq;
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
    }
}