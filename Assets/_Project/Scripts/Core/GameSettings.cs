using System;
using UnityEngine;

namespace ProjectNexus.Core
{
    /// <summary>User settings persisted locally.</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const float MinSensitivity = 0.02f;
        public const float MaxSensitivity = 0.5f;
        public const float MinFov = 75f;
        public const float MaxFov = 110f;
        public const float MinUiScale = 0.8f;
        public const float MaxUiScale = 1.3f;

        public float mouseSensitivity = 0.1f;
        public float fieldOfView = 90f;
        public bool invertY;
        public float masterVolume = 0.8f;
        public float musicVolume = 0.6f;
        public float sfxVolume = 0.9f;
        public float uiScale = 1f;
        public int qualityLevel = 2;
        public int resolutionWidth;
        public int resolutionHeight;
        public bool fullscreen = true;

        /// <summary>Forces every value into its legal range, including hand-edited or corrupt files.</summary>
        public GameSettings Sanitize()
        {
            mouseSensitivity = Clamp(mouseSensitivity, MinSensitivity, MaxSensitivity, 0.1f);
            fieldOfView = Clamp(fieldOfView, MinFov, MaxFov, 90f);
            masterVolume = Clamp(masterVolume, 0f, 1f, 0.8f);
            musicVolume = Clamp(musicVolume, 0f, 1f, 0.6f);
            sfxVolume = Clamp(sfxVolume, 0f, 1f, 0.9f);
            uiScale = Clamp(uiScale, MinUiScale, MaxUiScale, 1f);
            qualityLevel = Mathf.Clamp(qualityLevel, 0, 3);
            if (resolutionWidth < 640 || resolutionHeight < 360)
                resolutionWidth = resolutionHeight = 0;
            return this;
        }

        private static float Clamp(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
