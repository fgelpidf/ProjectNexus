using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.UI;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using F = ProjectNexus.EditorTools.UiFactory;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the bootstrap and main menu scenes.</summary>
    public static class MenuBuilder
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);
        private static readonly Vector2 Left = new Vector2(0f, 0.5f);
        private static readonly Vector2 Right = new Vector2(1f, 0.5f);
        private static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private const string CreditsText =
            "<b>PROJECT NEXUS</b>\n\n" +
            "Design brief and concept direction: project owner\n" +
            "Code, interface, placeholder models, materials and synthesised audio: generated for this project\n\n" +
            "Built with Unity and the High Definition Render Pipeline\n\n" +
            "<b>FONTS  //  SIL Open Font License 1.1</b>\n" +
            "Rajdhani  -  Indian Type Foundry\n" +
            "Orbitron  -  The Orbitron Project Authors\n" +
            "Share Tech Mono  -  Carrois Type Design\n" +
            "Liberation Sans (fallback)  -  shipped with TextMesh Pro";

        public static void BuildBootstrap(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera("Boot Camera");
            new GameObject("Bootstrap").AddComponent<Bootstrap>();
            EditorSceneManager.SaveScene(scene, path);
        }

        public static void BuildMainMenu(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera("Menu Camera");
            F.EventSystem();
            var audio = new GameObject("Audio").AddComponent<AudioService>();
            AssetUtil.Set(audio, "_library", AudioBuilder.Build());
            AssetUtil.Set(audio, "_music", SoundId.MusicMenu);
            F.Audio = audio;
            var theme = F.Theme;
            var colors = theme.colors;

            var canvas = F.Canvas("MenuCanvas");
            var scale = canvas.gameObject.AddComponent<UiScale>();
            F.Backdrop(canvas.transform, true);
            F.Visor(canvas.transform);

            var home = F.Stretch(canvas.transform, "Home");
            F.Intro(home, new Vector2(-1f, 0f));
            var title = F.Label(home, "Title", "PROJECT NEXUS", UiTextStyle.Hero, TopLeft, new Vector2(130f, -108f),
                new Vector2(1200f, 112f), TextAlignmentOptions.MidlineLeft, colors.text);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.fontSize = theme.sizes.hero - 8f;
            F.Image(home, "Accent", theme.sprites.white, colors.magenta, TopLeft, new Vector2(134f, -222f), new Vector2(120f, 4f));
            F.Image(home, "AccentLine", theme.sprites.white, theme.Line, TopLeft, new Vector2(262f, -223.5f), new Vector2(620f, 1.5f));
            F.Label(home, "Subtitle", "SECTOR A // REACTOR HALL", UiTextStyle.Heading, TopLeft, new Vector2(134f, -238f),
                new Vector2(800f, 36f), TextAlignmentOptions.MidlineLeft, colors.cyan);
            F.Label(home, "Brief", "Survive ten waves of security units. Defeat the Warden.", UiTextStyle.Small, TopLeft,
                new Vector2(134f, -276f), new Vector2(800f, 30f), TextAlignmentOptions.MidlineLeft, colors.textDim);

            var size = new Vector2(420f, 66f);
            var newRun = F.Button(home, "NewRun", "NEW RUN", Left, new Vector2(134f, 20f), size);
            var options = F.Button(home, "Options", "OPTIONS", Left, new Vector2(134f, -62f), size);
            var credits = F.Button(home, "Credits", "CREDITS", Left, new Vector2(134f, -144f), size);
            var quit = F.Button(home, "Quit", "QUIT", Left, new Vector2(134f, -226f), size);
            F.FocusKeeper(home.gameObject, newRun);

            var record = F.HoloPanel(home, "Record", Right, new Vector2(-130f, -70f), new Vector2(450f, 290f));
            F.Header(record, "COMBAT RECORD", Top, new Vector2(0f, -20f), 390f, style: UiTextStyle.Heading);
            var score = F.DataRow(record, "Score", "BEST SCORE", Top, new Vector2(0f, -92f), 390f);
            var wave = F.DataRow(record, "Wave", "BEST WAVE", Top, new Vector2(0f, -144f), 390f);
            var outcome = F.Label(record, "Outcome", "", UiTextStyle.Data, Bottom, new Vector2(0f, 34f), new Vector2(390f, 30f), color: colors.warning);

            F.Label(home, "Keys", "ARROWS  NAVIGATE  //  ENTER  SELECT  //  ESC  BACK", UiTextStyle.Caption, Vector2.zero,
                new Vector2(134f, 52f), new Vector2(800f, 24f), TextAlignmentOptions.MidlineLeft, colors.textDim);
            F.Label(home, "Version", $"v{UnityEditor.PlayerSettings.bundleVersion}", UiTextStyle.Caption, new Vector2(1f, 0f),
                new Vector2(-70f, 52f), new Vector2(200f, 24f), TextAlignmentOptions.MidlineRight, colors.textDim);

            var creditsRoot = F.Stretch(canvas.transform, "CreditsPanel");
            var window = F.HoloPanel(creditsRoot, "Window", Center, Vector2.zero, new Vector2(1120f, 700f));
            F.Intro(window, new Vector2(0f, -1f));
            F.Header(window, "CREDITS", Top, new Vector2(0f, -24f), 1040f);
            F.Label(window, "Body", CreditsText, UiTextStyle.Body, Top, new Vector2(0f, -124f), new Vector2(1040f, 460f), TextAlignmentOptions.Top);
            var back = F.Button(window, "Back", "BACK", Bottom, new Vector2(0f, 28f), new Vector2(320f, 58f));
            F.FocusKeeper(creditsRoot.gameObject, back);
            creditsRoot.gameObject.SetActive(false);

            F.SavePrefab(home.gameObject, "PF_UI_MainMenu");
            F.SavePrefab(creditsRoot.gameObject, "PF_UI_Credits");
            var panel = UiBuilder.Options(canvas.transform, audio);

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            AssetUtil.Set(controller, "_home", home.gameObject);
            AssetUtil.Set(controller, "_newRunButton", newRun);
            AssetUtil.Set(controller, "_optionsButton", options);
            AssetUtil.Set(controller, "_creditsButton", credits);
            AssetUtil.Set(controller, "_quitButton", quit);
            AssetUtil.Set(controller, "_options", panel);
            AssetUtil.Set(controller, "_credits", creditsRoot.gameObject);
            AssetUtil.Set(controller, "_creditsBack", back);
            AssetUtil.Set(controller, "_bestScore", score);
            AssetUtil.Set(controller, "_bestWave", wave);
            AssetUtil.Set(controller, "_bestOutcome", outcome);
            AssetUtil.Set(controller, "_audio", audio);
            AssetUtil.Set(controller, "_uiScale", scale);
            F.Audio = null;
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void Camera(string name)
        {
            var go = new GameObject(name, typeof(Camera), typeof(AudioListener));
            var camera = go.GetComponent<Camera>();
            GameplayBuilder.SolidBackground(camera);
            go.tag = "MainCamera";
        }
    }
}
