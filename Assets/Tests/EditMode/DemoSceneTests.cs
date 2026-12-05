using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectNexus.EditorTools;
using ProjectNexus.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class DemoSceneTests
    {
        private const string TempScene = "Assets/_Project/Scenes/ZzDemoTest.unity";

        [TearDown]
        public void Cleanup()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(TempScene);
        }

        [Test]
        public void DemoBuild_WithEmptyManifest_ListsMissingSlots_AndDoesNotThrow()
        {
            var empty = DemoManifest.Roles.ToDictionary(role => role, _ => new string[0]);

            var missing = DemoBuilder.Build(empty, TempScene);

            CollectionAssert.AreEquivalent(
                new[] { "Corridor", "Props", "Weapon", "Hands", "Robot", "Smoke", "Sparks", "Materials" }, missing);
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(TempScene));
        }

        [Test]
        public void MissingSlots_ReportsRoleWhoseAssetIsNotOnDisk()
        {
            var slots = new Dictionary<string, string[]>
            {
                ["Corridor"] = new[] { "Assets/ThirdParty/NotThere/a.prefab" },
                ["Smoke"] = new[] { DemoManifest.Generated },
            };

            CollectionAssert.AreEqual(new[] { "Corridor" }, DemoManifest.MissingSlots(slots));
        }

        [Test]
        public void DemoScene_IsNotInGameBuildSettings()
        {
            Assert.IsFalse(EditorBuildSettings.scenes.Any(s => s.path == DemoBuilder.ScenePath));
        }

        [Test]
        public void DemoScene_HasNoPrimitiveMeshes()
        {
            DemoBuilder.Build(DemoManifest.Default, TempScene);

            var primitives = new[] { "Cube", "Sphere", "Cylinder", "Capsule" };
            var offenders = Object.FindObjectsByType<MeshFilter>()
                .Where(f => f.sharedMesh != null && primitives.Contains(f.sharedMesh.name)
                    && AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith("Library/"))
                .Where(f => f.TryGetComponent<Renderer>(out var r) && r.enabled && r.sharedMaterial != null
                    && r.sharedMaterial.renderQueue < 3000)
                .Select(f => f.name)
                .ToList();

            Assert.IsEmpty(offenders, string.Join(", ", offenders));
        }

        [Test]
        public void DemoViewModel_UsesTheTexturedPackMaterials()
        {
            DemoBuilder.Build(DemoManifest.Default, TempScene);

            var untextured = Object.FindObjectsByType<Renderer>()
                .Where(r => r.gameObject.layer == GameplayBuilder.ViewModelLayer)
                .SelectMany(r => r.sharedMaterials)
                .Where(m => !AssetDatabase.GetAssetPath(m).EndsWith(".mat") || m.GetTexture("_BaseColorMap") == null)
                .Select(m => m.name)
                .Distinct()
                .ToList();

            Assert.IsEmpty(untextured, string.Join(", ", untextured));
        }

        [Test]
        public void DemoRobots_StayWhereTheyWerePlaced_AfterTheirPoseIsSampled()
        {
            DemoBuilder.Build(DemoManifest.Default, TempScene);
            var root = GameObject.Find("Robots");
            if (root == null)
                Assert.Ignore("Robot assets are not on disk.");

            var strays = root.GetComponentsInChildren<Renderer>()
                .Where(r => r.bounds.center.z < 10f || Mathf.Abs(r.bounds.center.x) > 5f)
                .Select(r => $"{r.name} at {r.bounds.center}")
                .ToList();

            Assert.IsEmpty(strays, string.Join(", ", strays));
        }

        [Test]
        public void CameraPath_PassesThroughItsWaypoints()
        {
            var points = new[] { Vector3.zero, new Vector3(1f, 2f, 3f), new Vector3(4f, 0f, 8f) };

            Assert.AreEqual(points[1], CameraPath.Evaluate(points, 1f));
            Assert.AreEqual(points[0], CameraPath.Evaluate(points, -1f));
            Assert.AreEqual(points[2], CameraPath.Evaluate(points, 9f));
        }
    }
}
