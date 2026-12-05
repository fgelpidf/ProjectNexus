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
                .Where(m => !AssetDatabase.GetAssetPath(m).EndsWith(".mat")
                    || m.shader.name == "HDRP/Lit" && m.GetTexture("_BaseColorMap") == null)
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
        public void DemoViewModel_HoldsTheRealisticRifle_InPlaceOfTheHandPackGun()
        {
            DemoBuilder.Build(DemoManifest.Default, TempScene);
            var held = Object.FindObjectsByType<Renderer>()
                .Where(r => r.gameObject.layer == GameplayBuilder.ViewModelLayer && r.enabled)
                .SelectMany(r => r.sharedMaterials)
                .Select(AssetDatabase.GetAssetPath)
                .ToList();
            if (held.Count == 0)
                Assert.Ignore("Hand assets are not on disk.");

            Assert.IsTrue(held.Any(p => p.Contains("/ScarRifle/")), "rifle not held");
            Assert.IsFalse(held.Any(p => p.EndsWith("Gun_Material.mat")), "pack gun still drawn");
        }

        [Test]
        public void DemoViewModel_LeavesTheLowerLeftOfTheScreenClear_WhileIdling()
        {
            DemoBuilder.Build(DemoManifest.Default, TempScene);
            var view = GameObject.Find("ViewModelCamera");
            if (view == null)
                Assert.Ignore("Hand assets are not on disk.");

            var camera = view.GetComponent<UnityEngine.Camera>();
            camera.aspect = 16f / 9f;
            var hands = view.GetComponentInChildren<Animator>();
            var clip = hands.runtimeAnimatorController.animationClips[0];
            var placed = hands.transform.localPosition;
            var intruders = 0;
            foreach (var moment in new[] { 0f, 0.33f, 0.66f })
            {
                clip.SampleAnimation(hands.gameObject, clip.length * moment);
                hands.transform.localPosition = placed;
                foreach (var bone in hands.GetComponentsInChildren<CollapsedBone>())
                    bone.Apply();
                foreach (var skin in hands.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled))
                {
                    var mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                    intruders += mesh.vertices
                        .Select(v => camera.WorldToViewportPoint(skin.transform.TransformPoint(v)))
                        .Count(p => p.z > camera.nearClipPlane && p.x > 0f && p.x < 0.4f && p.y > 0f && p.y < 0.35f);
                    Object.DestroyImmediate(mesh);
                }
            }

            Assert.AreEqual(0, intruders);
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
