using System.IO;
using NUnit.Framework;
using ProjectNexus.EditorTools;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class MaterialConverterTests
    {
        private const string TempRoot = "Assets/_Project/Art/CC0/ZzConverterTest";

        [SetUp]
        public void Prepare() => AssetUtil.EnsureFolder(TempRoot);

        [TearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TempRoot);

        [Test]
        public void StandardMaterial_BecomesHdrpLit_KeepingColourAndNormal()
        {
            var albedo = Texture("T_A_Albedo", new Color32(200, 100, 50, 255));
            var normal = Texture("T_A_Normal", new Color32(128, 128, 255, 255));
            var material = Standard("MAT_A");
            material.SetTexture("_MainTex", albedo);
            material.SetTexture("_BumpMap", normal);
            material.SetColor("_Color", new Color(0.5f, 0.25f, 1f, 1f));

            MaterialConverter.Convert(material);

            Assert.AreEqual("HDRP/Lit", material.shader.name);
            Assert.AreSame(albedo, material.GetTexture("_BaseColorMap"));
            Assert.AreSame(normal, material.GetTexture("_NormalMap"));
            Assert.AreEqual(0.25f, material.GetColor("_BaseColor").g, 0.01f);
        }

        [Test]
        public void MetallicSmoothnessAndOcclusion_ArePackedIntoMaskMap()
        {
            var material = Standard("MAT_B");
            material.SetTexture("_MetallicGlossMap", Texture("T_B_Metallic", new Color32(255, 255, 255, 128)));
            material.SetTexture("_OcclusionMap", Texture("T_B_AO", new Color32(64, 64, 64, 255)));
            material.SetFloat("_GlossMapScale", 1f);

            MaterialConverter.Convert(material);

            var mask = material.GetTexture("_MaskMap");
            Assert.IsNotNull(mask);
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            decoded.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(mask)));
            var pixel = decoded.GetPixels32()[0];
            Object.DestroyImmediate(decoded);
            Assert.AreEqual(255, pixel.r, 4, "metallic");
            Assert.AreEqual(64, pixel.g, 4, "occlusion");
            Assert.AreEqual(128, pixel.a, 4, "smoothness");
        }

        [Test]
        public void SmoothnessFromAlbedoAlpha_IsUsedWhenTheMaterialSaysSo()
        {
            var material = Standard("MAT_C");
            material.SetTexture("_MainTex", Texture("T_C_Albedo", new Color32(100, 100, 100, 200)));
            material.SetTexture("_MetallicGlossMap", Texture("T_C_Metallic", new Color32(255, 255, 255, 10)));
            material.SetFloat("_SmoothnessTextureChannel", 1f);
            material.SetFloat("_GlossMapScale", 0.5f);

            MaterialConverter.Convert(material);

            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            decoded.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(material.GetTexture("_MaskMap"))));
            var smoothness = decoded.GetPixels32()[0].a;
            Object.DestroyImmediate(decoded);
            Assert.AreEqual(100, smoothness, 4);
        }

        [Test]
        public void Emission_IsKept()
        {
            var map = Texture("T_D_Emission", new Color32(255, 255, 255, 255));
            var material = Standard("MAT_D");
            material.EnableKeyword("_EMISSION");
            material.SetTexture("_EmissionMap", map);
            material.SetColor("_EmissionColor", new Color(0f, 2f, 3f, 1f));

            MaterialConverter.Convert(material);

            Assert.AreSame(map, material.GetTexture("_EmissiveColorMap"));
            Assert.AreEqual(3f, material.GetColor("_EmissiveColor").b, 0.05f);
        }

        [Test]
        public void TransparentStandardMaterial_StaysTransparent()
        {
            var material = Standard("MAT_E");
            material.SetFloat("_Mode", 3f);

            MaterialConverter.Convert(material);

            Assert.AreEqual(1f, material.GetFloat("_SurfaceType"));
        }

        [Test]
        public void LegacyAdditiveParticle_UsesProjectAdditiveShader()
        {
            var map = Texture("T_F_Albedo", new Color32(255, 128, 0, 255));
            var material = Create("MAT_F", "Legacy Shaders/Particles/Additive");
            material.SetTexture("_MainTex", map);

            MaterialConverter.Convert(material);

            Assert.AreEqual("ProjectNexus/AdditiveParticle", material.shader.name);
            Assert.AreSame(map, material.GetTexture("_BaseMap"));
        }

        [Test]
        public void HdrpMaterial_IsLeftAlone()
        {
            var material = Create("MAT_G", "HDRP/Lit");
            material.SetFloat("_Metallic", 0.37f);

            Assert.IsFalse(MaterialConverter.Convert(material));
            Assert.AreEqual(0.37f, material.GetFloat("_Metallic"), 0.001f);
        }

        private static Material Standard(string name) => Create(name, "Standard");

        private static Material Create(string name, string shader)
        {
            var material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, $"{TempRoot}/{name}.mat");
            return material;
        }

        private static Texture2D Texture(string name, Color32 colour)
        {
            var source = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[16];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = colour;
            source.SetPixels32(pixels);
            var path = $"{TempRoot}/{name}.png";
            File.WriteAllBytes(path, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
