using System.Linq;
using NUnit.Framework;
using ProjectNexus.EditorTools;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class AssetPipelineTests
    {
        private const string TempRoot = "Assets/_Project/Art/CC0/ZzValidatorTest";

        [TearDown]
        public void Cleanup() => AssetDatabase.DeleteAsset(TempRoot);

        [Test]
        public void MaxTextureSize_Is4KOnlyForHeroAssets()
        {
            Assert.AreEqual(2048, AssetRules.MaxTextureSize("Assets/ThirdParty/Pack/T_Wall_Albedo.png"));
            Assert.AreEqual(4096, AssetRules.MaxTextureSize("Assets/ThirdParty/Pack/T_Rifle_Hero_Albedo.png"));
        }

        [Test]
        public void TextureSuffixes_SelectNormalAndLinearImport()
        {
            Assert.IsTrue(AssetRules.IsNormalMap("a/T_Wall_Normal.png"));
            Assert.IsFalse(AssetRules.IsNormalMap("a/T_Wall_Albedo.png"));
            foreach (var suffix in new[] { "Mask", "Roughness", "Metallic", "AO" })
                Assert.IsTrue(AssetRules.IsLinear($"a/T_Wall_{suffix}.png"), suffix);
            Assert.IsFalse(AssetRules.IsLinear("a/T_Wall_Albedo.png"));
        }

        [Test]
        public void Pack_InvertsRoughnessIntoAlpha()
        {
            var result = MaskMapPacker.Pack(Pixels(200), Pixels(100), Pixels(50), Pixels(255), 1)[0];
            Assert.AreEqual(new Color32(200, 100, 50, 0), result);
        }

        [Test]
        public void Pack_UsesDefaultsForMissingMaps()
        {
            var result = MaskMapPacker.Pack(null, null, null, null, 1)[0];
            Assert.AreEqual(new Color32(0, 255, 0, 127), result);
        }

        [Test]
        public void Validate_ReportsAssetMissingFromRegister()
        {
            var paths = new[] { "Assets/ThirdParty/Unknown/a.fbx", "Assets/ThirdParty/Unknown/b.fbx", "Assets/ThirdParty/Known/c.fbx" };
            var problems = AssetValidator.Validate(paths, "| Known | `Assets/ThirdParty/Known` |");
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("Assets/ThirdParty/Unknown", problems[0]);
        }

        [Test]
        public void Validate_ReportsNonHdrpMaterial()
        {
            AssetUtil.EnsureFolder(TempRoot);
            var path = $"{TempRoot}/MAT_Legacy.mat";
            AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")), path);
            var problems = AssetValidator.Validate(new[] { path }, $"| x | `{TempRoot}` |");
            Assert.IsTrue(problems.Any(p => p.Contains("Non-HDRP material")), string.Join("\n", problems));
        }

        private static Color32[] Pixels(byte value) => new[] { new Color32(value, value, value, 255) };
    }
}
