// Wickwood - the opening cinematic's "director": the clock, the music, the spoken lines with subtitles and the
// full-screen fades. Lives across the scene load (MainMenu -> Village_Main) so nothing stops while the village loads.
//
//   Clock     : T (seconds since the cinematic began). Follows the music while it plays, so pictures and music stay together.
//   Music     : Resources/Opening/Music_Opening
//   Voices    : Resources/Opening/Line1, Line2, Line3   (OPTIONAL - record the three lines in WWOpening.Lines and drop
//                                                       them in that folder with those names; each plays with its subtitle)
//   Subtitles : bottom of the screen, soft and readable, so the story works with the sound off too.
//
// Created by WWOpening.Begin(); destroys itself when the cinematic hands over to the game.
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWOpeningDirector : MonoBehaviour
    {
        public static WWOpeningDirector I { get; private set; }

        public const string MusicPath = "Opening/Music_Opening", VoicePrefix = "Opening/Line";
        public static readonly Color WarmWhite = new Color(1f, 0.95f, 0.82f);

        /// Seconds since the cinematic began.
        public float T { get; private set; }
        public bool Running { get; private set; }
        /// The player pressed skip: the cinematic goes straight to the hand-over.
        public bool Skipped { get; private set; }

        AudioSource music, voice;
        Image fade;
        CanvasGroup subGroup; TMP_Text subText; int subShown = -1; float subAlpha;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        public static WWOpeningDirector Ensure()
        {
            if (I) return I;
            var go = new GameObject("WW_OpeningDirector");
            DontDestroyOnLoad(go);
            I = go.AddComponent<WWOpeningDirector>();
            I.Build();
            return I;
        }

        void Build()
        {
            music = gameObject.AddComponent<AudioSource>(); music.playOnAwake = false; music.loop = false; music.spatialBlend = 0f; music.priority = 0;
            music.clip = Resources.Load<AudioClip>(MusicPath);
            voice = gameObject.AddComponent<AudioSource>(); voice.playOnAwake = false; voice.spatialBlend = 0f; voice.priority = 1;

            var canvasGo = new GameObject("OpeningCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 2000; // above the HUD and the loading screen
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.6f;

            // subtitles (under the fade, so the fade can cover them)
            var sub = new GameObject("Subtitle", typeof(RectTransform)); sub.transform.SetParent(canvasGo.transform, false);
            var srt = sub.GetComponent<RectTransform>(); srt.anchorMin = new Vector2(0.5f, 0f); srt.anchorMax = new Vector2(0.5f, 0f); srt.pivot = new Vector2(0.5f, 0f);
            srt.anchoredPosition = new Vector2(0, 70); srt.sizeDelta = new Vector2(1500, 170);
            subGroup = sub.AddComponent<CanvasGroup>(); subGroup.alpha = 0f; subGroup.blocksRaycasts = false;
            var band = new GameObject("Band", typeof(RectTransform)); band.transform.SetParent(sub.transform, false);
            var brt = band.GetComponent<RectTransform>(); brt.anchorMin = new Vector2(0.08f, 0.1f); brt.anchorMax = new Vector2(0.92f, 0.9f); brt.sizeDelta = Vector2.zero;
            var bimg = band.AddComponent<Image>(); bimg.color = new Color(0.12f, 0.08f, 0.10f, 0.42f); bimg.raycastTarget = false;
            var txt = new GameObject("Text", typeof(RectTransform)); txt.transform.SetParent(sub.transform, false);
            var trt = txt.GetComponent<RectTransform>(); trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = new Vector2(-260, -20);
            subText = txt.AddComponent<TextMeshProUGUI>(); subText.alignment = TextAlignmentOptions.Center; subText.fontSize = 46; subText.color = new Color(1f, 0.96f, 0.86f);
            subText.textWrappingMode = TextWrappingModes.Normal; subText.raycastTarget = false;
            subText.outlineWidth = 0.18f; subText.outlineColor = new Color32(40, 25, 30, 255);

            var img = new GameObject("Fade", typeof(RectTransform)); img.transform.SetParent(canvasGo.transform, false);
            var rt = img.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            fade = img.AddComponent<Image>(); fade.raycastTarget = false; fade.color = new Color(0, 0, 0, 0);
        }

        public void SetFont(TMP_FontAsset f) { if (f && subText) subText.font = f; }

        public void SetFade(Color c, float a) { if (fade) { c.a = Mathf.Clamp01(a); fade.color = c; } }
        public float FadeAlpha => fade ? fade.color.a : 0f;

        // ------------------------------------------------------------------ subtitles + voices
        /// Shows line `index` (its voice, if recorded, plays once), or hides the subtitle when index < 0.
        public void Line(int index, string text)
        {
            if (index != subShown)
            {
                subShown = index;
                if (index >= 0)
                {
                    subText.text = text;
                    var clip = Resources.Load<AudioClip>(VoicePrefix + (index + 1));
                    if (clip && !Skipped) { voice.clip = clip; voice.Play(); }
                }
            }
        }
        void LateUpdate()
        {
            subAlpha = Mathf.MoveTowards(subAlpha, subShown >= 0 && !Skipped ? 1f : 0f, Time.unscaledDeltaTime * 3f);
            if (subGroup) subGroup.alpha = subAlpha;
        }

        // ------------------------------------------------------------------ flow
        /// From the main menu: fade to black, then open the village (its WWOpening starts the clock).
        public void LoadScene(string scene, string spawn) { StartCoroutine(LoadRun(scene, spawn)); }
        IEnumerator LoadRun(string scene, string spawn)
        {
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { SetFade(Color.black, t / 0.6f); yield return null; }
            SetFade(Color.black, 1f);
            WWSceneLoader.Used = true;           // the Mender is placed by the spawn below, not by "Play straight into the scene"
            WWSceneLoader.PendingSpawn = spawn;
            var op = SceneManager.LoadSceneAsync(scene);
            while (!op.isDone) yield return null;
        }

        /// The first frame of the cinematic: the clock and the music start together.
        public void StartClock()
        {
            T = 0f; Running = true; Skipped = false; subShown = -1;
            if (music.clip) { music.time = 0f; music.volume = 1f; music.Play(); }
        }

        void Update()
        {
            if (!Running) return;
            T += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            // the music is the master clock
            if (!Skipped && music.isPlaying && music.clip && T < music.clip.length - 0.2f && Mathf.Abs(music.time - T) > 0.08f) T = music.time;
        }

        /// Skip: the music and any voice fade, and the cinematic jumps to the hand-over.
        public void Skip()
        {
            if (Skipped) return;
            Skipped = true;
            StartCoroutine(FadeMusic(0.8f));
        }
        IEnumerator FadeMusic(float time)
        {
            float v0 = music.volume;
            for (float t = 0; t < time; t += Time.unscaledDeltaTime) { music.volume = Mathf.Lerp(v0, 0f, t / time); voice.volume = music.volume; yield return null; }
            music.Stop(); voice.Stop();
        }

        /// The game has begun: let the music ring out, then tidy up.
        public void Finish()
        {
            Running = false; subShown = -1;
            StartCoroutine(FinishRun());
        }
        IEnumerator FinishRun()
        {
            float a0 = FadeAlpha; var c = fade ? fade.color : Color.white;
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { SetFade(c, Mathf.Lerp(a0, 0f, t / 0.5f)); yield return null; }
            SetFade(c, 0f);
            while (music.isPlaying || voice.isPlaying) yield return null;
            if (I == this) I = null;
            Destroy(gameObject);
        }
    }
}
