// Wickwood - what the player has met and explored: friends met, places visited and the ground walked on
// (used by Friends of Wickwood and the World Map). Saved as JSON next to the journal:
//     Application.persistentDataPath/wickwood_progress.json
// Gameplay can call WWProgress.Meet("bramble") or WWProgress.Visit("brambles_shed") at any time; both are safe to repeat.
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Wickwood
{
    public static class WWProgress
    {
        [System.Serializable] class SaveData { public int version = 1; public List<string> met = new List<string>(); public List<string> visited = new List<string>(); public List<int> walked = new List<int>(); }

        /// The village map is split into square cells this big (metres). A cell is "walked" once the player stands in it.
        public const float CellSize = 4f;
        public static readonly Vector2 WorldMin = new Vector2(-83, -45), WorldSize = new Vector2(150, 100); // matches the World Map picture
        public static int CellsX => Mathf.CeilToInt(WorldSize.x / CellSize);
        public static int CellsY => Mathf.CeilToInt(WorldSize.y / CellSize);

        static HashSet<string> met, visited; static HashSet<int> walked; static bool dirty; static float lastSave;

        public static event System.Action<string> Met;      // character id, first time only
        public static event System.Action<string> Visited;  // place id, first time only
        public static event System.Action Changed;

        public static string SavePath => Path.Combine(Application.persistentDataPath, "wickwood_progress.json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { met = null; visited = null; walked = null; Met = null; Visited = null; Changed = null; dirty = false; }

        // ------------------------------------------------------------------ friends
        public static bool HasMet(string id) { Ensure(); return !string.IsNullOrEmpty(id) && met.Contains(id); }
        public static void Meet(string id)
        {
            Ensure(); if (string.IsNullOrEmpty(id) || !met.Add(id)) return;
            Save(); Met?.Invoke(id); Changed?.Invoke();
        }
        /// Called by the dialogue box for every speaker: "Fen" -> meets the character whose display name is "Fen".
        public static void MeetSpeaker(string displayName)
        {
            if (string.IsNullOrEmpty(displayName)) return;
            var db = WWJournal.Database; var c = db ? db.CharacterNamed(displayName) : null;
            if (c != null) Meet(c.id);
        }

        // ------------------------------------------------------------------ places
        public static bool HasVisited(string id) { Ensure(); return !string.IsNullOrEmpty(id) && visited.Contains(id); }
        public static void Visit(string id)
        {
            Ensure(); if (string.IsNullOrEmpty(id) || !visited.Add(id)) return;
            Save(); Visited?.Invoke(id); Changed?.Invoke();
        }
        public static int VisitedCount { get { Ensure(); return visited.Count; } }

        // ------------------------------------------------------------------ walked ground (colours the map as you explore)
        public static int Cell(Vector2 xz)
        {
            int x = Mathf.FloorToInt((xz.x - WorldMin.x) / CellSize), y = Mathf.FloorToInt((xz.y - WorldMin.y) / CellSize);
            if (x < 0 || y < 0 || x >= CellsX || y >= CellsY) return -1;
            return y * CellsX + x;
        }
        public static bool Walk(Vector2 xz)
        {
            Ensure(); int c = Cell(xz); if (c < 0 || !walked.Add(c)) return false;
            dirty = true; Changed?.Invoke();
            if (Time.unscaledTime - lastSave > 5f) Save(); // walking adds cells often: save at most every few seconds
            return true;
        }
        public static IEnumerable<int> WalkedCells { get { Ensure(); return walked; } }

        /// Forget everything (a brand-new adventure). Ask the player first.
        public static void ClearAll() { Ensure(); met.Clear(); visited.Clear(); walked.Clear(); Save(); Changed?.Invoke(); }

        // ------------------------------------------------------------------ save / load
        static void Ensure()
        {
            if (met != null) return;
            met = new HashSet<string>(); visited = new HashSet<string>(); walked = new HashSet<int>();
            try
            {
                if (File.Exists(SavePath))
                {
                    var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                    if (d != null) { met.UnionWith(d.met); visited.UnionWith(d.visited); walked.UnionWith(d.walked); }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Progress could not be read, starting fresh: " + e.Message); }
            met.Add("wick"); // Wick is with the Mender from the very start
            Application.quitting -= SaveIfDirty; Application.quitting += SaveIfDirty;
        }

        static void SaveIfDirty() { if (dirty) Save(); }

        public static void Save()
        {
            if (met == null) return;
            dirty = false; lastSave = Time.unscaledTime;
            try
            {
                var d = new SaveData { met = new List<string>(met), visited = new List<string>(visited), walked = new List<int>(walked) };
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath); // write-then-swap so a crash never leaves half a file
            }
            catch (System.Exception e) { Debug.LogWarning("[Wickwood] Progress could not be saved: " + e.Message); }
        }
    }
}
