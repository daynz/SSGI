using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YZ_SSGI.Editor
{
    public class SsgiDebugWindow : EditorWindow
    {
        [MenuItem("Tools/SSGI/Add YZ-SSGI to Always included shaders")]
        private static void SetupShaders()
        {
            AddAlwaysIncludedShader("YZ_SSGI/ThicknessMaskBack");
            AddAlwaysIncludedShader("YZ_SSGI/ThicknessMaskFront");
            AddAlwaysIncludedShader("YZ_SSGI/SSGIObjects");
            AddAlwaysIncludedShader("YZ_SSGI/CaptureLight");
            AddAlwaysIncludedShader("YZ_SSGI/CaptureNormals");
            AddAlwaysIncludedShader("YZ_SSGI/DepthToWorldPos");
            AddAlwaysIncludedShader("YZ_SSGI/SSGI");
            AddAlwaysIncludedShader("YZ_SSGI/Denoise");
            AddAlwaysIncludedShader("YZ_SSGI/FinalBlit");
            AddAlwaysIncludedShader("YZ_SSGI/ExpandVertices");
            Debug.Log("添加完成");
        }

        /// <summary>
        /// https://forum.unity.com/threads/modify-always-included-shaders-with-pre-processor.509479/
        /// </summary>
        private static void AddAlwaysIncludedShader(string shaderName)
        {
            var shader = Shader.Find(shaderName);
            if (!shader)
                return;

            var graphicsSettingsObj =
                AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            var serializedObject = new SerializedObject(graphicsSettingsObj);
            var arrayProp = serializedObject.FindProperty("m_AlwaysIncludedShaders");
            var hasShader = false;
            for (var i = 0; i < arrayProp.arraySize; ++i)
            {
                var arrayElem = arrayProp.GetArrayElementAtIndex(i);
                if (shader != arrayElem.objectReferenceValue) continue;
                hasShader = true;
                break;
            }

            if (hasShader) return;
            {
                var arrayIndex = arrayProp.arraySize;
                arrayProp.InsertArrayElementAtIndex(arrayIndex);
                var arrayElem = arrayProp.GetArrayElementAtIndex(arrayIndex);
                arrayElem.objectReferenceValue = shader;
                serializedObject.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
        }
    }
}