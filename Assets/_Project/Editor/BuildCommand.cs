#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Build entry point used by Tools/Build-Windows.ps1.</summary>
    public static class BuildCommand
    {
        public static void BuildWindows64()
        {
            var scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrWhiteSpace(scene.path))
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new InvalidOperationException(
                    "No enabled scenes in Build Settings. Add Bootstrap/MainMenu/Arena scenes before building.");

            Player(scenes, "Windows", "PROJECT-NEXUS.exe");
        }

        /// <summary>Regenerates the cinematic demo scene and builds it as its own player, outside the game.</summary>
        public static void BuildDemo()
        {
            DemoBuilder.Build();
            Player(new[] { DemoBuilder.ScenePath }, "Demo", "NEXUS-DEMO.exe");
        }

        private static void Player(string[] scenes, string folder, string executable)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrWhiteSpace(projectRoot))
                throw new InvalidOperationException("Unable to resolve Unity project root.");

            var outputDirectory = Path.Combine(projectRoot, "Builds", folder);
            Directory.CreateDirectory(outputDirectory);
            var outputPath = Path.Combine(outputDirectory, executable);

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = Environment.GetCommandLineArgs().Contains("-development")
                    ? BuildOptions.Development
                    : BuildOptions.None
            };

            Debug.Log($"[PROJECT NEXUS] Building Windows x64 to: {outputPath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Windows build failed: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}.");
            }

            Debug.Log($"[PROJECT NEXUS] Build succeeded. Size: {summary.totalSize} bytes. Output: {outputPath}");
        }
    }
}
#endif
