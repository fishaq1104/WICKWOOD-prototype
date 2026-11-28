// Wickwood - shows the current chapter ("Glow One • Threadwell Green") on the chapter pill of every menu.
// The chapter is taken from the newest journal memory, so it moves on by itself as the story does.
using TMPro;
using UnityEngine;

namespace Wickwood
{
    public class WWChapterLabel : MonoBehaviour
    {
        public TMP_Text text;
        public string fallback = "Glow One • Threadwell Green";

        void OnEnable() { Refresh(); WWJournal.Changed += Refresh; }
        void OnDisable() { WWJournal.Changed -= Refresh; }

        void Refresh()
        {
            if (!text) text = GetComponentInChildren<TMP_Text>(); if (!text) return;
            var all = WWJournal.All;
            text.text = all.Count > 0 && !string.IsNullOrEmpty(all[all.Count - 1].chapter) ? all[all.Count - 1].chapter : fallback;
        }
    }
}
