// Wickwood - the Case Board: six clue cards pinned round "What happened to Big Sun?", threads to each clue found,
// and the four people to talk to. Opens with C / Tab / gamepad Y or the board button.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWCaseBoard : MonoBehaviour
    {
        public static WWCaseBoard I { get; private set; }
        public GameObject root;
        public Image[] cardIcons; public TMP_Text[] cardTitles, cardTexts; public CanvasGroup[] cardGroups; public RectTransform[] cards, threads;
        public RectTransform center; public Image centerIcon; public TMP_Text centerTitle, centerSub;
        public Image[] talkTicks; public CanvasGroup[] talkGroups;
        public Sprite question, tick; public Sprite[] clueSprites;
        public Button continueButton;
        bool open;

        void Awake() { I = this; if (root) root.SetActive(false); if (continueButton) continueButton.onClick.AddListener(Close); }

        public Sprite IconFor(string id) { for (int i = 0; i < WWStory.Clues.Length; i++) if (WWStory.Clues[i].id == id && i < clueSprites.Length) return clueSprites[i]; return null; }

        public void Toggle() { if (open) Close(); else Open(); }
        public void Open()
        {
            if (open || (WWUIState.AnyOpen)) return;
            open = true; WWUIState.Push(); root.SetActive(true); Refresh();
            if (WWStory.CaseReady) WWStory.Set("CaseBoardComplete");
            if (EventSystem.current && continueButton) EventSystem.current.SetSelectedGameObject(continueButton.gameObject);
        }
        public void Close() { if (!open) return; open = false; root.SetActive(false); WWUIState.Pop(); }

        void Refresh()
        {
            for (int i = 0; i < WWStory.Clues.Length && i < cards.Length; i++)
            {
                var c = WWStory.Clues[i]; bool f = WWStory.Has(c.id);
                cardIcons[i].sprite = f ? clueSprites[i] : question;
                cardTitles[i].text = f ? c.title : "???";
                cardTexts[i].text = f ? c.text : "Not found yet";
                cardGroups[i].alpha = f ? 1f : 0.62f;
                var t = threads[i]; t.gameObject.SetActive(f);
                if (f)
                {
                    Vector2 a = cards[i].anchoredPosition, b = center.anchoredPosition, d = b - a;
                    t.anchoredPosition = a; t.sizeDelta = new Vector2(d.magnitude, 5f);
                    t.localEulerAngles = new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                }
            }
            for (int i = 0; i < WWStory.Talks.Length && i < talkTicks.Length; i++)
            {
                bool done = WWStory.Has(WWStory.Talks[i] + "ConversationComplete");
                talkTicks[i].enabled = done; talkGroups[i].alpha = done ? 1f : 0.6f;
            }
            bool ready = WWStory.CaseReady;
            centerIcon.sprite = ready ? tick : question;
            centerTitle.text = ready ? "Now we understand!" : "What happened to Big Sun?";
            centerSub.text = ready ? "The clues and conversations fit together. Talk to Wick at Big Sun."
                                   : "Clues " + WWStory.CluesFound + " / 6     Talks " + WWStory.TalksDone + " / 4";
        }

        void Update()
        {
            var inp = WWInput.I; if (inp == null) return;
            if (open && (inp.Pause.WasPressedThisFrame() || inp.CaseBoard.WasPressedThisFrame())) { Close(); return; }
            if (!open && inp.CaseBoard.WasPressedThisFrame() && !WWUIState.AnyOpen && !WWUIState.JustClosed) Open();
        }
    }
}
