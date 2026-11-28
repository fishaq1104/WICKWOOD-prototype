// Wickwood - player settings saved between sessions (PlayerPrefs).
using UnityEngine;

namespace Wickwood
{
    public static class WWSettings
    {
        public static float CameraSensitivity { get => PlayerPrefs.GetFloat("ww.sens", 1f); set { PlayerPrefs.SetFloat("ww.sens", value); Changed?.Invoke(); } }
        public static bool InvertY { get => PlayerPrefs.GetInt("ww.invert", 0) == 1; set { PlayerPrefs.SetInt("ww.invert", value ? 1 : 0); Changed?.Invoke(); } }
        public static bool TouchControls { get => PlayerPrefs.GetInt("ww.touch", 0) == 1; set { PlayerPrefs.SetInt("ww.touch", value ? 1 : 0); Changed?.Invoke(); } }
        public static float Volume { get => PlayerPrefs.GetFloat("ww.volume", 0.8f); set { PlayerPrefs.SetFloat("ww.volume", value); AudioListener.volume = value; Changed?.Invoke(); } }
        /// 0 = Balanced (mobile-friendly), 1 = Beautiful (full quality)
        public static int Graphics
        {
            get => PlayerPrefs.GetInt("ww.gfx", Application.isMobilePlatform ? 0 : 1);
            set { PlayerPrefs.SetInt("ww.gfx", value); Apply(); Changed?.Invoke(); }
        }
        public static event System.Action Changed;

        public static void Apply()
        {
            AudioListener.volume = Volume;
            Shader.SetGlobalFloat("_WW_FuzzOff", Graphics == 0 ? 1f : 0f); // fuzzy wool shells only on "Beautiful"
            string want = Graphics == 0 ? "Mobile" : "PC";
            int idx = System.Array.IndexOf(QualitySettings.names, want);
            if (idx >= 0 && QualitySettings.GetQualityLevel() != idx) QualitySettings.SetQualityLevel(idx, true);
        }
    }
}
