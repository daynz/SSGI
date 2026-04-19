using UnityEngine;

namespace YZ_SSGI.Scripts.Core
{
    [RequireComponent(typeof(ReflectionProbe))]
    public class SsgiReflectionProbeOverride : MonoBehaviour
    {
        public float intensityMultiplier = 1f;
    }
}