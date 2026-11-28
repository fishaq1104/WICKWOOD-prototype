// Wickwood - in-game HUD: area name card, location banner, interaction prompt, message popup,
// control hints that match the device in use, and on-screen touch controls.
using TMPro;
using UnityEngine;

namespace Wickwood
{
    public class WWHud : MonoBehaviour
    {
        public Transform player;
        [Header("Area card (top-left)")]
        public TMP_Text areaText;
        [Header("Banner (top-centre)")]
        public CanvasGroup banner;
        public TMP_Text bannerTitle, bannerSub;
        [Header("Prompt / message")]
        public CanvasGroup prompt;
        public TMP_Text promptText;
        public CanvasGroup messageBox;
        public TMP_Text messageText;
        [Header("Hints + touch controls")]
        public TMP_Text hintText;
        public GameObject touchControls;
        public bool forceTouchControls = false;
        [Header("Clue notice + top-right buttons")]
        public CanvasGroup toast;
        public TMP_Text toastTitle, toastText;
        public UnityEngine.UI.Image toastIcon;
        public Sprite talkIcon, tickIcon;
        public TMP_Text mapKey, caseKey, pauseKey, caseCount;
        public TMP_Text journalKey;
        public Sprite journalIcon;
        public TMP_Text friendsKey;
        public Sprite friendsIcon, mapIcon;
        [Header("Hide the HUD behind full-screen menus")]
        [Tooltip("The HUD pieces (cards, buttons, notices, hints). Faded out while any screen below is showing.")]
        public CanvasGroup chrome;
        [Tooltip("Roots of the full-screen menus: case board, map, journal, friends, pause.")]
        public GameObject[] screens = new GameObject[0];
        float toastTimer; readonly System.Collections.Generic.Queue<(string, string, Sprite)> toasts = new System.Collections.Generic.Queue<(string, string, Sprite)>();

        public static WWHud I { get; private set; }
        WWPlayerController playerCtl;
        string hintOverride;

        void Awake() { I = this; }
        /// Shows a notice card (top-right), e.g. "Your adventure begins!".
        public void Toast(string title, string text, Sprite icon) { toasts.Enqueue((title, text, icon)); }
        /// Replaces the control hints at the bottom (null = back to the normal hints).
        public void SetHint(string text) { hintOverride = text; RefreshDevice(); }

        WWZone current; float bannerTimer, msgTimer, zoneCheck;
        WWInteractable nearest;

        void Start()
        {
            if (WWInput.I != null) WWInput.I.DeviceChanged += _ => RefreshDevice();
            WWSettings.Changed += RefreshDevice;
            RefreshDevice();
            SetAlpha(banner, 0); SetAlpha(prompt, 0); SetAlpha(messageBox, 0); SetAlpha(toast, 0);
            WWStory.FlagSet += OnFlag; UpdateCount();
            WWJournal.Recorded += OnMemory;
            WWProgress.Met += OnMet; WWProgress.Visited += OnVisited;
        }

        void OnFlag(string f)
        {
            var clue = WWStory.FindClue(f);
            if (clue.HasValue) toasts.Enqueue(("New clue found!", clue.Value.title, WWCaseBoard.I ? WWCaseBoard.I.IconFor(f) : null));

            else if (f == WWGlowOne.MetEveryone) toasts.Enqueue(("You met everyone!", "Threadwell Green is happy to know you", tickIcon));
            if ((clue.HasValue || f.EndsWith("ConversationComplete")) && WWStory.CaseReady) { toasts.Enqueue(("Every clue found!", "Open your Case Board", tickIcon)); WWStory.Set("AllCluesFound"); }
            UpdateCount();
        }

        void OnMemory(WWMemory m) { toasts.Enqueue(("New memory in your Journal!", m.title, journalIcon)); }
        void OnMet(string id)
        {
            var c = WWJournal.Database ? WWJournal.Database.Character(id) : null;
            if (c != null && id != "mender") toasts.Enqueue(("New friend!", c.displayName, c.portrait ? c.portrait : friendsIcon));
        }
        void OnVisited(string id)
        {
            var p = WWJournal.Database ? WWJournal.Database.Place(id) : null;
            if (p != null) toasts.Enqueue(("New place on your map!", p.displayName, mapIcon));
        }

        void UpdateCount() { if (caseCount) caseCount.text = (WWStory.CluesFound + WWStory.TalksDone) + "/10"; }

        void RefreshDevice()
        {
            var d = WWInput.I != null ? WWInput.I.LastDevice : WWDevice.KeyboardMouse;
            bool touch = forceTouchControls || WWSettings.TouchControls || d == WWDevice.Touch || (Application.isMobilePlatform && d != WWDevice.Gamepad);
            if (touchControls) touchControls.SetActive(touch);
            if (hintText && hintOverride != null) hintText.text = hintOverride;
            else if (hintText)
                hintText.text = d == WWDevice.Gamepad ? "Left stick to walk  •  Right stick to look  •  LB / RB to zoom  •  A to jump"
                              : touch ? "Joystick to walk  •  Drag to look around  •  Pinch to zoom"
                              : "WASD to walk  •  Drag to look  •  Space to jump  •  E to talk  •  M map  •  C case board  •  J journal  •  F friends";
            if (mapKey) mapKey.text = d == WWDevice.Gamepad ? "Select" : touch ? "" : "M";
            if (caseKey) caseKey.text = d == WWDevice.Gamepad ? "Y" : touch ? "" : "C";
            if (pauseKey) pauseKey.text = d == WWDevice.Gamepad ? "Start" : touch ? "" : "Esc";
            if (journalKey) journalKey.text = d == WWDevice.Gamepad ? "D-Up" : touch ? "" : "J";
            if (friendsKey) friendsKey.text = d == WWDevice.Gamepad ? "D-Right" : touch ? "" : "F";
        }

        void OnDestroy() { if (I == this) I = null; WWSettings.Changed -= RefreshDevice; WWStory.FlagSet -= OnFlag; WWJournal.Recorded -= OnMemory; WWProgress.Met -= OnMet; WWProgress.Visited -= OnVisited; }

        string InteractKey()
        {
            var d = WWInput.I != null ? WWInput.I.LastDevice : WWDevice.KeyboardMouse;
            return d == WWDevice.Gamepad ? "X" : d == WWDevice.Touch ? "●" : "E";
        }

        void Update()
        {
            if (chrome)
            {
                bool menu = false; foreach (var s in screens) if (s && s.activeInHierarchy) { menu = true; break; }
                chrome.alpha = menu ? 0f : 1f; chrome.blocksRaycasts = chrome.interactable = !menu;
            }
            if (player == null) return;
            Vector3 p = player.position;

            // ---- areas
            zoneCheck -= Time.deltaTime;
            if (zoneCheck <= 0)
            {
                zoneCheck = 0.25f;
                WWZone best = null;
                foreach (var z in WWZone.All)
                {
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(z.transform.position.x, z.transform.position.z));
                    if (d <= z.radius && (best == null || z.priority > best.priority || (z.priority == best.priority && z.radius < best.radius))) best = z;
                }
                if (best != current && best != null)
                {
                    current = best;
                    if (areaText) areaText.text = best.displayName;
                    if (bannerTitle) bannerTitle.text = best.displayName;
                    if (bannerSub) bannerSub.text = best.description;
                    bannerTimer = 3.2f;
                }
                else if (best == null) current = null;
            }
            bannerTimer -= Time.deltaTime;
            SetAlpha(banner, Mathf.MoveTowards(banner ? banner.alpha : 0, bannerTimer > 0 ? 1 : 0, Time.deltaTime * 2.5f));

            // ---- clue notices
            toastTimer -= Time.deltaTime;
            if (toastTimer <= -0.4f && toasts.Count > 0)
            {
                var (t1, t2, ic) = toasts.Dequeue(); toastTimer = 3.2f;
                if (toastTitle) toastTitle.text = t1; if (toastText) toastText.text = t2;
                if (toastIcon) { toastIcon.sprite = ic; toastIcon.enabled = ic != null; }
            }
            SetAlpha(toast, Mathf.MoveTowards(toast ? toast.alpha : 0, toastTimer > 0 ? 1 : 0, Time.deltaTime * 4f));

            // ---- interactables (not while the dialogue, map or case board is open)
            nearest = null; float bestD = float.MaxValue;
            if (!playerCtl) playerCtl = player.GetComponent<WWPlayerController>();
            bool busy = WWUIState.AnyOpen || WWUIState.JustClosed || (playerCtl && playerCtl.InputLocked); // no "Go inside" during the home intro
            if (!busy)
            foreach (var it in WWInteractable.All)
            {
                if (!it.Available) continue;
                float d = Vector3.Distance(p, it.transform.position);
                if (d < it.radius && d < bestD) { bestD = d; nearest = it; }
            }
            if (nearest != null && promptText) promptText.text = "<b>" + InteractKey() + "</b>   " + nearest.prompt;
            SetAlpha(prompt, Mathf.MoveTowards(prompt ? prompt.alpha : 0, nearest != null ? 1 : 0, Time.deltaTime * 6f));
            if (nearest != null && Time.timeScale > 0f && WWInput.I != null && WWInput.I.Interact.WasPressedThisFrame()) Use(nearest);

            // the message box waits while a conversation is on screen (so the two never overlap), then shows for its full time
            bool talking = WWDialogue.I && WWDialogue.I.Playing;
            if (!talking) msgTimer -= Time.deltaTime;
            SetAlpha(messageBox, Mathf.MoveTowards(messageBox ? messageBox.alpha : 0, msgTimer > 0 && !talking ? 1 : 0, Time.deltaTime * (talking ? 12f : 3f)));
        }

        /// Talk / read / look: story scenes and messages open in the dialogue box.
        public void Use(WWInteractable it)
        {
            var talk = it.GetComponent<WWTalk>();
            string msg = it.Interact();
            var conv = talk ? WWGlowOne.Get(talk.id) : null;
            if (conv != null && WWDialogue.I) { WWDialogue.I.Play(conv); return; }
            if (!string.IsNullOrEmpty(msg) && WWDialogue.I) { WWDialogue.I.Narrate(msg); return; }
            Show(msg);
        }

        /// A line from a friend in the message box, shown a little longer (Wick telling the Mender who to visit next).
        public void Say(string who, string line)
        {
            if (string.IsNullOrEmpty(line) || messageText == null) return;
            messageText.text = "<color=#844C61><b>" + who + ":</b></color>  " + line; msgTimer = 5.5f;
        }

        public void Show(string msg)
        {
            if (string.IsNullOrEmpty(msg) || messageText == null) return;
            messageText.text = msg; msgTimer = 3.5f;
        }

        static void SetAlpha(CanvasGroup g, float a) { if (g) { g.alpha = a; g.blocksRaycasts = false; g.interactable = false; } }
    }
}
