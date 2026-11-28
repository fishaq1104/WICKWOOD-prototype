// Wickwood - a conversation: lines, player choices and actions, played by WWDialogue.
using System.Collections.Generic;

namespace Wickwood
{
    public class WWStep
    {
        public string who, text; public WWOption[] options; public System.Action action;
    }
    public class WWOption
    {
        public string label; public System.Action effect; public List<WWStep> then = new List<WWStep>();
        public WWOption Say(string who, string text) { then.Add(new WWStep { who = who, text = text }); return this; }
        public WWOption Do(System.Action a) { then.Add(new WWStep { action = a }); return this; }
    }
    public class WWConv
    {
        public readonly List<WWStep> steps = new List<WWStep>();
        public WWConv Say(string who, string text) { steps.Add(new WWStep { who = who, text = text }); return this; }
        public WWConv Choose(params WWOption[] o) { steps.Add(new WWStep { options = o }); return this; }
        public WWConv Do(System.Action a) { steps.Add(new WWStep { action = a }); return this; }
        public static WWOption O(string label, System.Action effect = null) => new WWOption { label = label, effect = effect };
    }
}
