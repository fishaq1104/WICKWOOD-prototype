// Wickwood - copies the authored text in WWJournalContent into the memory assets that already exist
// (Wickwood > Journal > Build Everything never overwrites an asset, so edits in the Inspector are safe).
// Use this after changing WWJournalContent, e.g. when the prototype introductions replace the story scenes.
// Menu: Wickwood > Journal > Update Memories From Content
using UnityEditor;
using UnityEngine;

namespace Wickwood.EditorTools
{
    public static class WWJournalRefresh
    {
        [MenuItem("Wickwood/Journal/Update Memories From Content")]
        public static void Menu() { Debug.Log("[Wickwood] " + Apply()); }

        public static string Apply()
        {
            int n = 0;
            foreach (var d in WWJournalContent.Memories)
            {
                var def = AssetDatabase.LoadAssetAtPath<WWMemoryDef>(WWJournalBuild.DataDir + "/" + d.id + ".asset");
                if (def == null) continue;
                var m = def.memory;
                m.title = d.title; m.chapter = d.chapter; m.location = d.location; m.description = d.description;
                m.playerChoice = d.choice ?? ""; m.outcome = d.outcome; m.snapshot = d.snapshot ?? ""; m.category = d.category;
                m.characters.Clear(); foreach (var c in d.cast) m.characters.Add(new WWMemoryCharacter { characterId = c.who, role = c.role });
                def.triggerFlag = d.trigger ?? ""; def.useLastDialogueChoice = d.useChoice; def.isSample = d.sample;
                EditorUtility.SetDirty(def); n++;
            }
            AssetDatabase.SaveAssets();
            WWJournalBuild.Data(); // keep the database list in the authored order
            return "journal: " + n + " memories updated from WWJournalContent";
        }
    }
}
