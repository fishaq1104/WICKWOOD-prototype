// Wickwood - an authored journal memory asset (Assets/_Wickwood/Data/Memories). Own file so Unity can find the script.
using System.Collections.Generic;
using UnityEngine;

namespace Wickwood
{
    /// An authored memory. Set triggerFlag to record it automatically when that WWStory flag is set during play.
    [CreateAssetMenu(menuName = "Wickwood/Journal Memory", fileName = "MEM_New")]
    public class WWMemoryDef : ScriptableObject
    {
        public WWMemory memory = new WWMemory();
        [Tooltip("Optional: a WWStory flag (e.g. CLUE_WATERING_CAN). When it is set in play, this memory is recorded.")]
        public string triggerFlag;
        [Tooltip("Use the dialogue choice the player just picked as 'My choice…' (keeps the player's real decision).")]
        public bool useLastDialogueChoice;
        [Tooltip("Sample entry: added to an empty journal so the book has something to show (turn off on the database for release).")]
        public bool isSample;
    }
}
