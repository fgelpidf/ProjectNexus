using System.Linq;
using NUnit.Framework;
using ProjectNexus.Core;
using ProjectNexus.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class ProjectConfigurationTests
    {
        [Test]
        public void BuildSettings_ListBootstrapMenuArena_InOrder()
        {
            var paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            CollectionAssert.AreEqual(
                new[] { ProjectGenerator.BootstrapPath, ProjectGenerator.MainMenuPath, ProjectGenerator.ArenaPath },
                paths);
            foreach (var path in paths)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(path), path);
        }

        [Test]
        public void RenderPipeline_IsHdrp_ForEveryQualityLevel()
        {
            AssertHdrp(GraphicsSettings.defaultRenderPipeline);
            CollectionAssert.AreEqual(new[] { "Low", "Medium", "High", "Ultra" }, QualitySettings.names);
            for (var i = 0; i < QualitySettings.names.Length; i++)
                AssertHdrp(QualitySettings.GetRenderPipelineAssetAt(i));
        }

        private static void AssertHdrp(RenderPipelineAsset asset)
        {
            Assert.IsNotNull(asset);
            Assert.AreEqual("HDRenderPipelineAsset", asset.GetType().Name);
        }

        [Test]
        public void PlayerSettings_UseLinearColorSpace()
        {
            Assert.AreEqual(ColorSpace.Linear, PlayerSettings.colorSpace);
        }

        [Test]
        public void GameLayers_MatchTagManager()
        {
            Assert.AreEqual(GameLayers.Environment, LayerMask.NameToLayer("Environment"));
            Assert.AreEqual(GameLayers.Player, LayerMask.NameToLayer("Player"));
            Assert.AreEqual(GameLayers.Enemy, LayerMask.NameToLayer("Enemy"));
            Assert.AreEqual(GameLayers.Pickup, LayerMask.NameToLayer("Pickup"));
        }
    }
}
