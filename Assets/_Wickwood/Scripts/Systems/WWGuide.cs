// Wickwood - the guiding trail: works out who or what the Mender should visit next in Glow One, then shows
//   * a trail of glowing golden dots on the ground from the Mender to it (follows the baked NavMesh when there is one),
//   * a bobbing star above the person or clue,
//   * the next step in the Objective card (top-left) and a star on the World Map.
// The trail hides while a menu or conversation is open and when the Mender is already close enough to talk.
// Lives on HUD_Canvas in every gameplay scene (built by Wickwood > UI > 4. Build All Screens). Paths: Wickwood > Guide > Bake Paths.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Wickwood
{
    public class WWGuide : MonoBehaviour
    {
        public static WWGuide I { get; private set; }

        /// One step of the story: the WWTalk id to visit and the words for the Objective card.
        public struct Step { public string talk, goal, hint, say; public bool optional; } // say: what Wick says when this becomes the next step

        [Header("References (set by the builder)")]
        public Transform player;
        public TMP_Text goalText, hintText;
        public Sprite dotSprite, starSprite, glowSprite;
        [Tooltip("Solid felt centre of each trail dot (so it reads on sandy paths).")]
        public Sprite coreSprite;

        [Header("Look")]
        public Color dotColor = new Color(1f, 0.72f, 0.22f, 0.9f), coreColor = new Color(1f, 0.95f, 0.72f, 1f);
        public float dotSpacing = 1.3f, dotSize = 0.75f, coreSize = 0.2f, maxTrail = 70f, arriveDistance = 3.2f;
        [Tooltip("How high the trail lights float above the path (metres).")]
        public float hover = 0.35f;
        [Tooltip("The star grows with distance so it can be seen from across the village.")]
        public float starSize = 0.7f;
        [Tooltip("Show the trail for the optional kind deeds (bees, muddy path) once the main story is done.")]
        public bool guideOptional = true;

        public Vector3? Target { get; private set; }     // world position of the current goal in this scene (null = none here)
        float markerHeight = 1.6f;                        // how high above the goal the star floats
        public Step Current { get; private set; }
        public bool TargetIsTravel { get; private set; } // the goal is in another area: the trail leads to the way back

        readonly List<SpriteRenderer> dots = new List<SpriteRenderer>(), cores = new List<SpriteRenderer>();
        readonly List<Vector3> points = new List<Vector3>();
        Transform marker, markerGlow, ring; SpriteRenderer markerSr, glowSr, ringSr;
        NavMeshPath path; float repath, flagCheck; string lastKey, lastGoal, pendingSay;
        Camera cam;

        // ------------------------------------------------------------------ the story order (Glow One)
        static bool Has(string f) => WWStory.Has(f);
        public static Step NextStep()
        {
            // the very start: Wick is asleep on the table at the Mender's home
            if (WWHomeIntro.Pending == 1 && !Has(WWHomeIntro.WickJoined)) return S("wick_wake", "Wake up Wick", "He's asleep on the table: press E", "");
            // then a first walk round Threadwell Green, meeting everyone one by one (WWGlowOne.Tour)
            if (!WWGlowOne.HasMet("bigsun")) return S("bigsun", "Say hello to Big Sun", "The giant flower in the middle of the green", "Big Sun is the giant flower in the middle of the green. Let's go and say hello!");
            if (!WWGlowOne.HasMet("bramble")) return S("bramble", "Meet Bramble", "The gardener, near the flower beds", "Let's meet Bramble, the gardener!");
            if (!WWGlowOne.HasMet("fen")) return S("fen", "Meet Fen", "The keeper of the grove", "Next, let's meet Fen, the keeper of the grove.");
            if (!WWGlowOne.HasMet("pip")) return S("pip", "Meet Pip", "A little moss sprite close by", "Pip is close by. Let's say hi!");
            if (!WWGlowOne.HasMet("rook")) return S("rook", "Meet Rook", "Rook looks after the compost heap", "Rook looks after the compost heap. Let's go and meet Rook!");
            if (!WWGlowOne.HasMet("bee")) return S("bee", "Meet the beehive neighbours", "Two friends by the beehive", "Two neighbours by the beehive would love to meet you. Let's go!");
            if (!WWGlowOne.HasMet("mud")) return S("mud", "Visit the muddy path", "Two friends by the muddy path", "Someone is worried about the muddy path. Let's go and see!");
            return new Step { goal = "You've met everyone!", hint = "Explore Wickwood and visit your friends", say = "You've met everyone in Threadwell Green! Now you can explore wherever you like." };
        }
        static Step S(string talk, string goal, string hint, string say, bool optional = false) => new Step { talk = talk, goal = goal, hint = hint, say = say, optional = optional };

        // ------------------------------------------------------------------ setup
        void Awake() { I = this; path = new NavMeshPath(); }
        void OnDestroy() { if (I == this) I = null; if (root) Destroy(root.gameObject); }

        Transform root;
        void Start()
        {
            if (!player) { var pc = FindFirstObjectByType<WWPlayerController>(); if (pc) player = pc.transform; }
            root = new GameObject("GuideTrail").transform;
            var mat = new Material(Shader.Find("Sprites/Default")) { name = "GuideTrail (runtime)", renderQueue = 3100 };
            for (int i = 0; i < Mathf.CeilToInt(maxTrail / dotSpacing) + 2; i++)
            {
                var go = new GameObject("Dot"); go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = dotSprite ? dotSprite : glowSprite; sr.sharedMaterial = mat; sr.color = dotColor;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sr.receiveShadows = false;
                go.SetActive(false); dots.Add(sr);
                var core = new GameObject("Core"); core.transform.SetParent(root, false);
                var cr = core.AddComponent<SpriteRenderer>(); cr.sprite = coreSprite ? coreSprite : glowSprite; cr.sharedMaterial = mat; cr.color = coreColor; cr.sortingOrder = 1;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cr.receiveShadows = false;
                core.SetActive(false); cores.Add(cr);
            }
            (ring, ringSr) = MakeSprite("TargetRing", glowSprite, mat, new Color(1f, 0.85f, 0.4f, 0.55f));
            (markerGlow, glowSr) = MakeSprite("MarkerGlow", glowSprite, mat, new Color(1f, 0.86f, 0.45f, 0.75f));
            (marker, markerSr) = MakeSprite("MarkerStar", starSprite, mat, Color.white);
            markerSr.sortingOrder = 2; glowSr.sortingOrder = 1;
            Refresh(true);
        }

        (Transform, SpriteRenderer) MakeSprite(string n, Sprite s, Material m, Color c)
        {
            var go = new GameObject(n); go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = s; sr.sharedMaterial = m; sr.color = c;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sr.receiveShadows = false;
            go.SetActive(false); return (go.transform, sr);
        }

        static void Size(Transform t, SpriteRenderer sr, float metres)
        {
            if (!sr.sprite) return; float w = Mathf.Max(0.001f, sr.sprite.bounds.size.x);
            t.localScale = Vector3.one * (metres / w);
        }

        // ------------------------------------------------------------------ finding the goal in this scene
        void Refresh(bool force)
        {
            var step = NextStep();
            string key = step.talk + "|" + SceneManager.GetActiveScene().name;
            Current = step;
            if (goalText) goalText.text = step.goal;
            if (hintText) hintText.text = step.hint;
            if (!force && key == lastKey) { UpdateTarget(); return; }
            bool changed = lastKey != null && step.goal != lastGoal;
            lastKey = key; lastGoal = step.goal; UpdateTarget();
            // Wick tells the Mender who to visit next (a big friendly message, after the conversation has closed)
            if (changed && !string.IsNullOrEmpty(step.say)) pendingSay = step.say;
        }

        void UpdateTarget()
        {
            Target = null; TargetIsTravel = false;
            var step = Current;
            if (string.IsNullOrEmpty(step.talk) || (step.optional && !guideOptional)) return;
            // a WWTalk with this id in this scene? (bees / mud have two people: take the nearest)
            Vector3 p = player ? player.position : Vector3.zero; float best = float.MaxValue;
            foreach (var t in FindObjectsByType<WWTalk>(FindObjectsSortMode.None))
            {
                if (t.id != step.talk) continue;
                float d = (t.transform.position - p).sqrMagnitude; if (d < best) { best = d; Target = t.transform.position; markerHeight = Height(t.transform); }
            }
            if (Target.HasValue) return;
            // not here: the story happens in Village_Main, so lead the Mender to the way back
            foreach (var it in WWInteractable.All)
                if (it.kind == WWInteractable.Kind.Travel && it.targetScene == "Village_Main") { Target = it.transform.position; TargetIsTravel = true; markerHeight = 2.2f; return; }
        }

        readonly Dictionary<Transform, float> heights = new Dictionary<Transform, float>();
        float Height(Transform t) { if (!heights.TryGetValue(t, out var h)) heights[t] = h = TopOf(t); return h; }

        /// Height of the star above a goal: just over the top of the character or object it belongs to.
        static float TopOf(Transform talk)
        {
            var owner = talk.parent ? talk.parent : talk; float top = float.MinValue;
            foreach (var r in owner.GetComponentsInChildren<Renderer>())
                if (r.enabled && !(r is ParticleSystemRenderer) && Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(talk.position.x, talk.position.z)) < 2.5f)
                    top = Mathf.Max(top, r.bounds.max.y);
            return top > float.MinValue ? Mathf.Clamp(top - talk.position.y + 0.5f, 1.0f, 4f) : 1.6f;
        }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            if (!player || dots.Count == 0) return;
            flagCheck -= Time.unscaledDeltaTime;
            if (flagCheck <= 0f) { flagCheck = 0.5f; Refresh(false); }

            bool busy = WWUIState.AnyOpen;
            if (pendingSay != null && !busy && WWHud.I) { WWHud.I.Say("Wick", pendingSay); pendingSay = null; }
            bool show = Target.HasValue && !busy;
            float dist = Target.HasValue ? Vector2.Distance(new Vector2(player.position.x, player.position.z), new Vector2(Target.Value.x, Target.Value.z)) : 0f;
            bool trail = show && dist > arriveDistance;

            if (trail)
            {
                repath -= Time.unscaledDeltaTime;
                if (repath <= 0f || spots.Count == 0) { repath = 0.35f; BuildPoints(Target.Value); }
                LayDots();
            }
            else { HideDots(0); spots.Clear(); }

            // star above the goal (stays visible when close, so the Mender knows who to talk to)
            SetActive(marker, show); SetActive(markerGlow, show); SetActive(ring, show && !TargetIsTravel);
            if (show)
            {
                if (!cam) cam = Camera.main;
                float t = Time.time;
                var top = Target.Value + Vector3.up * (markerHeight + Mathf.Sin(t * 2.4f) * 0.12f);
                marker.position = top; markerGlow.position = top + (cam ? (cam.transform.position - top).normalized * -0.02f : Vector3.zero);
                if (cam) { marker.rotation = markerGlow.rotation = Quaternion.LookRotation(marker.position - cam.transform.position); }
                float far = cam ? Mathf.Clamp(Vector3.Distance(cam.transform.position, top) / 9f, 1f, 4f) : 1f; // bigger when far away
                Size(marker, markerSr, starSize * far * (1f + Mathf.Sin(t * 3.1f) * 0.05f)); Size(markerGlow, glowSr, starSize * 2.4f * far + Mathf.Sin(t * 2f) * 0.12f);
                ring.position = Ground(Target.Value, 0.6f) + Vector3.up * 0.06f; ring.rotation = Quaternion.Euler(90, 0, 0);
                Size(ring, ringSr, 2.4f + Mathf.Sin(t * 2.6f) * 0.25f);
            }
        }

        static void SetActive(Transform t, bool on) { if (t && t.gameObject.activeSelf != on) t.gameObject.SetActive(on); }

        // the trail is worked out a few times a second; every frame only animates the dots
        readonly List<Vector3> spots = new List<Vector3>();      // ground positions of the dots
        readonly List<float> spotDist = new List<float>();       // distance along the trail
        readonly RaycastHit[] hits = new RaycastHit[16];

        void BuildPoints(Vector3 goal)
        {
            points.Clear();
            Vector3 from = player.position;
            // follow the garden paths (WWNav prefers the painted dirt paths over the grass)
            if (!WWNav.FindPath(from, goal, points)) { points.Add(from); points.Add(goal); } // no baked paths: a straight line still points the way

            spots.Clear(); spotDist.Clear();
            float total = 0f; for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            float end = Mathf.Min(total - arriveDistance * 0.6f, maxTrail), walked = 0f, next = 1.0f; // first light a little ahead of the Mender's feet
            for (int i = 1; i < points.Count && spots.Count < dots.Count; i++)
            {
                Vector3 p0 = points[i - 1], p1 = points[i]; float seg = Vector3.Distance(p0, p1);
                while (next <= walked + seg && next <= end && spots.Count < dots.Count)
                {
                    spots.Add(Ground(Vector3.Lerp(p0, p1, (next - walked) / Mathf.Max(0.0001f, seg))));
                    spotDist.Add(next); next += dotSpacing;
                }
                walked += seg;
            }
        }

        void LayDots()
        {
            // little firefly lights hovering just above the path (they face the camera, so grass never hides them)
            if (!cam) cam = Camera.main;
            float t = Time.time; var face = cam ? cam.transform.rotation : Quaternion.identity;
            for (int n = 0; n < spots.Count; n++)
            {
                var d = dots[n]; var tr = d.transform; float at = spotDist[n];
                if (!d.gameObject.activeSelf) d.gameObject.SetActive(true);
                // a gentle wave of light runs along the trail toward the goal
                float wave = 0.5f + 0.5f * Mathf.Sin(at * 1.1f - t * 5f);
                float fadeIn = Mathf.Clamp01((at - 1.0f) / 1.2f), fadeFar = 1f - Mathf.Clamp01((at - (maxTrail - 8f)) / 8f);
                float a = Mathf.Lerp(0.35f, 1f, fadeIn) * fadeFar;
                var pos = spots[n] + Vector3.up * (hover + Mathf.Sin(t * 2.2f + at) * 0.05f);
                tr.position = pos; tr.rotation = face;
                var c = dotColor; c.a *= (0.55f + 0.45f * wave) * a; d.color = c;
                Size(tr, d, dotSize * (0.8f + 0.35f * wave));
                var k = cores[n]; if (!k.gameObject.activeSelf) k.gameObject.SetActive(true);
                k.transform.position = pos - (cam ? cam.transform.forward * 0.02f : Vector3.zero); k.transform.rotation = face;
                var kc = coreColor; kc.a *= a; k.color = kc; Size(k.transform, k, coreSize * (0.9f + 0.25f * wave));
            }
            HideDots(spots.Count);
        }

        void HideDots(int from)
        {
            for (int i = from; i < dots.Count; i++) { if (dots[i].gameObject.activeSelf) dots[i].gameObject.SetActive(false); if (cores[i].gameObject.activeSelf) cores[i].gameObject.SetActive(false); }
        }

        /// The walkable surface closest to a route point (the route already lies on the ground), so the lights never
        /// jump up onto a fence, a flower bed or a roof that happens to be above the path.
        Vector3 Ground(Vector3 p, float above = 0.8f)
        {
            var origin = new Vector3(p.x, p.y + above, p.z);
            int n = Physics.RaycastNonAlloc(origin, Vector3.down, hits, above + 3f, ~0, QueryTriggerInteraction.Ignore);
            float bestDy = float.MaxValue; Vector3 best = p;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                if (player && h.collider.transform.IsChildOf(player)) continue;
                if (h.normal.y < 0.5f) continue;
                float dy = Mathf.Abs(h.point.y - p.y); if (dy < bestDy) { bestDy = dy; best = h.point; }
            }
            return best;
        }
    }
}
