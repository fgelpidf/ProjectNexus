using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>Converts external built-in render pipeline materials to HDRP.</summary>
    public static class MaterialConverter
    {
        /// <summary>Converts a material in place. Returns false when it already targets HDRP.</summary>
        public static bool Convert(Material material)
        {
            var shader = material.shader.name;
            if (shader.StartsWith("HDRP/") || shader.StartsWith("Shader Graphs/") || shader.StartsWith("ProjectNexus/"))
                return false;

            // Everything is read before the shader changes: afterwards the old properties are not queryable.
            var source = new Source(material);
            if (shader.Contains("Additive"))
                ToAdditive(material, source);
            else
                ToLit(material, source);

            EditorUtility.SetDirty(material);
            return true;
        }

        [MenuItem("Project Nexus/Assets/Convert Materials")]
        public static void ConvertProject()
        {
            var folders = AssetRules.ExternalRoots.Select(r => r.TrimEnd('/')).Where(AssetDatabase.IsValidFolder).ToArray();
            if (folders.Length == 0)
                return;

            var converted = AssetDatabase.FindAssets("t:Material", folders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".mat"))
                .Distinct()
                .Count(path => Convert(AssetDatabase.LoadAssetAtPath<Material>(path)));
            AssetDatabase.SaveAssets();
            Debug.Log($"[PROJECT NEXUS] {converted} materials converted to HDRP.");
        }

        private static void ToAdditive(Material material, Source source)
        {
            material.shader = Shader.Find("ProjectNexus/AdditiveParticle");
            material.SetTexture("_BaseMap", source.Albedo);
            material.SetColor("_BaseColor", Color.white);
        }

        private static void ToLit(Material material, Source source)
        {
            var mask = source.NeedsMask ? WriteMask(material, source) : null;

            material.shader = Shader.Find("HDRP/Lit");
            material.SetTexture("_BaseColorMap", source.Albedo);
            material.SetTextureScale("_BaseColorMap", source.Tiling);
            material.SetColor("_BaseColor", source.Colour);
            material.SetFloat("_Metallic", source.Metallic);
            material.SetFloat("_Smoothness", source.Smoothness);

            if (source.Normal != null)
            {
                EnsureNormalImport(source.Normal);
                material.SetTexture("_NormalMap", source.Normal);
                material.SetFloat("_NormalScale", source.NormalScale);
            }

            material.SetTexture("_MaskMap", mask);

            if (source.Emits)
            {
                material.SetTexture("_EmissiveColorMap", source.EmissionMap);
                material.SetColor("_EmissiveColor", source.Emission);
                material.SetFloat("_EmissiveExposureWeight", 0f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            if (source.Transparent)
            {
                material.SetFloat("_SurfaceType", 1f);
                material.SetFloat("_BlendMode", 0f);
            }
            else if (source.Cutout)
            {
                material.SetFloat("_AlphaCutoffEnable", 1f);
                material.SetFloat("_AlphaCutoff", source.Cutoff);
            }

            HDMaterial.ValidateMaterial(material);
        }

        private static Texture2D WriteMask(Material material, Source source)
        {
            var size = source.MetallicMap != null ? source.MetallicMap : source.Occlusion;
            var width = size.width;
            var height = size.height;
            var length = width * height;

            var metallic = source.MetallicMap != null
                ? Read(source.MetallicMap, width, height)
                : Fill(length, source.Metallic);
            var smoothnessMap = source.SmoothnessInAlbedo && source.Albedo != null
                ? Read((Texture2D)source.Albedo, width, height)
                : source.MetallicMap != null ? metallic : null;
            var occlusion = source.Occlusion != null ? Read(source.Occlusion, width, height) : null;

            var roughness = new Color32[length];
            for (var i = 0; i < length; i++)
            {
                var smoothness = smoothnessMap != null
                    ? smoothnessMap[i].a / 255f * source.SmoothnessScale
                    : source.Smoothness;
                roughness[i].r = (byte)(255 - Mathf.RoundToInt(Mathf.Clamp01(smoothness) * 255f));
            }

            // Standard materials sample occlusion from green; the packer reads red.
            if (occlusion != null)
                for (var i = 0; i < length; i++)
                    occlusion[i].r = occlusion[i].g;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            texture.SetPixels32(MaskMapPacker.Pack(metallic, occlusion, null, roughness, length));
            var materialPath = AssetDatabase.GetAssetPath(material);
            var path = $"{Path.GetDirectoryName(materialPath)?.Replace('\\', '/')}/{Path.GetFileNameWithoutExtension(materialPath)}_Mask.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Reads through the GPU, so compressed and non-readable imports work; values are the ones a shader samples.
        private static Color32[] Read(Texture2D texture, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var previous = RenderTexture.active;
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false, true);
            copy.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            var pixels = copy.GetPixels32();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(copy);
            return pixels;
        }

        private static Color32[] Fill(int length, float value)
        {
            var channel = (byte)Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
            return Enumerable.Repeat(new Color32(channel, channel, channel, 255), length).ToArray();
        }

        private static void EnsureNormalImport(Texture texture)
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) is TextureImporter importer
                && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
        }

        /// <summary>The values of a built-in material, captured before its shader is replaced.</summary>
        private sealed class Source
        {
            public readonly Texture Albedo;
            public readonly Texture Normal;
            public readonly Texture EmissionMap;
            public readonly Texture2D MetallicMap;
            public readonly Texture2D Occlusion;
            public readonly Color Colour;
            public readonly Color Emission;
            public readonly Vector2 Tiling;
            public readonly float Metallic;
            public readonly float Smoothness;
            public readonly float SmoothnessScale;
            public readonly float NormalScale;
            public readonly float Cutoff;
            public readonly bool SmoothnessInAlbedo;
            public readonly bool Emits;
            public readonly bool Transparent;
            public readonly bool Cutout;

            public Source(Material material)
            {
                var shader = material.shader.name;
                // The specular workflow has no metallic data: its leftover metallic slot must not be used.
                var metallicWorkflow = shader == "Standard";
                Albedo = Map(material, "_MainTex");
                Normal = Map(material, "_BumpMap");
                EmissionMap = Map(material, "_EmissionMap");
                MetallicMap = metallicWorkflow ? Map(material, "_MetallicGlossMap") as Texture2D : null;
                Occlusion = Map(material, "_OcclusionMap") as Texture2D;
                Colour = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
                Emission = material.HasProperty("_EmissionColor") ? material.GetColor("_EmissionColor") : Color.black;
                Tiling = material.HasProperty("_MainTex") ? material.GetTextureScale("_MainTex") : Vector2.one;
                Metallic = metallicWorkflow ? Value(material, "_Metallic", 0f) : 0f;
                Smoothness = Value(material, "_Glossiness", 0.4f);
                SmoothnessScale = Value(material, "_GlossMapScale", 1f);
                NormalScale = Value(material, "_BumpScale", 1f);
                Cutoff = Value(material, "_Cutoff", 0.5f);
                SmoothnessInAlbedo = metallicWorkflow && Value(material, "_SmoothnessTextureChannel", 0f) > 0.5f;
                Emits = material.IsKeywordEnabled("_EMISSION") && Emission.maxColorComponent > 0.001f;
                var mode = Value(material, "_Mode", 0f);
                Transparent = mode >= 2f || shader.Contains("Transparent") || shader == "Hidden/InternalErrorShader";
                Cutout = mode > 0.5f && mode < 1.5f;
            }

            public bool NeedsMask => MetallicMap != null || Occlusion != null;

            private static Texture Map(Material material, string name) =>
                material.HasProperty(name) ? material.GetTexture(name) : null;

            private static float Value(Material material, string name, float fallback) =>
                material.HasProperty(name) ? material.GetFloat(name) : fallback;
        }
    }
}
