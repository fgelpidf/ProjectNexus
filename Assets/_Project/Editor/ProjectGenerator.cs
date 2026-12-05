using ProjectNexus.Core;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Regenerates every generated scene and registers them in the Build Settings.</summary>
    public static class ProjectGenerator
    {
        private const string Scenes = "Assets/_Project/Scenes";

        public static string BootstrapPath => $"{Scenes}/Bootstrap/{SceneNames.Bootstrap}.unity";
        public static string MainMenuPath => $"{Scenes}/MainMenu/{SceneNames.MainMenu}.unity";
        public static string ArenaPath => $"{Scenes}/Arena/{SceneNames.Arena}.unity";

        [MenuItem("Project Nexus/Setup/Generate Scenes And Content")]
        public static void GenerateAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
                throw new System.InvalidOperationException("Run ProjectSetup.Configure first: TMP resources are missing.");

            var content = GameContent.Build();
            AudioBuilder.Build();
            PrefabBuilder.BuildEnemies(content);
            UiThemeBuilder.Build();
            UiBuilder.BuildOptionsPrefab();
            MenuBuilder.BuildBootstrap(BootstrapPath);
            MenuBuilder.BuildMainMenu(MainMenuPath);
            ArenaBuilder.Build(ArenaPath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapPath, true),
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(ArenaPath, true),
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[PROJECT NEXUS] Generation complete.");
        }
    }
}
