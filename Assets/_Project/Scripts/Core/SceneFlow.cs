using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectNexus.Core
{
    /// <summary>Single place for scene transitions, so time scale, audio and cursor are always restored.</summary>
    public static class SceneFlow
    {
        public static void LoadMainMenu() => Load(SceneNames.MainMenu);

        public static void LoadArena() => Load(SceneNames.Arena);

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(sceneName);
        }
    }
}
