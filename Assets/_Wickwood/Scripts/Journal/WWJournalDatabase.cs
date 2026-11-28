// Wickwood - the journal database asset (Resources/WickwoodJournalDB). Own file so Unity can find the script.
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    [CreateAssetMenu(menuName = "Wickwood/Journal Database", fileName = "WickwoodJournalDB")]
    public class WWJournalDatabase : ScriptableObject
    {
        [Tooltip("Every memory that can be unlocked. The order here is only used for the 'x / total' progress count.")]
        public List<WWMemoryDef> memories = new List<WWMemoryDef>();
        public List<WWJournalCharacter> characters = new List<WWJournalCharacter>();
        [Tooltip("Snapshot pictures, looked up by sprite name from WWMemory.snapshot.")]
        public List<Sprite> snapshots = new List<Sprite>();
        [Tooltip("Add the sample memories when the journal is empty (handy for testing; switch off for the release build).")]
        public bool seedSampleMemories = true;
        [Tooltip("Places for the World Map and Friends of Wickwood > Locations.")]
        public List<WWPlace> places = new List<WWPlace>();

        public WWJournalCharacter Character(string id) { foreach (var c in characters) if (c.id == id) return c; return null; }
        public Sprite Snapshot(string name) { if (string.IsNullOrEmpty(name)) return null; foreach (var s in snapshots) if (s && s.name == name) return s; return null; }
        public WWPlace Place(string id) { foreach (var p in places) if (p.id == id) return p; return null; }
        public WWJournalCharacter CharacterNamed(string displayName) { foreach (var c in characters) if (c.displayName == displayName) return c; return null; }
        public WWMemoryDef Def(string id) { foreach (var d in memories) if (d && d.memory.id == id) return d; return null; }
    }
}
