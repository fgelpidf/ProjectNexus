using NUnit.Framework;
using ProjectNexus.EditorTools;
using ProjectNexus.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectNexus.Tests.EditMode
{
    public sealed class UiThemeTests
    {
        private static UiTheme Theme => AssetDatabase.LoadAssetAtPath<UiTheme>(UiThemeBuilder.ThemePath);

        [Test]
        public void Theme_UsesTheApprovedPalette()
        {
            var colors = Theme.colors;
            AssertHex("050B16", colors.background);
            AssertHex("13DFFF", colors.cyan);
            AssertHex("168BFF", colors.electric);
            AssertHex("D946EF", colors.magenta);
            AssertHex("EAF7FF", colors.text);
            AssertHex("8BA7BC", colors.textDim);
            AssertHex("36E6A0", colors.success);
            AssertHex("FFB547", colors.warning);
            AssertHex("FF365D", colors.danger);
        }

        private static void AssertHex(string expected, Color actual) =>
            Assert.AreEqual(expected, ColorUtility.ToHtmlStringRGB(actual));

        [Test]
        public void Theme_HasEveryFont_WithLiberationAsFallback()
        {
            var fonts = Theme.fonts;
            AssertFont(fonts.display, "Orbitron-Variable SDF");
            AssertFont(fonts.strong, "Rajdhani-Bold SDF");
            AssertFont(fonts.body, "Rajdhani-SemiBold SDF");
            AssertFont(fonts.mono, "ShareTechMono-Regular SDF");
        }

        private static void AssertFont(TMP_FontAsset font, string name)
        {
            Assert.IsNotNull(font, name);
            Assert.AreEqual(name, font.name);
            Assert.IsNotNull(font.atlasTexture, name);
            Assert.IsNotNull(font.material, name);
            CollectionAssert.Contains(font.fallbackFontAssetTable, TMP_Settings.defaultFontAsset, name);
            foreach (var character in "WAVE 1 / 10 x1.4 %")
                Assert.IsTrue(font.HasCharacter(character, true), $"{name} cannot draw '{character}'");
        }

        [Test]
        public void Theme_HasEverySprite_AndSurfacesAreNineSliced()
        {
            object sprites = Theme.sprites;
            foreach (var field in typeof(UiSprites).GetFields())
                Assert.IsNotNull(field.GetValue(sprites) as Sprite, field.Name);
            Assert.AreNotEqual(Vector4.zero, Theme.sprites.panelFill.border);
            Assert.AreNotEqual(Vector4.zero, Theme.sprites.panelLine.border);
            Assert.AreNotEqual(Vector4.zero, Theme.sprites.chipFill.border);
        }

        [Test]
        public void Theme_MapsEveryTextStyle_ToAFontAndASize()
        {
            foreach (UiTextStyle style in System.Enum.GetValues(typeof(UiTextStyle)))
            {
                Assert.IsNotNull(Theme.Font(style), style.ToString());
                Assert.Greater(Theme.Size(style), 0f, style.ToString());
            }
        }

        [Test]
        public void Factory_BuildsAFocusableButton_WithoutDecorativeRaycasts()
        {
            var canvas = UiFactory.Canvas("TestCanvas");
            try
            {
                var button = UiFactory.Button(canvas.transform, "Play", "PLAY", UiFactory.Center, Vector2.zero, new Vector2(300f, 60f));

                Assert.IsNotNull(button.GetComponent<UiSelectableFx>());
                Assert.AreEqual("PLAY", button.GetComponentInChildren<TMP_Text>().text);
                var raycasters = 0;
                foreach (var graphic in button.GetComponentsInChildren<Graphic>())
                    raycasters += graphic.raycastTarget ? 1 : 0;
                Assert.AreEqual(1, raycasters, "only the button body should receive the pointer");
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [Test]
        public void Factory_PanelsAreSliced_AndDoNotBlockThePointer()
        {
            var canvas = UiFactory.Canvas("TestCanvas", 0, false);
            try
            {
                var panel = UiFactory.HoloPanel(canvas.transform, "Panel", UiFactory.Center, Vector2.zero, new Vector2(400f, 200f));

                Assert.IsNull(canvas.GetComponent<GraphicRaycaster>());
                foreach (var image in panel.GetComponentsInChildren<Image>())
                {
                    Assert.AreEqual(Image.Type.Sliced, image.type, image.name);
                    Assert.IsFalse(image.raycastTarget, image.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(canvas.gameObject);
            }
        }
    }
}
