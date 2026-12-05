using System.Reflection;
using ProjectNexus.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Idempotent project configuration: player settings, layers, HDRP and quality levels.
    /// The TextMesh Pro essential resources are imported by Tools/Unity.ps1 via -importPackage.
    /// </summary>
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";

        // Screen-space reflections and contact shadows are dropped only on Low.
        private static readonly (string name, bool reflections, int shadowMap)[] Tiers =
        {
            ("Low", false, 512),
            ("Medium", true, 1024),
            ("High", true, 2048),
            ("Ultra", true, 4096),
        };

        [MenuItem("Project Nexus/Setup/Configure Project")]
        public static void Configure()
        {
            ConfigurePlayerSettings();
            ConfigureLayers();
            ConfigureRenderPipeline();
            AssetDatabase.SaveAssets();
            Debug.Log("[PROJECT NEXUS] Project configuration applied.");
        }

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "ProjectNexus";
            PlayerSettings.productName = "PROJECT NEXUS";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = false;
            // Mono until the IL2CPP module and a C++ toolchain are installed on the build machine.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);

            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue = 1; // Input System (New) only.
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureLayers()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            layers.GetArrayElementAtIndex(GameLayers.Environment).stringValue = "Environment";
            layers.GetArrayElementAtIndex(GameLayers.Player).stringValue = "Player";
            layers.GetArrayElementAtIndex(GameLayers.Enemy).stringValue = "Enemy";
            layers.GetArrayElementAtIndex(GameLayers.Pickup).stringValue = "Pickup";
            layers.GetArrayElementAtIndex(GameplayBuilder.ViewModelLayer).stringValue = "ViewModel";
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureRenderPipeline()
        {
            AssetUtil.EnsureFolder(SettingsFolder);
            var pipelines = new HDRenderPipelineAsset[Tiers.Length];

            for (var i = 0; i < Tiers.Length; i++)
            {
                var tier = Tiers[i];
                var path = $"{SettingsFolder}/HDRP_{tier.name}.asset";
                var pipeline = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
                if (pipeline == null)
                {
                    pipeline = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                    AssetDatabase.CreateAsset(pipeline, path);
                }

                var settings = pipeline.currentPlatformRenderPipelineSettings;
                settings.supportSSAO = true;
                settings.supportVolumetrics = true;
                settings.supportCustomPass = true;
                settings.supportSSR = tier.reflections;
                // The weapon pass draws Lit objects in forward while the scene stays deferred.
                settings.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.Both;
                settings.hdShadowInitParams.supportContactShadows = tier.reflections;
                settings.hdShadowInitParams.maxDirectionalShadowMapResolution = tier.shadowMap;
                settings.hdShadowInitParams.maxPunctualShadowMapResolution = tier.shadowMap;
                settings.hdShadowInitParams.maxAreaShadowMapResolution = tier.shadowMap;
                pipeline.currentPlatformRenderPipelineSettings = settings;
                EditorUtility.SetDirty(pipeline);
                pipelines[i] = pipeline;
            }

            GraphicsSettings.defaultRenderPipeline = pipelines[2];
            EnsureGlobalSettings();
            ConfigureQualityLevels(pipelines);
        }

        // HDRP creates its global settings lazily and exposes no public way to force it.
        private static void EnsureGlobalSettings()
        {
            var type = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings");
            var ensure = type?.GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (ensure == null || ensure.Invoke(null, new object[] { true }) == null)
                throw new System.InvalidOperationException("HDRP global settings could not be created.");
        }

        private static void ConfigureQualityLevels(HDRenderPipelineAsset[] pipelines)
        {
            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            for (var i = levels.arraySize - 1; i >= 0; i--)
            {
                var name = levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue;
                if (name == "Very Low" || name == "Very High")
                    levels.DeleteArrayElementAtIndex(i);
            }

            for (var i = 0; i < levels.arraySize && i < pipelines.Length; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                level.FindPropertyRelative("name").stringValue = Tiers[i].name;
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipelines[i];
                level.FindPropertyRelative("vSyncCount").intValue = 1;
            }

            quality.FindProperty("m_CurrentQuality").intValue = 2;
            var perPlatform = quality.FindProperty("m_PerPlatformDefaultQuality");
            if (perPlatform != null && perPlatform.isArray)
            {
                for (var i = 0; i < perPlatform.arraySize; i++)
                {
                    var value = perPlatform.GetArrayElementAtIndex(i).FindPropertyRelative("second");
                    if (value != null)
                        value.intValue = 2;
                }
            }

            quality.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
