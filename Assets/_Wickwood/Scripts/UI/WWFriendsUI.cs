// Wickwood - "Friends of Wickwood": the felt scrapbook of everyone and everything the Mender has met.
// Four fabric tabs: Characters, Relationships, Locations, Collections. The left page is a 3 x 3 grid
// (unknown entries show a "?" and a padlock); the right page shows the chosen entry.
// Data: characters + places come from WWJournalDatabase (Resources/WickwoodJournalDB), "met" / "visited" from
// WWProgress, memories from WWJournal, clues and relationships from WWStory. Nothing here is hard-coded per character.
// Open: Friends button, F, or D-pad Right.  Close: Close button, F, Esc / Start, B.  Pages: arrows or LB / RB.
// Built and wired by Wickwood > Friends > Build Everything (WWFriendsBuild.cs).
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWFriendsUI : MonoBehaviour
    {
        public enum Tab { Characters, Relationships, Locations, Collections }
        public static WWFriendsUI I { get; private set; }

        [Header("Root (full-screen overlay)")]
        public GameObject root;
        [Header("Tabs: Characters, Relationships, Locations, Collections")]
        public Button[] tabButtons = new Button[4];
        public Color[] tabColors = { new Color(0.98f, 0.80f, 0.45f), new Color(0.72f, 0.60f, 0.84f), new Color(0.66f, 0.80f, 0.52f), new Color(0.96f, 0.66f, 0.38f) };

        [Header("Top")]
        public TMP_Text titleText, subtitleText, chapterText;
        public Button homeButton, closeButton;

        [Header("Left page: grid")]
        public WWFriendSlot[] slots = new WWFriendSlot[9];
        public Button prevPage, nextPage; public TMP_Text pageText;
        public Sprite questionSprite;

        [Header("Right page: details")]
        public GameObject detailGroup, lockedGroup;
        public TMP_Text detailName, tagline, description, sectionTitle, footerLabel, footerStatus;
        public Image picture, polaroid; public GameObject polaroidGroup;
        public TMP_Text[] traits = new TMP_Text[3];
        public TMP_Text[] bullets = new TMP_Text[3];
        public Image[] leaves = new Image[4];
        public TMP_Text lockedTitle, lockedText;
        public Color leafOn = Color.white, leafOff = new Color(0.78f, 0.7f, 0.6f, 0.45f);

        static readonly string[] Titles = { "Friends of Wickwood", "Our Friendships", "Places of Wickwood", "My Collection" };
        static readonly string[] Subtitles = { "Meet the kind residents of our world!", "See how you and your friends get along", "Every corner of Wickwood you have explored", "Clues and treasures you have found" };
        static readonly string[] LevelNames = { "Not met yet", "Finding our way", "Getting to know", "Good friends", "Best of friends" };

        class Entry { public string id, name; public Sprite pic; public bool unlocked, icon; }
        readonly List<Entry> entries = new List<Entry>();
        Tab tab; int page, selected = -1; bool open; Vector2[] tabBase;

        public bool IsOpen => open;
        static WWJournalDatabase Db => WWJournal.Database;

        // ------------------------------------------------------------------ setup
        void Awake()
        {
            I = this;
            if (root) root.SetActive(false);
            tabBase = new Vector2[tabButtons.Length];
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (!tabButtons[i]) continue; int k = i;
                tabBase[i] = ((RectTransform)tabButtons[i].transform).anchoredPosition;
                tabButtons[i].onClick.AddListener(() => ShowTab((Tab)k));
            }
            for (int i = 0; i < slots.Length; i++) { if (!slots[i]) continue; int k = i; slots[i].button.onClick.AddListener(() => Select(page * slots.Length + k)); }
            if (homeButton) homeButton.onClick.AddListener(() => ShowTab(Tab.Characters));
            if (closeButton) closeButton.onClick.AddListener(Close);
            if (prevPage) prevPage.onClick.AddListener(() => Page(-1));
            if (nextPage) nextPage.onClick.AddListener(() => Page(1));
            WWProgress.Changed += OnChanged; WWJournal.Changed += OnChanged;
        }
        void OnDestroy() { WWProgress.Changed -= OnChanged; WWJournal.Changed -= OnChanged; if (I == this) I = null; }
        void OnChanged() { if (open) Refresh(); }

        // ------------------------------------------------------------------ open / close
        public void Toggle() { if (open) Close(); else Open(); }
        public void Open()
        {
            if (open || WWUIState.AnyOpen) return;
            open = true; WWUIState.Push(); root.SetActive(true);
            ShowTab(Tab.Characters);
        }
        public void Close()
        {
            if (!open) return;
            open = false; root.SetActive(false); WWUIState.Pop();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        // ------------------------------------------------------------------ tabs + grid
        public void ShowTab(Tab t)
        {
            tab = t; page = 0; selected = -1;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var rt = (RectTransform)tabButtons[i].transform; bool on = i == (int)t;
                rt.anchoredPosition = tabBase[i] + (on ? new Vector2(30, 0) : Vector2.zero);
                rt.localScale = Vector3.one * (on ? 1.06f : 0.96f);
                var img = tabButtons[i].targetGraphic as Image; if (img) img.color = on ? tabColors[i] : Color.Lerp(tabColors[i], new Color(0.85f, 0.8f, 0.74f), 0.35f);
                if (on) rt.SetAsLastSibling();
            }
            titleText.text = Titles[(int)t]; subtitleText.text = Subtitles[(int)t];
            Refresh();
            // start on the first thing the player knows about
            int first = entries.FindIndex(e => e.unlocked); Select(first >= 0 ? first : 0);
            if (EventSystem.current && slots.Length > 0 && slots[0]) EventSystem.current.SetSelectedGameObject(slots[Mathf.Max(0, selected - page * slots.Length)].button.gameObject);
        }

        void Refresh()
        {
            Collect();
            int pages = Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)slots.Length));
            page = Mathf.Clamp(page, 0, pages - 1);
            for (int i = 0; i < slots.Length; i++)
            {
                var s = slots[i]; int idx = page * slots.Length + i; bool has = idx < entries.Count;
                s.gameObject.SetActive(has); if (!has) continue;
                var e = entries[idx];
                s.nameText.text = e.unlocked ? e.name : "???";
                SetPicture(s.picture, e.unlocked ? e.pic : null, e.icon);
                s.locked.SetActive(!e.unlocked); s.tick.SetActive(e.unlocked && tab != Tab.Relationships);
                s.selected.SetActive(idx == selected);
                int lv = tab == Tab.Relationships && e.unlocked ? Level(Db ? Db.Character(e.id) : null) : 0;
                if (s.leafPill) s.leafPill.SetActive(tab == Tab.Relationships && e.unlocked);
                for (int k = 0; k < s.leaves.Length; k++) s.leaves[k].color = k < lv ? leafOn : leafOff;
            }
            pageText.text = "Page " + (page + 1) + " / " + pages;
            prevPage.interactable = page > 0; nextPage.interactable = page < pages - 1;
            chapterText.text = WWJournal.All.Count > 0 ? WWJournal.All[WWJournal.All.Count - 1].chapter : "Glow One • Threadwell Green";
            if (selected >= 0 && selected < entries.Count) Fill(entries[selected]);
        }

        void Page(int d) { page += d; Refresh(); }

        void Select(int index)
        {
            if (index < 0 || index >= entries.Count) { detailGroup.SetActive(false); lockedGroup.SetActive(false); return; }
            selected = index; page = index / slots.Length;
            Refresh();
        }

        void Collect()
        {
            entries.Clear();
            var db = Db; if (!db) return;
            switch (tab)
            {
                case Tab.Characters:
                case Tab.Relationships:
                    foreach (var c in db.characters)
                    {
                        if (c.id == "mender") continue; // that's the player
                        if (tab == Tab.Relationships && c.companion) continue;
                        entries.Add(new Entry { id = c.id, name = c.displayName, pic = c.portrait, unlocked = Known(c) });
                    }
                    break;
                case Tab.Locations:
                    foreach (var p in db.places) entries.Add(new Entry { id = p.id, name = p.displayName, pic = db.Snapshot(p.snapshot), unlocked = WWProgress.HasVisited(p.id) });
                    break;
                case Tab.Collections:
                    foreach (var c in WWStory.Clues) entries.Add(new Entry { id = c.id, name = c.title, pic = ClueIcon(c.icon), unlocked = Found(c.id), icon = true });
                    break;
            }
        }

        // ------------------------------------------------------------------ right page
        void Fill(Entry e)
        {
            detailGroup.SetActive(e.unlocked); lockedGroup.SetActive(!e.unlocked);
            if (!e.unlocked)
            {
                lockedTitle.text = "???";
                lockedText.text = tab == Tab.Locations ? "You haven't found this place yet.\nExplore the World Map to discover it!"
                                : tab == Tab.Collections ? "This clue is still hidden.\nLook closely and talk to everyone!"
                                : "You haven't met this friend yet.\nKeep exploring Wickwood!";
                return;
            }
            detailName.text = e.name;
            SetPicture(picture, e.pic, e.icon);
            var lines = new List<string>(); Sprite snap = null; string[] tr = { "", "", "" };
            switch (tab)
            {
                case Tab.Characters:
                {
                    var c = Db.Character(e.id); var mem = MemoriesWith(e.id);
                    tagline.text = c.tagline; description.text = c.bio;
                    for (int i = 0; i < 3; i++) tr[i] = c.traits != null && i < c.traits.Length ? c.traits[i] : "";
                    sectionTitle.text = "Our Journey Together";
                    for (int i = 0; i < mem.Count && lines.Count < 3; i++) lines.Add(i == 0 ? "First met: " + mem[i].title : mem[i].title);
                    if (lines.Count == 0) lines.Add(c.companion ? "Right beside me from the very start!" : "We've only just met!");
                    snap = Latest(mem);
                    Footer("Friendship:", Level(c));
                    break;
                }
                case Tab.Relationships:
                {
                    var c = Db.Character(e.id); var mem = MemoriesWith(e.id); int lv = Level(c);
                    tagline.text = "How we get along";
                    description.text = lv <= 1 ? c.displayName + " feels a little hurt. Kind, calm words can help mend it."
                                     : lv == 2 ? c.displayName + " is still getting to know you."
                                     : lv == 3 ? c.displayName + " trusts you and is happy to see you!"
                                     : c.displayName + " thinks you're a wonderful friend!";
                    int choices = 0; foreach (var m in mem) if (m.HasChoice) choices++;
                    var home = Db.Place(c.home);
                    tr[0] = "Moments together: " + mem.Count; tr[1] = "Choices together: " + choices; tr[2] = home != null ? "Find them at " + home.displayName : "";
                    sectionTitle.text = "Choices that mattered";
                    for (int i = mem.Count - 1; i >= 0 && lines.Count < 3; i--) if (mem[i].HasChoice) lines.Add("“" + mem[i].playerChoice + "”");
                    if (lines.Count == 0) lines.Add("No big choices together yet.");
                    snap = Latest(mem);
                    Footer("Friendship:", lv);
                    break;
                }
                case Tab.Locations:
                {
                    var p = Db.Place(e.id); var mem = MemoriesAt(p);
                    tagline.text = p.tagline; description.text = p.description;
                    var who = new List<string>(); foreach (var r in p.residents) { var c = Db.Character(r); if (c != null) who.Add(Known(c) ? c.displayName : "???"); }
                    tr[0] = who.Count > 0 ? "Friends here: " + string.Join(", ", who) : "A quiet spot to explore";
                    tr[1] = "Memories here: " + mem.Count; tr[2] = "Visited!";
                    sectionTitle.text = "What happened here";
                    for (int i = mem.Count - 1; i >= 0 && lines.Count < 3; i--) lines.Add(mem[i].title);
                    if (lines.Count == 0) lines.Add("Nothing yet… what will happen here?");
                    snap = Latest(mem);
                    footerLabel.text = "Explored:"; footerStatus.text = WWProgress.VisitedCount + " of " + Db.places.Count + " places"; ShowLeaves(-1);
                    break;
                }
                case Tab.Collections:
                {
                    var clue = WWStory.FindClue(e.id).Value; var def = ClueMemory(e.id);
                    tagline.text = "A clue about Big Sun"; description.text = clue.text;
                    tr[0] = def != null ? "Found at: " + def.memory.location : "Found in Threadwell Green";
                    tr[1] = "Part of: What happened to Big Sun?"; tr[2] = "Pinned to my Case Board";
                    sectionTitle.text = "What it told us";
                    if (def != null) foreach (var s in Sentences(def.memory.outcome)) if (lines.Count < 3) lines.Add(s);
                    if (lines.Count == 0) lines.Add("Every clue is one piece of the story.");
                    snap = def != null && Db ? Db.Snapshot(def.memory.snapshot) : null;
                    int found = 0; foreach (var c in WWStory.Clues) if (Found(c.id)) found++;
                    footerLabel.text = "Clues found:"; footerStatus.text = found + " of " + WWStory.Clues.Length; ShowLeaves(-1);
                    break;
                }
            }
            for (int i = 0; i < traits.Length; i++) { traits[i].text = tr[i]; traits[i].transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(tr[i])); }
            for (int i = 0; i < bullets.Length; i++) { bool on = i < lines.Count; bullets[i].transform.parent.gameObject.SetActive(on); if (on) bullets[i].text = lines[i]; }
            polaroidGroup.SetActive(snap != null); if (snap != null) SetPicture(polaroid, snap, false);
        }

        void Footer(string label, int level) { footerLabel.text = label; footerStatus.text = LevelNames[Mathf.Clamp(level, 0, 4)]; ShowLeaves(level); }
        void ShowLeaves(int level)
        {
            for (int i = 0; i < leaves.Length; i++) { leaves[i].gameObject.SetActive(level >= 0); leaves[i].color = i < level ? leafOn : leafOff; }
        }

        // ------------------------------------------------------------------ data helpers
        static bool Known(WWJournalCharacter c) => c.companion || WWProgress.HasMet(c.id) || MemoriesWith(c.id).Count > 0;

        /// 1-4 leaves. Story friends use WWStory relationship points (50 = just met, +10 per kind choice).
        public static int Level(WWJournalCharacter c)
        {
            if (c == null) return 0;
            if (c.companion) return 4;
            if (!Known(c)) return 0;
            if (string.IsNullOrEmpty(c.relationshipKey)) return 2;
            int v = WWStory.Rel(c.relationshipKey);
            return v < 40 ? 1 : v < 55 ? 2 : v < 70 ? 3 : 4;
        }

        static List<WWMemory> MemoriesWith(string id)
        {
            var l = new List<WWMemory>();
            foreach (var m in WWJournal.All) foreach (var c in m.characters) if (c.characterId == id) { l.Add(m); break; }
            return l;
        }
        static List<WWMemory> MemoriesAt(WWPlace p)
        {
            var l = new List<WWMemory>(); if (p == null) return l;
            foreach (var m in WWJournal.All) foreach (var k in p.memoryLocations) if (!string.IsNullOrEmpty(k) && m.location != null && m.location.Contains(k)) { l.Add(m); break; }
            return l;
        }
        static Sprite Latest(List<WWMemory> l) { for (int i = l.Count - 1; i >= 0; i--) { var s = Db ? Db.Snapshot(l[i].snapshot) : null; if (s) return s; } return null; }

        // a clue counts as found when it is set this session or its journal memory was recorded before
        static readonly Dictionary<string, string> ClueTrigger = new Dictionary<string, string> { { "CLUE_FEN_PUBLIC_QUESTION", "FenPublicQuestionComplete" }, { "CLUE_BRAMBLE_REACTION", "FenPublicQuestionComplete" } };
        static WWMemoryDef ClueMemory(string clue)
        {
            if (!Db) return null; string flag = ClueTrigger.TryGetValue(clue, out var f) ? f : clue;
            foreach (var d in Db.memories) if (d && d.triggerFlag == flag) return d;
            return null;
        }
        static bool Found(string clue) { if (WWStory.Has(clue)) return true; var d = ClueMemory(clue); return d != null && WWJournal.Has(d.memory.id); }

        Sprite ClueIcon(string name) { foreach (var s in clueIcons) if (s && s.name == name) return s; return questionSprite; }
        [Header("Clue icons (Collections)")] public Sprite[] clueIcons = new Sprite[0];

        static IEnumerable<string> Sentences(string s)
        {
            if (string.IsNullOrEmpty(s)) yield break;
            int start = 0;
            for (int i = 0; i < s.Length; i++)
                if (s[i] == '.' || s[i] == '!' || s[i] == '?') { var t = s.Substring(start, i - start + 1).Trim(); if (t.Length > 1) yield return t; start = i + 1; }
            if (start < s.Length) { var t = s.Substring(start).Trim(); if (t.Length > 1) yield return t; }
        }

        static void SetPicture(Image img, Sprite s, bool icon)
        {
            if (!img) return;
            img.sprite = s; img.enabled = s != null;
            var fit = img.GetComponent<AspectRatioFitter>();
            if (fit) { fit.aspectMode = icon ? AspectRatioFitter.AspectMode.FitInParent : AspectRatioFitter.AspectMode.EnvelopeParent; if (s) fit.aspectRatio = s.rect.width / Mathf.Max(1f, s.rect.height); }
        }

        // ------------------------------------------------------------------ input
        void Update()
        {
            var inp = WWInput.I; if (inp == null) return;
            if (!open)
            {
                if (inp.Friends != null && inp.Friends.WasPressedThisFrame() && !WWUIState.AnyOpen && !WWUIState.JustClosed) Open();
                return;
            }
            var kb = Keyboard.current; var gp = Gamepad.current;
            if (inp.Pause.WasPressedThisFrame() || (kb != null && kb.fKey.wasPressedThisFrame) || (gp != null && gp.buttonEast.wasPressedThisFrame)) { Close(); return; }
            if (inp.ZoomOut.WasPressedThisFrame() || (kb != null && kb.qKey.wasPressedThisFrame)) { if (prevPage.interactable) Page(-1); }
            if (inp.ZoomIn.WasPressedThisFrame() || (kb != null && kb.eKey.wasPressedThisFrame)) { if (nextPage.interactable) Page(1); }
        }
    }
}
