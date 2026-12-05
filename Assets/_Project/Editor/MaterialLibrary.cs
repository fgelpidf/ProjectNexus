using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>Project-created HDRP materials following the palette in Documentation/05_ART_DIRECTION.md.</summary>
    public static class MaterialLibrary
    {
        private const string Folder = "Assets/_Project/Materials";

        public static readonly Color Navy = Hex("#071321");
        public static readonly Color Gunmetal = Hex("#182632");
        public static readonly Color Steel = Hex("#52616C");
        public static readonly Color Cyan = Hex("#00C8FF");
        public static readonly Color Violet = Hex("#8A42FF");
        public static readonly Color Red = Hex("#FF3E4D");
        public static readonly Color Ice = Hex("#EAF4F8");
        public static readonly Color Amber = Hex("#F5A623");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        public static Material Floor => TextureForge.Panelled(Lit("MAT_Floor", Gunmetal * 1.9f, 0.55f, 0.55f), "Floor", 2, 2, 0.22f);
        public static Material Wall => TextureForge.Panelled(Lit("MAT_Wall", Gunmetal * 1.7f, 0.5f, 0.38f), "Wall", 2, 3, 0.12f);
        public static Material Cover => TextureForge.Panelled(Lit("MAT_Cover", Steel * 1.15f, 0.6f, 0.45f), "Cover", 3, 4, 0.3f);
        public static Material Weapon => Lit("MAT_Weapon", Steel * 0.8f, 0.75f, 0.5f);
        public static Material Trim => Lit("MAT_Trim", Navy * 2f, 0.7f, 0.55f);
        public static Material GlowCyan => Lit("MAT_GlowCyan", Cyan * 0.35f, 0f, 0.5f, Cyan * 1.5f);
        public static Material GlowViolet => Lit("MAT_GlowViolet", Violet * 0.35f, 0f, 0.5f, Violet * 1.7f);
        public static Material GlowRed => Lit("MAT_GlowRed", Red * 0.35f, 0f, 0.5f, Red * 1.4f);
        public static Material GlowAmber => Lit("MAT_GlowAmber", Amber * 0.4f, 0f, 0.5f, Amber * 1.8f);

        public static Material ReactorCore => Lit("MAT_ReactorCore", Cyan * 0.3f, 0f, 0.7f, Cyan * 0.9f);

        public static Material Lit(string name, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            var material = LoadOrCreate(name, "HDRP/Lit");
            baseColor.a = 1f;
            material.SetColor("_BaseColor", baseColor);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                material.SetColor("_EmissiveColor", emission.Value);
                // Glow strength stays independent of exposure, so palette values read the same everywhere.
                material.SetFloat("_EmissiveExposureWeight", 0f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material LoadOrCreate(string name, string shaderName)
        {
            var path = $"{Folder}/{name}.mat";
            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new System.InvalidOperationException($"Shader '{shaderName}' not found. Is HDRP installed?");

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                if (material.shader != shader)
                    material.shader = shader;
                return material;
            }

            AssetUtil.EnsureFolder(Folder);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
