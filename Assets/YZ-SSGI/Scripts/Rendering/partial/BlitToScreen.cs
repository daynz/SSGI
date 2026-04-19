using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Data;

namespace YZ_SSGI.Scripts.Rendering.partial
{
    public partial class SsgiPassPart
    {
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
    }
}