using UnityEngine;
using UnityEngine.Rendering.Universal;
using YZ_SSGI.Scripts.Rendering.partial;
using YZ_SSGI.Scripts.Settings;

namespace YZ_SSGI.Scripts.Rendering
{
    public class SsgiFeature : ScriptableRendererFeature
    {
        public static bool ShowInSceneView = true;
        public static bool ShowToggleIconInSceneView = true;
        public static bool SsgiActive = true;

        public SsgiSettings Settings => settings;

        [SerializeField] private bool showInSceneView = true;
        [SerializeField] private bool showToggleIconInSceneView = true;
        [SerializeField] private SsgiSettings settings;

        // private SsgiPass _pass;
        private SsgiPassPart _pass;

        public override void Create()
        {
            // _pass = new SsgiPass(settings);
            _pass = new SsgiPassPart(settings);

#if UNITY_EDITOR
            ApplyStaticSettings();
            LinkScriptableObjects();
#endif
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            _pass.Setup(renderer);
            renderer.EnqueuePass(_pass);
        }


#if UNITY_EDITOR
        private void OnValidate()
        {
            ApplyStaticSettings();
            LinkScriptableObjects();
            UnityEditor.SceneView.RepaintAll();
        }

        private void ApplyStaticSettings()
        {
            ShowInSceneView = showInSceneView;
            ShowToggleIconInSceneView = showToggleIconInSceneView;
        }

        private void LinkScriptableObjects()
        {
            if (settings == null)
            {
                return;
            }

            if (!settings.quality)
            {
                settings.quality = (SsgiQualitySettings)UnityEditor.AssetDatabase.LoadAssetAtPath(
                    "Assets/YZ-SSGI/Settings/Quality-Pc/SSGI Pc High Quality settings.asset",
                    typeof(SsgiQualitySettings));
            }

            if (!settings.lighting)
            {
                settings.lighting = (SsgiLightingSettings)UnityEditor.AssetDatabase.LoadAssetAtPath(
                    "Assets/YZ-SSGI/Settings/Shared/SSGI Lighting Settings.asset", typeof(SsgiLightingSettings));
            }

            if (!settings.advanced)
            {
                settings.advanced = (SsgiAdvancedSettings)UnityEditor.AssetDatabase.LoadAssetAtPath(
                    "Assets/YZ-SSGI/Settings/Shared/SSGI Advanced settings.asset", typeof(SsgiAdvancedSettings));
            }

            if (!settings.rayMarch)
            {
                settings.rayMarch = (SsgiRayMarchSettings)UnityEditor.AssetDatabase.LoadAssetAtPath(
                    "Assets/YZ-SSGI/Settings/Shared/SSGI RayMarch settings.asset", typeof(SsgiRayMarchSettings));
            }

            if (!settings.fallback)
            {
                settings.fallback = (SsgiFallbackSettings)UnityEditor.AssetDatabase.LoadAssetAtPath(
                    "Assets/YZ-SSGI/Settings/Shared/SSGI Fallback settings.asset", typeof(SsgiFallbackSettings));
            }
        }
#endif
    }
}