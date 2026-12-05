using System;
using TMPro;
using UnityEngine;

namespace ProjectNexus.UI
{
    /// <summary>Typographic roles shared by every screen.</summary>
    public enum UiTextStyle
    {
        Hero, Title, Heading, Body, Small, Caption, Button, NumberXL, NumberL, Data,
    }

    [Serializable]
    public struct UiColors
    {
        public Color background;
        public Color cyan;
        public Color electric;
        public Color magenta;
        public Color text;
        public Color textDim;
        public Color success;
        public Color warning;
        public Color danger;
    }

    [Serializable]
    public struct UiFonts
    {
        [Tooltip("Special headings (Orbitron).")] public TMP_FontAsset display;
        [Tooltip("Titles, numbers and buttons (Rajdhani Bold).")] public TMP_FontAsset strong;
        [Tooltip("Running text (Rajdhani SemiBold).")] public TMP_FontAsset body;
        [Tooltip("Technical data (Share Tech Mono).")] public TMP_FontAsset mono;
    }

    [Serializable]
    public struct UiSizes
    {
        public float hero, title, heading, body, small, caption, button, numberXL, numberL, data;
    }

    [Serializable]
    public struct UiSpacing
    {
        public float xs, s, m, l, xl;
        [Tooltip("Distance of HUD modules from the screen edges.")] public float screenMargin;
        [Tooltip("Distance of the visor frame from the screen edges.")] public float frameInset;
    }

    [Serializable]
    public struct UiMotionSettings
    {
        [Min(0f)] public float fast, normal, slow;
        [Min(0.1f)] public float bannerSeconds, feedSeconds, counterSeconds, glitchSeconds;
        public float slideDistance;
        public AnimationCurve ease;
    }

    [Serializable]
    public struct UiSprites
    {
        public Sprite white, panelFill, panelLine, panelGlow, chipFill, chipLine, corner, edgeFade, softGlow, grid;
        public Sprite radarFace, radarSweep, ring;
        public Sprite health, shield, diamond, diamondLine, triangle, square, dot, hexagon, cross, lockIcon, chevron, warning;
        public Sprite rifle, shotgun, energy;
    }

    /// <summary>
    /// The single source of the interface look: colours, fonts, sizes, motion and generated sprites.
    /// Builders read it while generating scenes and controllers read it at run time.
    /// </summary>
    [CreateAssetMenu(menuName = "Project Nexus/UI Theme", fileName = "UI_Theme")]
    public sealed class UiTheme : ScriptableObject
    {
        public UiColors colors = new UiColors
        {
            background = Hex(0x050B16),
            cyan = Hex(0x13DFFF),
            electric = Hex(0x168BFF),
            magenta = Hex(0xD946EF),
            text = Hex(0xEAF7FF),
            textDim = Hex(0x8BA7BC),
            success = Hex(0x36E6A0),
            warning = Hex(0xFFB547),
            danger = Hex(0xFF365D),
        };

        public UiFonts fonts;

        public UiSizes sizes = new UiSizes
        {
            hero = 96f, title = 52f, heading = 28f, body = 24f, small = 20f, caption = 16f, button = 28f,
            numberXL = 72f, numberL = 40f, data = 22f,
        };

        public UiSpacing spacing = new UiSpacing { xs = 4f, s = 8f, m = 16f, l = 24f, xl = 40f, screenMargin = 48f, frameInset = 14f };

        public UiMotionSettings motion = new UiMotionSettings
        {
            fast = 0.12f, normal = 0.28f, slow = 0.6f, bannerSeconds = 2.2f, feedSeconds = 2.6f, counterSeconds = 0.9f,
            glitchSeconds = 0.45f, slideDistance = 28f, ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f),
        };

        public UiSprites sprites;

        [Header("Surfaces")]
        [Range(0f, 1f)] public float panelAlpha = 0.74f;
        [Range(0f, 1f)] public float lineAlpha = 0.55f;
        [Range(0f, 1f)] public float glowAlpha = 0.22f;
        [Range(0f, 1f)] public float shadeAlpha = 0.8f;

        [Header("HUD rules")]
        [Range(0f, 1f)] public float criticalHealth = 0.35f;

        public Color PanelFill => WithAlpha(colors.background, panelAlpha);
        public Color Line => WithAlpha(colors.cyan, lineAlpha);
        public Color Glow => WithAlpha(colors.cyan, glowAlpha);
        public Color Shade => WithAlpha(colors.background, shadeAlpha);

        /// <summary>Unlit part of bars and tracks.</summary>
        public Color Track => WithAlpha(Color.Lerp(colors.background, colors.textDim, 0.35f), 0.75f);

        public static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        public TMP_FontAsset Font(UiTextStyle style)
        {
            switch (style)
            {
                case UiTextStyle.Hero:
                case UiTextStyle.Title: return fonts.display;
                case UiTextStyle.Heading:
                case UiTextStyle.Button:
                case UiTextStyle.NumberXL:
                case UiTextStyle.NumberL: return fonts.strong;
                case UiTextStyle.Caption:
                case UiTextStyle.Data: return fonts.mono;
                default: return fonts.body;
            }
        }

        public float Size(UiTextStyle style)
        {
            switch (style)
            {
                case UiTextStyle.Hero: return sizes.hero;
                case UiTextStyle.Title: return sizes.title;
                case UiTextStyle.Heading: return sizes.heading;
                case UiTextStyle.Small: return sizes.small;
                case UiTextStyle.Caption: return sizes.caption;
                case UiTextStyle.Button: return sizes.button;
                case UiTextStyle.NumberXL: return sizes.numberXL;
                case UiTextStyle.NumberL: return sizes.numberL;
                case UiTextStyle.Data: return sizes.data;
                default: return sizes.body;
            }
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}
