using System;
using System.IO;
using System.Linq;
using ProjectNexus.UI;
using UnityEditor;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>
    /// Draws the interface sprites (9-slice surfaces, icons, radar and weapon silhouettes) as white PNG files that
    /// the theme tints. Idempotent: a file is rewritten and reimported only when its pixels or settings change.
    /// </summary>
    public static class UiSpriteForge
    {
        public const string Folder = "Assets/_Project/UI/Sprites";
        private const int Samples = 4;

        public static UiSprites Build()
        {
            AssetUtil.EnsureFolder(Folder);
            var panel = new[] { 14f, 5f, 14f, 5f };
            var chip = new[] { 8f, 3f, 8f, 3f };
            return new UiSprites
            {
                white = Sprite("S_White", 8, 8, (x, y) => 1f),
                panelFill = Sprite("S_PanelFill", 64, 64, (x, y) => Inside(CutBox(x, y, 64, 0f, panel)), 22),
                panelLine = Sprite("S_PanelLine", 64, 64, (x, y) => Frame(x, y, 64, panel, 1.4f, 3f), 22),
                panelGlow = Sprite("S_PanelGlow", 96, 96, (x, y) => Halo(CutBox(x, y, 96, 16f, panel)), 40),
                chipFill = Sprite("S_ChipFill", 32, 32, (x, y) => Inside(CutBox(x, y, 32, 0f, chip)), 12),
                chipLine = Sprite("S_ChipLine", 32, 32, (x, y) => Frame(x, y, 32, chip, 1.3f, 2.4f), 12),
                corner = Sprite("S_Corner", 160, 160, Corner),
                edgeFade = Sprite("S_EdgeFade", 8, 64, (x, y) => Mathf.Pow(1f - y / 64f, 2f)),
                softGlow = Sprite("S_SoftGlow", 128, 128, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Radius(x, y, 128) / 64f), 2f)),
                grid = Sprite("S_Grid", 64, 64, (x, y) => x < 1f || y < 1f ? 1f : 0f, 0, true),
                radarFace = Sprite("S_RadarFace", 256, 256, RadarFace),
                radarSweep = Sprite("S_RadarSweep", 256, 256, RadarSweep),
                ring = Sprite("S_Ring", 128, 128, (x, y) => Band(Radius(x, y, 128) - 61f, 1.6f)),
                health = Icon("I_Health", P(24, 6, 40, 6, 40, 24, 58, 24, 58, 40, 40, 40, 40, 58, 24, 58, 24, 40, 6, 40, 6, 24, 24, 24)),
                shield = Outlined("I_Shield", 64, 64, 3.5f, 0.35f, P(8, 54, 32, 60, 56, 54, 54, 28, 44, 14, 32, 5, 20, 14, 10, 28)),
                diamond = Icon("I_Diamond", P(32, 4, 56, 32, 32, 60, 8, 32)),
                diamondLine = Outlined("I_DiamondLine", 64, 64, 6f, 0f, P(32, 2, 60, 32, 32, 62, 4, 32)),
                triangle = Icon("I_Triangle", P(32, 60, 56, 8, 32, 20, 8, 8)),
                square = Icon("I_Square", P(13, 13, 51, 13, 51, 51, 13, 51)),
                dot = Sprite("I_Dot", 64, 64, (x, y) => Inside(Radius(x, y, 64) - 22f)),
                hexagon = Outlined("I_Hexagon", 64, 64, 6f, 0.3f, P(32, 2, 59, 17, 59, 47, 32, 62, 5, 47, 5, 17)),
                cross = Icon("I_Cross", P(24, 8, 40, 8, 40, 24, 56, 24, 56, 40, 40, 40, 40, 56, 24, 56, 24, 40, 8, 40, 8, 24, 24, 24)),
                lockIcon = Icon("I_Lock", P(14, 6, 50, 6, 50, 36, 14, 36), P(20, 36, 26, 36, 26, 50, 20, 50),
                    P(38, 36, 44, 36, 44, 50, 38, 50), P(20, 50, 26, 50, 38, 50, 44, 50, 40, 58, 24, 58)),
                chevron = Icon("I_Chevron", P(8, 44, 18, 54, 32, 38, 46, 54, 56, 44, 32, 18)),
                warning = Outlined("I_Warning", 64, 64, 5f, 0f, P(32, 60, 62, 6, 2, 6),
                    P(29, 42, 35, 42, 34, 24, 30, 24), P(29, 18, 35, 18, 35, 12, 29, 12)),
                rifle = Outlined("W_Rifle", 256, 96, 2f, 0.16f,
                    P(4, 40, 4, 64, 22, 66, 48, 58, 48, 46, 22, 36),
                    P(48, 42, 48, 66, 160, 66, 172, 60, 172, 44, 150, 42),
                    P(172, 48, 232, 48, 232, 56, 172, 56), P(232, 45, 252, 45, 252, 59, 232, 59),
                    P(72, 66, 78, 76, 124, 76, 130, 66), P(86, 76, 86, 82, 114, 82, 114, 76),
                    P(76, 42, 94, 42, 84, 14, 68, 16), P(112, 42, 138, 42, 148, 8, 126, 6)),
                shotgun = Outlined("W_Shotgun", 256, 96, 2f, 0.16f,
                    P(4, 22, 8, 54, 52, 62, 66, 56, 66, 42, 34, 32),
                    P(66, 40, 66, 66, 124, 66, 124, 40),
                    P(124, 54, 248, 54, 248, 65, 124, 65), P(124, 41, 224, 41, 224, 51, 124, 51),
                    P(150, 30, 150, 44, 204, 44, 204, 30), P(76, 40, 98, 40, 86, 14, 68, 18),
                    P(240, 65, 240, 72, 246, 72, 246, 65)),
                energy = Outlined("W_Energy", 256, 96, 2f, 0.16f,
                    P(4, 34, 4, 68, 40, 68, 56, 60, 56, 42, 28, 30),
                    P(56, 38, 56, 70, 140, 74, 156, 62, 156, 40, 120, 36),
                    P(156, 60, 246, 66, 246, 58, 156, 52), P(156, 42, 246, 36, 246, 44, 156, 50),
                    P(176, 51, 188, 45, 200, 51, 188, 57), P(206, 51, 218, 45, 230, 51, 218, 57),
                    P(76, 72, 86, 84, 132, 84, 138, 74), P(82, 38, 102, 38, 90, 12, 74, 16),
                    P(116, 36, 142, 40, 138, 18, 118, 16)),
            };
        }

        private static Vector2[] P(params float[] values) =>
            Enumerable.Range(0, values.Length / 2).Select(i => new Vector2(values[i * 2], values[i * 2 + 1])).ToArray();

        private static float Radius(float x, float y, int size) => new Vector2(x - size * 0.5f, y - size * 0.5f).magnitude;

        private static float Inside(float distance) => Mathf.Clamp01(0.5f - distance);

        private static float Band(float distance, float width) => Mathf.Clamp01(width * 0.5f + 0.5f - Mathf.Abs(distance));

        /// <summary>Signed distance to a square with cut corners (top left, top right, bottom right, bottom left).</summary>
        private static float CutBox(float x, float y, int size, float inset, float[] cuts)
        {
            var width = size - inset * 2f;
            var px = x - inset;
            var py = y - inset;
            var box = Mathf.Max(Mathf.Max(-px, px - width), Mathf.Max(-py, py - width));
            const float k = 0.70710678f;
            var tl = (cuts[0] - (px + (width - py))) * k;
            var tr = (cuts[1] - (width - px + (width - py))) * k;
            var br = (cuts[2] - (width - px + py)) * k;
            var bl = (cuts[3] - (px + py)) * k;
            return Mathf.Max(box, Mathf.Max(Mathf.Max(tl, tr), Mathf.Max(br, bl)));
        }

        /// <summary>A thin outline that thickens along the two large cut corners.</summary>
        private static float Frame(float x, float y, int size, float[] cuts, float width, float accent)
        {
            var distance = CutBox(x, y, size, 0f, cuts);
            var onCut = x + (size - y) < cuts[0] + accent * 1.6f || size - x + y < cuts[2] + accent * 1.6f;
            var thickness = onCut ? accent : width;
            return Inside(distance) * Mathf.Clamp01(distance + thickness + 0.5f);
        }

        private static float Halo(float distance) =>
            distance > 0f ? Mathf.Exp(-distance / 4.5f) * Mathf.Clamp01((15f - distance) / 4f) : Mathf.Exp(distance / 3f);

        private static float Corner(float x, float y)
        {
            // A top-left visor bracket; the builders mirror it for the other three corners.
            var points = P(4, 12, 4, 118, 40, 154, 150, 154);
            var distance = float.MaxValue;
            for (var i = 0; i < points.Length - 1; i++)
                distance = Mathf.Min(distance, Segment(new Vector2(x, y), points[i], points[i + 1]));
            var fade = Mathf.Clamp01((150f - x) / 60f) * Mathf.Clamp01((y - 12f) / 50f);
            var line = Mathf.Clamp01(1.6f - distance);
            var glow = 0.35f * Mathf.Exp(-distance / 3.5f);
            return (line + glow) * (0.25f + 0.75f * fade);
        }

        private static float Segment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return (point - a - ab * t).magnitude;
        }

        private static float RadarFace(float x, float y)
        {
            var radius = Radius(x, y, 256);
            if (radius > 128f)
                return 0f;

            var alpha = Band(radius - 125f, 2.2f);
            alpha = Mathf.Max(alpha, 0.45f * Band(radius - 83f, 1.2f));
            alpha = Mathf.Max(alpha, 0.35f * Band(radius - 42f, 1.2f));
            var axis = Mathf.Min(Mathf.Abs(x - 128f), Mathf.Abs(y - 128f));
            if (radius < 124f)
                alpha = Mathf.Max(alpha, 0.22f * Band(axis, 1.2f));
            var angle = Mathf.Atan2(y - 128f, x - 128f) * Mathf.Rad2Deg;
            if (radius > 117f && radius < 125f && Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Round(angle / 15f) * 15f)) * radius * Mathf.Deg2Rad < 0.9f)
                alpha = Mathf.Max(alpha, 0.55f);
            return alpha;
        }

        private static float RadarSweep(float x, float y)
        {
            var radius = Radius(x, y, 256);
            if (radius > 124f)
                return 0f;

            // The leading edge points up; the tail fades counter-clockwise because the sweep turns clockwise.
            var behind = Mathf.Repeat(Mathf.Atan2(y - 128f, x - 128f) * Mathf.Rad2Deg - 90f, 360f);
            return behind < 80f ? Mathf.Pow(1f - behind / 80f, 2f) : 0f;
        }

        private static Sprite Icon(string name, params Vector2[][] shapes) =>
            Sprite(name, 64, 64, (x, y) => Contains(shapes, x, y) ? 1f : 0f, 0, false, true);

        /// <summary>Line art: a bright outline around the union of the shapes over a faint fill.</summary>
        private static Sprite Outlined(string name, int width, int height, float line, float fill, params Vector2[][] shapes) =>
            Sprite(name, width, height, (x, y) =>
            {
                var point = new Vector2(x, y);
                var distance = float.MaxValue;
                foreach (var shape in shapes)
                {
                    for (var i = 0; i < shape.Length; i++)
                        distance = Mathf.Min(distance, Segment(point, shape[i], shape[(i + 1) % shape.Length]));
                }

                var edge = Mathf.Clamp01(line * 0.5f + 0.5f - distance);
                return Mathf.Max(edge, Contains(shapes, x, y) ? fill : 0f);
            });

        private static bool Contains(Vector2[][] shapes, float x, float y)
        {
            foreach (var shape in shapes)
            {
                var inside = false;
                for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
                {
                    if (shape[i].y > y != shape[j].y > y &&
                        x < (shape[j].x - shape[i].x) * (y - shape[i].y) / (shape[j].y - shape[i].y) + shape[i].x)
                        inside = !inside;
                }

                if (inside)
                    return true;
            }

            return false;
        }

        private static Sprite Sprite(string name, int width, int height, Func<float, float, float> alpha,
            int border = 0, bool repeat = false, bool supersample = false)
        {
            var path = $"{Folder}/{name}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color32[width * height];
            var samples = supersample ? Samples : 1;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var sum = 0f;
                    for (var sy = 0; sy < samples; sy++)
                    {
                        for (var sx = 0; sx < samples; sx++)
                            sum += Mathf.Clamp01(alpha(x + (sx + 0.5f) / samples, y + (sy + 0.5f) / samples));
                    }

                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(sum / (samples * samples) * 255f));
                }
            }

            texture.SetPixels32(pixels);
            var bytes = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes))
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            Configure(path, border, repeat);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Configure(string path, int border, bool repeat)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            var wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var edges = Vector4.one * border;
            if (importer.textureType == TextureImporterType.Sprite && settings.spriteMeshType == SpriteMeshType.FullRect &&
                importer.spriteImportMode == SpriteImportMode.Single && importer.spriteBorder == edges && importer.wrapMode == wrap &&
                !importer.mipmapEnabled && importer.textureCompression == TextureImporterCompression.Uncompressed &&
                importer.alphaIsTransparency)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.spriteBorder = edges;
            importer.wrapMode = wrap;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }
}
