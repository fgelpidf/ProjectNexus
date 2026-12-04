using ProjectNexus.Core;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the Sector A graybox (Documentation/06_LEVEL_DESIGN.md) and bakes its NavMesh.</summary>
    public static class ArenaBuilder
    {
        public const float HalfSize = 32f;
        private const string NavMeshPath = "Assets/_Project/Scenes/Arena/NAV_SectorA.asset";

        public static void Build(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var geometry = new GameObject("Geometry").transform;

            BuildShell(geometry);
            BuildReactor(geometry);
            BuildCover(geometry);
            BuildPlatforms(geometry);
            var gates = BuildSpawnGates(geometry);
            BuildLighting();
            ArenaDressing.Build();
            BakeNavMesh(geometry.gameObject);

            // Asset references are loaded after NewScene, which unloads anything unused.
            GameplayBuilder.Build(gates, AudioBuilder.Build(), GameContent.Build());

            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[PROJECT NEXUS] Arena generated with {gates.Length} spawn gates.");
        }

        private static void BuildShell(Transform parent)
        {
            Block(parent, "Floor", new Vector3(0f, -0.5f, 0f), new Vector3(HalfSize * 2f, 1f, HalfSize * 2f), MaterialLibrary.Floor);
            const float height = 9f;
            const float span = HalfSize * 2f + 2f;
            Block(parent, "Wall_North", new Vector3(0f, height / 2f, HalfSize + 0.5f), new Vector3(span, height, 1f), MaterialLibrary.Wall);
            Block(parent, "Wall_South", new Vector3(0f, height / 2f, -HalfSize - 0.5f), new Vector3(span, height, 1f), MaterialLibrary.Wall);
            Block(parent, "Wall_East", new Vector3(HalfSize + 0.5f, height / 2f, 0f), new Vector3(1f, height, span), MaterialLibrary.Wall);
            Block(parent, "Wall_West", new Vector3(-HalfSize - 0.5f, height / 2f, 0f), new Vector3(1f, height, span), MaterialLibrary.Wall);

            // Wall light strips double as orientation cues: cyan north/south, violet east/west.
            Decor(parent, "Strip_North", new Vector3(0f, 5f, HalfSize - 0.05f), new Vector3(40f, 0.25f, 0.1f), MaterialLibrary.GlowCyan);
            Decor(parent, "Strip_South", new Vector3(0f, 5f, -HalfSize + 0.05f), new Vector3(40f, 0.25f, 0.1f), MaterialLibrary.GlowCyan);
            Decor(parent, "Strip_East", new Vector3(HalfSize - 0.05f, 5f, 0f), new Vector3(0.1f, 0.25f, 40f), MaterialLibrary.GlowViolet);
            Decor(parent, "Strip_West", new Vector3(-HalfSize + 0.05f, 5f, 0f), new Vector3(0.1f, 0.25f, 40f), MaterialLibrary.GlowViolet);
        }

        private static void BuildReactor(Transform parent)
        {
            Cylinder(parent, "Reactor_Base", new Vector3(0f, 0.15f, 0f), 9f, 0.3f, MaterialLibrary.Trim);
            Cylinder(parent, "Reactor_Core", new Vector3(0f, 7f, 0f), 2.6f, 14f, MaterialLibrary.ReactorCore);
            Cylinder(parent, "Reactor_Cap", new Vector3(0f, 14.4f, 0f), 6f, 0.8f, MaterialLibrary.Trim);
            // Partial circular cover: four segments leave the diagonals open.
            for (var i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 90f, 0f);
                var segment = Block(parent, $"Reactor_Shield_{i}", rotation * new Vector3(0f, 0.7f, 5.5f),
                    new Vector3(4f, 1.4f, 0.8f), MaterialLibrary.Cover);
                segment.transform.rotation = rotation;
            }
        }

        private static void BuildCover(Transform parent)
        {
            // Asymmetric mirror: both halves offer the same value with different shapes.
            Block(parent, "Cover_NW", new Vector3(-13f, 1f, 13f), new Vector3(5f, 2f, 2f), MaterialLibrary.Cover);
            Block(parent, "Cover_NE", new Vector3(13f, 1f, 14f), new Vector3(2f, 2f, 5f), MaterialLibrary.Cover);
            Block(parent, "Cover_SE", new Vector3(13f, 1f, -13f), new Vector3(5f, 2f, 2f), MaterialLibrary.Cover);
            Block(parent, "Cover_SW", new Vector3(-13f, 1f, -14f), new Vector3(2f, 2f, 5f), MaterialLibrary.Cover);
            Block(parent, "Cover_N", new Vector3(0f, 0.65f, 19f), new Vector3(7f, 1.3f, 1.4f), MaterialLibrary.Cover);
            Block(parent, "Cover_S", new Vector3(0f, 0.65f, -19f), new Vector3(7f, 1.3f, 1.4f), MaterialLibrary.Cover);
            Block(parent, "Pillar_W", new Vector3(-20f, 3f, 0f), new Vector3(3f, 6f, 3f), MaterialLibrary.Trim);
            Block(parent, "Pillar_E", new Vector3(17f, 3f, 0f), new Vector3(3f, 6f, 3f), MaterialLibrary.Trim);
            Decor(parent, "Pillar_W_Glow", new Vector3(-20f, 6.1f, 0f), new Vector3(3.1f, 0.2f, 3.1f), MaterialLibrary.GlowViolet);
            Decor(parent, "Pillar_E_Glow", new Vector3(17f, 6.1f, 0f), new Vector3(3.1f, 0.2f, 3.1f), MaterialLibrary.GlowAmber);
        }

        private static void BuildPlatforms(Transform parent)
        {
            // Raised east platform with stairs on both ends; each step stays below the controller step offset.
            Block(parent, "Platform_E", new Vector3(26f, 0.6f, 0f), new Vector3(6f, 1.2f, 10f), MaterialLibrary.Cover);
            for (var i = 0; i < 3; i++)
            {
                var height = 0.9f - i * 0.3f;
                var offset = 5.4f + i * 0.8f;
                Block(parent, $"Stair_N_{i}", new Vector3(26f, height / 2f, offset), new Vector3(6f, height, 0.8f), MaterialLibrary.Trim);
                Block(parent, $"Stair_S_{i}", new Vector3(26f, height / 2f, -offset), new Vector3(6f, height, 0.8f), MaterialLibrary.Trim);
            }

            Block(parent, "Crate_W_A", new Vector3(-26f, 0.5f, 7f), new Vector3(2f, 1f, 2f), MaterialLibrary.Cover);
            Block(parent, "Crate_W_B", new Vector3(-26f, 1f, -7f), new Vector3(2.5f, 2f, 2.5f), MaterialLibrary.Cover);
        }

        private static Transform[] BuildSpawnGates(Transform parent)
        {
            var corners = new[]
            {
                new Vector3(-27f, 0f, 27f), new Vector3(27f, 0f, 27f),
                new Vector3(27f, 0f, -27f), new Vector3(-27f, 0f, -27f),
            };
            var names = new[] { "NW", "NE", "SE", "SW" };
            var gates = new Transform[corners.Length];
            var root = new GameObject("SpawnGates").transform;

            for (var i = 0; i < corners.Length; i++)
            {
                var corner = corners[i];
                var inward = new Vector3(-Mathf.Sign(corner.x), 0f, -Mathf.Sign(corner.z)).normalized;
                var gate = new GameObject($"SpawnGate_{names[i]}").transform;
                gate.SetParent(root, false);
                gate.SetPositionAndRotation(corner, Quaternion.LookRotation(inward));
                gates[i] = gate;

                // Two screens block direct sight into the spawn pocket while leaving two exits.
                Block(parent, $"Screen_{names[i]}_X", corner + new Vector3(Mathf.Sign(inward.x) * 7f, 1.75f, 0f),
                    new Vector3(1f, 3.5f, 5f), MaterialLibrary.Wall);
                Block(parent, $"Screen_{names[i]}_Z", corner + new Vector3(0f, 1.75f, Mathf.Sign(inward.z) * 7f),
                    new Vector3(5f, 3.5f, 1f), MaterialLibrary.Wall);
                Decor(parent, $"GateGlow_{names[i]}", corner + new Vector3(0f, 0.03f, 0f), new Vector3(5f, 0.05f, 5f), MaterialLibrary.GlowRed);
            }

            return gates;
        }

        private static void BuildLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.37f, 0.46f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = MaterialLibrary.Navy;
            RenderSettings.fogDensity = 0.011f;

            var sun = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(0.72f, 0.82f, 1f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(58f, -35f, 0f);

            PointLight("Reactor Light", new Vector3(0f, 6f, -3.5f), MaterialLibrary.Cyan, 25f, 18f);
            PointLight("Reactor Light Back", new Vector3(0f, 6f, 3.5f), MaterialLibrary.Cyan, 25f, 18f);
            PointLight("West Light", new Vector3(-23f, 7f, 0f), MaterialLibrary.Violet, 35f, 20f);
            PointLight("East Light", new Vector3(23f, 7f, 0f), MaterialLibrary.Amber, 28f, 18f);
        }

        private static void PointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.transform.position = position;
        }

        private static void BakeNavMesh(GameObject root)
        {
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = GameLayers.EnvironmentMask;
            surface.BuildNavMesh();

            if (surface.navMeshData == null)
                throw new System.InvalidOperationException("NavMesh bake produced no data.");

            AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        }

        private static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(BoxCollider))
            {
                layer = GameLayers.Environment,
                isStatic = true,
            };
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.GetComponent<MeshFilter>().sharedMesh = MeshForge.Box(size);
            go.GetComponent<BoxCollider>().size = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        private static void Decor(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = Block(parent, name, position, size, material);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void Cylinder(Transform parent, string name, Vector3 position, float diameter, float height, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.layer = GameLayers.Environment;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(diameter, height / 2f, diameter);
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            // The primitive's capsule collider does not match a flat cylinder: use the mesh instead.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.AddComponent<MeshCollider>().convex = true;
        }
    }
}
