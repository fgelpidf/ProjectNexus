using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Reports external assets that are unregistered or not ready for HDRP.</summary>
    public static class AssetValidator
    {
        private const string RegisterPath = "Documentation/ASSET_REGISTER.md";

        public static List<string> Validate(IReadOnlyList<string> assetPaths, string registerMarkdown)
        {
            var problems = new List<string>();
            var roots = assetPaths.Where(AssetRules.IsExternal).Select(PackageRoot).Distinct();
            foreach (var root in roots)
            {
                // The register names paths between backticks, so "Pack" does not match "PackExtra".
                if (!registerMarkdown.Contains($"`{root}`"))
                    problems.Add($"Not in {RegisterPath}: {root}");
            }

            foreach (var path in assetPaths.Where(p => p.EndsWith(".mat", StringComparison.OrdinalIgnoreCase)))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                    continue;

                var shader = material.shader.name;
                if (!shader.StartsWith("HDRP/") && !shader.StartsWith("Shader Graphs/") && !shader.StartsWith("ProjectNexus/"))
                    problems.Add($"Non-HDRP material: {path} ({shader})");
                else if (shader == "HDRP/Lit" && material.GetTexture("_BaseColorMap") == null)
                    problems.Add($"Material without base colour map: {path}");
            }

            return problems;
        }

        [MenuItem("Project Nexus/Assets/Validate")]
        public static void ValidateProject()
        {
            var folders = AssetRules.ExternalRoots.Select(r => r.TrimEnd('/')).Where(AssetDatabase.IsValidFolder).ToArray();
            var paths = folders.Length == 0
                ? new List<string>()
                : AssetDatabase.FindAssets(string.Empty, folders).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !AssetDatabase.IsValidFolder(p)).Distinct().ToList();
            var problems = Validate(paths, File.ReadAllText(RegisterPath));
            if (problems.Count == 0)
                Debug.Log($"[PROJECT NEXUS] {paths.Count} external assets validated.");
            else
                Debug.LogError($"[PROJECT NEXUS] {problems.Count} asset problems:\n{string.Join("\n", problems)}");
        }

        // "Assets/ThirdParty/<package>" or "Assets/_Project/Art/CC0/<package>".
        private static string PackageRoot(string path)
        {
            var root = AssetRules.ExternalRoots.First(r => path.StartsWith(r, StringComparison.Ordinal));
            var slash = path.IndexOf('/', root.Length);
            return slash < 0 ? path : path.Substring(0, slash);
        }
    }
}
