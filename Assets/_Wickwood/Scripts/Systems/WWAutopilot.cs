// Wickwood - plays the game by itself for a gameplay video (Wickwood > Video > Record Gameplay Video).
// It uses the game exactly like a player: real key presses (E to talk and read on, J / M / C / F for the screens,
// A / D to turn pages, 1 for choices), button presses in the menus, walking along the paths with the Mender's own
// movement, and a smoothly drifting third-person camera. Nothing in the game is skipped or faked.
//
// Route (Glow One, in the order the golden trail shows): New Adventure -> opening cinematic -> Wick's introduction ->
// Big Sun -> Bramble (+ the checklist and the footprints by the shed) -> Fen -> journal -> Pip -> the watering can ->
// Friends of Wickwood -> the compost tracks -> Rook -> case board -> the beehive neighbours ->
// the muddy path -> the gate sign -> Big Sun again -> journal, friends and map, now full -> the Lantern Tree.
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWAutopilot : MonoBehaviour
    {
        public static bool Running, Finished;
        public static string Status = "";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Running = false; Finished = false; Status = ""; }

        public static void Launch()
        {
            var go = new GameObject("WW_Autopilot"); DontDestroyOnLoad(go);
            go.AddComponent<WWAutopilot>();
        }

        WWPlayerController pc; CinemachineOrbitalFollow orbital; WWCameraRig rig;
        enum CamMode { None, Follow, Look, Pan }
        CamMode camMode = CamMode.None; Vector3 camLook; float panYaw, panSpeed, lookZoom = 1.05f, lookSide = -1f;
        float baseWalk = 3.4f;

        // keep the scripted key presses working even if Windows locks the screen or another window takes focus mid-recording
        InputSettings.BackgroundBehavior oldBg; InputSettings.EditorInputBehaviorInPlayMode oldEd; bool savedInput;
        void Start()
        {
            var st = InputSystem.settings;
            if (st) { oldBg = st.backgroundBehavior; oldEd = st.editorInputBehaviorInPlayMode; savedInput = true;
                st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; }
            Application.runInBackground = true;
            Running = true; StartCoroutine(Run());
        }
        void OnDestroy()
        {
            var st = InputSystem.settings;
            if (savedInput && st) { st.backgroundBehavior = oldBg; st.editorInputBehaviorInPlayMode = oldEd; }
        }

        // ------------------------------------------------------------------ helpers
        static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        /// A real key press through the Input System (down for a few frames, then up).
        static IEnumerator Press(Key k)
        {
            var kb = Keyboard.current; if (kb == null) yield break;
            InputSystem.QueueStateEvent(kb, new KeyboardState(k));
            yield return null; yield return null; yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        /// A button press in the menus (it highlights, then presses, as with a mouse or gamepad).
        static IEnumerator Click(Selectable b)
        {
            if (!b || !b.gameObject.activeInHierarchy) yield break;
            var es = EventSystem.current;
            if (es) es.SetSelectedGameObject(b.gameObject);
            yield return Wait(0.45f);
            ExecuteEvents.Execute(b.gameObject, new BaseEventData(es), ExecuteEvents.submitHandler);
            yield return Wait(0.2f);
        }

        void Bind()
        {
            pc = FindFirstObjectByType<WWPlayerController>();
            rig = FindFirstObjectByType<WWCameraRig>();
            orbital = rig ? rig.orbital : FindFirstObjectByType<CinemachineOrbitalFollow>();
            if (pc) baseWalk = pc.walkSpeed;
            MakeCamera();
        }

        static float Yaw(Vector3 d) { d.y = 0; return d.sqrMagnitude < 1e-6f ? 0f : Quaternion.LookRotation(d).eulerAngles.y; }

        // ------------------------------------------------------------------ the camera: a third-person camera like the game's, that
        // swings round walls, sheds and trees instead of squashing in behind the Mender's head (used only for the recording)
        CinemachineCamera vcam; float curYaw, curPitch = 22f, curDist = 6f, chosenOffset, chosenLift; bool camInit;
        Transform wickT;

        void MakeCamera()
        {
            if (vcam) return;
            var go = new GameObject("CM_Autopilot");
            vcam = go.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens; lens.FieldOfView = 46f; lens.NearClipPlane = 0.1f; lens.FarClipPlane = 600f; vcam.Lens = lens;
            vcam.Priority = 500;
            var brain = Camera.main ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f);
            var w = GameObject.Find("Wick_Companion"); if (w) wickT = w.transform;
            soft.Clear();
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds; float m = b.size.magnitude;
                if (m < 0.9f || m > 14f) continue;
                if (pc && r.transform.IsChildOf(pc.transform)) continue;
                if (wickT && r.transform.IsChildOf(wickT)) continue;
                soft.Add(b);
            }
        }
        readonly List<Bounds> soft = new List<Bounds>();

        /// How far the camera can go from `focus` in direction `dir` before something solid is in the way.
        float Clear(Vector3 focus, Vector3 dir, float dist)
        {
            float clear = dist;
            foreach (var h in Physics.SphereCastAll(focus, 0.4f, dir, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance <= 0f) continue;
                var t = h.collider.transform;
                if (t.IsChildOf(pc.transform) || (wickT && t.IsChildOf(wickT))) continue;
                clear = Mathf.Min(clear, h.distance);
            }
            var ray = new Ray(focus, dir);
            foreach (var b in soft)
            {
                if (b.Contains(focus) || b.max.y < focus.y - 0.9f) continue;
                float d; if (b.IntersectRay(ray, out d) && d > 0f && d < clear) clear = d;
            }
            return clear;
        }

        void LateUpdate()
        {
            if (!vcam || !pc || camMode == CamMode.None) return;
            if (rig && rig.enabled) rig.enabled = false;
            float t = Time.time, dt = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 head = pc.transform.position + Vector3.up * 1.1f;
            Vector3 focus = head; float baseYaw, pitch, dist;
            switch (camMode)
            {
                case CamMode.Look:
                {
                    Vector3 target = camLook + Vector3.up * (lookZoom > 1.2f ? 2.2f : 0.9f);
                    focus = Vector3.Lerp(head, target, lookZoom > 1.2f ? 0.45f : 0.35f);
                    baseYaw = Yaw(camLook - pc.transform.position) + 34f * lookSide; pitch = 18f; dist = lookZoom > 1.2f ? 7.5f : 5.2f; break;
                }
                case CamMode.Pan: baseYaw = panYaw; pitch = 16f; dist = 7.5f; break;
                default:
                    baseYaw = (pc.model ? pc.model.eulerAngles.y : pc.transform.eulerAngles.y) + Mathf.Sin(t * 0.37f) * 8f + Mathf.Sin(t * 0.83f) * 3f;
                    pitch = 22f + Mathf.Sin(t * 0.29f) * 3f; dist = 6.4f; break;
            }
            // try the wanted angle first, then swing a little either way or rise higher, and keep whichever has the clearest view
            float bestOff = chosenOffset, bestLift = chosenLift, bestScore = -1f;
            float keep = Clear(focus, Quaternion.Euler(pitch + chosenLift, baseYaw + chosenOffset, 0) * Vector3.back, dist) - Mathf.Abs(chosenOffset) * 0.012f - chosenLift * 0.02f;
            foreach (float lift in new[] { 0f, 16f, 30f })
            foreach (float off in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f })
            {
                float c = Clear(focus, Quaternion.Euler(pitch + lift, baseYaw + off, 0) * Vector3.back, dist) - Mathf.Abs(off) * 0.012f - lift * 0.02f;
                if (c > bestScore + 0.01f) { bestScore = c; bestOff = off; bestLift = lift; }
            }
            if (bestScore > keep + 0.5f || (keep >= dist - 0.7f && bestScore > keep + 0.05f && Mathf.Abs(bestOff) + bestLift < Mathf.Abs(chosenOffset) + chosenLift)) { chosenOffset = bestOff; chosenLift = bestLift; }
            float wantYaw = baseYaw + chosenOffset;
            float wantPitch = pitch + chosenLift;
            float wantDist = Mathf.Max(2.6f, Clear(focus, Quaternion.Euler(wantPitch, wantYaw, 0) * Vector3.back, dist) - 0.3f);
            if (!camInit) { curYaw = wantYaw; curDist = wantDist; curPitch = wantPitch; camInit = true; }
            float sharp = 1f - Mathf.Exp(-(camMode == CamMode.Follow ? 1.8f : 2.4f) * dt);
            // smooth and speed-limited, so the picture never whips round or jumps
            float dy = Mathf.DeltaAngle(curYaw, Mathf.LerpAngle(curYaw, wantYaw, sharp));
            curYaw += Mathf.Clamp(dy, -55f * dt, 55f * dt);
            curPitch = Mathf.MoveTowards(curPitch, Mathf.Lerp(curPitch, wantPitch, sharp), 30f * dt);
            float nd = Mathf.Lerp(curDist, wantDist, 1f - Mathf.Exp(-(wantDist < curDist ? 4f : 1.2f) * dt));
            curDist = Mathf.MoveTowards(curDist, nd, (wantDist < curDist ? 3.5f : 1.5f) * dt);
            Vector3 pos = focus + Quaternion.Euler(curPitch, curYaw, 0) * Vector3.back * curDist;
            vcam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
        }

        // ------------------------------------------------------------------ walking
        IEnumerator WalkTo(Vector3 dest, float stopDist)
        {
            CloseScreens();
            var pts = new List<Vector3>();
            Vector3 from = pc.transform.position;
            if (!WWNav.FindPath(from, dest, pts) || pts.Count < 2) { pts.Clear(); pts.Add(from); pts.Add(dest); }
            float len = 0; for (int i = 1; i < pts.Count; i++) len += Vector3.Distance(pts[i - 1], pts[i]);
            // the end of the walk: just short of the target
            Vector3 last = pts[pts.Count - 1], prev = pts[pts.Count - 2];
            Vector3 back = last - prev; back.y = 0;
            pts[pts.Count - 1] = dest - (back.sqrMagnitude > 0.01f ? back.normalized : (dest - from).normalized) * stopDist;
            pc.walkSpeed = len > 9f ? 5.2f : baseWalk;          // a little run on longer stretches
            camMode = CamMode.Follow;
            for (int i = 1; i < pts.Count; i++)
            {
                bool isLast = i == pts.Count - 1;
                pc.MoveTo(pts[i], 1f);
                float window = 0, legTime = 0, legMax = Vector3.Distance(pc.transform.position, pts[i]) / Mathf.Max(1f, pc.walkSpeed) * 2f + 2.5f; Vector3 lastPos = pc.transform.position; int stuck = 0;
                while (true)
                {
                    legTime += Time.deltaTime; if (legTime > legMax) break;
                    Vector3 to = pts[i] - pc.transform.position; to.y = 0;
                    if (isLast ? pc.AutoArrived : to.magnitude < 1.1f) break;       // flow on to the next point without stopping
                    if (isLast && to.magnitude < 2.5f) pc.walkSpeed = Mathf.Lerp(baseWalk, pc.walkSpeed, 0.95f);
                    window += Time.deltaTime;
                    if (window > 1.2f)
                    {
                        if ((pc.transform.position - lastPos).sqrMagnitude < 0.03f) { stuck++; if (stuck > 2) break; }
                        window = 0; lastPos = pc.transform.position;
                    }
                    yield return null;
                }
            }
            pc.StopAuto();
            pc.walkSpeed = baseWalk;
        }

        /// Which side to film a conversation from: the one where nothing (a wall, a shed, a tree) is in the way.
        float ClearSide(Vector3 target, float zoom)
        {
            float best = -1f, bestClear = -1f;
            Vector3 head = pc.transform.position + Vector3.up * 1.2f;
            float dist = zoom > 1.2f ? 7.5f : 5.2f;
            foreach (float side in new[] { 1f, -1f })   // Wick floats at the right shoulder, so the left side is tried last only on a tie
            {
                float yaw = Yaw(target - pc.transform.position) + 34f * side;
                Vector3 back = Quaternion.Euler(18f, yaw, 0f) * Vector3.back;
                float clear = dist;
                foreach (var h in Physics.SphereCastAll(head, 0.4f, back, dist, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.transform.IsChildOf(pc.transform)) continue;
                    var w = GameObject.Find("Wick_Companion"); if (w && h.collider.transform.IsChildOf(w.transform)) continue;
                    if (h.distance > 0f) clear = Mathf.Min(clear, h.distance);
                }
                if (clear > bestClear + 0.3f) { bestClear = clear; best = side; }
            }
            return best;
        }

        IEnumerator Face(Vector3 p, float time = 0.35f)
        {
            if (!pc.model) yield break;
            var from = pc.model.rotation; var to = Quaternion.Euler(0, Yaw(p - pc.transform.position), 0);
            for (float t = 0; t < time; t += Time.deltaTime) { pc.model.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t / time)); yield return null; }
            pc.model.rotation = to;
        }

        // ------------------------------------------------------------------ talking and reading, at a comfortable reading pace
        IEnumerator Converse()
        {
            var d = WWDialogue.I; if (!d) yield break;
            int guard = 0;
            while (d.Playing && guard++ < 60)
            {
                if (d.choicesRoot && d.choicesRoot.activeInHierarchy) { yield return Wait(1.9f); yield return Press(Key.Digit1); yield return Wait(0.5f); continue; }
                var tx = d.bodyText;
                float typed = 0;
                while (d.Playing && !(d.choicesRoot && d.choicesRoot.activeInHierarchy) && tx && tx.textInfo != null && tx.maxVisibleCharacters < tx.textInfo.characterCount && typed < 8f) { typed += Time.unscaledDeltaTime; yield return null; }
                if (!d.Playing || (d.choicesRoot && d.choicesRoot.activeInHierarchy)) continue;
                int n = tx && tx.textInfo != null ? tx.textInfo.characterCount : 40;
                yield return Wait(Mathf.Clamp(0.6f + n * 0.026f, 1.1f, 3.0f));
                if (!d.Playing) break;
                yield return Press(Key.E);
                yield return Wait(0.3f);
            }
        }

        /// Walk up to something, wait a moment for the prompt, press E and see it through.
        IEnumerator Use(WWInteractable it, float zoom = 1.05f)
        {
            if (!it) yield break;
            Status = "Using " + it.name + " (" + it.prompt + ")";
            yield return WalkTo(it.transform.position, Mathf.Min(it.radius * 0.55f, 1.4f));
            camLook = it.transform.position; lookZoom = zoom; lookSide = ClearSide(it.transform.position, zoom); camMode = CamMode.Look;
            yield return Face(it.transform.position);
            yield return Wait(0.55f);
            yield return Press(Key.E);
            yield return Wait(0.4f);
            if (WWDialogue.I && WWDialogue.I.Playing) yield return Converse();
            else yield return Wait(2.6f);  // a message or a little animation
            yield return Wait(0.4f);
            camMode = CamMode.Follow;
        }

        WWInteractable Talk(string id)
        {
            WWInteractable best = null; float bd = float.MaxValue;
            foreach (var tk in FindObjectsByType<WWTalk>(FindObjectsSortMode.None))
            {
                if (tk.id != id) continue;
                var it = tk.GetComponent<WWInteractable>(); if (!it || !it.isActiveAndEnabled) continue;
                float d = Vector3.Distance(it.transform.position, pc.transform.position);
                if (d < bd) { bd = d; best = it; }
            }
            return best;
        }
        WWInteractable Named(string name, string prompt = null)
        {
            WWInteractable best = null; float bd = float.MaxValue;
            foreach (var it in FindObjectsByType<WWInteractable>(FindObjectsSortMode.None))
            {
                if (it.name != name || (prompt != null && it.prompt != prompt) || !it.isActiveAndEnabled) continue;
                float d = Vector3.Distance(it.transform.position, pc.transform.position);
                if (d < bd) { bd = d; best = it; }
            }
            return best;
        }

        // ------------------------------------------------------------------ the screens
        static void CloseScreens()
        {
            if (WWJournalUI.I) WWJournalUI.I.Close();
            if (WWFriendsUI.I) WWFriendsUI.I.Close();
            if (WWWorldMap.I) WWWorldMap.I.Close();
            if (WWCaseBoard.I) WWCaseBoard.I.Close();
        }
        static IEnumerator Toggle(Key k, bool wantOpen, System.Action open)
        {
            yield return Press(k);
            yield return Wait(0.25f);
            if (wantOpen && !WWUIState.AnyOpen && open != null) open();
            if (!wantOpen) CloseScreens();
        }
        IEnumerator Map(float look = 3.6f)
        {
            Status = "Map";
            yield return Wait(0.5f); yield return Toggle(Key.M, true, () => { if (WWWorldMap.I) WWWorldMap.I.Open(); }); yield return Wait(look); yield return Toggle(Key.M, false, null); yield return Wait(0.8f);
        }
        IEnumerator CaseBoard()
        {
            Status = "Case board";
            yield return Wait(0.5f); yield return Toggle(Key.C, true, () => { if (WWCaseBoard.I) WWCaseBoard.I.Open(); }); yield return Wait(4.2f); yield return Toggle(Key.C, false, null); yield return Wait(0.8f);
        }
        IEnumerator Journal(bool full)
        {
            Status = "Journal";
            var j = WWJournalUI.I; if (!j) yield break;
            yield return Wait(0.5f); yield return Toggle(Key.J, true, () => j.Open()); yield return Wait(2.2f);
            int[] tabs = full ? new[] { 2, 3, 1 } : new[] { 2, 3 };
            foreach (int tab in tabs)
            {
                if (tab < j.tabButtons.Length) yield return Click(j.tabButtons[tab]);
                yield return Wait(1.6f);
                var cards = new List<WWJournalCard>(FindObjectsByType<WWJournalCard>(FindObjectsSortMode.None));
                cards.RemoveAll(c => !c.isActiveAndEnabled || !c.button || !c.button.interactable);
                cards.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
                if (cards.Count > 0)
                {
                    yield return Click(cards[0].button); yield return Wait(2.6f);
                    if (j.nextButton && j.nextButton.interactable) { yield return Press(Key.D); yield return Wait(2.2f); }
                    if (j.backToList && j.backToList.gameObject.activeInHierarchy) { yield return Click(j.backToList); yield return Wait(1.0f); }
                }
            }
            yield return Click(j.tabButtons[0]); yield return Wait(1.6f);
            yield return Toggle(Key.J, false, null); yield return Wait(0.6f);
        }
        IEnumerator Friends(bool full)
        {
            Status = "Friends of Wickwood";
            var f = WWFriendsUI.I; if (!f) yield break;
            yield return Wait(0.5f); yield return Toggle(Key.F, true, () => f.Open()); yield return Wait(2.0f);
            var slots = new List<WWFriendSlot>(FindObjectsByType<WWFriendSlot>(FindObjectsSortMode.None));
            slots.RemoveAll(s => !s.isActiveAndEnabled || !s.button || !s.button.interactable);
            slots.Sort((a, b) => { int c = b.transform.position.y.CompareTo(a.transform.position.y); return Mathf.Abs(b.transform.position.y - a.transform.position.y) > 5f ? c : a.transform.position.x.CompareTo(b.transform.position.x); });
            for (int i = 1; i < Mathf.Min(slots.Count, full ? 4 : 3); i++) { yield return Click(slots[i].button); yield return Wait(1.7f); }
            if (f.tabButtons.Length > 1) { yield return Click(f.tabButtons[1]); yield return Wait(2.4f); }
            if (full && f.tabButtons.Length > 2) { yield return Click(f.tabButtons[2]); yield return Wait(2.4f); }
            yield return Toggle(Key.F, false, null); yield return Wait(0.6f);
        }

        IEnumerator LookAround(float seconds, float degPerSec)
        {
            camMode = CamMode.Pan; panYaw = curYaw; panSpeed = degPerSec;
            yield return Wait(seconds);
            camMode = CamMode.Follow;
        }

        // =====================================================================================  THE PLAYTHROUGH
        IEnumerator Run()
        {
            // ---- the title screen: a moment to take it in, then New Adventure
            Status = "Title screen";
            yield return Wait(3.2f);
            var menu = FindFirstObjectByType<WWMainMenu>();
            if (menu && menu.newGameButton) yield return Click(menu.newGameButton.GetComponent<Selectable>());
            yield return Wait(1.2f);
            if (menu && menu.confirmPanel && menu.confirmPanel.activeInHierarchy && menu.firstConfirm) yield return Click(menu.firstConfirm);

            // ---- the opening cinematic plays in full, then Wick introduces himself
            Status = "Opening cinematic";
            float guard = 0;
            while (WWOpening.Pending != 1 && guard < 10f) { guard += Time.unscaledDeltaTime; yield return null; }
            while (WWOpening.Pending == 1) yield return null;
            Bind();
            camMode = CamMode.Follow;
            guard = 0;
            while ((!WWDialogue.I || !WWDialogue.I.Playing) && guard < 4f) { guard += Time.unscaledDeltaTime; yield return null; }
            Status = "Wick's introduction";
            yield return Converse();
            yield return Wait(1.2f);
            camMode = CamMode.Follow;

            // ---- a hello to the little felt friends by the cottage, then down the path to Big Sun
            var bigSun = Talk("bigsun");
            if (bigSun) { yield return WalkTo(bigSun.transform.position, 6f); yield return LookAround(3.2f, 28f); yield return Use(bigSun, 1.45f); }
            yield return Map();

            // ---- Bramble, and two clues near the shed
            yield return Use(Talk("bramble"));
            yield return Use(Talk("clue_checklist"));
            yield return Use(Talk("clue_shed"));
            // ---- Fen, then a look in the journal
            yield return Use(Talk("fen"));
            yield return Journal(false);
            // ---- Pip, the watering can, then Friends of Wickwood
            yield return Use(Talk("pip"));
            yield return Use(Talk("clue_can"));
            yield return Friends(false);
            // ---- the compost tracks, Rook, then the case board
            yield return Use(Talk("clue_tracks"));
            yield return Use(Talk("rook"));
            yield return CaseBoard();
            // ---- the beehive neighbours (and a listen at the hive), then the muddy path
            yield return Use(Talk("bee"));
            yield return Use(Named("Interact_Beehive"));
            yield return Use(Talk("mud"));
            yield return Use(Named("Interact_GateSign"));
            // ---- back to Big Sun: everyone has been met
            yield return Use(Talk("bigsun"), 1.45f);
            yield return Journal(true);
            yield return Friends(true);
            yield return Map(4f);
            // ---- up the hill to the Lantern Tree, where Wick's light first glowed
            var tree = Named("Lantern_Tree");
            yield return Use(tree);
            if (tree)
            {   // step back down the hill, turn round and take in the Lantern Tree one last time
                Vector3 away = pc.transform.position - tree.transform.position; away.y = 0;
                yield return WalkTo(tree.transform.position + away.normalized * 9f, 0.2f);
                yield return Face(tree.transform.position, 0.6f);
                camLook = tree.transform.position; camMode = CamMode.Look;
                yield return Wait(1.5f);
                camMode = CamMode.Pan; panYaw = curYaw; panSpeed = 9f;
                yield return Wait(4.5f);
            }
            yield return Wait(0.8f);

            Status = "Done";
            camMode = CamMode.None; if (vcam) vcam.gameObject.SetActive(false); if (rig) rig.enabled = true;
            Running = false; Finished = true;
        }
    }
}
