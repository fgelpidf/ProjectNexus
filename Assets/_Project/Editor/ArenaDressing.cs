using ProjectNexus.World;
using UnityEngine;
using UnityEngine.Rendering;
using M = ProjectNexus.EditorTools.MaterialLibrary;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Non-colliding set dressing for Sector A: wall ribs, overhead pipework, floor guide lines, reactor rings and
    /// drifting dust. Nothing here changes collision, sight lines at player height or the NavMesh.
    /// </summary>
    public static class ArenaDressing
    {
        public static void Build()
        {
            var root = new GameObject("Dressing").transform;
            Ribs(root);
            Overhead(root);
            FloorGuides(root);
            Reactor(root);
            Dust(root);
        }

        private static void Ribs(Transform root)
        {
            const float edge = ArenaBuilder.HalfSize - 0.3f;
            for (var offset = -24f; offset <= 24f; offset += 8f)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    Box(root, "Rib", new Vector3(offset, 4.5f, side * edge), new Vector3(0.7f, 9f, 0.55f), M.Trim);
                    Box(root, "Rib", new Vector3(side * edge, 4.5f, offset), new Vector3(0.55f, 9f, 0.7f), M.Trim);
                    Box(root, "RibLamp", new Vector3(offset, 2.6f, side * (edge - 0.3f)), new Vector3(0.16f, 0.9f, 0.05f), M.GlowAmber);
                    Box(root, "RibLamp", new Vector3(side * (edge - 0.3f), 2.6f, offset), new Vector3(0.05f, 0.9f, 0.16f), M.GlowAmber);
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                Box(root, "Ledge", new Vector3(0f, 9.1f, side * 31.4f), new Vector3(64f, 0.5f, 1.6f), M.Wall);
                Box(root, "Ledge", new Vector3(side * 31.4f, 9.1f, 0f), new Vector3(1.6f, 0.5f, 64f), M.Wall);
                Pipe(root, new Vector3(0f, 7.6f, side * 31.2f), 63f, 0.45f, new Vector3(0f, 0f, 90f));
                Pipe(root, new Vector3(side * 31.2f, 6.9f, 0f), 63f, 0.6f, new Vector3(90f, 0f, 0f));
            }
        }

        private static void Overhead(Transform root)
        {
            foreach (var offset in new[] { -20f, -10f, 10f, 20f })
            {
                Box(root, "Beam", new Vector3(0f, 16.5f, offset), new Vector3(64f, 0.6f, 0.9f), M.Trim);
                Box(root, "BeamLamp", new Vector3(offset * 0.8f, 16.15f, offset), new Vector3(3f, 0.1f, 0.35f), M.GlowCyan);
                Box(root, "BeamLamp", new Vector3(-offset * 0.8f, 16.15f, offset), new Vector3(3f, 0.1f, 0.35f), M.GlowCyan);
                Pipe(root, new Vector3(offset, 15.6f, 0f), 63f, 0.35f, new Vector3(90f, 0f, 0f));
            }

            // Conduits feed the reactor cap from the four walls.
            for (var i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 90f, 0f);
                Pipe(root, rotation * new Vector3(0f, 14.4f, 17.5f), 29f, 0.7f, new Vector3(90f, i * 90f, 0f));
            }
        }

        private static void FloorGuides(Transform root)
        {
            for (var i = 0; i < 4; i++)
            {
                var yaw = 45f + i * 90f;
                var rotation = Quaternion.Euler(0f, yaw, 0f);
                for (var distance = 9f; distance <= 27f; distance += 3f)
                {
                    var dash = Box(root, "GuideDash", rotation * new Vector3(0f, 0.012f, distance), new Vector3(0.18f, 0.01f, 1.4f), M.GlowRed);
                    dash.transform.rotation = rotation;
                }
            }

            foreach (var side in new[] { -1f, 1f })
            {
                Box(root, "LaneLine", new Vector3(side * 8.5f, 0.012f, 0f), new Vector3(0.12f, 0.01f, 40f), M.GlowCyan);
                Box(root, "LaneLine", new Vector3(side * 22.2f, 0.012f, 0f), new Vector3(0.12f, 0.01f, 30f), M.GlowViolet);
            }
        }

        private static void Reactor(Transform root)
        {
            for (var ring = 0; ring < 3; ring++)
            {
                var pivot = Shapes.Node(root, $"ReactorRing_{ring}", new Vector3(0f, 3.8f + ring * 3.4f, 0f));
                const int segments = 12;
                var radius = 2.5f - ring * 0.2f;
                for (var i = 0; i < segments; i++)
                {
                    var rotation = Quaternion.Euler(0f, i * 360f / segments, 0f);
                    var segment = Box(pivot, "Segment", Vector3.zero, new Vector3(radius * 0.42f, 0.32f, 0.35f),
                        i % 3 == 0 ? M.GlowViolet : M.Trim);
                    segment.transform.localPosition = rotation * new Vector3(0f, 0f, radius);
                    segment.transform.localRotation = rotation;
                }

                AssetUtil.Set(pivot.gameObject.AddComponent<AmbientMotion>(), "_degreesPerSecond", new Vector3(0f, ring % 2 == 0 ? 18f : -27f, 0f));
            }

            for (var i = 0; i < 6; i++)
            {
                var rotation = Quaternion.Euler(0f, i * 60f + 30f, 0f);
                Box(root, "ReactorStrut", rotation * new Vector3(0f, 7f, 1.55f), new Vector3(0.22f, 13.6f, 0.22f), M.Trim).transform.rotation = rotation;
            }

            var glow = new GameObject("Reactor Pulse", typeof(Light)).GetComponent<Light>();
            glow.transform.SetParent(root, false);
            glow.transform.position = new Vector3(0f, 12f, 0f);
            glow.type = LightType.Point;
            glow.color = M.Cyan;
            glow.range = 26f;
            glow.intensity = 40f;
            var motion = glow.gameObject.AddComponent<AmbientMotion>();
            AssetUtil.Set(motion, "_light", glow);
            AssetUtil.Set(motion, "_pulse", 0.35f);
        }

        private static void Dust(Transform root)
        {
            var go = new GameObject("Dust");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 6f, 0f);
            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.startLifetime = 14f;
            main.startSpeed = 0.15f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startColor = new Color(0.5f, 0.8f, 1f, 0.35f);
            main.maxParticles = 450;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.rateOverTime = 30f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(55f, 11f, 55f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = PrefabBuilder.Additive("MAT_Dust", new Color(0.8f, 0.9f, 1f, 0.6f));
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.GetComponent<MeshFilter>().sharedMesh = MeshForge.Box(size);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static void Pipe(Transform root, Vector3 position, float length, float diameter, Vector3 euler)
        {
            var pipe = Shapes.Part(root, "Pipe", PrimitiveType.Cylinder, Vector3.zero, new Vector3(diameter, length / 2f, diameter), M.Cover, euler);
            pipe.transform.position = position;
        }
    }
}
