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

            Shader.SetGlobalVector(ShaderIDs.CamWorldPosition, camPos);
            Shader.SetGlobalVector(ShaderIDs.CamWorldForward, cam.transform.forward);
            
            // 获取命令缓冲区并命名
            var cmd = CommandBufferPool.Get("YZ_SSGI_WorldPositions");

            // 生成/复用缓冲RT，用于存储世界坐标结果
            var target = SsgiUtility.GenBufferedRTHandle(RTHandleWrappers, SsgiPassType.WorldPositions,
                renderingData.cameraData.camera, descriptor, FilterMode.Point);

            // 深度转世界坐标材质
            if (!_worldPosMaterial)
            {
                _worldPosMaterial = new Material(Shader.Find("YZ_SSGI/YZ-DepthToWorldPos"));
            }

            // 执行Shader：从深度纹理重建世界坐标并写入目标
            cmd.Blit(renderingData.cameraData.renderer.cameraDepthTargetHandle, target, _worldPosMaterial);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
}