using UnityEngine;

namespace PopAndProfit
{
    internal sealed class WarehouseMenuSettings
    {
        private const string VOLUME_KEY = "PopAndProfit.Settings.Volume";
        private const string SENSITIVITY_KEY = "PopAndProfit.Settings.SensitivityScale";
        private const string DISPLAY_KEY = "PopAndProfit.Settings.Fullscreen";
        private const float VOLUME_STEP = 0.1f;
        private const float SENSITIVITY_STEP = 0.25f;
        private readonly PlayerMovement movement;
        private readonly float defaultSensitivity;
        private float sensitivityScale;
        private bool fullscreen;

        internal WarehouseMenuSettings(PlayerMovement movement)
        {
            this.movement = movement;
            defaultSensitivity = movement.MouseSensitivity;
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VOLUME_KEY, AudioListener.volume));
            sensitivityScale = Mathf.Clamp(PlayerPrefs.GetFloat(SENSITIVITY_KEY, 1f), 0.25f, 3f);
            movement.SetMouseSensitivity(defaultSensitivity * sensitivityScale);
            fullscreen = PlayerPrefs.GetInt(DISPLAY_KEY, Screen.fullScreen ? 1 : 0) == 1;
            if (Screen.fullScreen != fullscreen)
            {
                Screen.fullScreen = fullscreen;
            }
        }

        internal string VolumeLabel() => $"{Mathf.RoundToInt(AudioListener.volume * 100f)}%";
        internal string SensitivityLabel() => $"{Mathf.RoundToInt(sensitivityScale * 100f)}%";
        internal string DisplayLabel() => fullscreen ? "Повноекранний" : "Віконний";
        internal void LowerVolume() => SetVolume(AudioListener.volume - VOLUME_STEP);
        internal void RaiseVolume() => SetVolume(AudioListener.volume + VOLUME_STEP);
        internal void LowerSensitivity() => SetSensitivity(sensitivityScale - SENSITIVITY_STEP);
        internal void RaiseSensitivity() => SetSensitivity(sensitivityScale + SENSITIVITY_STEP);

        internal void ToggleDisplay()
        {
            fullscreen = !fullscreen;
            Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt(DISPLAY_KEY, fullscreen ? 1 : 0);
            PlayerPrefs.Save();
        }

        private static void SetVolume(float volume)
        {
            AudioListener.volume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(VOLUME_KEY, AudioListener.volume);
            PlayerPrefs.Save();
        }

        private void SetSensitivity(float scale)
        {
            sensitivityScale = Mathf.Clamp(scale, 0.25f, 3f);
            movement.SetMouseSensitivity(defaultSensitivity * sensitivityScale);
            PlayerPrefs.SetFloat(SENSITIVITY_KEY, sensitivityScale);
            PlayerPrefs.Save();
        }
    }
}
