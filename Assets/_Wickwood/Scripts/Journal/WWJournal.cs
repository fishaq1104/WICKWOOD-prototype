// Wickwood - the Lantern Journal manager: records memories, keeps them in chronological order and saves them.
// Gameplay adds a memory with:
//     WWJournal.Record("MEM_KiteFound");                    // an authored WWMemoryDef by id
//     WWJournal.Record(new WWMemory { id = "...", ... });    // or a memory built in code
// Memories are never overwritten: recording the same id twice is ignored, so the player's original choice is kept.
// Saved as JSON in Application.persistentDataPath/wickwood_journal.json.
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wickwood
{
    public static class WWJournal
    {
        [System.Serializable] class SaveData { public int version = 1; public List<WWMemory> memories = new List<WWMemory>(); }

        static WWJournalDatabase db;
        static List<WWMemory> memories;
        static string lastChoice; static int lastChoiceFrame;

        /// Raised after a new memory is added (the HUD shows a "New memory!" notice).
        public static event System.Action<WWMemory> Recorded;
        /// Raised whenever the list changes (recorded, cleared, reloaded).
        public static event System.Action Changed;

        public static WWJournalDatabase Database { get { if (db == null) db = Resources.Load<WWJournalDatabase>("WickwoodJournalDB"); return db; } }
        public static string SavePath => Path.Combine(Application.persistentDataPath, "wickwood_journal.json");

        /// All recorded memories, oldest first.
        public static IReadOnlyList<WWMemory> All { get { Ensure(); return memories; } }
        public static int Count { get { Ensure(); return memories.Count; } }
        public static int Total { get { int n = 0; if (Database) foreach (var d in Database.memories) if (d && (!d.isSample || Database.seedSampleMemories)) n++; return Mathf.Max(Count, n); } }
        public static bool Has(string id) { Ensure(); foreach (var m in memories) if (m.id == id) return true; return false; }

        // ---- hooks into the story: memories whose triggerFlag is set get recorded automatically
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { db = null; memories = null; Recorded = null; Changed = null; WWStory.FlagSet -= OnFlag; WWStory.FlagSet += OnFlag; }

        static void OnFlag(string flag)
        {
            if (Database == null) return;
            foreach (var d in Database.memories)
                if (d && !string.IsNullOrEmpty(d.triggerFlag) && d.triggerFlag == flag) RecordDef(d);
        }

        /// Called by WWDialogue whenever the player picks an option, so a memory can quote the real decision.
        public static void NoteChoice(string label) { lastChoice = label; lastChoiceFrame = Time.frameCount; }
        /// Called when a new conversation starts, so an old choice is never quoted for a later memory.
        public static void NoteConversationStart() { lastChoice = null; }

        public static bool Record(string memoryId)
        {
            var d = Database ? Database.Def(memoryId) : null;
            if (d == null) { Debug.LogWarning("[Wickwood] Journal: no memory definition '" + memoryId + "'"); return false; }
            return RecordDef(d);
        }

        static bool RecordDef(WWMemoryDef d)
        {
            var m = d.memory.Clone();
            if (d.useLastDialogueChoice && !string.IsNullOrEmpty(lastChoice)) m.playerChoice = lastChoice;
            return Record(m);
        }

        public static bool Record(WWMemory m) => Add(m, true);

        static bool Add(WWMemory m, bool notify)
        {
            Ensure();
            if (m == null || string.IsNullOrEmpty(m.id) || Has(m.id)) return false;
            m = m.Clone();
            m.order = memories.Count == 0 ? 1 : memories[memories.Count - 1].order + 1;
            m.recordedAt = System.DateTime.Now.ToString("s");
            memories.Add(m);
            Save();
            if (notify) Recorded?.Invoke(m);
            Changed?.Invoke();
            return true;
        }

        /// Wipes the journal (New Journey). Asks nothing: call it only after the player confirmed.
        public static void ClearAll() { Ensure(); memories.Clear(); Save(); Changed?.Invoke(); }

        /// Adds the sample memories (isSample) in their authored order. Used when the journal is empty.
        public static void SeedSamples()
        {
            if (Database == null) return;
            foreach (var d in Database.memories) if (d && d.isSample) Add(d.memory, false); // quietly: no "new memory" notices
        }

        // ---------------------------------------------------------------- save / load
        static void Ensure()
        {
            if (memories != null) return;
            memories = new List<WWMemory>();
            try
            {
                if (File.Exists(SavePath))
                {
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                    if (data != null && data.memories != null) memories.AddRange(data.memories);
                    memories.Sort((a, b) => a.order.CompareTo(b.order));
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Journal could not be read, starting fresh: " + e.Message); memories.Clear(); }
            if (memories.Count == 0 && Database != null && Database.seedSampleMemories) SeedSamples();
        }

        public static void Save()
        {
            if (memories == null) return;
            try
            {
                var data = new SaveData { memories = memories };
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath); // write-then-swap so a crash never leaves a half-written journal
            }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Journal could not be saved: " + e.Message); }
        }

        /// Forget the in-memory copy and read the save again (used by tests / after loading a save slot).
        public static void Reload() { memories = null; Ensure(); Changed?.Invoke(); }
    }
}
