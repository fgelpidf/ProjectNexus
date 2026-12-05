using System;
using System.IO;
using UnityEditor;

namespace ProjectNexus.EditorTools
{
    /// <summary>Import conventions for external assets (Documentation/12_ASSET_PIPELINE.md).</summary>
    public static class AssetRules
    {
        public static readonly string[] ExternalRoots = { "Assets/ThirdParty/", "Assets/_Project/Art/CC0/" };

        public static bool IsExternal(string path) =>
            Array.Exists(ExternalRoots, root => path.StartsWith(root, StringComparison.Ordinal));

        public static int MaxTextureSize(string path) => Name(path).Contains("_Hero") ? 4096 : 2048;

        public static bool IsNormalMap(string path) => Name(path).EndsWith("_Normal", StringComparison.Ordinal);

        public static bool IsLinear(string path)
        {
            var name = Name(path);
            return Array.Exists(new[] { "_Mask", "_Roughness", "_Metallic", "_AO" },
                suffix => name.EndsWith(suffix, StringComparison.Ordinal));
        }

        private static string Name(string path) => Path.GetFileNameWithoutExtension(path);
    }

    /// <summary>Applies the texture conventions only to external asset folders.</summary>
    public sealed class ExternalTexturePostprocessor : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!AssetRules.IsExternal(assetPath))
                return;

            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = AssetRules.MaxTextureSize(assetPath);
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (AssetRules.IsNormalMap(assetPath))
                importer.textureType = TextureImporterType.NormalMap;
            else if (AssetRules.IsLinear(assetPath))
                importer.sRGBTexture = false;
        }
    }
}
