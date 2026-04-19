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
        private void Denoise(
            ScriptableRenderContext context, 
            RenderingData renderingData, 
            float limitedResScale,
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
    }
}