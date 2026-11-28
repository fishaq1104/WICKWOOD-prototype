// Wickwood - one square in the Friends of Wickwood grid (a friend, a place or a treasure).
// Unknown entries show a felt "?" and a little padlock until they are met / visited / found.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWFriendSlot : MonoBehaviour
    {
        public Button button;
        public Image picture;            // portrait / snapshot / clue icon (inside a rounded mask)
        public TMP_Text nameText;
        public GameObject tick;          // green felt tick: met / visited / found
        public GameObject locked;        // "?" + padlock
        public GameObject selected;      // soft glow behind the slot
        public GameObject leafPill;      // the little cream pill the leaves sit on
        public Image[] leaves = new Image[0]; // small relationship leaves (Relationships tab)
    }
}
