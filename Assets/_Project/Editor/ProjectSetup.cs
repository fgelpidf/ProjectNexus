using ProjectNexus.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Idempotent project configuration: player settings, layers, URP and quality levels.
    /// The TextMesh Pro essential resources are imported by Tools/Unity.ps1 via -importPackage.
    /// </summary>
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string PostProcessDataPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset";

        private static readonly (string name, float renderScale, int msaa, int shadowMap, float shadowDistance, bool hdr)[] Tiers =
        {
            ("Low", 0.75f, 1, 512, 25f, false),
            ("Medium", 0.9f, 2, 1024, 40f, true),
            ("High", 1f, 4, 2048, 60f, true),
            ("Ultra", 1f, 4, 4096, 90f, true),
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
            var renderer = LoadOrCreateRenderer($"{SettingsFolder}/URP_Renderer.asset");
            var pipelines = new UniversalRenderPipelineAsset[Tiers.Length];

            for (var i = 0; i < Tiers.Length; i++)
            {
                var tier = Tiers[i];
                var path = $"{SettingsFolder}/URP_{tier.name}.asset";
                var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (pipeline == null)
                {
                    pipeline = UniversalRenderPipelineAsset.Create(renderer);
                    AssetDatabase.CreateAsset(pipeline, path);
                }

                pipeline.renderScale = tier.renderScale;
                pipeline.msaaSampleCount = tier.msaa;
                pipeline.shadowDistance = tier.shadowDistance;
                pipeline.supportsHDR = tier.hdr;
                var serialized = new SerializedObject(pipeline);
                serialized.FindProperty("m_MainLightShadowmapResolution").intValue = tier.shadowMap;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(pipeline);
                pipelines[i] = pipeline;
            }

            GraphicsSettings.defaultRenderPipeline = pipelines[2];
            ConfigureQualityLevels(pipelines);
        }

        private static UniversalRendererData LoadOrCreateRenderer(string path)
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data != null)
                return data;

            data = ScriptableObject.CreateInstance<UniversalRendererData>();
            data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(PostProcessDataPath);
            AssetDatabase.CreateAsset(data, path);
            ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            EditorUtility.SetDirty(data);
            return data;
        }

        private static void ConfigureQualityLevels(UniversalRenderPipelineAsset[] pipelines)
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
