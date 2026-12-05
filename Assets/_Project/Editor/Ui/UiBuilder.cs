using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using F = ProjectNexus.EditorTools.UiFactory;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the shared settings screen and the screens of a run.</summary>
    public static class UiBuilder
    {
        public const string OptionsPrefabPath = F.PrefabFolder + "/PF_UI_Settings.prefab";

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private static UiTheme T => F.Theme;
        private static UiColors C => T.colors;
        private static UiSprites S => T.sprites;

        /// <summary>
        /// Builds the settings prefab. It is done once per generation, before the scenes that instantiate it.
        /// </summary>
        public static void BuildOptionsPrefab()
        {
            var canvas = F.Canvas("PrefabCanvas");
            var panel = Settings(canvas.transform);
            AssetUtil.EnsureFolder(F.PrefabFolder);
            PrefabUtility.SaveAsPrefabAsset(panel.gameObject, OptionsPrefabPath);
            Object.DestroyImmediate(canvas.gameObject);
        }

        /// <summary>Places the settings screen in a scene and connects the scene's audio to its widgets.</summary>
        public static OptionsPanel Options(Transform parent, AudioService audio)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OptionsPrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            foreach (var fx in instance.GetComponentsInChildren<UiSelectableFx>(true))
                AssetUtil.Set(fx, "_audio", audio);
            instance.SetActive(false);
            return instance.GetComponent<OptionsPanel>();
        }

        private static OptionsPanel Settings(Transform parent)
        {
            var root = F.Stretch(parent, "OptionsPanel");
            var panel = root.gameObject.AddComponent<OptionsPanel>();
            AssetUtil.Set(panel, "_theme", T);
            F.Backdrop(root, false);
            F.Visor(root);

            const float width = 1120f;
            var body = F.HoloPanel(root, "Window", Center, Vector2.zero, new Vector2(width, 720f));
            F.Intro(body, new Vector2(0f, -1f));
            F.Header(body, "SETTINGS", Top, new Vector2(0f, -24f), width - 80f);

            var names = new[] { "CONTROLS", "VIDEO", "AUDIO", "INTERFACE" };
            var tabs = new Button[names.Length];
            var marks = new Graphic[names.Length];
            var pages = new CanvasGroup[names.Length];
            var roots = new RectTransform[names.Length];
            for (var i = 0; i < names.Length; i++)
            {
                tabs[i] = F.Button(body, $"Tab_{names[i]}", names[i], Top, new Vector2((i - 1.5f) * 258f, -112f), new Vector2(244f, 48f));
                marks[i] = F.Image(tabs[i].transform, "Current", S.white, C.magenta, Bottom, new Vector2(0f, -7f), new Vector2(200f, 3f));
                roots[i] = F.Rect(body, $"Page_{names[i]}", Top, new Vector2(0f, -180f), new Vector2(width - 80f, 440f));
                pages[i] = roots[i].gameObject.AddComponent<CanvasGroup>();
            }

            var sensitivity = SliderRow(panel, roots[0], "_sensitivity", "MOUSE SENSITIVITY", 0f);
            var invert = ToggleRow(panel, roots[0], "_invertY", "INVERT Y AXIS", -60f);
            ControlsTable(roots[0], -128f);

            var fieldOfView = SliderRow(panel, roots[1], "_fieldOfView", "FIELD OF VIEW", 0f);
            SelectorRow(panel, roots[1], "_quality", "QUALITY", -68f);
            SelectorRow(panel, roots[1], "_resolution", "RESOLUTION", -136f);
            ToggleRow(panel, roots[1], "_fullscreen", "FULLSCREEN", -204f);

            var master = SliderRow(panel, roots[2], "_master", "MASTER VOLUME", 0f);
            SliderRow(panel, roots[2], "_music", "MUSIC VOLUME", -68f);
            SliderRow(panel, roots[2], "_sfx", "EFFECTS VOLUME", -136f);

            var scale = SliderRow(panel, roots[3], "_uiScale", "INTERFACE SIZE", 0f);
            F.Label(roots[3], "Hint", "Scales the HUD and every menu.", UiTextStyle.Small, Top, new Vector2(0f, -80f),
                new Vector2(900f, 32f), color: C.textDim);

            var back = F.Button(body, "Back", "BACK", Bottom, new Vector2(0f, 28f), new Vector2(320f, 58f));
            F.Label(body, "Hint", "ESC  BACK  //  CHANGES ARE SAVED ON CLOSE", UiTextStyle.Caption, Bottom, new Vector2(0f, 96f),
                new Vector2(900f, 22f), color: C.textDim);
            F.FocusKeeper(root.gameObject, back);

            AssetUtil.Set(panel, "_back", back);
            AssetUtil.Set(panel, "_tabs", tabs);
            AssetUtil.Set(panel, "_tabMarks", marks);
            AssetUtil.Set(panel, "_pages", pages);
            AssetUtil.Set(panel, "_pageEntries", new Selectable[] { sensitivity, fieldOfView, master, scale });
            // The first section is the one shown by default, in the prefab as well.
            for (var i = 0; i < pages.Length; i++)
            {
                pages[i].alpha = i == 0 ? 1f : 0f;
                pages[i].interactable = pages[i].blocksRaycasts = i == 0;
                marks[i].enabled = i == 0;
            }

            return panel;
        }

        private static void RowLabel(Transform page, string label, float y) =>
            F.Label(page, $"{label} Label", label, UiTextStyle.Body, TopLeft, new Vector2(20f, y), new Vector2(330f, 48f),
                TextAlignmentOptions.MidlineLeft);

        private static Slider SliderRow(OptionsPanel panel, Transform page, string field, string label, float y)
        {
            RowLabel(page, label, y);
            var slider = F.Slider(page, $"{label} Slider", TopLeft, new Vector2(370f, y - 4f), new Vector2(500f, 40f));
            var value = F.Label(page, $"{label} Value", "", UiTextStyle.Data, TopLeft, new Vector2(890f, y), new Vector2(130f, 48f),
                TextAlignmentOptions.MidlineRight, C.cyan);
            AssetUtil.Set(panel, field, slider);
            AssetUtil.Set(panel, field + "Value", value);
            return slider;
        }

        private static Toggle ToggleRow(OptionsPanel panel, Transform page, string field, string label, float y)
        {
            RowLabel(page, label, y);
            var toggle = F.Toggle(page, $"{label} Toggle", TopLeft, new Vector2(370f, y - 2f), new Vector2(180f, 44f));
            AssetUtil.Set(panel, field, toggle);
            return toggle;
        }

        private static void SelectorRow(OptionsPanel panel, Transform page, string field, string label, float y)
        {
            RowLabel(page, label, y);
            var selector = F.Selector(page, $"{label} Selector", TopLeft, new Vector2(370f, y - 2f), new Vector2(500f, 44f));
            AssetUtil.Set(panel, field, selector);
        }

        private static void ControlsTable(Transform page, float top)
        {
            F.Label(page, "ControlsTitle", "CONTROLS  //  KEYBOARD AND MOUSE", UiTextStyle.Caption, TopLeft, new Vector2(20f, top),
                new Vector2(600f, 26f), TextAlignmentOptions.MidlineLeft, C.cyan);
            F.Separator(page, TopLeft, new Vector2(20f, top - 30f), 1000f);
            var rows = new[]
            {
                ("MOVE", "W A S D"), ("AIM", "MOUSE"), ("FIRE", "LEFT BUTTON"), ("RELOAD", "R"), ("SWITCH WEAPON", "1 2 3  /  WHEEL"),
                ("SPRINT", "SHIFT"), ("JUMP (CLEARS SHOCKWAVES)", "SPACE"), ("START NEXT WAVE", "ENTER"), ("PAUSE", "ESC  /  P"),
            };
            for (var i = 0; i < rows.Length; i++)
            {
                var column = i < 5 ? 0 : 1;
                var line = i < 5 ? i : i - 5;
                var cell = F.Rect(page, $"Control_{i}", TopLeft, new Vector2(20f + column * 520f, top - 40f - line * 40f), new Vector2(480f, 38f));
                F.Label(cell, "Action", rows[i].Item1, UiTextStyle.Small, Center, Vector2.zero, new Vector2(480f, 38f),
                    TextAlignmentOptions.MidlineLeft, C.textDim);
                F.Label(cell, "Key", rows[i].Item2, UiTextStyle.Data, Center, Vector2.zero, new Vector2(480f, 38f),
                    TextAlignmentOptions.MidlineRight);
                F.Separator(cell, Bottom, Vector2.zero, 480f, UiTheme.WithAlpha(C.cyan, 0.16f));
            }
        }

        public static void Gameplay(RunController run, AudioService audio)
        {
            F.Audio = audio;
            var hudCanvas = F.Canvas("HudCanvas", 0, false);
            var screenCanvas = F.Canvas("ScreenCanvas", 10);
            var scales = new[] { hudCanvas.gameObject.AddComponent<UiScale>(), screenCanvas.gameObject.AddComponent<UiScale>() };
            HudBuilder.Build(hudCanvas, run);
            Screens(screenCanvas, run, audio, scales);
            F.EventSystem();
            F.Audio = null;
        }

        private static void Screens(Canvas canvas, RunController run, AudioService audio, UiScale[] scales)
        {
            var screens = canvas.gameObject.AddComponent<RunScreens>();
            AssetUtil.Set(screens, "_run", run);
            AssetUtil.Set(screens, "_uiScales", scales);
            var pause = Pause(canvas.transform, screens);
            var intermission = Intermission(canvas.transform, screens);
            var results = Results(canvas.transform, screens);
            F.SavePrefab(pause, "PF_UI_Pause");
            F.SavePrefab(intermission, "PF_UI_Intermission");
            F.SavePrefab(results, "PF_UI_Results");
            AssetUtil.Set(screens, "_options", Options(canvas.transform, audio));
        }

        private static GameObject Modal(Transform parent, string name)
        {
            var root = F.Stretch(parent, name);
            F.Backdrop(root, false);
            F.Visor(root);
            return root.gameObject;
        }

        private static GameObject Pause(Transform parent, RunScreens screens)
        {
            var root = Modal(parent, "Pause");

            var menu = F.HoloPanel(root.transform, "Menu", Center, new Vector2(-266f, 0f), new Vector2(470f, 500f));
            F.Intro(menu, new Vector2(-1f, 0f));
            F.Header(menu, "PAUSED", Top, new Vector2(0f, -26f), 400f);
            var size = new Vector2(390f, 62f);
            var resume = F.Button(menu, "Resume", "RESUME", Top, new Vector2(0f, -130f), size);
            var options = F.Button(menu, "Options", "OPTIONS", Top, new Vector2(0f, -208f), size);
            var restart = F.Button(menu, "Restart", "RESTART RUN", Top, new Vector2(0f, -286f), size);
            var main = F.Button(menu, "Menu", "MAIN MENU", Top, new Vector2(0f, -364f), size);
            F.FocusKeeper(root, resume);

            var info = F.HoloPanel(root.transform, "Summary", Center, new Vector2(262f, 0f), new Vector2(480f, 500f));
            F.Intro(info, new Vector2(1f, 0f));
            F.Header(info, "RUN SUMMARY", Top, new Vector2(0f, -26f), 410f, style: UiTextStyle.Heading);
            var wave = F.DataRow(info, "Wave", "WAVE", Top, new Vector2(0f, -100f), 410f);
            var score = F.DataRow(info, "Score", "SCORE", Top, new Vector2(0f, -150f), 410f);
            var kills = F.DataRow(info, "Kills", "ELIMINATIONS", Top, new Vector2(0f, -200f), 410f);
            F.Label(info, "UpgradesTitle", "UPGRADES", UiTextStyle.Caption, Top, new Vector2(0f, -270f), new Vector2(410f, 26f),
                TextAlignmentOptions.MidlineLeft, C.cyan);
            var upgrades = F.Label(info, "Upgrades", "", UiTextStyle.Data, Top, new Vector2(0f, -304f), new Vector2(410f, 170f),
                TextAlignmentOptions.TopLeft, C.warning);
            upgrades.lineSpacing = 18f;
            var summary = info.gameObject.AddComponent<PauseSummary>();
            AssetUtil.Set(summary, "_wave", wave);
            AssetUtil.Set(summary, "_score", score);
            AssetUtil.Set(summary, "_kills", kills);
            AssetUtil.Set(summary, "_upgrades", upgrades);

            AssetUtil.Set(screens, "_pause", root);
            AssetUtil.Set(screens, "_pauseSummary", summary);
            AssetUtil.Set(screens, "_resume", resume);
            AssetUtil.Set(screens, "_optionsButton", options);
            AssetUtil.Set(screens, "_restart", restart);
            AssetUtil.Set(screens, "_menu", main);
            return root;
        }

        private static GameObject Intermission(Transform parent, RunScreens screens)
        {
            var root = Modal(parent, "Intermission");
            var title = F.Label(root.transform, "Title", "", UiTextStyle.Title, Center, new Vector2(0f, 296f), new Vector2(1300f, 70f), color: C.cyan);
            F.Separator(root.transform, Center, new Vector2(0f, 254f), 760f);
            F.Label(root.transform, "Subtitle", "CHOOSE AN UPGRADE", UiTextStyle.Data, Center, new Vector2(0f, 226f), new Vector2(900f, 30f));

            var choices = new Button[3];
            var cards = new UpgradeCard[3];
            var size = new Vector2(360f, 390f);
            for (var i = 0; i < 3; i++)
            {
                choices[i] = F.Card(root.transform, $"Choice_{i}", Center, new Vector2((i - 1) * 394f, -16f), size);
                var body = choices[i].transform;
                F.Label(body, "Number", (i + 1).ToString(), UiTextStyle.NumberL, TopLeft, new Vector2(20f, -14f), new Vector2(60f, 46f),
                    TextAlignmentOptions.MidlineLeft, C.cyan);
                var icon = F.Icon(body, "Icon", S.diamond, C.cyan, Top, new Vector2(0f, -46f), 72f);
                var name = F.Label(body, "Name", "", UiTextStyle.Heading, Top, new Vector2(0f, -136f), new Vector2(320f, 68f));
                F.Separator(body, Top, new Vector2(0f, -212f), 280f);
                var description = F.Label(body, "Description", "", UiTextStyle.Body, Top, new Vector2(0f, -224f), new Vector2(310f, 90f),
                    TextAlignmentOptions.Top, C.textDim);
                var stacks = F.Label(body, "Stacks", "", UiTextStyle.Data, Bottom, new Vector2(0f, 38f), new Vector2(300f, 28f), color: C.warning);
                var bar = F.SegmentedBar(body, "StackBar", Bottom, new Vector2(0f, 20f), new Vector2(220f, 10f), 3, C.warning, 4f);
                cards[i] = choices[i].gameObject.AddComponent<UpgradeCard>();
                AssetUtil.Set(cards[i], "_theme", T);
                AssetUtil.Set(cards[i], "_title", name);
                AssetUtil.Set(cards[i], "_description", description);
                AssetUtil.Set(cards[i], "_stacks", stacks);
                AssetUtil.Set(cards[i], "_stackBar", bar);
                AssetUtil.Set(cards[i], "_icon", icon);
            }

            F.Label(root.transform, "Hint", "CLICK OR PRESS 1 / 2 / 3", UiTextStyle.Data, Center, new Vector2(0f, -266f),
                new Vector2(900f, 32f), color: C.textDim);
            F.FocusKeeper(root, choices[0]);

            AssetUtil.Set(screens, "_intermission", root);
            AssetUtil.Set(screens, "_intermissionTitle", title);
            AssetUtil.Set(screens, "_choices", choices);
            AssetUtil.Set(screens, "_cards", cards);
            return root;
        }

        private static GameObject Results(Transform parent, RunScreens screens)
        {
            var root = Modal(parent, "Results");
            var window = F.HoloPanel(root.transform, "Window", Center, Vector2.zero, new Vector2(860f, 730f));
            F.Intro(window, new Vector2(0f, -1f));
            var line = window.Find("Line").GetComponent<Image>();
            var title = F.Label(window, "Title", "", UiTextStyle.Hero, Top, new Vector2(0f, -26f), new Vector2(820f, 116f));
            title.fontSize = T.sizes.hero - 16f;
            var subtitle = F.Label(window, "Subtitle", "", UiTextStyle.Data, Top, new Vector2(0f, -144f), new Vector2(700f, 30f));
            var rule = F.Separator(window, Top, new Vector2(0f, -184f), 700f);
            var wave = F.DataRow(window, "Wave", "WAVE REACHED", Top, new Vector2(0f, -204f), 640f);
            var score = F.DataRow(window, "Score", "SCORE", Top, new Vector2(0f, -256f), 640f);
            var kills = F.DataRow(window, "Kills", "ELIMINATIONS", Top, new Vector2(0f, -308f), 640f);
            var accuracy = F.DataRow(window, "Accuracy", "ACCURACY", Top, new Vector2(0f, -360f), 640f);
            var time = F.DataRow(window, "Time", "COMBAT TIME", Top, new Vector2(0f, -412f), 640f);
            var best = F.DataRow(window, "Best", "BEST SCORE", Top, new Vector2(0f, -464f), 640f);
            var record = F.Rect(window, "Record", Top, new Vector2(0f, -522f), new Vector2(360f, 44f));
            F.Fill(record, "Fill", S.chipFill, UiTheme.WithAlpha(C.warning, 0.16f));
            F.Fill(record, "Line", S.chipLine, C.warning);
            F.Label(record, "Text", "NEW BEST SCORE", UiTextStyle.Heading, Center, Vector2.zero, new Vector2(360f, 44f), color: C.warning);
            var size = new Vector2(310f, 64f);
            var restart = F.Button(window, "Restart", "NEW RUN", Bottom, new Vector2(-170f, 40f), size);
            var menu = F.Button(window, "Menu", "MAIN MENU", Bottom, new Vector2(170f, 40f), size);
            F.FocusKeeper(root, restart);

            var view = root.AddComponent<ResultsView>();
            AssetUtil.Set(view, "_theme", T);
            AssetUtil.Set(view, "_title", title);
            AssetUtil.Set(view, "_subtitle", subtitle);
            AssetUtil.Set(view, "_wave", wave);
            AssetUtil.Set(view, "_score", score);
            AssetUtil.Set(view, "_kills", kills);
            AssetUtil.Set(view, "_accuracy", accuracy);
            AssetUtil.Set(view, "_time", time);
            AssetUtil.Set(view, "_best", best);
            AssetUtil.Set(view, "_record", record.gameObject);
            AssetUtil.Set(view, "_accents", new Graphic[] { line, rule });
            AssetUtil.Set(view, "_glitch", F.Glitch(root, title));

            AssetUtil.Set(screens, "_results", root);
            AssetUtil.Set(screens, "_resultsView", view);
            AssetUtil.Set(screens, "_resultsRestart", restart);
            AssetUtil.Set(screens, "_resultsMenu", menu);
            return root;
        }
    }
}
