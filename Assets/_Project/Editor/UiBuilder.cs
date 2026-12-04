using System.Linq;
using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using M = ProjectNexus.EditorTools.MaterialLibrary;
using F = ProjectNexus.EditorTools.UiFactory;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the options panel, the in-game HUD and the run screens.</summary>
    public static class UiBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Color Shade = new Color(0.027f, 0.075f, 0.13f, 0.985f);

        private static Sprite White => TextureForge.White();

        public static OptionsPanel Options(Transform parent)
        {
            var root = F.Panel(parent, "OptionsPanel", Shade);
            var t = root.transform;
            F.Text(t, "Title", "OPTIONS", 56f, Center, new Vector2(0f, 430f), new Vector2(700f, 80f), color: M.Cyan);
            var panel = root.gameObject.AddComponent<OptionsPanel>();

            void Row(string field, string label, float y)
            {
                F.Text(t, label, label, 26f, Center, new Vector2(-370f, y), new Vector2(360f, 40f), TextAlignmentOptions.MidlineRight);
                var slider = Slider(t, label + "Slider", new Vector2(70f, y), new Vector2(460f, 26f));
                var value = F.Text(t, label + "Value", "", 26f, Center, new Vector2(390f, y), new Vector2(140f, 40f), TextAlignmentOptions.MidlineLeft);
                AssetUtil.Set(panel, field, slider);
                AssetUtil.Set(panel, field + "Value", value);
            }

            Row("_sensitivity", "MOUSE SENSITIVITY", 330f);
            Row("_fieldOfView", "FIELD OF VIEW", 270f);
            Row("_master", "MASTER VOLUME", 210f);
            Row("_music", "MUSIC VOLUME", 150f);
            Row("_sfx", "EFFECTS VOLUME", 90f);
            Row("_uiScale", "INTERFACE SIZE", 30f);

            F.Text(t, "InvertLabel", "INVERT Y AXIS", 26f, Center, new Vector2(-370f, -40f), new Vector2(360f, 40f), TextAlignmentOptions.MidlineRight);
            AssetUtil.Set(panel, "_invertY", Toggle(t, "InvertY", new Vector2(-140f, -40f)));
            F.Text(t, "FullscreenLabel", "FULLSCREEN", 26f, Center, new Vector2(120f, -40f), new Vector2(260f, 40f), TextAlignmentOptions.MidlineRight);
            AssetUtil.Set(panel, "_fullscreen", Toggle(t, "Fullscreen", new Vector2(300f, -40f)));

            var quality = F.Button(t, "Quality", "QUALITY", Center, new Vector2(0f, -115f), new Vector2(560f, 56f));
            var resolution = F.Button(t, "Resolution", "RESOLUTION", Center, new Vector2(0f, -180f), new Vector2(560f, 56f));
            var back = F.Button(t, "Back", "BACK", Center, new Vector2(0f, -275f), new Vector2(320f, 60f));
            F.Text(t, "Controls",
                "WASD move   //   MOUSE aim   //   LMB fire   //   R reload   //   1 2 3 or WHEEL switch weapon\n" +
                "SHIFT sprint   //   SPACE jump (clears shockwaves)   //   ENTER start next wave   //   ESC or P pause",
                21f, Center, new Vector2(0f, -400f), new Vector2(1500f, 80f), color: new Color(0.65f, 0.75f, 0.82f));

            AssetUtil.Set(panel, "_quality", quality);
            AssetUtil.Set(panel, "_resolution", resolution);
            AssetUtil.Set(panel, "_back", back);
            AssetUtil.Set(panel, "_qualityLabel", quality.GetComponentInChildren<TMP_Text>());
            AssetUtil.Set(panel, "_resolutionLabel", resolution.GetComponentInChildren<TMP_Text>());
            root.gameObject.SetActive(false);
            return panel;
        }

        public static void Gameplay(RunController run, AudioService audio)
        {
            var hudCanvas = F.Canvas("HudCanvas", 0);
            var screenCanvas = F.Canvas("ScreenCanvas", 10);
            var scales = new[] { hudCanvas.gameObject.AddComponent<UiScale>(), screenCanvas.gameObject.AddComponent<UiScale>() };
            Hud(hudCanvas, run);
            Screens(screenCanvas, run, audio, scales);
            F.EventSystem();
        }

        private static void Hud(Canvas canvas, RunController run)
        {
            var hud = canvas.gameObject.AddComponent<HudPresenter>();
            var root = F.Stretch(canvas.transform, "Root");
            AssetUtil.Set(hud, "_run", run);
            AssetUtil.Set(hud, "_root", root.gameObject);

            // Damage feedback sits under everything else.
            var flash = Group(root, "DamageFlash");
            Edge(flash.transform, new Vector2(0.5f, 1f), new Vector2(3000f, 70f));
            Edge(flash.transform, new Vector2(0.5f, 0f), new Vector2(3000f, 70f));
            Edge(flash.transform, new Vector2(0f, 0.5f), new Vector2(70f, 2000f));
            Edge(flash.transform, new Vector2(1f, 0.5f), new Vector2(70f, 2000f));
            var direction = Group(root, "DamageDirection");
            F.Box(direction.transform, "Arrow", Center, new Vector2(0f, 190f), new Vector2(110f, 12f), M.Red);

            var crosshair = new RectTransform[4];
            for (var i = 0; i < 4; i++)
                crosshair[i] = F.Box(root, $"Cross_{i}", Center, Vector2.zero, i < 2 ? new Vector2(2f, 10f) : new Vector2(10f, 2f), M.Ice).rectTransform;
            F.Box(root, "Dot", Center, Vector2.zero, new Vector2(3f, 3f), M.Cyan);

            var marker = Group(root, "HitMarker");
            var bars = new Graphic[4];
            for (var i = 0; i < 4; i++)
            {
                var angle = 45f + i * 90f;
                var offset = Quaternion.Euler(0f, 0f, angle) * new Vector3(18f, 0f, 0f);
                var bar = F.Box(marker.transform, $"Bar_{i}", Center, offset, new Vector2(14f, 3f), Color.white);
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
                bars[i] = bar;
            }

            var top = new Vector2(0.5f, 1f);
            AssetUtil.Set(hud, "_wave", F.Text(root, "Wave", "", 36f, top, new Vector2(0f, -22f), new Vector2(600f, 48f), color: M.Cyan));
            AssetUtil.Set(hud, "_remaining", F.Text(root, "Remaining", "", 26f, top, new Vector2(0f, -68f), new Vector2(600f, 36f)));
            var topRight = new Vector2(1f, 1f);
            AssetUtil.Set(hud, "_score", F.Text(root, "Score", "", 30f, topRight, new Vector2(-34f, -24f), new Vector2(460f, 40f), TextAlignmentOptions.TopRight));
            AssetUtil.Set(hud, "_combo", F.Text(root, "Combo", "", 24f, topRight, new Vector2(-34f, -66f), new Vector2(460f, 34f), TextAlignmentOptions.TopRight, M.Amber));

            var bottomLeft = Vector2.zero;
            F.Box(root, "HealthPlate", bottomLeft, new Vector2(28f, 28f), new Vector2(440f, 96f), new Color(0f, 0f, 0f, 0.45f));
            AssetUtil.Set(hud, "_health", F.Text(root, "Health", "", 32f, bottomLeft, new Vector2(48f, 70f), new Vector2(400f, 44f), TextAlignmentOptions.BottomLeft));
            AssetUtil.Set(hud, "_healthFill", Bar(root, "HealthBar", bottomLeft, new Vector2(48f, 46f), new Vector2(400f, 16f), M.Cyan));
            AssetUtil.Set(hud, "_upgrades", F.Text(root, "Upgrades", "", 19f, bottomLeft, new Vector2(34f, 134f), new Vector2(800f, 28f), TextAlignmentOptions.BottomLeft, M.Amber));

            var bottomRight = new Vector2(1f, 0f);
            F.Box(root, "AmmoPlate", bottomRight, new Vector2(-28f, 28f), new Vector2(440f, 140f), new Color(0f, 0f, 0f, 0.45f));
            AssetUtil.Set(hud, "_weapon", F.Text(root, "Weapon", "", 26f, bottomRight, new Vector2(-48f, 128f), new Vector2(400f, 32f), TextAlignmentOptions.BottomRight));
            AssetUtil.Set(hud, "_ammo", F.Text(root, "Ammo", "", 62f, bottomRight, new Vector2(-48f, 52f), new Vector2(400f, 76f), TextAlignmentOptions.BottomRight));
            AssetUtil.Set(hud, "_slots", F.Text(root, "Slots", "", 16f, bottomRight, new Vector2(-48f, 34f), new Vector2(420f, 22f), TextAlignmentOptions.BottomRight, new Color(0.65f, 0.75f, 0.82f)));

            var reload = F.Box(root, "ReloadBar", Center, new Vector2(0f, -70f), new Vector2(180f, 8f), new Color(0f, 0f, 0f, 0.6f));
            var fill = F.Box(reload.transform, "Fill", Center, Vector2.zero, new Vector2(180f, 8f), M.Amber);
            Filled(fill);
            AssetUtil.Set(hud, "_reloadBar", reload.gameObject);
            AssetUtil.Set(hud, "_reloadFill", fill);
            AssetUtil.Set(hud, "_prompt", F.Text(root, "Prompt", "", 25f, Center, new Vector2(0f, -150f), new Vector2(1100f, 36f), color: M.Amber));
            AssetUtil.Set(hud, "_banner", F.Text(root, "Banner", "", 54f, Center, new Vector2(0f, 220f), new Vector2(1400f, 70f)));

            var boss = F.Rect(root, "Boss", top, new Vector2(0f, -116f), new Vector2(900f, 60f));
            var label = F.Text(boss, "Label", "WARDEN", 22f, top, Vector2.zero, new Vector2(900f, 30f), color: M.Ice);
            var bossFill = Bar(boss, "Health", top, new Vector2(0f, -34f), new Vector2(900f, 18f), M.Red);
            AssetUtil.Set(hud, "_boss", boss.gameObject);
            AssetUtil.Set(hud, "_bossLabel", label);
            AssetUtil.Set(hud, "_bossFill", bossFill);

            AssetUtil.Set(hud, "_crosshair", crosshair);
            AssetUtil.Set(hud, "_hitMarker", marker);
            AssetUtil.Set(hud, "_hitMarkerBars", bars);
            AssetUtil.Set(hud, "_damageFlash", flash);
            AssetUtil.Set(hud, "_damageDirection", (RectTransform)direction.transform);
            AssetUtil.Set(hud, "_damageDirectionGroup", direction);
        }

        private static void Screens(Canvas canvas, RunController run, AudioService audio, UiScale[] scales)
        {
            var screens = canvas.gameObject.AddComponent<RunScreens>();
            AssetUtil.Set(screens, "_run", run);
            AssetUtil.Set(screens, "_audio", audio);
            AssetUtil.Set(screens, "_uiScales", scales);
            var t = canvas.transform;

            var pause = F.Panel(t, "Pause", new Color(0.027f, 0.075f, 0.13f, 0.82f)).transform;
            F.Text(pause, "Title", "PAUSED", 70f, Center, new Vector2(0f, 250f), new Vector2(800f, 90f), color: M.Cyan);
            AssetUtil.Set(screens, "_resume", F.Button(pause, "Resume", "RESUME", Center, new Vector2(0f, 90f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_optionsButton", F.Button(pause, "Options", "OPTIONS", Center, new Vector2(0f, 5f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_restart", F.Button(pause, "Restart", "RESTART RUN", Center, new Vector2(0f, -80f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_menu", F.Button(pause, "Menu", "MAIN MENU", Center, new Vector2(0f, -165f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_pause", pause.gameObject);

            var intermission = F.Panel(t, "Intermission", new Color(0.027f, 0.075f, 0.13f, 0.78f)).transform;
            AssetUtil.Set(screens, "_intermissionTitle", F.Text(intermission, "Title", "", 46f, Center, new Vector2(0f, 270f), new Vector2(1500f, 70f), color: M.Cyan));
            var choices = new Button[3];
            for (var i = 0; i < 3; i++)
                choices[i] = F.Button(intermission, $"Choice_{i}", "", Center, new Vector2((i - 1) * 440f, 0f), new Vector2(400f, 320f));
            var labels = choices.Select(c => c.GetComponentInChildren<TMP_Text>()).ToArray();
            foreach (var label in labels)
            {
                label.fontSize = 30f;
                label.rectTransform.sizeDelta = new Vector2(360f, 290f);
            }

            F.Text(intermission, "Hint", "CLICK OR PRESS 1 / 2 / 3", 24f, Center, new Vector2(0f, -230f), new Vector2(900f, 40f));
            AssetUtil.Set(screens, "_choices", choices);
            AssetUtil.Set(screens, "_choiceLabels", labels);
            AssetUtil.Set(screens, "_intermission", intermission.gameObject);

            var results = F.Panel(t, "Results", Shade).transform;
            AssetUtil.Set(screens, "_resultsTitle", F.Text(results, "Title", "", 100f, Center, new Vector2(0f, 330f), new Vector2(1200f, 130f)));
            AssetUtil.Set(screens, "_resultsBody", F.Text(results, "Body", "", 34f, Center, new Vector2(0f, 50f), new Vector2(900f, 380f)));
            AssetUtil.Set(screens, "_resultsRestart", F.Button(results, "Restart", "NEW RUN", Center, new Vector2(0f, -230f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_resultsMenu", F.Button(results, "Menu", "MAIN MENU", Center, new Vector2(0f, -315f), new Vector2(440f, 68f)));
            AssetUtil.Set(screens, "_results", results.gameObject);

            AssetUtil.Set(screens, "_options", Options(t));
        }

        private static CanvasGroup Group(Transform parent, string name)
        {
            var group = F.Stretch(parent, name).gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return group;
        }

        private static void Edge(Transform parent, Vector2 anchor, Vector2 size) =>
            F.Box(parent, "Edge", anchor, Vector2.zero, size, new Color(1f, 0.16f, 0.22f, 0.55f));

        private static void Filled(Image image)
        {
            image.sprite = White;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillOrigin = 0;
        }

        private static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var back = F.Box(parent, name, anchor, position, size, new Color(0f, 0f, 0f, 0.65f));
            var fill = F.Box(back.transform, "Fill", Center, Vector2.zero, size - new Vector2(4f, 4f), color);
            Filled(fill);
            return fill;
        }

        private static Slider Slider(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = F.Rect(parent, name, Center, position, size);
            var background = F.Stretch(rect, "Background").gameObject.AddComponent<Image>();
            background.color = M.Gunmetal * 1.6f;
            var fillArea = F.Stretch(rect, "FillArea");
            var fill = F.Stretch(fillArea, "Fill").gameObject.AddComponent<Image>();
            fill.color = new Color(0f, 0.55f, 0.75f);
            fill.raycastTarget = false;
            var handleArea = F.Stretch(rect, "HandleArea");
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            var handle = F.Stretch(handleArea, "Handle").gameObject.AddComponent<Image>();
            handle.rectTransform.sizeDelta = new Vector2(20f, 10f);
            var slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            Tint(slider);
            return slider;
        }

        private static Toggle Toggle(Transform parent, string name, Vector2 position)
        {
            var rect = F.Rect(parent, name, Center, position, new Vector2(40f, 40f));
            var background = rect.gameObject.AddComponent<Image>();
            var mark = F.Box(rect, "Mark", Center, Vector2.zero, new Vector2(24f, 24f), M.Cyan);
            var toggle = rect.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = background;
            toggle.graphic = mark;
            Tint(toggle);
            return toggle;
        }

        private static void Tint(Selectable selectable)
        {
            var colors = selectable.colors;
            colors.normalColor = M.Steel;
            colors.highlightedColor = M.Ice;
            colors.selectedColor = M.Amber;
            colors.pressedColor = M.Cyan;
            selectable.colors = colors;
        }
    }
}
