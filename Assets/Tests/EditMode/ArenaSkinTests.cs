using System.Linq;
using NUnit.Framework;
using ProjectNexus.Combat;
using ProjectNexus.EditorTools;
using ProjectNexus.Enemies;
using ProjectNexus.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNexus.Tests.EditMode
{
    /// <summary>The generated game must wear the pack art whenever the packs are on disk.</summary>
    public sealed class ArenaSkinTests
    {
        private static readonly string[] Enemies = { "Rusher", "Gunner", "Heavy", "Warden" };

        [OneTimeSetUp]
        public void RequirePacks()
        {
            if (!AssetDatabase.IsValidFolder("Assets/ThirdParty/MechRobot"))
                Assert.Ignore("Third-party packs are not on disk: the generators keep the primitive look.");
        }

        [TearDown]
        public void Cleanup() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        [Test]
        public void Arena_ShowsNoGrayboxSurfaces()
        {
            EditorSceneManager.OpenScene(ProjectGenerator.ArenaPath);

            var graybox = new[] { "MAT_Floor", "MAT_Wall", "MAT_Cover" };
            var offenders = Object.FindObjectsByType<MeshRenderer>()
                .Where(r => r.enabled && r.sharedMaterials.Any(m => m != null && graybox.Contains(m.name)))
                .Select(r => r.name)
                .Distinct()
                .ToList();

            Assert.IsEmpty(offenders, string.Join(", ", offenders));
        }

        [Test]
        public void ArenaSkin_IsDrawnFromPackMeshes_AndAddsNoColliders()
        {
            EditorSceneManager.OpenScene(ProjectGenerator.ArenaPath);
            var skin = GameObject.Find("Skin");
            Assert.IsNotNull(skin, "no Skin root");

            Assert.Greater(skin.GetComponentsInChildren<MeshFilter>().Count(f => FromPack(f.sharedMesh)), 200);
            Assert.IsEmpty(skin.GetComponentsInChildren<Collider>().Select(c => c.name).Distinct().ToList(),
                "art must not change collision or the NavMesh");
        }

        [TestCaseSource(nameof(Enemies))]
        public void Enemy_WearsAnAnimatedRobot_ThatFitsItsHitbox(string role)
        {
            var enemy = Enemy(role);
            var robot = enemy.GetComponentsInChildren<Renderer>(true).Where(r => FromPack(MeshOf(r))).ToList();
            Assert.IsNotEmpty(robot, "no robot model");
            var animator = enemy.GetComponentInChildren<Animator>(true);
            Assert.IsNotNull(animator);
            Assert.IsNotNull(animator.runtimeAnimatorController);

            var body = enemy.GetComponentsInChildren<BoxCollider>(true).Single(c => c.name == "Hitbox_Body");
            var top = body.transform.localPosition.y + body.size.y / 2f;
            var model = Measure(enemy);
            Assert.That(model.max.y, Is.InRange(top * 0.8f, top * 1.35f), "height");
            Assert.LessOrEqual(model.size.x, body.size.x * 1.35f, "width");
        }

        [TestCaseSource(nameof(Enemies))]
        public void Enemy_WeakPointsStickOutOfTheBodyHitbox(string role)
        {
            var enemy = Enemy(role);
            var body = enemy.GetComponentsInChildren<BoxCollider>(true).Single(c => c.name == "Hitbox_Body");
            var front = body.transform.localPosition.z + body.size.z / 2f;
            var top = body.transform.localPosition.y + body.size.y / 2f;
            var weak = enemy.GetComponentsInChildren<SphereCollider>(true).Where(c => c.name == "Hitbox_WeakPoint").ToList();

            Assert.IsNotEmpty(weak);
            foreach (var sphere in weak)
            {
                var centre = sphere.transform.localPosition;
                Assert.IsTrue(centre.z + sphere.radius > front + 0.1f || centre.y + sphere.radius > top + 0.1f,
                    $"weak point at {centre} is buried");
            }
        }

        [Test]
        public void EveryWeapon_IsHeldAsAPackModel()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PF_Player.prefab");
            var views = player.GetComponentsInChildren<WeaponView>(true);
            Assert.AreEqual(3, views.Length);

            foreach (var view in views)
            {
                var drawn = view.GetComponentsInChildren<Renderer>(true)
                    .Where(r => r.enabled && FromPack(MeshOf(r)))
                    .ToList();
                Assert.GreaterOrEqual(drawn.Count, 2, $"{view.name}: hands and gun expected");
                Assert.IsTrue(drawn.All(r => r.gameObject.layer == GameplayBuilder.ViewModelLayer), view.name);
                var muzzle = view.transform.parent.InverseTransformPoint(view.Muzzle.position);
                Assert.That(muzzle.z, Is.InRange(0.35f, 2f), $"{view.name} muzzle depth");
                Assert.That(muzzle.y, Is.InRange(-0.45f, 0.05f), $"{view.name} muzzle height");
            }
        }

        private static GameObject Enemy(string role) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/PF_Enemy_{role}.prefab");

        private static Mesh MeshOf(Renderer renderer) => renderer is SkinnedMeshRenderer skin
            ? skin.sharedMesh
            : renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;

        private static bool FromPack(Mesh mesh) =>
            mesh != null && AssetDatabase.GetAssetPath(mesh).StartsWith("Assets/ThirdParty/");

        // Bounds in the prefab's own space, from the posed vertices rather than the import-time box.
        private static Bounds Measure(GameObject prefab)
        {
            var instance = Object.Instantiate(prefab);
            var bounds = new Bounds();
            var first = true;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true).Where(r => FromPack(MeshOf(r))))
            {
                var mesh = MeshOf(renderer);
                if (renderer is SkinnedMeshRenderer skin)
                {
                    mesh = new Mesh();
                    skin.BakeMesh(mesh, true);
                }

                var box = mesh.bounds;
                var points = renderer is SkinnedMeshRenderer
                    ? mesh.vertices
                    : Enumerable.Range(0, 8).Select(i => box.center + Vector3.Scale(box.extents,
                        new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).ToArray();
                foreach (var vertex in points)
                {
                    var point = instance.transform.InverseTransformPoint(renderer.transform.TransformPoint(vertex));
                    if (first)
                        bounds = new Bounds(point, Vector3.zero);
                    bounds.Encapsulate(point);
                    first = false;
                }

                if (renderer is SkinnedMeshRenderer)
                    Object.DestroyImmediate(mesh);
            }

            Object.DestroyImmediate(instance);
            return bounds;
        }
    }
}
