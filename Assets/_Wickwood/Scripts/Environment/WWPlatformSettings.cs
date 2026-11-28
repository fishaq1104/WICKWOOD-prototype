// Wickwood - tunes quality for the device: lighter on phones/tablets, full quality on PC/console.
using UnityEngine;

namespace Wickwood
{
    [DefaultExecutionOrder(-200)]
    public class WWPlatformSettings : MonoBehaviour
    {
        public Terrain terrain;
        void Awake()
        {
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform)
            {
                int mobile = System.Array.IndexOf(QualitySettings.names, "Mobile");
                if (mobile >= 0) QualitySettings.SetQualityLevel(mobile, true);
                QualitySettings.lodBias = 0.7f;
                if (terrain) { terrain.detailObjectDensity = 0.45f; terrain.detailObjectDistance = 55f; terrain.heightmapPixelError = 8f; }
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
        }
    }
}
