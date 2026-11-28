// Wickwood - Lantern Journal data. Pure data, no UI.
//   WWMemory          : one memory (serializable, also what gets saved to disk).
//   WWMemoryDef       : a ScriptableObject holding an authored memory (Assets/_Wickwood/Data/Memories).
//   WWJournalDatabase : every memory definition + the character roster + snapshot images (Resources/WickwoodJournalDB).
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    /// What kind of moment this is. Journey shows every kind; the other tabs filter by these.
    public enum WWMemoryCategory { Story, Choice, Encounter, Discovery, Milestone }

    /// A character taking part in a memory and what they did there ("Helped discover the problem").
    [System.Serializable]
    public class WWMemoryCharacter
    {
        public string characterId;          // matches WWJournalCharacter.id, e.g. "bramble"
        [TextArea] public string role;      // their involvement in this memory
    }

    [System.Serializable]
    public class WWMemory
    {
        public string id;                                   // unique, stable (used to avoid duplicates and for saving)
        public string title;                                // "The Broken Kite"
        public string chapter;                              // "Glow One • Threadwell Green"
        public string location;                             // "Pip's Meadow"
        [TextArea(2, 5)] public string description;         // What happened?
        [TextArea(1, 3)] public string playerChoice;        // My choice… (empty = no decision in this memory)
        [TextArea(2, 4)] public string outcome;             // What happened next?
        public List<WWMemoryCharacter> characters = new List<WWMemoryCharacter>();
        public string snapshot;                             // name of a sprite in WWJournalDatabase.snapshots
        public WWMemoryCategory category = WWMemoryCategory.Story;
        public int order;                                   // chronological order (set when recorded)
        public string recordedAt;                           // real date/time it was recorded (ISO), filled automatically

        public bool HasChoice => !string.IsNullOrEmpty(playerChoice);
        public WWMemory Clone() { var m = (WWMemory)MemberwiseClone(); m.characters = new List<WWMemoryCharacter>(); foreach (var c in characters) m.characters.Add(new WWMemoryCharacter { characterId = c.characterId, role = c.role }); return m; }
    }

    [System.Serializable]
    public class WWJournalCharacter
    {
        public string id;          // "bramble"
        public string displayName; // "Bramble"
        public Sprite portrait;
        [TextArea] public string bio;
        [Header("Friends of Wickwood")]
        public string tagline;                    // one short line under the name ("The gentle gardener…")
        public string[] traits = new string[0];   // up to three words ("Gentle", "Shy")
        public string home;                       // WWPlace.id where they can usually be found
        public string relationshipKey;            // name used by WWStory.Rel ("Bramble"); empty = no meter
        public bool companion;                    // Wick: always met, always best friends
    }

    /// A place in Wickwood: shown on the World Map and in Friends of Wickwood > Locations.
    [System.Serializable]
    public class WWPlace
    {
        public string id;                         // "brambles_shed" (also the save key)
        public string displayName;                // "Bramble's Shed"
        public string tagline;
        [TextArea(2, 4)] public string description;
        public string snapshot;                   // sprite name in WWJournalDatabase.snapshots
        public Vector2 mapPosition;               // world X / Z in Village_Main
        public float radius = 8f;                 // walk this close (metres) to discover it
        public string scene;                      // set when the place is its own scene (e.g. Garden_Area)
        public string[] residents = new string[0];       // character ids who live or work here
        public string[] memoryLocations = new string[0]; // WWMemory.location texts that happened here
    }
}
