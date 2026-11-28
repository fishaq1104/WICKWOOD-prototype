// Wickwood - Glow One story state: clue + conversation flags, relationships. Saved between sessions by WWSave.
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    public static class WWStory
    {
        public struct Clue { public string id, title, text, icon; }
        public static readonly Clue[] Clues =
        {
            new Clue { id = "CLUE_CHECKLIST",          title = "Garden Checklist",   text = "Big Sun was scheduled to be watered today.",            icon = "Clue_Checklist" },
            new Clue { id = "CLUE_WATERING_CAN",       title = "Watering Can",       text = "It doesn't look like Big Sun had its usual drink.",     icon = "Clue_WateringCan" },
            new Clue { id = "CLUE_COMPOST_TRACKS",     title = "Compost Tracks",     text = "Tracks lead toward the compost heap.",                  icon = "Clue_CompostTracks" },
            new Clue { id = "CLUE_SHED_FOOTPRINTS",    title = "Shed Footprints",    text = "Footprints lead toward Bramble's shed.",                icon = "Clue_ShedFootprints" },
            new Clue { id = "CLUE_FEN_PUBLIC_QUESTION",title = "Fen's Question",     text = "Fen asked Bramble loudly, in front of everyone.",       icon = "Clue_FenQuestion" },
            new Clue { id = "CLUE_BRAMBLE_REACTION",   title = "Bramble's Reaction", text = "Bramble went quiet and looked upset.",                  icon = "Clue_BrambleReaction" },
        };
        public static readonly string[] Talks = { "Bramble", "Fen", "Pip", "Rook" }; // flags: <Name>ConversationComplete

        static readonly HashSet<string> flags = new HashSet<string>();
        static readonly Dictionary<string, int> rel = new Dictionary<string, int> { { "Bramble", 50 }, { "Fen", 50 }, { "Pip", 50 }, { "Rook", 50 } };
        public static event System.Action<string> FlagSet;

        static bool loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { flags.Clear(); ResetRel(); loaded = false; } // FlagSet keeps its listeners (the journal hooks in at the same time)
        static void ResetRel() { foreach (var k in new List<string>(rel.Keys)) rel[k] = 50; }
        /// Reads the saved story the first time anything asks.
        static void Ensure() { if (loaded) return; loaded = true; WWSave.LoadStory(flags, rel); }

        public static bool Has(string f) { Ensure(); return flags.Contains(f); }
        public static void Set(string f) { Ensure(); if (flags.Add(f)) { WWSave.StoryChanged(); FlagSet?.Invoke(f); } }
        public static void AddRel(string who, int d) { Ensure(); if (rel.ContainsKey(who)) { rel[who] = Mathf.Clamp(rel[who] + d, 0, 100); WWSave.StoryChanged(); } }
        public static int Rel(string who) { Ensure(); return rel.TryGetValue(who, out var v) ? v : 50; }
        public static IEnumerable<string> AllFlags { get { Ensure(); return flags; } }
        public static IEnumerable<KeyValuePair<string, int>> AllRelationships { get { Ensure(); return rel; } }
        /// A brand-new adventure (WWSave.NewGame).
        public static void ResetAll() { flags.Clear(); ResetRel(); loaded = true; }

        public static int CluesFound { get { int n = 0; foreach (var c in Clues) if (Has(c.id)) n++; return n; } }
        public static int TalksDone { get { int n = 0; foreach (var t in Talks) if (Has(t + "ConversationComplete")) n++; return n; } }
        public static bool CaseReady => CluesFound == Clues.Length && TalksDone == Talks.Length;
        public static Clue? FindClue(string id) { foreach (var c in Clues) if (c.id == id) return c; return null; }
    }

    /// Which full-screen UI is open; gameplay input waits while anything is.
    public static class WWUIState
    {
        static int open; public static int LastClose = -1;
        public static bool AnyOpen => open > 0;
        public static bool JustClosed => LastClose == Time.frameCount || LastClose == Time.frameCount - 1;
        public static void Push() { open++; Freeze(true); }
        public static void Pop() { open = Mathf.Max(0, open - 1); LastClose = Time.frameCount; if (open == 0) Freeze(false); }
        static void Freeze(bool f)
        {
            foreach (var p in Object.FindObjectsByType<WWPlayerController>(FindObjectsSortMode.None)) p.enabled = !f;
            foreach (var c in Object.FindObjectsByType<WWCameraRig>(FindObjectsSortMode.None)) c.enabled = !f;
        }
    }
}
