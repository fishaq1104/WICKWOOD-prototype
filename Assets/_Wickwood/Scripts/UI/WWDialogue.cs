// Wickwood - storybook dialogue box: speaker portrait + name tag, typewriter text, up to three choices.
// Advance with E / Enter / Space / A / click / tap. Choices with mouse, touch, gamepad or keys 1-3.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWDialogue : MonoBehaviour
    {
        [System.Serializable] public class Portrait { public string speaker; public Sprite sprite; }
        public static WWDialogue I { get; private set; }

        public GameObject root;
        public GameObject portraitGroup, nameTag;
        public Image portraitImage;
        public TMP_Text nameText, bodyText;
        public RectTransform continueMark, bodyRect;
        public GameObject choicesRoot;
        public Button[] choiceButtons;
        public TMP_Text[] choiceTexts;
        public List<Portrait> portraits = new List<Portrait>();
        public float charsPerSecond = 48f;

        readonly List<WWStep> queue = new List<WWStep>();
        int idx, startFrame; float shown; bool typing, choosing, playing; WWStep current;
        System.Action onDone; Vector2 contBase, bodyWithPortrait, bodyFull;

        public bool Playing => playing;

        void Awake()
        {
            I = this;
            if (root) root.SetActive(false);
            if (continueMark) contBase = continueMark.anchoredPosition;
            if (bodyRect) { bodyWithPortrait = bodyRect.offsetMin; bodyFull = new Vector2(70, bodyRect.offsetMin.y); }
            for (int i = 0; i < choiceButtons.Length; i++) { int k = i; choiceButtons[i].onClick.AddListener(() => Pick(k)); }
        }

        public void Narrate(string text) { Play(new WWConv().Say(null, text)); }

        public void Play(WWConv conv, System.Action done = null)
        {
            if (conv == null || conv.steps.Count == 0) return;
            if (!playing) WWJournal.NoteConversationStart();
            queue.Clear(); queue.AddRange(conv.steps); idx = 0; onDone = done;
            if (!playing) { playing = true; WWUIState.Push(); }
            root.SetActive(true); startFrame = Time.frameCount;
            Next();
        }

        void Next()
        {
            choosing = false; if (choicesRoot) choicesRoot.SetActive(false);
            while (idx < queue.Count)
            {
                var s = queue[idx++];
                if (s.action != null) { s.action(); continue; }
                if (s.options != null) { ShowChoices(s); return; }
                ShowLine(s); return;
            }
            Close();
        }

        void ShowLine(WWStep s)
        {
            current = s;
            bool hasWho = !string.IsNullOrEmpty(s.who);
            Sprite pic = null; if (hasWho) foreach (var p in portraits) if (p.speaker == s.who) { pic = p.sprite; break; }
            if (portraitGroup) portraitGroup.SetActive(pic != null);
            if (portraitImage) portraitImage.sprite = pic;
            if (nameTag) nameTag.SetActive(hasWho);
            if (nameText) nameText.text = s.who;
            if (hasWho) WWProgress.MeetSpeaker(s.who); // Friends of Wickwood: anyone who speaks has been met
            if (bodyRect) bodyRect.offsetMin = pic != null ? bodyWithPortrait : bodyFull;
            bodyText.text = hasWho ? "“" == s.text.Substring(0, 1) ? s.text : s.text : s.text;
            bodyText.maxVisibleCharacters = 0; bodyText.ForceMeshUpdate();
            shown = 0; typing = true;
        }

        void ShowChoices(WWStep s)
        {
            choosing = true; current = s;
            if (continueMark) continueMark.gameObject.SetActive(false);
            choicesRoot.SetActive(true);
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                bool on = i < s.options.Length;
                choiceButtons[i].gameObject.SetActive(on);
                if (on) choiceTexts[i].text = s.options[i].label;
            }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(choiceButtons[0].gameObject);
            startFrame = Time.frameCount;
        }

        void Pick(int i)
        {
            if (!choosing || current?.options == null || i >= current.options.Length) return;
            var o = current.options[i];
            WWJournal.NoteChoice(o.label);
            o.effect?.Invoke();
            queue.InsertRange(idx, o.then);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Next();
        }

        void Close()
        {
            playing = false; root.SetActive(false); WWUIState.Pop();
            var d = onDone; onDone = null; d?.Invoke();
        }

        bool AdvancePressed()
        {
            if (Time.frameCount - startFrame < 2) return false;
            var inp = WWInput.I;
            if (inp != null && (inp.Interact.WasPressedThisFrame() || inp.Jump.WasPressedThisFrame())) return true;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;
            return false;
        }

        void Update()
        {
            if (!playing) return;
            if (choosing)
            {
                var kb = Keyboard.current;
                if (kb != null && Time.frameCount - startFrame > 1)
                {
                    if (kb.digit1Key.wasPressedThisFrame) Pick(0);
                    else if (kb.digit2Key.wasPressedThisFrame) Pick(1);
                    else if (kb.digit3Key.wasPressedThisFrame) Pick(2);
                }
                return;
            }
            int total = bodyText.textInfo.characterCount;
            if (typing)
            {
                shown += Time.unscaledDeltaTime * charsPerSecond;
                bodyText.maxVisibleCharacters = Mathf.Min(total, (int)shown);
                if (shown >= total) typing = false;
            }
            if (continueMark)
            {
                continueMark.gameObject.SetActive(!typing);
                continueMark.anchoredPosition = contBase + Vector2.up * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 8f;
            }
            if (AdvancePressed())
            {
                if (typing) { typing = false; shown = total; bodyText.maxVisibleCharacters = total; }
                else Next();
            }
        }
    }
}
