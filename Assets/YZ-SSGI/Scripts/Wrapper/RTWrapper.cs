using UnityEngine;
using YZ_SSGI.Scripts.Enums;

namespace YZ_SSGI.Scripts.Wrapper
{
    public class RTWrapper
    {
        public Camera Cam;
        public SsgiPassType Type;

        public RenderTexture RT1;
        public RenderTexture RT2;

        public void Dispose()
        {
            if (RT1)
            {
                Object.DestroyImmediate(RT1);
            }

            if (RT2)
            {
                Object.DestroyImmediate(RT2);
            }

            RT1 = null;
            RT2 = null;
            Cam = null;
        }
    }
}