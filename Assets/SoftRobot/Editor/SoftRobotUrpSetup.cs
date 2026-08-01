#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SoftRobotUnity.Editor
{
    /// <summary>
    /// Keeps this project on URP and provides a manual repair command if its
    /// graphics settings are ever cleared.
    /// </summary>
    public static class SoftRobotUrpSetup
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string RendererPath = SettingsFolder + "/PC_Renderer.asset";
        private const string PipelinePath = SettingsFolder + "/PC_RPAsset.asset";

        [InitializeOnLoadMethod]
        private static void ConfigureOnEditorLoad()
        {
            EditorApplication.delayCall += EnsureUrpIsConfiguredIfMissing;
        }

        // Automatic path: only step in when the project has no render pipeline configured at
        // all (a fresh clone of this project). Never overwrite a pipeline a host project already
        // set up — copying Assets/SoftRobot into an existing project should not silently hijack
        // its Graphics/Quality settings on the next domain reload.
        private static void EnsureUrpIsConfiguredIfMissing()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureUrpIsConfiguredIfMissing;
                return;
            }

            if (GraphicsSettings.defaultRenderPipeline != null)
                return;

            EnsureUrpIsConfigured();
        }

        [MenuItem("Soft Robot/Configure Universal Render Pipeline")]
        public static void EnsureUrpIsConfigured()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += EnsureUrpIsConfigured;
                return;
            }

            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder("Assets", "Settings");

            UniversalRendererData rendererData =
                AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);

            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            UniversalRenderPipelineAsset pipelineAsset =
                AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);

            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(pipelineAsset, PipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;

            int originalQualityLevel = QualitySettings.GetQualityLevel();
            string[] qualityNames = QualitySettings.names;
            for (int i = 0; i < qualityNames.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipelineAsset;
            }
            QualitySettings.SetQualityLevel(originalQualityLevel, false);

            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(pipelineAsset);
            AssetDatabase.SaveAssets();

            Debug.Log("Soft Robot project is configured to use the Universal Render Pipeline.");
        }
    }
}
#endif
