// Wickwood - loads scenes with a cosy loading screen and remembers where the player should appear.
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWSceneLoader : MonoBehaviour
    {
        public static string PendingSpawn;
        /// False when the game was started straight from a gameplay scene (Unity's Play button), not through a scene change.
        public static bool Used;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { PendingSpawn = null; Used = false; }
        static WWSceneLoader instance;
        CanvasGroup group; TMP_Text title, tip; Image bar;
        bool busy;

        static readonly string[] Tips =
        {
            "Big Sun loves a drink of water!",
            "Lanterns never go out in Wickwood.",
            "Look for things that sparkle - you can press them!",
            "Bees are friendly here. Say hello!",
            "Shhh... the Whispering Woods are listening.",
            "Every chest holds a little surprise."
        };

        public static void Load(string scene, string spawn = null)
        {
            Used = true;
            if (instance == null)
            {
                var go = new GameObject("WW_SceneLoader");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<WWSceneLoader>();
                instance.BuildUI();
            }
            if (!instance.busy) instance.StartCoroutine(instance.Run(scene, spawn));
        }

        IEnumerator Run(string scene, string spawn)
        {
            busy = true;
            PendingSpawn = spawn;
            Time.timeScale = 1f;
            title.text = Pretty(scene);
            tip.text = Tips[Random.Range(0, Tips.Length)];
            bar.fillAmount = 0;
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime * 3f) { group.alpha = t; yield return null; }
            group.alpha = 1; group.blocksRaycasts = true;
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) { bar.fillAmount = Mathf.Clamp01(op.progress / 0.9f); yield return null; }
            bar.fillAmount = 1;
            yield return new WaitForSecondsRealtime(0.35f);
            for (float t = 1; t > 0; t -= Time.unscaledDeltaTime * 2f) { group.alpha = t; yield return null; }
            group.alpha = 0; group.blocksRaycasts = false;
            busy = false;
        }

        static string Pretty(string scene)
        {
            switch (scene)
            {
                case "MainMenu": return "Wickwood";
                case "Village_Main": return "Threadwell Green";
                case "Garden_Area": return "The Sunny Gardens";
                case "Greenhouse_Area": return "The Great Greenhouse";
                case "Forest_Area": return "Deep in the Whispering Woods";
                case "Cottage_Interior": return "The Mender's Home";
                default: return scene.Replace("_", " ");
            }
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("LoadingCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 1000;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.6f;
            canvasGo.AddComponent<GraphicRaycaster>();
            group = canvasGo.AddComponent<CanvasGroup>(); group.alpha = 0; group.blocksRaycasts = false;
            var bg = new GameObject("Background", typeof(RectTransform)); bg.transform.SetParent(canvasGo.transform, false);
            var bgr = bg.GetComponent<RectTransform>(); bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.sizeDelta = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.98f, 0.93f, 0.84f);
            title = MakeText(canvasGo.transform, "Title", 72, new Vector2(0, 80), FontStyles.Bold, new Color(0.30f, 0.20f, 0.24f));
            tip = MakeText(canvasGo.transform, "Tip", 34, new Vector2(0, -150), FontStyles.Italic, new Color(0.58f, 0.30f, 0.46f));
            var barBg = new GameObject("BarBg", typeof(RectTransform)); barBg.transform.SetParent(canvasGo.transform, false);
            var bbr = barBg.GetComponent<RectTransform>(); bbr.sizeDelta = new Vector2(700, 26); bbr.anchoredPosition = new Vector2(0, -40);
            barBg.AddComponent<Image>().color = new Color(0.86f, 0.78f, 0.7f);
            var fill = new GameObject("Fill", typeof(RectTransform)); fill.transform.SetParent(barBg.transform, false);
            var fr = fill.GetComponent<RectTransform>(); fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.sizeDelta = Vector2.zero;
            bar = fill.AddComponent<Image>(); bar.color = new Color(0.95f, 0.66f, 0.2f);
            var tex = Texture2D.whiteTexture; bar.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
            bar.type = Image.Type.Filled; bar.fillMethod = Image.FillMethod.Horizontal;
        }

        static TMP_Text MakeText(Transform parent, string name, float size, Vector2 pos, FontStyles style, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>(); rt.sizeDelta = new Vector2(1600, 120); rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>(); t.fontSize = size; t.fontStyle = style; t.color = c; t.alignment = TextAlignmentOptions.Center;
            return t;
        }
    }
}
