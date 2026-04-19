using UnityEditor;
using UnityEngine;

namespace YZ_SSGI.Editor
{
    [InitializeOnLoad]
    public class PointLabelHandlersEditor : UnityEditor.Editor
    {
        // private const string PathIconHover = "MFSSGI-SceneViewIcon-Hover";
        // private const string PathIconOff = "MFSSGI-SceneViewIcon-Off";
        // private const string PathIconOn = "MFSSGI-SceneViewIcon-On";
        //
        // private static Texture2D _iconHover;
        // private static Texture2D _iconOff;
        // private static Texture2D _iconOn;
        //
        // static PointLabelHandlersEditor()
        // {
        //     SceneView.duringSceneGui -= OnDuringSceneGui;
        //     SceneView.duringSceneGui += OnDuringSceneGui;
        // }
        //
        // private static void OnDuringSceneGui(SceneView sceneView)
        // {
        //     if (!sceneView)
        //     {
        //         return;
        //     }
        //
        //     if (!SSGIFeature.ShowToggleIconInSceneView)
        //     {
        //         SSGIFeature.SSGIActive = true;
        //         return;
        //     }
        //
        //     if (!SSGIFeature.ShowInSceneView)
        //     {
        //         return;
        //     }
        //
        //     if (!_iconHover)
        //     {
        //         _iconHover = Resources.Load<Texture2D>(PathIconHover);
        //     }
        //
        //     if (!_iconOff)
        //     {
        //         _iconOff = Resources.Load<Texture2D>(PathIconOff);
        //     }
        //
        //     if (!_iconOn)
        //     {
        //         _iconOn = Resources.Load<Texture2D>(PathIconOn);
        //     }
        //
        //     if (!_iconOn)
        //     {
        //         return;
        //     }
        //
        //     Handles.BeginGUI();
        //     
        //     var icon = SSGIFeature.SSGIActive ? _iconOn : _iconOff;
        //     var location = new Rect(sceneView.position.width - _iconOn.width - 5,
        //         sceneView.position.height - _iconOn.height - 35, _iconOn.width, _iconOn.height);
        //
        //     GUI.color = Color.white;
        //     GUI.DrawTexture(location, icon);
        //
        //     GUI.color = Color.clear;
        //     if (GUI.Button(location, ""))
        //     {
        //         SSGIFeature.SSGIActive = !SSGIFeature.SSGIActive;
        //     }
        //
        //     Handles.EndGUI();
        // }
    }
}