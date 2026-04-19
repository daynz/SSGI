using UnityEngine;
using YZ_SSGI.Scripts.Core;

namespace YZ_SSGI.Scripts.Wrapper
{
    public class ReflectionProbeWrapper
    {
        public readonly ReflectionProbe Probe;
        public readonly SsgiReflectionProbeOverride Override;
        public float Fade;

        public ReflectionProbeWrapper(ReflectionProbe probe)
        {
            Probe = probe;
            Override = probe.GetComponent<SsgiReflectionProbeOverride>();
        }
    }
}