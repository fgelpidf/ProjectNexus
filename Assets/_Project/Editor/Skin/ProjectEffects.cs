using System.IO;
using ProjectNexus.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>The project's own cables, floor wear, wet patches, smoke and sparks.</summary>
    internal static class ProjectEffects
    {
        private const string Folder = "Assets/_Project/Art/Demo";

        public static Material Rubber() => Lit("MAT_DemoRubber", new Color(0.015f, 0.016f, 0.018f), 0f, 0.38f);
        public static Material Sheath() => Lit("MAT_DemoCableOrange", new Color(0.32f, 0.11f, 0.015f), 0f, 0.42f);

        public static Material Wet() => Decal("MAT_DemoWet", Noise("T_DemoPuddle", 11, 3.2f, 0.52f, 0.62f),
            new Color(0.015f, 0.018f, 0.022f, 0.72f), 0.96f);

        public static Material Grime() => Decal("MAT_DemoGrime", Noise("T_DemoGrime", 29, 5.5f, 0.45f, 0.8f),
            new Color(0.07f, 0.045f, 0.025f, 0.8f), 0.12f);

        public static Material SmokeMaterial() => Particle("MAT_DemoSmoke", SoftDisc(), new Color(0.34f, 0.4f, 0.48f, 0.16f), true);
        public static Material SparkMaterial() => Particle("MAT_DemoSparks", SoftDisc(), new Color(9f, 3.6f, 0.7f, 1f), false);
        public static Texture2D Disc() => SoftDisc();

        public static void Surfaces()
        {
            var root = new GameObject("Surfaces").transform;

            var rubber = Rubber();
            var sheath = Sheath();
            Cable(root, "Cable_A", new Vector3(-1.35f, 2.75f, 3f), new Vector3(-1.2f, 2.6f, 10f), 0.55f, 0.035f, rubber);
            Cable(root, "Cable_B", new Vector3(-1.38f, 2.68f, 3.2f), new Vector3(-1.3f, 2.7f, 9.4f), 0.75f, 0.022f, sheath);
            Cable(root, "Cable_C", new Vector3(1.3f, 2.7f, 11f), new Vector3(0.9f, 1.55f, 12.6f), 0.35f, 0.028f, rubber);
            Cable(root, "Cable_D", new Vector3(-4.4f, 3.7f, 23f), new Vector3(0.2f, 3.85f, 25.5f), 0.9f, 0.05f, rubber);
            Cable(root, "Cable_E", new Vector3(4.4f, 3.6f, 22f), new Vector3(1.6f, 3.85f, 27f), 0.7f, 0.04f, rubber);

            var wet = Wet();
            var dirt = Grime();

            Project(root, wet, new Vector3(-0.35f, 0.15f, 5.2f), 17f, new Vector2(1.9f, 2.6f));
            Project(root, wet, new Vector3(0.45f, 0.15f, 11.8f), 112f, new Vector2(1.7f, 2.4f));
            Project(root, wet, new Vector3(-0.2f, 0.15f, 17f), 251f, new Vector2(2.2f, 2f));
            Project(root, wet, new Vector3(0.6f, 0.15f, 24.2f), 40f, new Vector2(3.4f, 3f));
            Project(root, dirt, new Vector3(0.3f, 0.15f, 2.6f), 63f, new Vector2(2.4f, 3f));
            Project(root, dirt, new Vector3(-0.4f, 0.15f, 14.6f), 205f, new Vector2(2.6f, 3.4f));
            Project(root, dirt, new Vector3(-2.4f, 0.15f, 25.6f), 12f, new Vector2(3.5f, 3.5f));
        }

        public static void Smoke()
        {
            var material = SmokeMaterial();
            var root = new GameObject("Smoke").transform;
            Plume(root, "Smoke_Vent", new Vector3(1.25f, 0.15f, 8.6f), material, 5f, 0.55f);
            Plume(root, "Smoke_Pipe", new Vector3(-1.25f, 0.2f, 16.2f), material, 6f, 0.65f);
            Plume(root, "Smoke_Room", new Vector3(3.6f, 0.2f, 27.4f), material, 7f, 1.1f);
        }

        public static void Sparks()
        {
            var material = SparkMaterial();
            var root = new GameObject("Sparks").transform;
            Burst(root, "Sparks_Cable", new Vector3(0.9f, 1.55f, 12.6f), material);
            Burst(root, "Sparks_Room", new Vector3(-3.9f, 2.5f, 28.6f), material);
        }

        public static void Plume(Transform parent, string name, Vector3 position, Material material, float rate, float size)
        {
            var system = System(name, position, material);
            system.transform.SetParent(parent, true);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 60;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 14f;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 2f));
            Fade(system, 0f, 0.2f);
        }

        public static void Burst(Transform parent, string name, Vector3 position, Material material)
        {
            var system = System(name, position, material);
            system.transform.SetParent(parent, true);
            var main = system.main;
            main.duration = 1.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.gravityModifier = 1f;
            main.maxParticles = 160;
            var emission = system.emission;
            emission.rateOverTime = 14f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, 40), new ParticleSystem.Burst(0.65f, 18), new ParticleSystem.Burst(1.2f, 28),
            });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.03f;
            var collision = system.collision;
            collision.enabled = false;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 2f;
            Fade(system, 0f, 0.6f);

            var light = LightingUtil.Point($"{name}_Light", position, DemoBuilder.Orange, 2600f, 3.5f);
            light.transform.SetParent(system.transform, true);
            var flicker = light.gameObject.AddComponent<AmbientMotion>();
            AssetUtil.Set(flicker, "_light", light);
            AssetUtil.Set(flicker, "_pulse", 0.85f);
            AssetUtil.Set(flicker, "_pulseSpeed", 23f);
        }

        private static ParticleSystem System(string name, Vector3 position, Material material)
        {
            var system = new GameObject(name).AddComponent<ParticleSystem>();
            system.transform.position = position;
            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Color.white;
            system.useAutoRandomSeed = false;
            system.randomSeed = (uint)(name.Length * 977 + 13);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        private static void Fade(ParticleSystem system, float start, float peak)
        {
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(start, 0f), new GradientAlphaKey(1f, peak), new GradientAlphaKey(0f, 1f) });
            colour.color = gradient;
        }

        // A rubber tube hanging in a parabola between two fixing points.
        public static void Cable(Transform parent, string name, Vector3 from, Vector3 to, float sag, float radius, Material material)
        {
            const int Steps = 28;
            const int Sides = 10;
            var vertices = new Vector3[(Steps + 1) * (Sides + 1)];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[Steps * Sides * 6];

            Vector3 At(float t) => Vector3.Lerp(from, to, t) + Vector3.down * (sag * 4f * t * (1f - t));

            for (var i = 0; i <= Steps; i++)
            {
                var t = i / (float)Steps;
                var tangent = (At(t + 0.01f) - At(t - 0.01f)).normalized;
                var side = Vector3.Cross(tangent, Vector3.up).normalized;
                var up = Vector3.Cross(side, tangent);
                for (var s = 0; s <= Sides; s++)
                {
                    var angle = s / (float)Sides * Mathf.PI * 2f;
                    var normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    var index = i * (Sides + 1) + s;
                    vertices[index] = At(t) + normal * radius;
                    normals[index] = normal;
                    uvs[index] = new Vector2(s / (float)Sides, t * 20f);
                }
            }

            var k = 0;
            for (var i = 0; i < Steps; i++)
            {
                for (var s = 0; s < Sides; s++)
                {
                    var a = i * (Sides + 1) + s;
                    var b = a + Sides + 1;
                    triangles[k++] = a;
                    triangles[k++] = a + 1;
                    triangles[k++] = b;
                    triangles[k++] = a + 1;
                    triangles[k++] = b + 1;
                    triangles[k++] = b;
                }
            }

            AssetUtil.EnsureFolder(Folder);
            var path = $"{Folder}/SM_{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.name = $"SM_{name}";
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);

            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        public static void Project(Transform parent, Material material, Vector3 position, float yaw, Vector2 size)
        {
            var decal = new GameObject(material.name).AddComponent<DecalProjector>();
            decal.transform.SetParent(parent, false);
            decal.transform.SetPositionAndRotation(position, Quaternion.Euler(90f, yaw, 0f));
            decal.size = new Vector3(size.x, size.y, 0.4f);
            decal.pivot = Vector3.zero;
            decal.material = material;
        }

        private static Material Lit(string name, Color colour, float metallic, float smoothness)
        {
            var material = Load(name, "HDRP/Lit");
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Decal(string name, Texture2D shape, Color colour, float smoothness)
        {
            var material = Load(name, "HDRP/Decal");
            material.SetTexture("_BaseColorMap", shape);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_AffectAlbedo", 1f);
            material.SetFloat("_AffectNormal", 0f);
            material.SetFloat("_AffectMetal", 0f);
            material.SetFloat("_AffectAO", 0f);
            material.SetFloat("_AffectSmoothness", 1f);
            material.SetFloat("_DecalBlend", 1f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Particle(string name, Texture2D texture, Color colour, bool alphaBlended)
        {
            var material = Load(name, "ProjectNexus/AdditiveParticle");
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", colour);
            material.SetFloat("_DstBlend", (float)(alphaBlended ? BlendMode.OneMinusSrcAlpha : BlendMode.One));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Load(string name, string shader)
        {
            AssetUtil.EnsureFolder(Folder);
            var path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Texture2D SoftDisc() => Texture("T_DemoSoftDisc", 128, (u, v) =>
        {
            var d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
            var wisp = 0.65f + 0.35f * Mathf.PerlinNoise(u * 5f + 3f, v * 5f + 7f);
            var alpha = Mathf.SmoothStep(1f, 0f, d) * wisp;
            return new Color(1f, 1f, 1f, alpha);
        });

        // An irregular patch: fractal noise cut between two thresholds and faded towards the edges.
        private static Texture2D Noise(string name, int seed, float frequency, float low, float high) => Texture(name, 256, (u, v) =>
        {
            var value = 0f;
            var amplitude = 0.55f;
            var f = frequency;
            for (var octave = 0; octave < 4; octave++)
            {
                value += Mathf.PerlinNoise(u * f + seed, v * f + seed * 0.37f) * amplitude;
                amplitude *= 0.5f;
                f *= 2.1f;
            }

            var edge = Mathf.SmoothStep(1f, 0f, Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
            var alpha = Mathf.Clamp01(Mathf.InverseLerp(low, high, value)) * Mathf.Clamp01(edge * 2.5f);
            return new Color(1f, 1f, 1f, alpha);
        });

        private static Texture2D Texture(string name, int size, System.Func<float, float, Color> sample)
        {
            AssetUtil.EnsureFolder(Folder);
            var path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (var y = 0; y < size; y++)
                    for (var x = 0; x < size; x++)
                        texture.SetPixel(x, y, sample((x + 0.5f) / size, (y + 0.5f) / size));
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
