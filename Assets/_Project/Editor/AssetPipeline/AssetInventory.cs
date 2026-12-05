using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Writes what the external packages actually contain: shaders, textures, sizes, rigs and clips.</summary>
    public static class AssetInventory
    {
        private const string Output = "Artifacts/AssetInventory.txt";

        [MenuItem("Project Nexus/Assets/Inventory")]
        public static void Write()
        {
            var folders = AssetRules.ExternalRoots.Select(r => r.TrimEnd('/')).Where(AssetDatabase.IsValidFolder).ToArray();
            var report = new StringBuilder();
            if (folders.Length > 0)
            {
                foreach (var path in Paths("t:Material", folders).Where(p => p.EndsWith(".mat")))
                    Material(report, path);
                foreach (var path in Paths("t:GameObject", folders))
                    Model(report, path);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            File.WriteAllText(Output, report.ToString());
            Debug.Log($"[PROJECT NEXUS] Asset inventory written to {Output}.");
        }

        private static string[] Paths(string filter, string[] folders) =>
            AssetDatabase.FindAssets(filter, folders).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p).ToArray();

        private static void Material(StringBuilder report, string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            var textures = material.GetTexturePropertyNames()
                .Where(name => material.GetTexture(name) != null)
                .Select(name => $"{name}={material.GetTexture(name).name}");
            report.AppendLine($"MAT {path} | {material.shader.name} | {string.Join(", ", textures)}");
        }

        private static void Model(StringBuilder report, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
                return;

            var instance = Object.Instantiate(asset);
            var renderers = instance.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
            var bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds();
            foreach (var renderer in renderers)
                bounds.Encapsulate(renderer.bounds);

            var triangles = instance.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => Triangles(f.sharedMesh))
                + instance.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.sharedMesh != null).Sum(s => Triangles(s.sharedMesh));
            var missing = instance.GetComponentsInChildren<Transform>(true)
                .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            var materials = renderers.SelectMany(r => r.sharedMaterials).Select(m => m == null ? "NULL" : m.name).Distinct();
            report.AppendLine($"OBJ {path} | size {bounds.size.ToString("F2")} center {bounds.center.ToString("F2")} | tris {triangles} | missing scripts {missing} | {string.Join(", ", materials)}");

            if (AssetImporter.GetAtPath(path) is ModelImporter model)
            {
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__"))
                    .Select(c => $"{c.name} ({c.length:0.00}s)");
                report.AppendLine($"    rig {model.animationType} | scale {model.globalScale} | clips: {string.Join(", ", clips)}");
                foreach (var split in model.clipAnimations)
                    report.AppendLine($"    split {split.name} frames {split.firstFrame:0}-{split.lastFrame:0}");
            }

            Object.DestroyImmediate(instance);
        }

        private static long Triangles(Mesh mesh) =>
            Enumerable.Range(0, mesh.subMeshCount).Sum(i => (long)mesh.GetIndexCount(i)) / 3;
    }
}
