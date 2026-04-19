using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Data;
using YZ_SSGI.Scripts.Utilities;

namespace YZ_SSGI.Scripts.Rendering.partial
{
    public partial class SsgiPassPart
    {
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
    }
}