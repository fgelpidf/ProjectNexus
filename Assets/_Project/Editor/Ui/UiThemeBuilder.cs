using System.Collections.Generic;
using System.IO;
using System.Linq;
using ProjectNexus.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Creates the interface theme: generated sprites, TextMesh Pro font assets and the theme asset itself.
    /// Colours and sizes edited in the Inspector survive a regeneration; a font slot is filled only while empty.
    /// </summary>
    public static class UiThemeBuilder
    {
        public const string ThemePath = "Assets/_Project/UI/Theme/UI_Theme.asset";
        public const string FontFolder = "Assets/_Project/UI/Fonts";
        private const string ExtraCharacters = "°·×–—•…";

        [MenuItem("Project Nexus/Setup/Generate UI Theme")]
        public static UiTheme Build()
        {
            var sprites = UiSpriteForge.Build();
            var display = Font("Orbitron-Variable");
            var strong = Font("Rajdhani-Bold");
            var body = Font("Rajdhani-SemiBold");
            var mono = Font("ShareTechMono-Regular");

            var theme = AssetUtil.LoadOrCreate<UiTheme>(ThemePath);
            theme.sprites = sprites;
            var fallback = TMP_Settings.defaultFontAsset;
            if (theme.fonts.display == null) theme.fonts.display = display != null ? display : fallback;
            if (theme.fonts.strong == null) theme.fonts.strong = strong != null ? strong : fallback;
            if (theme.fonts.body == null) theme.fonts.body = body != null ? body : fallback;
            if (theme.fonts.mono == null) theme.fonts.mono = mono != null ? mono : fallback;
            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssetIfDirty(theme);
            return theme;
        }

        /// <summary>The static SDF asset of one project font, or null when the font file is not in the project.</summary>
        private static TMP_FontAsset Font(string name)
        {
            var path = $"{FontFolder}/{name} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
                return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>($"{FontFolder}/{name}.ttf");
            if (source == null)
            {
                Debug.LogWarning($"[PROJECT NEXUS] Font {name} is missing: the interface falls back to Liberation Sans.");
                return null;
            }

            var asset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            asset.name = Path.GetFileNameWithoutExtension(path);
            var characters = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + ExtraCharacters;
            // Glyphs a font does not have are served by the Liberation Sans fallback.
            asset.TryAddCharacters(characters, out string _);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            asset.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };

            AssetDatabase.CreateAsset(asset, path);
            for (var i = 0; i < asset.atlasTextures.Length; i++)
            {
                asset.atlasTextures[i].name = $"{asset.name} Atlas {i}";
                AssetDatabase.AddObjectToAsset(asset.atlasTextures[i], asset);
            }

            asset.material.name = $"{asset.name} Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }
    }
}
