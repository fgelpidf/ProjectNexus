using ProjectNexus.Audio;
using ProjectNexus.Core;
using ProjectNexus.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectNexus.EditorTools
{
    /// <summary>Generates the bootstrap and main menu scenes.</summary>
    public static class MenuBuilder
    {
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
            UiFactory.EventSystem();
            var audio = new GameObject("Audio").AddComponent<AudioService>();
            AssetUtil.Set(audio, "_library", AudioBuilder.Build());
            AssetUtil.Set(audio, "_music", SoundId.MusicMenu);

            var canvas = UiFactory.Canvas("MenuCanvas");
            var scale = canvas.gameObject.AddComponent<UiScale>();
            UiFactory.Panel(canvas.transform, "Backdrop", MaterialLibrary.Navy).raycastTarget = false;
            var center = UiFactory.Center;
            var home = UiFactory.Stretch(canvas.transform, "Home");
            UiFactory.Box(home, "AccentTop", center, new Vector2(0f, 385f), new Vector2(900f, 4f), MaterialLibrary.Cyan);
            UiFactory.Text(home, "Title", "PROJECT NEXUS", 104f, center, new Vector2(0f, 300f), new Vector2(1400f, 130f), color: MaterialLibrary.Cyan);
            UiFactory.Text(home, "Subtitle", "SECTOR A // REACTOR HALL", 30f, center, new Vector2(0f, 215f), new Vector2(1000f, 50f));
            UiFactory.Text(home, "Brief", "Survive ten waves of security units. Defeat the Warden.", 24f, center,
                new Vector2(0f, 168f), new Vector2(1200f, 40f), color: new Color(0.65f, 0.75f, 0.82f));
            var size = new Vector2(420f, 68f);
            var newRun = UiFactory.Button(home, "NewRun", "NEW RUN", center, new Vector2(0f, 60f), size);
            var options = UiFactory.Button(home, "Options", "OPTIONS", center, new Vector2(0f, -25f), size);
            var credits = UiFactory.Button(home, "Credits", "CREDITS", center, new Vector2(0f, -110f), size);
            var quit = UiFactory.Button(home, "Quit", "QUIT", center, new Vector2(0f, -195f), size);
            var best = UiFactory.Text(home, "Best", "", 26f, center, new Vector2(0f, -320f), new Vector2(1200f, 40f), color: MaterialLibrary.Amber);
            UiFactory.Text(home, "Version", $"v{UnityEditor.PlayerSettings.bundleVersion}", 18f, new Vector2(1f, 0f),
                new Vector2(-24f, 18f), new Vector2(200f, 28f), TMPro.TextAlignmentOptions.BottomRight);

            var creditsRoot = UiFactory.Stretch(canvas.transform, "CreditsPanel");
            UiFactory.Text(creditsRoot, "Title", "CREDITS", 60f, center, new Vector2(0f, 280f), new Vector2(800f, 90f), color: MaterialLibrary.Cyan);
            UiFactory.Text(creditsRoot, "Body",
                "PROJECT NEXUS\n\nDesign brief and concept direction: project owner\nCode, placeholder models, materials and synthesised audio: generated for this project\n\nBuilt with Unity and the Universal Render Pipeline\nUI font: Liberation Sans (SIL Open Font License), shipped with TextMesh Pro",
                28f, center, new Vector2(0f, 40f), new Vector2(1400f, 340f));
            var back = UiFactory.Button(creditsRoot, "Back", "BACK", center, new Vector2(0f, -260f), new Vector2(320f, 62f));
            creditsRoot.gameObject.SetActive(false);
            var panel = UiBuilder.Options(canvas.transform);

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            AssetUtil.Set(controller, "_home", home.gameObject);
            AssetUtil.Set(controller, "_newRunButton", newRun);
            AssetUtil.Set(controller, "_optionsButton", options);
            AssetUtil.Set(controller, "_creditsButton", credits);
            AssetUtil.Set(controller, "_quitButton", quit);
            AssetUtil.Set(controller, "_options", panel);
            AssetUtil.Set(controller, "_credits", creditsRoot.gameObject);
            AssetUtil.Set(controller, "_creditsBack", back);
            AssetUtil.Set(controller, "_best", best);
            AssetUtil.Set(controller, "_audio", audio);
            AssetUtil.Set(controller, "_uiScale", scale);
            EditorSceneManager.SaveScene(scene, path);
        }

        private static void Camera(string name)
        {
            var go = new GameObject(name, typeof(Camera), typeof(AudioListener));
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = MaterialLibrary.Navy;
            go.tag = "MainCamera";
        }
    }
}
