using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the project's own tiling surface textures: industrial panels with seams, bolts and wear.</summary>
    public static class TextureForge
    {
        private const string Folder = "Assets/_Project/Art/Environment/Generated";
        private const int Size = 512;

        public static Sprite White()
        {
            var path = $"{Folder}/T_White.png";
            if (!File.Exists(path))
                Write(path, 8, (x, y) => Color.white);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Applies panel albedo and normal maps to an HDRP Lit material.</summary>
        public static Material Panelled(Material material, string name, int columns, int rows, float wear)
        {
            var albedoPath = $"{Folder}/T_{name}_Albedo.png";
            var normalPath = $"{Folder}/T_{name}_Normal.png";
            if (!File.Exists(albedoPath) || !File.Exists(normalPath))
            {
                var height = Heights(columns, rows, name.Length * 17 + columns, wear, out var shade);
                Write(albedoPath, Size, (x, y) =>
                {
                    var value = shade[y * Size + x];
                    return new Color(value, value, value, 1f);
                });
                Write(normalPath, Size, (x, y) =>
                {
                    float At(int px, int py) => height[(py + Size) % Size * Size + (px + Size) % Size];
                    var normal = new Vector3((At(x - 1, y) - At(x + 1, y)) * 2.5f, (At(x, y - 1) - At(x, y + 1)) * 2.5f, 1f).normalized;
                    return new Color(normal.x * 0.5f + 0.5f, normal.y * 0.5f + 0.5f, normal.z * 0.5f + 0.5f, 1f);
                });
                var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }

            material.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath));
            material.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.SetFloat("_NormalScale", 0.9f);
            HDMaterial.ValidateMaterial(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static float[] Heights(int columns, int rows, int seed, float wear, out float[] shade)
        {
            var random = new System.Random(seed);
            var tones = new float[columns * rows];
            for (var i = 0; i < tones.Length; i++)
                tones[i] = 0.82f + 0.18f * (float)random.NextDouble();

            var height = new float[Size * Size];
            shade = new float[Size * Size];
            var cellWidth = (float)Size / columns;
            var cellHeight = (float)Size / rows;
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var column = Mathf.Min(columns - 1, (int)(x / cellWidth));
                    var row = Mathf.Min(rows - 1, (int)(y / cellHeight));
                    var localX = x - column * cellWidth;
                    var localY = y - row * cellHeight;
                    var edge = Mathf.Min(Mathf.Min(localX, cellWidth - localX), Mathf.Min(localY, cellHeight - localY));
                    var seam = Mathf.Clamp01((edge - 1.5f) / 4f);
                    var boltX = Mathf.Min(localX, cellWidth - localX) - 18f;
                    var boltY = Mathf.Min(localY, cellHeight - localY) - 18f;
                    var bolt = Mathf.Clamp01((6f - Mathf.Sqrt(boltX * boltX + boltY * boltY)) / 2f);
                    // Two octaves of noise give roughness-like variation and brighter worn edges.
                    var grain = Mathf.PerlinNoise(x * 0.035f + seed, y * 0.035f) * 0.65f + Mathf.PerlinNoise(x * 0.21f, y * 0.21f + seed) * 0.35f;
                    var worn = edge < 10f && grain > 0.55f ? wear : 0f;
                    var index = y * Size + x;
                    height[index] = seam * 1f + bolt * 0.6f + grain * 0.08f;
                    shade[index] = Mathf.Clamp01(tones[row * columns + column] * (0.45f + 0.55f * seam) *
                                                 (0.84f + 0.32f * grain) + bolt * 0.12f + worn);
                }
            }

            return height;
        }

        private static void Write(string path, int size, Func<int, int, Color> pixel)
        {
            AssetUtil.EnsureFolder(Folder);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                    pixels[y * size + x] = pixel(x, y);
            }

            texture.SetPixels(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
    }
}
