// Wickwood - one card in the journal lists (memory, choice, friend or discovery). Unused fields are left empty.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWJournalCard : MonoBehaviour
    {
        public Button button;
        public Image picture;            // snapshot or portrait (inside a rounded mask)
        public TMP_Text number, title, line1, line2, line3;
        public RectTransform chips;      // small portraits (choices)
    }
}
