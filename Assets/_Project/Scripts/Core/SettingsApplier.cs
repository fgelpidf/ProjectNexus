using UnityEngine;

namespace ProjectNexus.Core
{
    /// <summary>Applies the process-wide part of the settings (quality, resolution, window mode).</summary>
    public static class SettingsApplier
    {
        public static void ApplyDisplay(GameSettings settings)
        {
            if (QualitySettings.GetQualityLevel() != settings.qualityLevel)
                QualitySettings.SetQualityLevel(settings.qualityLevel, true);

            if (Application.isEditor || Application.isBatchMode)
                return;

            var width = settings.resolutionWidth;
            var height = settings.resolutionHeight;
            if (width <= 0)
            {
                width = Display.main.systemWidth;
                height = Display.main.systemHeight;
            }

            var mode = settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode)
                Screen.SetResolution(width, height, mode);
        }
    }
}
