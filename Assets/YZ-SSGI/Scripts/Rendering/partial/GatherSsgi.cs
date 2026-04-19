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

            // var tempMain = SsgiUtility.GenBufferedRTHandle(
            //     RTHandleWrappers,
            //     SsgiPassType.SsgiColor,
            //     cam,
            //     descriptor, FilterMode.Point
            // );
            // var tempRepro = SsgiUtility.GenBufferedRTHandle(
            //     RTHandleWrappers,
            //     SsgiPassType.SsgiColor,
            //     cam,
            //     descriptor, FilterMode.Point
            // );
            // var tempShadow = SsgiUtility.GenBufferedRTHandle(
            //     RTHandleWrappers,
            //     SsgiPassType.SsgiColor,
            //     cam,
            //     descriptor, FilterMode.Point
            // );

            // cmd.Blit(null, tempMain, _scanEnvironmentMaterial, passMain);
            // cmd.SetGlobalTexture("_MainGI", tempMain);
            //
            // // Pass 1: 重投影
            // cmd.Blit(null, tempRepro, _scanEnvironmentMaterial, passRepro);
            // cmd.SetGlobalTexture("_ReprojectedGI", tempRepro);
            //
            // // Pass 2: 阴影处理
            // cmd.Blit(null, tempShadow, _scanEnvironmentMaterial, passShadow);
            // cmd.SetGlobalTexture("_ProcessedGI", tempShadow);
            //
            // // Pass 3: 最终合成（输出到目标RT）
            // cmd.Blit(null, target, _scanEnvironmentMaterial, passFinal);

            // 执行渲染
            cmd.Blit(null, target, _scanEnvironmentMaterial);

            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}