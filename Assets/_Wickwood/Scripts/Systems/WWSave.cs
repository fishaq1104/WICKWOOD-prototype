// Wickwood - the adventure save: story flags + friendships (WWStory), where the Mender is (scene, position, facing)
// and whether the home introduction has been seen. Saved as JSON next to the journal:
//     Application.persistentDataPath/wickwood_save.json
// The journal (WWJournal) and the map / friends progress (WWProgress) keep their own files; NewGame() clears all three.
//
//   New game   : WWSave.NewGame()  -> the Mender wakes up at home (WWHomeIntro)
//   Continue   : load WWSave.Scene with spawn WWSave.ResumeSpawn -> WWPlayerController puts the Mender back where they were
//   Checkpoint : WWPlayerController keeps the last safe spot on the paths and returns there after a fall
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wickwood
{
    public static class WWSave
    {
        [System.Serializable]
        class Data
        {
            public int version = 1;
            public bool introDone;
            public string scene = "";
            public bool hasPos; public Vector3 pos; public float yaw;
            public List<string> flags = new List<string>();
            public List<string> relWho = new List<string>(); public List<int> relValue = new List<int>();
        }

        /// Spawn id that means "put the Mender back where the save says".
        public const string ResumeSpawn = "__resume";
        public static string SavePath => Path.Combine(Application.persistentDataPath, "wickwood_save.json");

        static Data d; static bool dirty; static float lastWrite = -99f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { d = null; dirty = false; lastWrite = -99f; }

        static void Ensure()
        {
            if (d != null) return;
            d = new Data();
            try { if (File.Exists(SavePath)) d = JsonUtility.FromJson<Data>(File.ReadAllText(SavePath)) ?? new Data(); }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Save could not be read, starting fresh: " + e.Message); d = new Data(); }
            Application.quitting -= Flush; Application.quitting += Flush;
        }

        // ------------------------------------------------------------------ what the main menu needs
        /// True when there is an adventure to continue (the intro was seen, the story moved on, or the journal has real memories).
        public static bool HasGame
        {
            get
            {
                Ensure();
                if (d.introDone || d.flags.Count > 0) return true;
                var db = WWJournal.Database;
                foreach (var m in WWJournal.All) { var def = db ? db.Def(m.id) : null; if (def == null || !def.isSample) return true; }
                return false;
            }
        }
        public static bool IntroDone { get { Ensure(); return d.introDone; } set { Ensure(); d.introDone = value; Write(); } }
        /// The scene to continue in (Village_Main when nothing was saved yet).
        public static string Scene { get { Ensure(); return string.IsNullOrEmpty(d.scene) ? "Village_Main" : d.scene; } }

        /// Forget the whole adventure: story, position, journal, friends and map. Ask the player first.
        public static void NewGame()
        {
            Ensure();
            d = new Data();
            WWStory.ResetAll();
            WWJournal.ClearAll();
            if (WWJournal.Database && WWJournal.Database.seedSampleMemories) WWJournal.SeedSamples();
            WWProgress.ClearAll();
            Write();
        }

        // ------------------------------------------------------------------ position
        public static bool TryGetPosition(string scene, out Vector3 pos, out float yaw)
        {
            Ensure(); pos = d.pos; yaw = d.yaw;
            return d.hasPos && d.scene == scene;
        }
        /// Remembered in memory straight away; written to disk at most every few seconds (and on quit / scene change).
        public static void SetPosition(string scene, Vector3 pos, float yaw)
        {
            Ensure(); d.scene = scene; d.pos = pos; d.yaw = yaw; d.hasPos = true; dirty = true;
            if (Time.unscaledTime - lastWrite > 5f) Write();
        }

        // ------------------------------------------------------------------ story (called by WWStory)
        internal static void LoadStory(HashSet<string> flags, Dictionary<string, int> rel)
        {
            Ensure();
            flags.UnionWith(d.flags);
            for (int i = 0; i < d.relWho.Count && i < d.relValue.Count; i++) rel[d.relWho[i]] = d.relValue[i];
        }
        internal static void StoryChanged() { dirty = true; Write(); }

        // ------------------------------------------------------------------ disk
        public static void Flush() { if (dirty) Write(); }

        static void Write()
        {
            Ensure();
            d.flags = new List<string>(WWStory.AllFlags);
            d.relWho.Clear(); d.relValue.Clear();
            foreach (var kv in WWStory.AllRelationships) { d.relWho.Add(kv.Key); d.relValue.Add(kv.Value); }
            dirty = false; lastWrite = Time.unscaledTime;
            try
            {
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath); // write-then-swap so a crash never leaves half a file
            }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Save could not be written: " + e.Message); }
        }
    }
}
