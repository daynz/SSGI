using UnityEngine;
using UnityEngine.Rendering;
using YZ_SSGI.Scripts.Enums;

namespace YZ_SSGI.Scripts.Wrapper
{
    public class RTHandleWrapper
    {
        public Camera Cam;
        public SsgiPassType Type;

        public RTHandle RT1;
        public RTHandle RT2;

        public void Dispose()
        {
            RT1?.Release();
            RT2?.Release();
            RT1 = null;
            RT2 = null;
            Cam = null;
        }
    }
}