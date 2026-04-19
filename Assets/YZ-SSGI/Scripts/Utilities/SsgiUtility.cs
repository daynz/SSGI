using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Enums;
using YZ_SSGI.Scripts.Wrapper;

namespace YZ_SSGI.Scripts.Utilities
{
    public static class SsgiUtility
    {
        public static RenderTextureDescriptor GetDescriptor(RenderTextureDescriptor currentCamTexDescriptor,
            RenderTextureFormat format,
            float customScale, bool requiresDepth = false, int msaa = 1)
        {
            var descriptor = currentCamTexDescriptor;
            descriptor.width = (int)(currentCamTexDescriptor.width * customScale);
            descriptor.height = (int)(currentCamTexDescriptor.height * customScale);
            descriptor.colorFormat = format;
            descriptor.depthBufferBits = requiresDepth ? 16 : 0;
            descriptor.useMipMap = false;
            descriptor.autoGenerateMips = false;
            descriptor.sRGB = false;
            descriptor.msaaSamples = msaa;
            return descriptor;
        }
        
        public static void LimitFarClipPlane(RenderingData renderingData, CommandBuffer cmd, float far)
        {
            var cam = renderingData.cameraData.camera;
            if (cam.orthographic)
            {
                // TODO: Limit ortho cam 限制正交相机
            }
            else
            {
                cmd.SetProjectionMatrix(Matrix4x4.Perspective(cam.fieldOfView, cam.aspect, cam.nearClipPlane,
                    Mathf.Min(cam.farClipPlane, far)));
            }
        }

        public static void SetTempRTActive(ScriptableRenderContext context, CommandBuffer cmd,
            RenderTextureDescriptor descriptor, int nameID, Color color = default(Color),
            FilterMode filterMode = FilterMode.Point)
        {
            cmd.GetTemporaryRT(nameID, descriptor, filterMode);
            cmd.SetRenderTarget(nameID);
            cmd.ClearRenderTarget(true, true, color);
            context.ExecuteCommandBuffer(cmd);
            cmd.Clear();
        }

        public static Vector4 GetRefProbeRayMarchParams(Camera camera, Vector3 center)
        {
            var screenPoint = camera.WorldToViewportPoint(center);

            var distToCenter = new Vector2(screenPoint.x - 0.5f, screenPoint.y - 0.5f);
            var absDistToCenter = new Vector2(Mathf.Abs(distToCenter.x), Mathf.Abs(distToCenter.y));
            if (absDistToCenter.x > 0.5f)
            {
                absDistToCenter.y /= screenPoint.x * 2f;
                absDistToCenter.x = 0.5f;
            }

            if (absDistToCenter.y > 0.5f)
            {
                absDistToCenter.x /= screenPoint.y * 2f;
                absDistToCenter.y = 0.5f;
            }

            //screenPoint = new Vector3((absDistToCenter.x + 0.5f) * Mathf.Sign(distToCenter.x), (absDistToCenter.y + 0.5f)
            //* Mathf.Sign(distToCenter.y), screenPoint.z);
            screenPoint.x = Mathf.Clamp01(screenPoint.x);
            screenPoint.y = Mathf.Clamp01(screenPoint.y);

            if (screenPoint.z < 0f)
            {
                screenPoint.x = -screenPoint.x;
                screenPoint.y = 1f - screenPoint.y;
            }
            else
            {
                screenPoint.y = -screenPoint.y;
            }

            return screenPoint;
        }

        public static float GetTime()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                return Time.realtimeSinceStartup;
            }
            else
            {
                return (float)UnityEditor.EditorApplication.timeSinceStartup;
            }
#else
            return Time.realtimeSinceStartup;
#endif
        }

        #region RTHandle
        
        public static RTHandleWrapper FetchBufferedRTHandleWrapper(
            List<RTHandleWrapper> rtHandleWrappers,
            SsgiPassType type, 
            Camera camera)
        {
            var wrapper = rtHandleWrappers.Find(item => item.Cam == camera && item.Type == type);
            if (wrapper != null) return wrapper;

            wrapper = new RTHandleWrapper
            {
                Cam = camera,
                Type = type
            };
            rtHandleWrappers.Add(wrapper);

            return wrapper;
        }

        public static RTHandle GenBufferedRTHandle(
            List<RTHandleWrapper> rtHandleWrappers, 
            SsgiPassType type,
            Camera camera,
            RenderTextureDescriptor descriptor,
            FilterMode filterMode)
        {
            // 获取双缓冲包装器
            var wrapper = FetchBufferedRTHandleWrapper(rtHandleWrappers, type, camera);

            (wrapper.RT1, wrapper.RT2) = (wrapper.RT2, wrapper.RT1);

            var needsRealloc = wrapper.RT1 == null
                               || wrapper.RT1.rt.width != descriptor.width 
                               || wrapper.RT1.rt.height != descriptor.height;
            
            if (needsRealloc)
            {
                wrapper.RT1?.Release();

                // 分配 RTHandle
                var prefix = wrapper.RT2 != null ? "B" : "A";
                string rtName = $"{type.ToString()} [{prefix}]";
                
                wrapper.RT1 = RTHandles.Alloc(
                    descriptor, 
                    filterMode, 
                    TextureWrapMode.Clamp, 
                    name: rtName);
            }
            
            return wrapper.RT1;
        }
        
        #endregion

        public static void Shuffle<T>(T[] array)
        {
            var n = array.Length;
            while (n > 1)
            {
                n--;
                var k = Random.Range(0, n + 1);
                (array[k], array[n]) = (array[n], array[k]);
            }
        }
    }
}