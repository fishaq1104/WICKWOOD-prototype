// Wickwood - the 30-second opening cinematic for a new adventure: "The Unstitched Threads".
// Plays in Village_Main, with the real village, the real cast, Big Sun and Wick. Then the game begins.
//
//    0-7 s   A HAPPY WORLD     Threadwell Green from the sky: friends stand round Big Sun, joined by glowing golden threads.
//                              "In Wickwood, every friendship shines like a golden thread."
//    7-14 s  THE THREADS SNAP  Bramble and Fen argue and turn their backs: the thread between them snaps. One by one the
//                              others snap too, the friends turn away, Big Sun droops and the colour drains from the village.
//                              "But one day, the threads began to snap... and Wickwood started to lose its colour."
//   14-20 s  THE LAST LIGHT    Wick, the last little light, rises from Big Sun and flies across the grey village to the
//                              Mender, who is sitting outside their cottage mending a patchwork.
//   20-26 s  THE ASK           Wick: "Wickwood is coming unstitched... Will you help us mend it?"
//                              Wick gives the Mender a glowing golden needle - and a little colour comes back.
//   26-30 s  THE BEGINNING     The Mender stands, faces Threadwell Green and steps forward; the camera settles behind them
//                              into the normal game camera. Wick then explains the golden trail (WWGlowOne "wick_arrive").
//
// Every frame is worked out from the clock (WWOpeningDirector.T), so the pictures always match the music.
// Esc / E / Enter / gamepad Start or B skips. Built by Wickwood > Opening > Build Opening Cinematic.
// Set PlayOnNewGame = false to go back to the older start (waking Wick at the Mender's home, WWHomeIntro).
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Wickwood
{
    public class WWOpening : MonoBehaviour
    {
        /// New Adventure plays this cinematic (false = the older wake-up at the Mender's home).
        public static bool PlayOnNewGame = true;
        public const string VillageScene = "Village_Main", ArrivalSpawn = "Mender";
        /// 1 while a new adventure's cinematic is waiting to play.
        public static int Pending;

        /// The three spoken lines (subtitles), and when they show. Voice files: Resources/Opening/Line1..3.
        public static readonly string[] Lines =
        {
            "In Wickwood, every friendship shines like a golden thread.",
            "But one day, the threads began to snap... and Wickwood started to lose its colour.",
            "Wick: \"Wickwood is coming unstitched... Will you help us mend it?\"",
        };
        static readonly Vector2[] LineTimes = { new Vector2(0.8f, 5.6f), new Vector2(9.8f, 14.2f), new Vector2(21.8f, 25.8f) };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Pending = 0; }

        /// New Adventure (after WWSave.NewGame()).
        public static void StartNewAdventure()
        {
            if (PlayOnNewGame && Application.CanStreamedLevelBeLoaded(VillageScene)) Begin();
            else WWHomeIntro.Begin();
        }
        public static void Begin()
        {
            Pending = 1; WWSave.IntroDone = false;
            WWOpeningDirector.Ensure().LoadScene(VillageScene, ArrivalSpawn);
        }

        [Header("Set by the builder")]
        public Transform bigSun, bigSunHead;
        [Tooltip("The friends round Big Sun for the cinematic. 0 = Bramble and 1 = Fen (they argue).")]
        public Transform[] cast = new Transform[0];
        [Tooltip("The normal characters in the village, hidden while the cinematic's friends are out.")]
        public GameObject[] realCast = new GameObject[0];
        [Tooltip("Where the Mender sits mending, outside the cottage (blue arrow = towards Big Sun).")]
        public Transform seat;
        public GameObject mendingProps;
        public Transform needle;
        public ParticleSystem sparks, threadGlow;
        public Material threadMat;
        public CinemachineCamera cmCam;
        public TMP_FontAsset font;

        // ------------------------------------------------------------------ helpers
        static float S(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));
        static float Lin(float a, float b, float t) => Mathf.Clamp01(Mathf.InverseLerp(a, b, t));
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized; }
        static float Yaw(Vector3 d) { d.y = 0; return d.sqrMagnitude < 1e-6f ? 0f : Quaternion.LookRotation(d).eulerAngles.y; }
        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float k) => Vector3.Lerp(Vector3.Lerp(a, b, k), Vector3.Lerp(b, c, k), k);
        /// Characters' faces are their -Z side: this turns one to face a point.
        static Quaternion Facing(Vector3 from, Vector3 to) => Quaternion.LookRotation(Flat(from - to));

        static float Height(Transform root)
        {
            bool any = false; Bounds b = default;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || !r.enabled) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any ? b.size.y : 1.05f;
        }

        static bool SkipPressed()
        {
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) ||
                   (g != null && (g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame));
        }

        // ------------------------------------------------------------------ state
        WWOpeningDirector dir;
        bool running, handing;
        WWPlayerController player; CharacterController cc; WWCameraRig rig; CinemachineOrbitalFollow orbital; CinemachineBrain brain;
        CinemachineBlendDefinition oldBlend; Transform model, head, wick; WWCompanionFollow wickFollow; Light wickLight; float wickLightBase = 1f; Vector3 wickScale = Vector3.one;
        float sz = 1f, castH = 1.05f;
        Vector3 P, F, R, C, sunTop;
        readonly List<Behaviour> hidden = new List<Behaviour>(); GameObject guideTrail;
        Vector3 camSmooth; int lastShot = -1;
        Volume dofVol, greyVol; DepthOfField dof;
        readonly List<Light> lights = new List<Light>(); readonly List<float> lightBase = new List<float>();
        readonly List<GameObject> fliers = new List<GameObject>(); // butterflies and bees that could flutter across the camera
        Quaternion headRot; Behaviour headSway;
        Vector3[] castPos; Quaternion[] castRot; float[] castYawAway;
        Vector3 needleScale; bool sparkBurst;

        class Thread { public int a, b; public float snap; public LineRenderer h1, h2; public bool burst; }
        readonly List<Thread> threads = new List<Thread>();

        void Start() { StartCoroutine(Setup()); }

        void Update()
        {
            if (!running || dir == null || handing) return;
            if (SkipPressed()) dir.Skip();
            Play(dir.T);
        }

        // =====================================================================================  SET-UP
        IEnumerator Setup()
        {
            foreach (var c in cast) if (c) c.gameObject.SetActive(false);
            if (needle) needle.gameObject.SetActive(false);
            if (cmCam) cmCam.gameObject.SetActive(false);
            if (Pending != 1) yield break;   // (Play pressed straight into the village on a new adventure: WWPlayerController starts it)
            dir = WWOpeningDirector.Ensure();
            dir.SetFont(font);
            dir.SetFade(Color.black, 1f);
            yield return null; // WWPlayerController.Start places the Mender first

            player = FindFirstObjectByType<WWPlayerController>();
            if (!player) { Pending = 0; dir.Finish(); yield break; }
            cc = player.GetComponent<CharacterController>();
            model = player.model ? player.model : player.transform;
            foreach (var tr in model.GetComponentsInChildren<Transform>(true)) if (tr.name == "Head") { head = tr; break; }
            sz = Mathf.Clamp(Height(model) / 1.05f, 0.6f, 3f);
            rig = FindFirstObjectByType<WWCameraRig>(); orbital = rig ? rig.orbital : FindFirstObjectByType<CinemachineOrbitalFollow>();
            var mainCam = Camera.main; brain = mainCam ? mainCam.GetComponent<CinemachineBrain>() : null;
            var w = GameObject.Find("Wick_Companion");
            if (w) { wick = w.transform; wickScale = wick.localScale; wickFollow = w.GetComponent<WWCompanionFollow>(); wickLight = w.GetComponentInChildren<Light>(true); if (wickLight) wickLightBase = Mathf.Max(0.6f, wickLight.intensity); }

            // the stage
            P = seat.position; F = Flat(seat.forward); R = Vector3.Cross(Vector3.up, F);
            C = bigSun ? bigSun.position : Vector3.zero;
            sunTop = bigSunHead ? bigSunHead.position : C + Vector3.up * 5f;
            castPos = new Vector3[cast.Length]; castRot = new Quaternion[cast.Length]; castYawAway = new float[cast.Length];
            for (int i = 0; i < cast.Length; i++)
            {
                if (!cast[i]) continue;
                cast[i].gameObject.SetActive(true);
                castPos[i] = cast[i].position; castRot[i] = Facing(castPos[i], C);
                castYawAway[i] = Quaternion.LookRotation(Flat(C - castPos[i])).eulerAngles.y; // facing away from Big Sun (their backs to it)
            }
            if (cast.Length > 0 && cast[0]) castH = Height(cast[0]);
            foreach (var g in realCast) if (g) g.SetActive(false);
            if (mendingProps) mendingProps.SetActive(true);
            if (needle) needleScale = needle.localScale;

            // the game steps aside
            player.InputLocked = true; player.StopAuto(); player.enabled = false; if (cc) cc.enabled = false;
            player.transform.position = P;
            if (rig) rig.enabled = false;
            if (wickFollow) wickFollow.enabled = false;
            if (wick) wick.gameObject.SetActive(false);
            HideGame(true);
            if (brain) { oldBlend = brain.DefaultBlend; brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f); }
            if (cmCam) { cmCam.Priority = 1000; cmCam.gameObject.SetActive(true); }
            MakeVolumes();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional || (wick && l.transform.IsChildOf(wick)) || (needle && l.transform.IsChildOf(needle))) continue;
                lights.Add(l); lightBase.Add(l.intensity);
            }
            if (bigSunHead) { headRot = bigSunHead.localRotation; headSway = bigSunHead.GetComponent<WWSway>(); if (headSway) headSway.enabled = false; }
            BuildThreads();
            foreach (var b in FindObjectsByType<WWButterfly>(FindObjectsSortMode.None)) if (b.gameObject.activeSelf) { b.gameObject.SetActive(false); fliers.Add(b.gameObject); }
            foreach (var o in FindObjectsByType<WWOrbiter>(FindObjectsSortMode.None)) if (o.gameObject.activeSelf) { o.gameObject.SetActive(false); fliers.Add(o.gameObject); }

            dir.StartClock();
            running = true;
            Play(0f);
        }

        void MakeVolumes()
        {
            var go = new GameObject("Opening_DoF"); go.transform.SetParent(transform, false);
            dofVol = go.AddComponent<Volume>(); dofVol.isGlobal = true; dofVol.priority = 100;
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); dofVol.profile = p;
            dof = p.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focalLength.Override(50f); dof.aperture.Override(4f); dof.focusDistance.Override(10f);
            // the colour draining away: a grey grade blended in by weight
            var g2 = new GameObject("Opening_Grey"); g2.transform.SetParent(transform, false);
            greyVol = g2.AddComponent<Volume>(); greyVol.isGlobal = true; greyVol.priority = 101; greyVol.weight = 0f;
            var q = ScriptableObject.CreateInstance<VolumeProfile>(); greyVol.profile = q;
            var ca = q.Add<ColorAdjustments>(); ca.saturation.Override(-82f); ca.postExposure.Override(-0.35f); ca.contrast.Override(-8f);
            var vg = q.Add<Vignette>(); vg.intensity.Override(0.38f); vg.smoothness.Override(0.5f);
        }
        void Focus(float d, float aperture) { if (dof) { dof.focusDistance.value = Mathf.Max(0.2f, d); dof.aperture.value = aperture; } }

        // ---- golden threads: a ring linking the friends, and a thread from each friend up to Big Sun
        void BuildThreads()
        {
            int n = cast.Length;
            var order = new List<Thread>();
            for (int i = 0; i < n; i++) order.Add(new Thread { a = i, b = (i + 1) % n });   // ring (0-1 is Bramble-Fen)
            for (int i = 0; i < n; i++) order.Add(new Thread { a = i, b = -1 });            // spokes to Big Sun
            var rng = new System.Random(5);
            float next = 10.4f;
            var rest = new List<Thread>(); foreach (var th in order) if (!(th.a == 0 && th.b == 1)) rest.Add(th);
            for (int i = rest.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); var tmp = rest[i]; rest[i] = rest[j]; rest[j] = tmp; }
            foreach (var th in order) if (th.a == 0 && th.b == 1) th.snap = 9.6f;        // Bramble and Fen's thread goes first (in time with the music)
            foreach (var th in rest) { th.snap = next; next += 0.24f; }
            foreach (var th in order)
            {
                th.h1 = Line("Thread_" + th.a + "_" + th.b + "_A"); th.h2 = Line("Thread_" + th.a + "_" + th.b + "_B");
                threads.Add(th);
            }
        }
        LineRenderer Line(string name)
        {
            var go = new GameObject(name); go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>(); lr.sharedMaterial = threadMat; lr.positionCount = 10; lr.useWorldSpace = true;
            lr.widthMultiplier = 0.07f; lr.numCapVertices = 3; lr.shadowCastingMode = ShadowCastingMode.Off; lr.receiveShadows = false;
            lr.textureMode = LineTextureMode.Stretch;
            return lr;
        }
        Vector3 Chest(int i) => i < 0 ? sunTop : (cast[i] ? cast[i].position + Vector3.up * castH * 0.55f : C);

        /// A soft hanging curve from a to b (sag in the middle).
        static void Curve(LineRenderer lr, Vector3 a, Vector3 b, float sag)
        {
            int n = lr.positionCount;
            for (int k = 0; k < n; k++) { float u = k / (n - 1f); lr.SetPosition(k, Vector3.Lerp(a, b, u) + Vector3.down * sag * 4f * u * (1f - u)); }
        }

        void Threads(float t)
        {
            foreach (var th in threads)
            {
                Vector3 a = Chest(th.a), b = Chest(th.b);
                float len = Vector3.Distance(a, b);
                Vector3 mid = (a + b) * 0.5f + Vector3.down * len * 0.06f + Vector3.up * Mathf.Sin(t * 1.3f + th.a) * 0.05f;
                if (t < th.snap)
                {
                    float grow = S(0.2f + th.a * 0.1f, 1.6f + th.a * 0.1f, t);   // the threads draw themselves in at the start
                    Curve(th.h1, a, Vector3.Lerp(a, mid, grow), len * 0.03f);
                    Curve(th.h2, Vector3.Lerp(b, mid, grow), b, len * 0.03f);
                    th.h1.widthMultiplier = th.h2.widthMultiplier = 0.07f * (1f + 0.25f * Mathf.Sin(t * 3f + th.b));
                    if (threadGlow && Random.value < 0.25f) Emit(threadGlow, Vector3.Lerp(a, b, Random.value) + Vector3.down * len * 0.04f, 1);
                }
                else
                {
                    if (!th.burst) { th.burst = true; if (sparks) Emit(sparks, mid, th.a == 0 && th.b == 1 ? 40 : 18); }
                    float k = Lin(th.snap, th.snap + 1.3f, t), e = 1f - Mathf.Pow(1f - k, 2f);
                    Vector3 hangA = a + Vector3.down * len * 0.3f + (mid - a).normalized * len * 0.08f, hangB = b + Vector3.down * len * 0.3f + (mid - b).normalized * len * 0.08f;
                    Curve(th.h1, a, Vector3.Lerp(mid, hangA, e), len * 0.04f * (1f - e));
                    Curve(th.h2, Vector3.Lerp(mid, hangB, e), b, len * 0.04f * (1f - e));
                    th.h1.widthMultiplier = th.h2.widthMultiplier = 0.07f * (1f - k);
                }
                bool on = th.h1.widthMultiplier > 0.001f && t < 15f;
                th.h1.enabled = th.h2.enabled = on;
            }
        }
        static void Emit(ParticleSystem ps, Vector3 at, int count)
        {
            var ep = new ParticleSystem.EmitParams { position = at, applyShapeToPosition = true };
            ps.Emit(ep, count);
        }

        // =====================================================================================  THE FILM
        void Play(float t)
        {
            if (dir.Skipped) { BeginHandOver(0.6f); return; }
            dir.SetFade(Color.black, 1f - S(0f, 1.4f, t));
            int line = -1; for (int i = 0; i < Lines.Length; i++) if (t >= LineTimes[i].x && t < LineTimes[i].y) line = i;
            dir.Line(line, line >= 0 ? Lines[line] : null);

            // ---- the colour drains away, then a little comes back with the golden needle
            float grey = S(10.2f, 13.6f, t) * (1f - 0.7f * S(25.4f, 27.8f, t));
            if (greyVol) greyVol.weight = grey;
            for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = lightBase[i] * (1f - 0.65f * grey);
            if (bigSunHead) bigSunHead.localRotation = headRot * Quaternion.Euler(32f * S(11f, 13.8f, t) * (1f - 0.5f * S(25.6f, 28f, t)), 0, 0);

            // ---- friends round Big Sun (until the camera leaves them, then the normal village characters come back)
            bool castOut = t < 21.8f;
            for (int i = 0; i < cast.Length; i++)
            {
                if (!cast[i]) continue;
                if (cast[i].gameObject.activeSelf != castOut) cast[i].gameObject.SetActive(castOut);
                if (!castOut) continue;
                Quaternion rot = castRot[i]; Vector3 cp = castPos[i];
                float hop = Mathf.Abs(Mathf.Sin(t * 5f + i * 1.3f)) * 0.06f * castH * (1f - S(9f, 10f, t));  // happy bouncing
                if (i == 0 || i == 1)
                {   // Bramble and Fen: face each other, argue (cross little hops), then turn their backs
                    int other = 1 - i;
                    var faceOther = Facing(castPos[i], castPos[other]);
                    var backTurned = Quaternion.LookRotation(Flat(castPos[other] - castPos[i]));
                    rot = Quaternion.Slerp(rot, faceOther, S(7.1f, 7.6f, t));
                    rot = Quaternion.Slerp(rot, backTurned, S(9.2f, 9.8f, t));
                    if (t > 7.6f && t < 9.2f) hop = Mathf.Abs(Mathf.Sin((t - 7.6f) * 14f + i * 1.6f)) * 0.12f * castH;
                }
                else rot = Quaternion.Slerp(rot, Quaternion.Euler(0, castYawAway[i], 0), S(10.6f + i * 0.25f, 11.4f + i * 0.25f, t));
                cast[i].SetPositionAndRotation(cp + Vector3.up * hop, rot);
            }
            if (!castOut) foreach (var g in realCast) if (g && !g.activeSelf) g.SetActive(true);
            Threads(t);

            // ---- the Mender: sitting outside the cottage mending, looks up at Wick, takes the needle, stands, steps out
            float stand = S(26.0f, 26.8f, t), step = S(27.6f, 29.0f, t);
            Vector3 root = P + F * (1.0f * sz * step);
            player.transform.position = root;
            float look = 1f - S(19.3f, 20.0f, t);                       // head down over the mending, then up at Wick
            float walkBob = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.045f * sz * Mathf.Sin(Mathf.PI * Lin(27.6f, 29.0f, t));
            model.localPosition = Vector3.up * (-0.16f * sz * (1f - stand) + 0.08f * sz * Mathf.Sin(Mathf.PI * Lin(26.0f, 26.8f, t)) + walkBob);
            model.rotation = Quaternion.Euler(14f * look * (1f - stand), Yaw(F), 0f);
            Vector3 hd = head ? head.position : root + Vector3.up * 0.8f * sz;

            // ---- Wick: the last little light rises from Big Sun and flies to the Mender
            bool wickOut = t >= 14.0f;
            if (wick && wick.gameObject.activeSelf != wickOut) wick.gameObject.SetActive(wickOut);
            Vector3 wp = WickPos(t), wd = WickPos(t + 0.05f) - wp;
            if (wick && wickOut)
            {
                wick.position = wp;
                wick.localScale = wickScale * Mathf.Lerp(0.15f, 1f, S(14.0f, 14.8f, t));
                Quaternion want = t < 19.6f && wd.sqrMagnitude > 1e-5f ? Quaternion.LookRotation(Flat(-wd)) : Facing(wp, t < 26.4f ? hd : (Camera.main ? Camera.main.transform.position : hd));
                wick.rotation = Quaternion.Slerp(wick.rotation, want, 1f - Mathf.Exp(-6f * Time.deltaTime));
                if (wickLight) wickLight.intensity = wickLightBase * (1.6f + 0.25f * (t > 21.8f && t < 25.8f ? Mathf.Abs(Mathf.Sin((t - 21.8f) * 6.5f)) : 0f));
            }

            // ---- the golden needle
            if (needle)
            {
                bool show = t >= 23.6f && t < 26.6f;
                if (needle.gameObject.activeSelf != show) needle.gameObject.SetActive(show);
                if (show)
                {
                    Vector3 hands = root + F * 0.45f * sz + Vector3.up * 0.55f * sz;
                    Vector3 np = Bezier(wp + Vector3.up * 0.2f * sz, (wp + hands) * 0.5f + Vector3.up * 0.6f * sz, hands, S(24.0f, 25.2f, t));
                    needle.position = np + Vector3.up * Mathf.Sin(t * 3f) * 0.03f * sz;
                    needle.rotation = Quaternion.Euler(25f, t * 90f, 35f);
                    needle.localScale = needleScale * sz * S(23.6f, 24.0f, t) * (1f - S(26.2f, 26.6f, t));
                    if (!sparkBurst && t >= 25.3f && sparks) { sparkBurst = true; Emit(sparks, hands, 60); }
                }
            }

            // ---- camera
            int shot; Vector3 pos, at; float fov, aperture = 4f, focus;
            float sc = castH / 1.05f;
            Vector3 pairMid = cast.Length > 1 && cast[0] && cast[1] ? (castPos[0] + castPos[1]) * 0.5f : C + F * 6f;
            Vector3 dirA = Flat(pairMid - C);
            if (t < 7.0f)
            {   // 1: from the sky down to the friends round Big Sun
                shot = 0; float k = S(0f, 7f, t);
                Vector3 d = Quaternion.AngleAxis(-35f, Vector3.up) * dirA;
                pos = Vector3.Lerp(C + d * 26f + Vector3.up * 20f, C + d * 9f + Vector3.up * 2.6f, k);
                at = Vector3.Lerp(C + Vector3.up * 1f, C + Vector3.up * 1.4f, k); fov = Mathf.Lerp(50f, 44f, k); aperture = 8f;
            }
            else if (t < 10.1f)
            {   // 2: Bramble and Fen arguing; their thread snaps
                shot = 1; float k = S(7f, 10.1f, t);
                Vector3 side = Vector3.Cross(Vector3.up, Flat(castPos[1] - castPos[0])); if (Vector3.Dot(side, pairMid - C) < 0) side = -side;
                pos = pairMid + side * Mathf.Lerp(4.2f, 3.5f, k) * sc + Vector3.up * 1.2f * sc;
                at = pairMid + Vector3.up * 0.55f * sc; fov = 40f; aperture = 4f;
            }
            else if (t < 14.2f)
            {   // 3: pulling back as every thread snaps and the colour drains away
                shot = 2; float k = S(10.1f, 14.2f, t);
                Vector3 d = Quaternion.AngleAxis(70f, Vector3.up) * dirA;
                pos = Vector3.Lerp(C + d * 10f + Vector3.up * 3.5f, C + d * 17f + Vector3.up * 9f, k);
                at = C + Vector3.up * 2.5f; fov = 46f; aperture = 8f;
            }
            else if (t < 19.4f)
            {   // 4: chasing Wick across the grey village
                // high above the treetops, off to one side, following the little light across the grey village
                shot = 3; Vector3 route = Flat(P - C), side = Vector3.Cross(Vector3.up, route);
                Vector3 mid = (C + P) * 0.5f;
                pos = mid + side * 16f + Vector3.up * 13f - route * 4f + route * 8f * S(14.9f, 19.4f, t);
                at = wp; fov = 46f; aperture = 11f;
                if (t < 14.9f) { pos = sunTop + Flat(P - C) * -5f + Vector3.up * 1.5f; at = sunTop; }    // the little light appears at Big Sun
            }
            else if (t < 21.8f)
            {   // 5: the Mender, mending outside the cottage, looks up as Wick arrives
                shot = 4; float k = S(19.4f, 21.8f, t);
                pos = P + (R * 2.3f + F * 2.6f + Vector3.up * 1.25f) * sz * Mathf.Lerp(1f, 0.9f, k);
                at = Vector3.Lerp(hd, wp, 0.4f); fov = 40f; aperture = 3.2f;
            }
            else if (t < 26.0f)
            {   // 6: close, side by side: Wick asks for help and gives the Mender the golden needle
                shot = 5; float k = S(21.8f, 26f, t);
                pos = P + (R * Mathf.Lerp(2.0f, 1.75f, k) + F * 0.6f + Vector3.up * 0.9f) * sz;
                at = Vector3.Lerp((hd + wp) * 0.5f, root + F * 0.45f * sz + Vector3.up * 0.6f * sz, S(24.2f, 25.4f, t) * 0.6f); fov = 36f; aperture = 2.8f;
            }
            else
            {   // 7: round behind the Mender to Threadwell Green - then the game camera takes over
                shot = 6; float k = S(26f, 29.2f, t);
                Vector3 around = Quaternion.AngleAxis(180f * k, Vector3.up) * F;
                pos = root + (around * Mathf.Lerp(2.4f, 4.6f, k) + Vector3.up * Mathf.Lerp(0.9f, 2.6f, k)) * sz;
                at = Vector3.Lerp(hd, C + Vector3.up * 3f, S(26.6f, 29.2f, t)); fov = Mathf.Lerp(40f, 46f, k); aperture = Mathf.Lerp(2.8f, 8f, k);
            }
            if (shot >= 3) pos = Unblocked(shot == 3 ? wp : hd, pos);
            if (shot != lastShot) { camSmooth = pos; lastShot = shot; }
            else camSmooth = Vector3.Lerp(camSmooth, pos, 1f - Mathf.Exp(-(shot == 3 ? 6f : 14f) * Time.deltaTime));
            if (cmCam)
            {
                cmCam.transform.SetPositionAndRotation(camSmooth, Quaternion.LookRotation(at - camSmooth));
                var lens = cmCam.Lens; lens.FieldOfView = fov; lens.NearClipPlane = 0.05f; cmCam.Lens = lens;
            }
            focus = shot == 1 ? Vector3.Distance(camSmooth, pairMid) : shot == 3 ? Vector3.Distance(camSmooth, wp) : shot >= 4 ? Vector3.Distance(camSmooth, hd) : Vector3.Distance(camSmooth, at);
            Focus(focus, aperture);

            if (t >= 29.2f) BeginHandOver(1.5f);
        }

        /// Wick's flight: out of Big Sun, a high arc over the roofs, a hover in front of the Mender, then to the shoulder.
        Vector3 WickPos(float t)
        {
            Vector3 start = sunTop;
            Vector3 hover = P + (F * 1.15f + Vector3.up * 1.0f) * sz;
            Vector3 ctrl = (start + hover) * 0.5f + Vector3.up * 9f;
            Vector3 p = Bezier(start, ctrl, hover, S(14.6f, 19.8f, t));
            p += Vector3.up * (Mathf.Sin(t * 2.4f) * 0.06f * sz + (t > 21.8f && t < 25.8f ? Mathf.Abs(Mathf.Sin((t - 21.8f) * 7f)) * 0.04f * sz : 0f));
            Vector3 root = P + F * (1.0f * sz * S(27.6f, 29.0f, t));
            var off = wickFollow ? wickFollow.offset : new Vector3(0.8f, 0.55f, -0.35f);
            Vector3 shoulder = root + Quaternion.LookRotation(F) * new Vector3(off.x, 0, off.z) * sz + Vector3.up * off.y * sz;
            return Vector3.Lerp(p, shoulder, S(26.2f, 27.8f, t));
        }

        /// Keeps the camera out of walls, roofs and trees: if something is between the subject and the camera, come closer.
        Vector3 Unblocked(Vector3 target, Vector3 want)
        {
            Vector3 d = want - target; float len = d.magnitude; if (len < 0.05f) return want;
            d /= len;
            float best = len;
            foreach (var h in Physics.SphereCastAll(target, 0.2f, d, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance <= 0f) continue;
                var tr = h.collider.transform;
                if (player && tr.IsChildOf(player.transform)) continue;
                if (wick && tr.IsChildOf(wick)) continue;
                if (h.collider is TerrainCollider && want.y > h.point.y + 0.2f) continue;
                best = Mathf.Min(best, Mathf.Max(0.6f, h.distance - 0.15f));
            }
            return target + d * best;
        }

        void HideGame(bool hide)
        {
            if (hide)
            {
                hidden.Clear();
                foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    if (c.enabled && c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && c.gameObject.scene == gameObject.scene) { c.enabled = false; hidden.Add(c); }
                foreach (var g in FindObjectsByType<WWGuide>(FindObjectsSortMode.None)) if (g.enabled) { g.enabled = false; hidden.Add(g); }
                foreach (var p in FindObjectsByType<WWPauseMenu>(FindObjectsSortMode.None)) if (p.enabled) { p.enabled = false; hidden.Add(p); }
                guideTrail = GameObject.Find("GuideTrail"); if (guideTrail) guideTrail.SetActive(false);
            }
            else
            {
                foreach (var b in hidden) if (b) b.enabled = true;
                hidden.Clear();
                if (guideTrail) guideTrail.SetActive(true);
            }
        }

        // ------------------------------------------------------------------ the hand-over to the game
        void BeginHandOver(float blend) { if (handing) return; handing = true; StartCoroutine(HandOver(blend)); }

        IEnumerator HandOver(float blend)
        {
            Vector3 endPos = P + F * 1.0f * sz;
            player.transform.position = endPos;
            model.localPosition = Vector3.zero; model.rotation = Quaternion.Euler(0, Yaw(F), 0);
            foreach (var c in cast) if (c) c.gameObject.SetActive(false);
            foreach (var g in realCast) if (g) g.SetActive(true);
            foreach (var th in threads) { if (th.h1) th.h1.enabled = false; if (th.h2) th.h2.enabled = false; }
            if (needle) needle.gameObject.SetActive(false);
            if (wick) { wick.gameObject.SetActive(true); wick.localScale = wickScale; wick.position = WickPos(29.2f); }
            if (orbital) { orbital.VerticalAxis.Value = 20f; orbital.RadialAxis.Value = 1f; }
            if (rig) rig.SnapBehind(Yaw(F)); else if (orbital) orbital.HorizontalAxis.Value = Yaw(F);
            if (brain) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blend);
            dir.Line(-1, null);
            yield return null;
            if (cmCam) cmCam.gameObject.SetActive(false);   // the brain blends smoothly into the normal orbit camera
            float g0 = greyVol ? greyVol.weight : 0f;
            for (float t = 0; t < blend; t += Time.deltaTime)
            {
                float k = t / blend;
                if (dofVol) dofVol.weight = 1f - k;
                if (greyVol) greyVol.weight = g0 * (1f - k);
                for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = Mathf.Lerp(lights[i].intensity, lightBase[i], k);
                if (bigSunHead) bigSunHead.localRotation = Quaternion.Slerp(bigSunHead.localRotation, headRot, k);
                dir.SetFade(Color.black, Mathf.Min(dir.FadeAlpha, 1f - t / Mathf.Max(0.01f, blend * 0.5f)));
                yield return null;
            }
            RestoreWorld();
            foreach (var g in fliers) if (g) g.SetActive(true);

            // the game begins
            if (cc) cc.enabled = true;
            player.enabled = true; player.Teleport(endPos + Vector3.up * 0.05f); player.InputLocked = false;
            if (rig) rig.enabled = true;
            if (wickFollow) wickFollow.enabled = true;
            HideGame(false);
            Pending = 0; WWSave.IntroDone = true;
            running = false;
            dir.Finish();
            yield return new WaitForSeconds(0.6f);
            if (brain) brain.DefaultBlend = oldBlend;
            // Wick explains the golden trail (WWGlowOne "wick_arrive"), then the tour of Threadwell Green begins
            var welcome = WWGlowOne.Get("wick_arrive");
            if (welcome != null && WWDialogue.I && !WWStory.Has(WWHomeIntro.WickJoined))
                WWDialogue.I.Play(welcome, () => { if (WWHud.I) WWHud.I.Show("Threadwell Green! Walk over to Big Sun and say hello."); });
            else
            {
                WWStory.Set(WWHomeIntro.WickJoined);
                if (WWHud.I) WWHud.I.Show("Threadwell Green! Walk over to Big Sun and say hello.");
            }
        }

        void RestoreWorld()
        {
            for (int i = 0; i < lights.Count; i++) if (lights[i]) lights[i].intensity = lightBase[i];
            if (bigSunHead) { bigSunHead.localRotation = headRot; if (headSway) headSway.enabled = true; }
            if (dofVol) Destroy(dofVol.gameObject);
            if (greyVol) Destroy(greyVol.gameObject);
            foreach (var th in threads) { if (th.h1) Destroy(th.h1.gameObject); if (th.h2) Destroy(th.h2.gameObject); }
            threads.Clear();
        }

        void OnDestroy()
        {
            if (running && player) { player.enabled = true; player.InputLocked = false; if (cc) cc.enabled = true; HideGame(false); }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.9f);
            if (seat) { Gizmos.DrawWireSphere(seat.position, 0.5f); Gizmos.DrawLine(seat.position, seat.position + seat.forward * 2f); }
            if (cast != null) foreach (var c in cast) if (c) Gizmos.DrawWireSphere(c.position, 0.4f);
        }
    }
}
