// Wickwood - the Lantern Journal screen (presentation only; data lives in WWJournal / WWJournalDatabase).
// An open felt scrapbook: four fabric tabs (My Journey, My Choices, My Encounters, My Discoveries),
// a list view (feature picture on the left page, scrollable cards on the right page) and a two-page memory view.
// Open: Journal button, J, or D-pad Up. Close: Close Journal, J, Esc / Start.  Prev/next: arrows, ← →, LB / RB.
// Built and wired by Wickwood > Journal > Build Everything (WWJournalBuild.cs); every reference is set there.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWJournalUI : MonoBehaviour
    {
        public enum Tab { Journey, Choices, Encounters, Discoveries }
        public static WWJournalUI I { get; private set; }

        [Header("Root (full-screen overlay)")]
        public GameObject root;

        [Header("Tabs: Journey, Choices, Encounters, Discoveries")]
        public Button[] tabButtons = new Button[4];

        [Header("Top")]
        public TMP_Text chapterText;
        public Button homeButton;

        [Header("Progress card")]
        public TMP_Text progressText;
        public RectTransform progressFill;      // anchorMax.x is set to the unlocked fraction

        [Header("Left page")]
        public GameObject leftList, leftDetail;
        public TMP_Text listTitle, listSubtitle;
        public GameObject featureGroup; public Image featureImage; public TMP_Text featureCaption; public Button featureButton;
        public GameObject emptyNote; public TMP_Text emptyText;
        public Image snapshot; public GameObject snapshotPlaceholder;
        public TMP_Text memoryNumber, memoryTitle, memoryChapter, memoryLocation;
        public Button backToList;

        [Header("Right page")]
        public GameObject rightList, rightDetail;
        public ScrollRect scroll; public RectTransform listContent; public GridLayoutGroup listGrid;
        public TMP_Text whatText, choiceText, nextText;
        public Image choicePill; public GameObject choiceStar;
        public RectTransform chipsRoot; public GameObject whoGroup; public TMP_Text whoEmpty;

        [Header("Bottom")]
        public Button prevButton, nextButton, closeButton;
        public TMP_Text counterText;

        [Header("Card prefabs")]
        public WWJournalCard journeyCard, choiceCard, encounterCard, discoveryCard;
        public WWJournalChip chipPrefab, miniPortraitPrefab;

        [Header("Look")]
        public Color[] tabColors = { new Color(0.98f, 0.80f, 0.45f), new Color(0.72f, 0.60f, 0.84f), new Color(0.66f, 0.80f, 0.52f), new Color(0.96f, 0.66f, 0.38f) };
        public Color choicePillColor = new Color(0.98f, 0.76f, 0.78f), noChoiceColor = new Color(0.88f, 0.86f, 0.82f);

        static readonly string[] TabTitles = { "My Journey", "My Choices", "My Encounters", "My Discoveries" };
        static readonly string[] TabSubtitles =
        {
            "Every memory, in the order it happened.",
            "The decisions I made, and what came next.",
            "The friends I met along the way.",
            "Clues, special objects and big moments.",
        };
        static readonly string[] TabEmpty =
        {
            "No memories yet!\nExplore Wickwood and talk to the people you meet.",
            "No choices yet.\nWhen you decide what to say or do, it will be kept here.",
            "No one met yet.\nSay hello to someone in Threadwell Green!",
            "Nothing discovered yet.\nLook closely: clues can hide anywhere.",
        };

        bool open, detail;
        Tab tab;
        Vector2[] tabBase;
        readonly List<WWMemory> items = new List<WWMemory>();      // memories shown in the current tab
        readonly List<string> people = new List<string>();         // encounters tab: character ids
        List<WWMemory> detailList = new List<WWMemory>();          // what prev / next walks through
        int detailIndex; string detailPerson;

        public bool IsOpen => open;

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            I = this;
            if (root) root.SetActive(false);
            tabBase = new Vector2[tabButtons.Length];
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (!tabButtons[i]) continue;
                int k = i; tabBase[i] = ((RectTransform)tabButtons[i].transform).anchoredPosition;
                tabButtons[i].onClick.AddListener(() => ShowTab((Tab)k));
            }
            if (homeButton) homeButton.onClick.AddListener(() => ShowTab(Tab.Journey));
            if (backToList) backToList.onClick.AddListener(() => ShowTab(tab));
            if (closeButton) closeButton.onClick.AddListener(Close);
            if (prevButton) prevButton.onClick.AddListener(() => Step(-1));
            if (nextButton) nextButton.onClick.AddListener(() => Step(1));
            if (featureButton) featureButton.onClick.AddListener(OpenFeature);
            WWJournal.Changed += OnJournalChanged;
        }
        void OnDestroy() { WWJournal.Changed -= OnJournalChanged; if (I == this) I = null; }
        void OnJournalChanged() { if (open) { if (detail) RefreshDetail(); else ShowTab(tab); RefreshFrame(); } }

        // ------------------------------------------------------------------ open / close
        public void Toggle() { if (open) Close(); else Open(); }

        public void Open()
        {
            if (open || WWUIState.AnyOpen) return;
            open = true; WWUIState.Push();
            root.SetActive(true);
            ShowTab(Tab.Journey);
        }

        public void Close()
        {
            if (!open) return;
            open = false; root.SetActive(false); WWUIState.Pop();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------------ tabs + list view
        public void ShowTab(Tab t)
        {
            tab = t; detail = false;
            leftList.SetActive(true); rightList.SetActive(true); leftDetail.SetActive(false); rightDetail.SetActive(false);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var rt = (RectTransform)tabButtons[i].transform; bool on = i == (int)t;
                rt.anchoredPosition = tabBase[i] + (on ? new Vector2(-10, 0) : Vector2.zero);
                rt.localScale = Vector3.one * (on ? 1.06f : 0.96f);
                var img = tabButtons[i].targetGraphic as Image; if (img) img.color = on ? tabColors[i] : Color.Lerp(tabColors[i], new Color(0.85f, 0.8f, 0.74f), 0.35f);
                if (on) rt.SetAsLastSibling();
            }
            listTitle.text = TabTitles[(int)t]; listSubtitle.text = TabSubtitles[(int)t];

            Collect();
            Clear(listContent);
            bool empty = t == Tab.Encounters ? people.Count == 0 : items.Count == 0;
            emptyNote.SetActive(empty); featureGroup.SetActive(!empty);
            emptyText.text = TabEmpty[(int)t];
            scroll.gameObject.SetActive(!empty);

            bool rows = t == Tab.Choices;
            listGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            listGrid.constraintCount = rows ? 1 : 2;
            listGrid.cellSize = rows ? new Vector2(600, 264) : new Vector2(286, 336);

            Button first = null;
            if (t == Tab.Encounters)
                for (int i = 0; i < people.Count; i++) { var b = MakeEncounterCard(people[i]); if (!first) first = b; }
            else
                for (int i = 0; i < items.Count; i++) { var b = MakeMemoryCard(t, items[i], i); if (!first) first = b; }

            // the latest thing in this tab gets a big picture on the left page
            if (!empty)
            {
                var latest = t == Tab.Encounters ? Latest(people[people.Count - 1]) : items[items.Count - 1];
                var who = t == Tab.Encounters ? WWJournal.Database?.Character(people[people.Count - 1]) : null;
                if (who != null && who.portrait) SetPicture(featureImage, who.portrait, true); else SetPhoto(featureImage, latest);
                featureCaption.text = t == Tab.Encounters ? "Last met:  <b>" + (who != null ? who.displayName : "") + "</b>" : "Latest:  <b>" + latest.title + "</b>";
            }
            scroll.verticalNormalizedPosition = 1f;
            counterText.text = empty ? "Nothing here yet" : CountLabel(t, t == Tab.Encounters ? people.Count : items.Count);
            prevButton.interactable = nextButton.interactable = !empty;
            RefreshFrame();
            Select(first ? first.gameObject : tabButtons[(int)t].gameObject);
        }

        static string CountLabel(Tab t, int n)
        {
            switch (t)
            {
                case Tab.Choices: return n + (n == 1 ? " choice" : " choices");
                case Tab.Encounters: return n + (n == 1 ? " friend" : " friends");
                case Tab.Discoveries: return n + (n == 1 ? " discovery" : " discoveries");
                default: return n + (n == 1 ? " memory" : " memories");
            }
        }

        void Collect()
        {
            items.Clear(); people.Clear();
            foreach (var m in WWJournal.All)
            {
                switch (tab)
                {
                    case Tab.Journey: items.Add(m); break;
                    case Tab.Choices: if (m.HasChoice) items.Add(m); break;
                    case Tab.Discoveries: if (m.category == WWMemoryCategory.Discovery || m.category == WWMemoryCategory.Milestone) items.Add(m); break;
                    case Tab.Encounters:
                        foreach (var c in m.characters)
                            if (c != null && !string.IsNullOrEmpty(c.characterId) && c.characterId != "mender" && !people.Contains(c.characterId)) people.Add(c.characterId);
                        break;
                }
            }
        }

        List<WWMemory> MemoriesWith(string person)
        {
            var l = new List<WWMemory>();
            foreach (var m in WWJournal.All) foreach (var c in m.characters) if (c.characterId == person) { l.Add(m); break; }
            return l;
        }
        WWMemory Latest(string person) { var l = MemoriesWith(person); return l.Count > 0 ? l[l.Count - 1] : null; }
        static string RoleOf(WWMemory m, string person) { if (m != null) foreach (var c in m.characters) if (c.characterId == person) return c.role; return ""; }

        Button MakeMemoryCard(Tab t, WWMemory m, int index)
        {
            var prefab = t == Tab.Choices ? choiceCard : t == Tab.Discoveries ? discoveryCard : journeyCard;
            var card = Instantiate(prefab, listContent);
            SetPhoto(card.picture, m);
            if (card.number) card.number.text = "#" + m.order;
            card.title.text = m.title;
            if (t == Tab.Choices)
            {
                card.line1.text = FirstSentence(m.description);
                card.line2.text = m.playerChoice;
                card.line3.text = "→  " + FirstSentence(m.outcome);
                if (card.chips) foreach (var c in m.characters) AddMini(card.chips, c.characterId);
            }
            else if (t == Tab.Discoveries) { card.line1.text = m.location; card.line2.text = FirstSentence(m.description); }
            else { card.line1.text = m.chapter; card.line2.text = m.location; }
            card.button.onClick.AddListener(() => OpenDetail(items, index, null));
            return card.button;
        }

        Button MakeEncounterCard(string person)
        {
            var who = WWJournal.Database ? WWJournal.Database.Character(person) : null;
            var mem = MemoriesWith(person);
            var card = Instantiate(encounterCard, listContent);
            SetPicture(card.picture, who != null ? who.portrait : null);
            card.title.text = who != null ? who.displayName : person;
            card.line1.text = "First met:  " + (mem.Count > 0 ? mem[0].title : "");
            card.line2.text = mem.Count + (mem.Count == 1 ? " moment together" : " moments together");
            card.line3.text = RoleOf(mem.Count > 0 ? mem[mem.Count - 1] : null, person);
            card.button.onClick.AddListener(() => OpenDetail(mem, 0, person));
            return card.button;
        }

        void OpenFeature()
        {
            if (tab == Tab.Encounters) { if (people.Count > 0) { var p = people[people.Count - 1]; var l = MemoriesWith(p); OpenDetail(l, 0, p); } }
            else if (items.Count > 0) OpenDetail(items, items.Count - 1, null);
        }

        // ------------------------------------------------------------------ memory detail (the two pages)
        void OpenDetail(List<WWMemory> list, int index, string person)
        {
            if (list == null || list.Count == 0) return;
            detailList = new List<WWMemory>(list); detailIndex = Mathf.Clamp(index, 0, list.Count - 1); detailPerson = person;
            detail = true;
            leftList.SetActive(false); rightList.SetActive(false); leftDetail.SetActive(true); rightDetail.SetActive(true);
            RefreshDetail();
            Select(nextButton.interactable ? nextButton.gameObject : backToList.gameObject);
        }

        void Step(int d)
        {
            if (!detail)
            {   // in the list, the arrows page through the cards
                float page = Mathf.Clamp01(scroll.viewport.rect.height / Mathf.Max(1f, listContent.rect.height - scroll.viewport.rect.height));
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - d * page);
                return;
            }
            int n = detailIndex + d; if (n < 0 || n >= detailList.Count) return;
            detailIndex = n; RefreshDetail();
        }

        void RefreshDetail()
        {
            if (detailList.Count == 0) { ShowTab(tab); return; }
            var m = detailList[detailIndex];
            // left page: the snapshot and its caption
            bool hasPic = SetPhoto(snapshot, m); snapshotPlaceholder.SetActive(!hasPic);
            memoryNumber.text = "Memory #" + m.order;
            memoryTitle.text = "– " + m.title + " –";
            memoryChapter.text = m.chapter; memoryLocation.text = m.location;
            // right page: what happened, my choice, who was there, what happened next
            whatText.text = m.description;
            bool hasChoice = m.HasChoice;
            choiceText.text = hasChoice ? m.playerChoice : "Just noticing and listening.";
            choiceText.fontStyle = hasChoice ? FontStyles.Normal : FontStyles.Italic;
            choicePill.color = hasChoice ? choicePillColor : noChoiceColor; choiceStar.SetActive(hasChoice);
            Clear(chipsRoot);
            int shown = 0;
            foreach (var c in m.characters) { if (shown >= 3) break; if (AddChip(c)) shown++; }
            whoEmpty.gameObject.SetActive(shown == 0);
            nextText.text = string.IsNullOrEmpty(m.outcome) ? "We'll see…" : m.outcome;
            // bottom bar
            string who = detailPerson != null && WWJournal.Database && WWJournal.Database.Character(detailPerson) != null ? WWJournal.Database.Character(detailPerson).displayName : null;
            string noun = tab == Tab.Choices ? "Choice" : tab == Tab.Discoveries ? "Discovery" : tab == Tab.Encounters ? (who ?? "Moment") : "Memory";
            counterText.text = noun + " " + (detailIndex + 1) + " of " + detailList.Count;
            prevButton.interactable = detailIndex > 0; nextButton.interactable = detailIndex < detailList.Count - 1;
        }

        bool AddChip(WWMemoryCharacter c)
        {
            var who = WWJournal.Database ? WWJournal.Database.Character(c.characterId) : null;
            if (who == null) return false;
            var chip = Instantiate(chipPrefab, chipsRoot);
            SetPicture(chip.portrait, who.portrait); chip.nameText.text = who.displayName; chip.roleText.text = c.role;
            return true;
        }
        void AddMini(RectTransform parent, string id)
        {
            var who = WWJournal.Database ? WWJournal.Database.Character(id) : null;
            if (who == null || id == "mender" || parent.childCount >= 3) return;
            var chip = Instantiate(miniPortraitPrefab, parent); SetPicture(chip.portrait, who.portrait);
        }

        // ------------------------------------------------------------------ frame: chapter + progress
        void RefreshFrame()
        {
            var all = WWJournal.All;
            chapterText.text = all.Count > 0 ? all[all.Count - 1].chapter : "Glow One • Threadwell Green";
            int n = WWJournal.Count, total = WWJournal.Total;
            progressText.text = n + " / " + total;
            progressFill.anchorMax = new Vector2(total > 0 ? Mathf.Clamp01(n / (float)total) : 0f, 1f);
        }

        // ------------------------------------------------------------------ helpers
        static Sprite Snap(WWMemory m) => m != null && WWJournal.Database ? WWJournal.Database.Snapshot(m.snapshot) : null;

        static void SetPicture(Image img, Sprite s, bool whole = false)
        {
            if (!img) return;
            img.sprite = s; img.enabled = s != null;
            var fit = img.GetComponent<AspectRatioFitter>();
            if (fit && s)
            {   // snapshots fill the frame; portraits are shown whole so faces aren't cropped
                fit.aspectMode = whole ? AspectRatioFitter.AspectMode.FitInParent : AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = s.rect.width / Mathf.Max(1f, s.rect.height);
            }
        }

        /// The memory's snapshot, or (for memories without one) the portrait of the first friend in it.
        static bool SetPhoto(Image img, WWMemory m)
        {
            var s = Snap(m);
            if (s) { SetPicture(img, s); return true; }
            Sprite p = null;
            if (m != null && WWJournal.Database)
                foreach (var c in m.characters)
                {
                    if (c == null || c.characterId == "mender") continue;
                    var who = WWJournal.Database.Character(c.characterId);
                    if (who != null && who.portrait) { p = who.portrait; break; }
                }
            SetPicture(img, p, true);
            return p != null;
        }

        static string FirstSentence(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            int i = s.IndexOfAny(new[] { '.', '!', '?' });
            return i > 0 && i < s.Length - 1 ? s.Substring(0, i + 1) : s;
        }

        /// Removes old cards straight away (Destroy only happens at the end of the frame, so detach first).
        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i); c.SetParent(null, false); Destroy(c.gameObject); }
        }

        static void Select(GameObject go) { if (EventSystem.current) EventSystem.current.SetSelectedGameObject(go); }

        void Update()
        {
            var inp = WWInput.I; if (inp == null) return;
            if (!open)
            {
                if (inp.Journal.WasPressedThisFrame() && !WWUIState.AnyOpen && !WWUIState.JustClosed) Open();
                return;
            }
            var kb = Keyboard.current; var gp = Gamepad.current;
            // close: J, Esc / Start or B (not D-pad Up, which moves between buttons while the book is open)
            if ((kb != null && kb.jKey.wasPressedThisFrame) || inp.Pause.WasPressedThisFrame() || (gp != null && gp.buttonEast.wasPressedThisFrame)) { Close(); return; }
            bool left = inp.ZoomOut.WasPressedThisFrame() || (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame));
            bool right = inp.ZoomIn.WasPressedThisFrame() || (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame));
            if (detail && left) Step(-1); else if (detail && right) Step(1);
            if (kb != null && kb.backspaceKey.wasPressedThisFrame && detail) ShowTab(tab);
        }
    }
}
