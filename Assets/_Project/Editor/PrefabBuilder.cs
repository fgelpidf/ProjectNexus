using ProjectNexus.Core;
using ProjectNexus.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using M = ProjectNexus.EditorTools.MaterialLibrary;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Generates the enemy, projectile and shield node prefabs. Enemies wear the pack robots when those are on disk
    /// and fall back to primitive bodies otherwise.
    /// </summary>
    public static class PrefabBuilder
    {
        private const string Folder = "Assets/_Project/Prefabs";

        public static Material Additive(string name, Color color)
        {
            var material = M.LoadOrCreate(name, "ProjectNexus/AdditiveParticle");
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void BuildEnemies(GameContent content)
        {
            var shieldNode = BuildShieldNode();
            Assign(content.Rusher, BuildRusher());
            Assign(content.Gunner, BuildGunner());
            Assign(content.Heavy, BuildHeavy());
            Assign(content.Warden, BuildWarden(content.WardenMechanics, shieldNode));
            AssetDatabase.SaveAssets();
        }

        public static GameObject BuildProjectile()
        {
            var root = new GameObject("PF_Projectile");
            Shapes.Part(root.transform, "Core", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.28f, 0.28f, 0.5f), M.GlowRed);
            Shapes.Part(root.transform, "Halo", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.5f,
                Additive("MAT_ProjectileHalo", new Color(1f, 0.25f, 0.25f, 0.35f)));
            var trail = root.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Additive("MAT_Trail", new Color(1f, 0.35f, 0.3f, 0.7f));
            trail.time = 0.12f;
            trail.startWidth = 0.22f;
            trail.endWidth = 0f;
            trail.autodestruct = false;
            return Shapes.SavePrefab(root, $"{Folder}/PF_Projectile.prefab");
        }

        private static void Assign(EnemyDefinition definition, EnemyBrain prefab)
        {
            definition.prefab = prefab;
            EditorUtility.SetDirty(definition);
        }

        private static ShieldNode BuildShieldNode()
        {
            var root = new GameObject("PF_ShieldNode") { layer = GameLayers.Enemy };
            Shapes.Part(root.transform, "Orb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.1f, M.GlowCyan);
            Shapes.Part(root.transform, "Shell", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 1.6f,
                Additive("MAT_Shield", new Color(0.1f, 0.65f, 1f, 0.22f)));
            Shapes.Part(root.transform, "Spine", PrimitiveType.Cylinder, new Vector3(0f, -1f, 0f), new Vector3(0.25f, 0.55f, 0.25f), M.Trim);
            Shapes.Part(root.transform, "Beacon", PrimitiveType.Cylinder, new Vector3(0f, 5f, 0f), new Vector3(0.06f, 4f, 0.06f),
                Additive("MAT_Beacon", new Color(0.1f, 0.75f, 1f, 0.6f)));
            root.AddComponent<SphereCollider>().radius = 0.8f;
            root.AddComponent<ShieldNode>();
            var prefab = Shapes.SavePrefab(root, $"{Folder}/PF_ShieldNode.prefab");
            return prefab.GetComponent<ShieldNode>();
        }

        private sealed class Rig
        {
            public GameObject Root;
            public Transform Model;
            public System.Collections.Generic.List<Renderer> Cores = new System.Collections.Generic.List<Renderer>();
            public System.Collections.Generic.List<Renderer> Plates = new System.Collections.Generic.List<Renderer>();
            public System.Collections.Generic.List<Collider> Colliders = new System.Collections.Generic.List<Collider>();

            public Rig(string name)
            {
                Root = new GameObject(name) { layer = GameLayers.Enemy };
                Model = Shapes.Node(Root.transform, "Model", Vector3.zero);
            }

            public void Plate(string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default) =>
                Plates.Add(Shapes.Part(Model, name, type, position, scale, material, euler, GameLayers.Enemy).GetComponent<Renderer>());

            public void Core(string name, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 euler = default) =>
                Cores.Add(Shapes.Part(Model, name, type, position, scale, M.GlowRed, euler, GameLayers.Enemy).GetComponent<Renderer>());

            public void Body(Vector3 center, Vector3 size) =>
                Colliders.Add(Shapes.BoxHitbox(Root.transform, "Hitbox_Body", center, size, false));

            public void Weak(Vector3 center, float radius) =>
                Colliders.Add(Shapes.SphereHitbox(Root.transform, "Hitbox_WeakPoint", center, radius, true));

            public Animator Animator;

            /// <summary>
            /// Wears a robot and derives the body hitbox from its silhouette. Weak points sit on the robot's visible
            /// cores, stand proud of the front face and are marked by a glowing lens.
            /// </summary>
            public void Wear(RobotSkin.Robot robot, params (float height, float radius)[] weakPoints)
            {
                Plates.AddRange(robot.Renderers);
                Animator = robot.Animator;
                var size = robot.Bounds.size;
                var height = robot.Bounds.max.y;
                var depth = Mathf.Min(size.z * 0.6f, size.x * 0.65f);
                Body(new Vector3(0f, height / 2f, 0f), new Vector3(size.x * 0.82f, height, depth));
                foreach (var (y, radius) in weakPoints)
                    Spot(new Vector3(0f, y, depth / 2f + radius * 0.4f), radius);
            }

            private void Spot(Vector3 centre, float radius)
            {
                Weak(centre, radius);
                Core("Core", PrimitiveType.Sphere, centre + Vector3.forward * radius * 0.35f,
                    new Vector3(radius * 0.75f, radius * 0.75f, radius * 0.35f));
            }

            public EnemyBrain Save(float radius, float height, Vector3 eye, Vector3 muzzle, GameObject shield = null)
            {
                var agent = Root.AddComponent<NavMeshAgent>();
                agent.radius = radius;
                agent.height = height;
                agent.stoppingDistance = 0.4f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.MedQualityObstacleAvoidance;
                agent.enabled = false;
                Root.AddComponent<EnemyHealth>();
                var visuals = Root.AddComponent<EnemyVisuals>();
                AssetUtil.Set(visuals, "_model", Model);
                AssetUtil.Set(visuals, "_cores", Cores.ToArray());
                AssetUtil.Set(visuals, "_plates", Plates.ToArray());
                if (shield != null)
                    AssetUtil.Set(visuals, "_shield", shield);
                if (Animator != null)
                    AssetUtil.Set(visuals, "_animator", Animator);
                var brain = Root.AddComponent<EnemyBrain>();
                AssetUtil.Set(brain, "_visuals", visuals);
                AssetUtil.Set(brain, "_eye", Shapes.Node(Root.transform, "Eye", eye));
                AssetUtil.Set(brain, "_muzzle", Shapes.Node(Root.transform, "Muzzle", muzzle));
                AssetUtil.Set(brain, "_colliders", Colliders.ToArray());
                return brain;
            }

            public EnemyBrain Finish(EnemyBrain brain)
            {
                var prefab = Shapes.SavePrefab(Root, $"{Folder}/{Root.name}.prefab");
                return prefab.GetComponent<EnemyBrain>();
            }
        }

        private static EnemyBrain BuildRusher()
        {
            var rig = new Rig("PF_Enemy_Rusher");
            if (PackArt.Available)
            {
                rig.Wear(RobotSkin.Mech(rig.Model, "Rusher", 1.35f, new Color(1f, 0.72f, 0.65f)), (0.7f, 0.2f), (1.02f, 0.13f));
                return rig.Finish(rig.Save(0.4f, 1.4f, new Vector3(0f, 1.15f, 0.2f), new Vector3(0f, 0.9f, 0.6f)));
            }

            var plate = M.Lit("MAT_Enemy_Rusher", new Color(0.36f, 0.16f, 0.17f), 0.65f, 0.4f);
            rig.Plate("Torso", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(0.75f, 0.5f, 0.85f), plate, new Vector3(18f, 0f, 0f));
            rig.Plate("Head", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0.25f), new Vector3(0.38f, 0.26f, 0.4f), plate);
            foreach (var side in new[] { -1f, 1f })
            {
                rig.Plate("Leg", PrimitiveType.Cube, new Vector3(side * 0.28f, 0.3f, -0.1f), new Vector3(0.18f, 0.62f, 0.22f), M.Trim, new Vector3(-14f, 0f, 0f));
                rig.Plate("Claw", PrimitiveType.Cube, new Vector3(side * 0.52f, 0.7f, 0.42f), new Vector3(0.12f, 0.14f, 0.75f), M.Cover, new Vector3(12f, side * -12f, 0f));
            }

            rig.Core("Core", PrimitiveType.Sphere, new Vector3(0f, 0.72f, 0.45f), Vector3.one * 0.28f);
            rig.Core("Visor", PrimitiveType.Cube, new Vector3(0f, 1.14f, 0.46f), new Vector3(0.28f, 0.06f, 0.03f));
            rig.Body(new Vector3(0f, 0.7f, -0.02f), new Vector3(0.95f, 1.15f, 0.85f));
            rig.Weak(new Vector3(0f, 0.74f, 0.47f), 0.2f);
            rig.Weak(new Vector3(0f, 1.3f, 0.28f), 0.19f);
            return rig.Finish(rig.Save(0.4f, 1.4f, new Vector3(0f, 1.15f, 0.2f), new Vector3(0f, 0.9f, 0.6f)));
        }

        private static EnemyBrain BuildGunner()
        {
            var rig = new Rig("PF_Enemy_Gunner");
            if (PackArt.Available)
            {
                rig.Wear(RobotSkin.Sentry(rig.Model, "Gunner", 2f, new Color(0.85f, 0.92f, 1f)), (1.72f, 0.22f));
                return rig.Finish(rig.Save(0.45f, 2f, new Vector3(0f, 1.82f, 0.1f), new Vector3(0f, 1.35f, 0.98f)));
            }

            var plate = M.Lit("MAT_Enemy_Gunner", new Color(0.27f, 0.31f, 0.38f), 0.65f, 0.45f);
            rig.Plate("Torso", PrimitiveType.Capsule, new Vector3(0f, 1.2f, 0f), new Vector3(0.65f, 0.45f, 0.5f), plate);
            rig.Plate("Head", PrimitiveType.Cube, new Vector3(0f, 1.82f, 0f), new Vector3(0.34f, 0.28f, 0.34f), plate);
            rig.Plate("Gun", PrimitiveType.Cube, new Vector3(0.48f, 1.25f, 0.35f), new Vector3(0.2f, 0.22f, 0.95f), M.Trim);
            foreach (var side in new[] { -1f, 1f })
            {
                rig.Plate("Leg", PrimitiveType.Cube, new Vector3(side * 0.2f, 0.4f, 0f), new Vector3(0.2f, 0.8f, 0.25f), M.Trim);
                rig.Plate("Shoulder", PrimitiveType.Cube, new Vector3(side * 0.46f, 1.5f, 0f), new Vector3(0.26f, 0.2f, 0.4f), M.Cover);
                rig.Core("Sensor", PrimitiveType.Sphere, new Vector3(side * 0.46f, 1.66f, 0.12f), Vector3.one * 0.1f);
            }

            rig.Core("Visor", PrimitiveType.Cube, new Vector3(0f, 1.84f, 0.18f), new Vector3(0.27f, 0.09f, 0.04f));
            rig.Core("MuzzleGlow", PrimitiveType.Sphere, new Vector3(0.48f, 1.25f, 0.85f), Vector3.one * 0.13f);
            rig.Body(new Vector3(0f, 0.85f, 0f), new Vector3(0.9f, 1.65f, 0.55f));
            rig.Weak(new Vector3(0f, 1.86f, 0.02f), 0.23f);
            return rig.Finish(rig.Save(0.45f, 2f, new Vector3(0f, 1.82f, 0.1f), new Vector3(0.48f, 1.25f, 0.98f)));
        }

        private static EnemyBrain BuildHeavy()
        {
            var rig = new Rig("PF_Enemy_Heavy");
            if (PackArt.Available)
            {
                rig.Wear(RobotSkin.Mech(rig.Model, "Heavy", 2.4f, new Color(0.82f, 0.78f, 0.55f)), (1.25f, 0.32f));
                return rig.Finish(rig.Save(0.8f, 2.7f, new Vector3(0f, 2.45f, 0.2f), new Vector3(0f, 1.5f, 0.95f)));
            }

            var plate = M.Lit("MAT_Enemy_Heavy", new Color(0.34f, 0.29f, 0.2f), 0.7f, 0.35f);
            rig.Plate("Torso", PrimitiveType.Cube, new Vector3(0f, 1.7f, 0f), new Vector3(1.55f, 1.25f, 0.95f), plate);
            rig.Plate("Head", PrimitiveType.Cube, new Vector3(0f, 2.46f, 0.15f), new Vector3(0.45f, 0.28f, 0.45f), M.Trim);
            foreach (var side in new[] { -1f, 1f })
            {
                rig.Plate("Leg", PrimitiveType.Cube, new Vector3(side * 0.46f, 0.55f, 0f), new Vector3(0.48f, 1.1f, 0.55f), M.Trim);
                rig.Plate("Pauldron", PrimitiveType.Cube, new Vector3(side * 1.05f, 2.2f, 0f), new Vector3(0.62f, 0.5f, 0.85f), plate, new Vector3(0f, 0f, side * -14f));
                rig.Plate("Fist", PrimitiveType.Cube, new Vector3(side * 1.12f, 1.15f, 0.2f), new Vector3(0.5f, 0.75f, 0.55f), M.Cover);
            }

            rig.Core("ChestCore", PrimitiveType.Sphere, new Vector3(0f, 1.72f, 0.48f), new Vector3(0.52f, 0.52f, 0.25f));
            rig.Core("Visor", PrimitiveType.Cube, new Vector3(0f, 2.47f, 0.39f), new Vector3(0.34f, 0.07f, 0.03f));
            rig.Body(new Vector3(0f, 1.3f, -0.05f), new Vector3(2.1f, 2.55f, 0.95f));
            rig.Weak(new Vector3(0f, 1.72f, 0.5f), 0.3f);
            return rig.Finish(rig.Save(0.8f, 2.7f, new Vector3(0f, 2.45f, 0.2f), new Vector3(0f, 1.7f, 0.8f)));
        }

        private static EnemyBrain BuildWarden(WardenDefinition mechanics, ShieldNode node)
        {
            var rig = new Rig("PF_Enemy_Warden");
            if (PackArt.Available)
            {
                rig.Wear(RobotSkin.Mech(rig.Model, "Warden", 3.5f, new Color(0.7f, 0.5f, 1f)), (1.82f, 0.42f), (2.65f, 0.34f));
                return FinishWarden(rig, mechanics, node, new Vector3(0f, 3.2f, 0.8f), new Vector3(0f, 2.1f, 1.5f), new Vector3(6.2f, 5.4f, 6.2f));
            }

            var plate = M.Lit("MAT_Enemy_Warden", new Color(0.24f, 0.14f, 0.34f), 0.75f, 0.5f);
            rig.Plate("Waist", PrimitiveType.Cylinder, new Vector3(0f, 1.7f, 0f), new Vector3(0.9f, 0.45f, 0.9f), M.Trim);
            rig.Plate("Torso", PrimitiveType.Cube, new Vector3(0f, 2.75f, 0f), new Vector3(1.8f, 1.5f, 1.05f), plate);
            rig.Plate("Head", PrimitiveType.Cube, new Vector3(0f, 3.85f, 0.05f), new Vector3(0.6f, 0.55f, 0.6f), plate, new Vector3(0f, 45f, 0f));
            foreach (var side in new[] { -1f, 1f })
            {
                rig.Plate("Leg", PrimitiveType.Cube, new Vector3(side * 0.6f, 0.72f, 0f), new Vector3(0.42f, 1.5f, 0.55f), M.Trim, new Vector3(0f, 0f, side * 10f));
                rig.Plate("Blade", PrimitiveType.Cube, new Vector3(side * 1.5f, 3.4f, -0.2f), new Vector3(0.28f, 2.1f, 0.5f), plate, new Vector3(0f, 0f, side * -28f));
                rig.Plate("Cannon", PrimitiveType.Cylinder, new Vector3(side * 1.25f, 2.4f, 0.4f), new Vector3(0.4f, 0.65f, 0.4f), M.Cover, new Vector3(90f, 0f, 0f));
                rig.Core("CannonGlow", PrimitiveType.Sphere, new Vector3(side * 1.25f, 2.4f, 1.08f), Vector3.one * 0.3f);
                rig.Core("Horn", PrimitiveType.Cube, new Vector3(side * 0.42f, 4.35f, 0f), new Vector3(0.1f, 0.65f, 0.1f), new Vector3(0f, 0f, side * -22f));
            }

            rig.Core("ChestCore", PrimitiveType.Sphere, new Vector3(0f, 2.75f, 0.52f), new Vector3(0.7f, 0.7f, 0.35f));
            rig.Core("Visor", PrimitiveType.Cube, new Vector3(0f, 3.87f, 0.46f), new Vector3(0.36f, 0.1f, 0.04f));
            rig.Body(new Vector3(0f, 1.9f, -0.05f), new Vector3(2.6f, 3.2f, 1.05f));
            rig.Weak(new Vector3(0f, 2.75f, 0.55f), 0.42f);
            rig.Weak(new Vector3(0f, 3.9f, 0.1f), 0.42f);

            return FinishWarden(rig, mechanics, node, new Vector3(0f, 3.8f, 0.5f), new Vector3(0f, 2.4f, 1.4f), new Vector3(4.4f, 5f, 4.4f));
        }

        private static EnemyBrain FinishWarden(Rig rig, WardenDefinition mechanics, ShieldNode node, Vector3 eye,
            Vector3 muzzle, Vector3 shieldSize)
        {
            var shield = Shapes.Part(rig.Root.transform, "Shield", PrimitiveType.Sphere, new Vector3(0f, shieldSize.y * 0.46f, 0f),
                shieldSize, Additive("MAT_Shield", new Color(0.1f, 0.65f, 1f, 0.22f)));
            shield.SetActive(false);
            var brain = rig.Save(1f, 3.8f, eye, muzzle, shield);
            var controller = rig.Root.AddComponent<WardenController>();
            AssetUtil.Set(controller, "_definition", mechanics);
            AssetUtil.Set(controller, "_nodePrefab", node);
            return rig.Finish(brain);
        }
    }
}
