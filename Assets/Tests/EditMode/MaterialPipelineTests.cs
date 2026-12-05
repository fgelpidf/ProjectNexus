using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class MaterialPipelineTests
    {
        private const string Root = "Assets/_Project";

        private static IEnumerable<Material> ProjectMaterials() =>
            AssetDatabase.FindAssets("t:Material", new[] { Root })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".mat"))
                .Select(AssetDatabase.LoadAssetAtPath<Material>);

        [Test]
        public void ProjectMaterials_UseHdrpShaders()
        {
            var materials = ProjectMaterials().ToArray();
            Assert.IsNotEmpty(materials);
            var wrong = materials.Where(m => !m.shader.name.StartsWith("HDRP/") && m.shader.name != "ProjectNexus/AdditiveParticle")
                .Select(m => $"{m.name}: {m.shader.name}");
            Assert.IsEmpty(string.Join("\n", wrong));
        }

        [Test]
        public void EmissiveMaterials_HaveNonBlackEmissiveColor()
        {
            var glows = ProjectMaterials().Where(m => m.name.StartsWith("MAT_Glow")).ToArray();
            Assert.IsNotEmpty(glows);
            foreach (var material in glows)
            {
                Assert.IsTrue(material.HasProperty("_EmissiveColor"), material.name);
                Assert.Greater(material.GetColor("_EmissiveColor").maxColorComponent, 0f, material.name);
            }
        }
    }
}
