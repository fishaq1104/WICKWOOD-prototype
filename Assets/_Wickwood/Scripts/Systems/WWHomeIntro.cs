// Wickwood - the start of a new adventure at the Mender's home. Plays once per new game (WWSave.IntroDone).
//
//   Inside  (Cottage_Interior): the Mender wakes up by the bed and the camera takes a slow look round the cosy home.
//           Wick is fast asleep on the table: the golden trail leads the Mender over, and pressing E wakes him up
//           ("Oh hiiii! I'm Wick, your guide..."). Then Wick floats to the Mender's shoulder and they walk out together.
//   Outside (Village_Main)    : the Mender steps out onto the doorstep and walks the garden path (WWNav) to the middle
//           of Threadwell Green, following the golden guide trail. Then the player takes over.
//
// Reuses the existing systems: WWPlayerController walks (MoveTo) so the usual walk animation plays, the Cinemachine
// orbit camera is the intro camera (WWCameraRig is paused while it plays), WWDialogue speaks, WWHud shows the notices.
// Press E (gamepad X) to skip any time. One component per scene, placed by Wickwood > Start > Build Home Start.
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Wickwood
{
    public class WWHomeIntro : MonoBehaviour
    {
        public enum Stage { Inside, Outside }

        /// 0 = nothing to play, 1 = wake up inside, 2 = walk outside. Set by Begin() for a new game.
        public static int Pending;
        /// Spawn ids used by the introduction.
        public const string BedSpawn = "Bed", DoorSpawn = "Mender";

        /// Starts a new adventure at home (after WWSave.NewGame()).
        public static void Begin() { Pending = 1; WWSave.IntroDone = false; WWSceneLoader.Load("Cottage_Interior", BedSpawn); }

        public Stage stage = Stage.Inside;
        [Tooltip("Inside: stops on the way to the front door (the last one is the door).")]
        public Transform[] walk = new Transform[0];
        [Tooltip("Outside: where the walk ends, in the middle of Threadwell Green.")]
        public Transform arrive;
        [Tooltip("Outside: what the Mender looks at on arrival (Big Sun).")]
        public Transform lookAt;
        [Tooltip("Inside: how long the camera looks round the room (seconds).")]
        public float lookRound = 4f;
        [Tooltip("Inside: where Wick sleeps until the Mender wakes him.")]
        public Transform wickSpot;
        [Tooltip("Inside: the 'Wake up Wick' interaction (WWInteractable + WWTalk \"wick_wake\"), shown only during the intro.")]
        public GameObject wakeWick;
        [Tooltip("Inside: the front door interaction, hidden until Wick is awake (so the Mender can't leave without him).")]
        public GameObject door;

        /// The story flag set when Wick wakes up (WWGlowOne "wick_wake").
        public const string WickJoined = "WickJoined";
        Transform wick; WWCompanionFollow wickFollow; Transform zzz; bool wickAsleep, wickFlying;
        static WWHomeIntro inside; // the running wake-up, so Wick's conversation can make him fly up

        /// Called by Wick's wake-up conversation (WWGlowOne "wick_wake"): he lifts off the table and flies up to the Mender.
        public static void WickWakesUp() { if (inside && inside.wick) inside.StartCoroutine(inside.FlyUp()); }

        IEnumerator FlyUp()
        {
            wickAsleep = false; wickFlying = true;
            Vector3 from = wick.position; var p = player ? player.transform.position : from;
            var toMender = p - from; toMender.y = 0;
            // hover in front of the Mender's face, a little to the side of the table
            Vector3 to = from + toMender * 0.45f + Vector3.up * 0.75f;
            float startYaw = wick.eulerAngles.y, faceYaw = Yaw(from - p); // Wick's face is his -Z side: +Z points away from the Mender
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                float k = t / 1.2f, e = 1f - Mathf.Pow(1f - k, 3f);                 // ease out
                float hop = Mathf.Sin(k * Mathf.PI) * 0.25f;                           // a little pop as he wakes
                wick.position = Vector3.Lerp(from, to, e) + Vector3.up * hop;
                wick.rotation = Quaternion.Euler(0, startYaw + Mathf.DeltaAngle(startYaw, faceYaw) * e + 360f * e, Mathf.Lerp(12f, 0f, e * 2f));
                yield return null;
            }
            // happy hovering while he talks
            while (wickFlying)
            {
                wick.position = to + Vector3.up * Mathf.Sin(Time.time * 2.4f) * 0.06f;
                wick.rotation = Quaternion.Euler(0, faceYaw + Mathf.Sin(Time.time * 1.7f) * 6f, 0);
                yield return null;
            }
        }

        WWPlayerController player; WWCameraRig rig; CinemachineOrbitalFollow orbital;
        bool skip, running, followCamera = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Pending = 0; }

        void Start()
        {
            int want = stage == Stage.Inside ? 1 : 2;
            // Unity's Play button straight into the home on a new adventure: play the wake-up here too
            if (stage == Stage.Inside && Pending == 0 && !WWSave.IntroDone && !WWSceneLoader.Used) Pending = 1;
            if (stage == Stage.Inside && Pending != 1 && wakeWick) wakeWick.SetActive(false); // Wick only sleeps on the table once
            if (stage == Stage.Inside) inside = this;
            if (Pending != want) return;
            player = FindFirstObjectByType<WWPlayerController>();
            rig = FindFirstObjectByType<WWCameraRig>();
            orbital = rig ? rig.orbital : FindFirstObjectByType<CinemachineOrbitalFollow>();
            if (!player) { Pending = 0; return; }
            StartCoroutine(stage == Stage.Inside ? Inside() : Outside());
        }

        void Update()
        {
            if (wickAsleep && wick && wickSpot) // a sleepy lantern: slow breathing bob, a little tilt, floating z's
            {
                float t = Time.time;
                wick.position = wickSpot.position + Vector3.up * (Mathf.Sin(t * 1.3f) * 0.04f);
                wick.rotation = Quaternion.Euler(0, wickSpot.eulerAngles.y, 12f + Mathf.Sin(t * 0.9f) * 3f);
                if (zzz)
                {
                    zzz.position = wickSpot.position + new Vector3(0.6f, 1.0f + Mathf.Repeat(t * 0.25f, 0.35f), 0); // drifting up beside the lantern (it is about 1 m tall)
                    var cam = Camera.main; if (cam) zzz.rotation = Quaternion.LookRotation(zzz.position - cam.transform.position);
                }
            }
            // E / gamepad X skips (not while Wick is talking: there E moves the conversation on)
            if (running && !WWUIState.AnyOpen && WWInput.I != null && WWInput.I.Interact.WasPressedThisFrame()) skip = true;
        }

        // ------------------------------------------------------------------ helpers
        void Lock(bool on)
        {
            running = on;
            player.InputLocked = on; if (!on) player.StopAuto();
            if (rig) rig.enabled = !on;
            if (WWHud.I) WWHud.I.SetHint(on ? "Press  E  to skip" : null);
        }

        static float Yaw(Vector3 dir) { dir.y = 0; return dir.sqrMagnitude < 0.0001f ? 0f : Quaternion.LookRotation(dir).eulerAngles.y; }

        /// The camera eases round behind the Mender's facing (the orbit camera stays in charge of framing).
        void FollowCamera(float sharp = 2.5f)
        {
            if (!orbital || !player.model) return;
            float yaw = player.model.eulerAngles.y;
            orbital.HorizontalAxis.Value = Mathf.LerpAngle(orbital.HorizontalAxis.Value, yaw, 1f - Mathf.Exp(-sharp * Time.deltaTime));
            orbital.VerticalAxis.Value = Mathf.Lerp(orbital.VerticalAxis.Value, 18f, 1f - Mathf.Exp(-2f * Time.deltaTime));
        }

        /// Walks the Mender along a list of points; returns early when skipped. Gives up on a point it cannot reach.
        IEnumerator WalkAlong(List<Vector3> pts, float speed01)
        {
            for (int i = 1; i < pts.Count && !skip; i++)
            {
                player.MoveTo(pts[i], speed01);
                float window = 0f; Vector3 last = player.transform.position;
                while (!player.AutoArrived && !skip)
                {
                    if (followCamera) FollowCamera();
                    // never get stuck on a prop: if the Mender hardly moved in 1.5 s, hop to the next stop
                    window += Time.deltaTime;
                    if (window >= 1.5f)
                    {
                        if ((player.transform.position - last).sqrMagnitude < 0.04f) { player.Teleport(pts[i] + Vector3.up * 0.1f); player.StopAuto(); }
                        window = 0f; last = player.transform.position;
                    }
                    yield return null;
                }
            }
            player.StopAuto();
        }

        IEnumerator WaitForLoadingScreen() { yield return new WaitForSecondsRealtime(0.9f); }

        // ------------------------------------------------------------------ inside the home
        IEnumerator Inside()
        {
            Lock(true);
            yield return null; // let WWPlayerController.Start run first
            var bed = WWSpawnPoint.Find(BedSpawn); // always wake up by the bed (also when Play was pressed in this scene)
            if (bed) { player.Teleport(bed.transform.position + Vector3.up * 0.1f); if (player.model) player.model.rotation = Quaternion.Euler(0, bed.transform.eulerAngles.y, 0); }
            if (door) door.SetActive(false);
            SleepWick();

            // the camera looks from the open side of the room (the bed is in the corner behind the Mender):
            // it starts east of the Mender, by the fire, and drifts round to the south, by the front door
            const float fromH = 270f, toH = 360f;
            if (orbital) { orbital.HorizontalAxis.Value = fromH; orbital.VerticalAxis.Value = 20f; orbital.RadialAxis.Value = 0.8f; }
            if (WWHud.I) WWHud.I.Toast("Good morning!", "The Mender's Home", WWHud.I.journalIcon);
            yield return WaitForLoadingScreen();
            for (float t = 0; t < lookRound && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / lookRound);
                if (orbital) { orbital.HorizontalAxis.Value = Mathf.Lerp(fromH, toH, k); orbital.RadialAxis.Value = Mathf.Lerp(0.8f, 0.75f, k); orbital.VerticalAxis.Value = Mathf.Lerp(20f, 30f, k); }
                yield return null;
            }
            skip = false;

            // the player's turn: walk over to sleepy Wick (the golden trail shows the way) and press E to wake him
            if (wakeWick && !WWStory.Has(WickJoined))
            {
                float toWick = wickSpot ? Yaw(wickSpot.position - player.transform.position) : 0f;
                for (float t = 0; t < 0.6f; t += Time.deltaTime) { if (orbital) orbital.HorizontalAxis.Value = Mathf.LerpAngle(orbital.HorizontalAxis.Value, toWick, t / 0.6f); yield return null; }
                Lock(false);
                if (WWHud.I) { WWHud.I.SetHint("Walk to Wick and press  E  to wake him up"); WWHud.I.Toast("Wick is asleep!", "Follow the trail and wake him up", WWHud.I.journalIcon); }
                while (!WWStory.Has(WickJoined)) yield return null;   // set by Wick's wake-up conversation
                while (WWUIState.AnyOpen) yield return null;
                Lock(true);
            }
            if (wakeWick) wakeWick.SetActive(false);
            WakeWick();
            for (float t = 0; t < 1f; t += Time.deltaTime) yield return null; // Wick floats up to the Mender's shoulder
            if (door) door.SetActive(true);

            // to the front door (the camera stays by the door, watching the Mender come towards it), then outside
            if (orbital) { orbital.HorizontalAxis.Value = toH; orbital.VerticalAxis.Value = 30f; orbital.RadialAxis.Value = 0.75f; }
            followCamera = false;
            // the Mender may be anywhere in the room now: go round the furniture to the front door (the last stop)
            var pts = new List<Vector3>();
            var doorStop = walk.Length > 0 && walk[walk.Length - 1] ? walk[walk.Length - 1].position : player.transform.position;
            if (!WWNav.FindPath(player.transform.position, doorStop, pts)) { pts.Clear(); pts.Add(player.transform.position); foreach (var w in walk) if (w) pts.Add(w.position); }
            yield return WalkAlong(pts, 0.75f);
            Pending = 2;
            running = false;
            WWSceneLoader.Load("Village_Main", DoorSpawn);
        }

        // ------------------------------------------------------------------ outside: down the garden path
        IEnumerator Outside()
        {
            Lock(true);
            if (orbital && player.model) { orbital.HorizontalAxis.Value = player.model.eulerAngles.y; orbital.VerticalAxis.Value = 20f; }
            if (WWHud.I) WWHud.I.Toast("Your adventure begins!", "Follow the golden trail!", WWHud.I.mapIcon);
            yield return WaitForLoadingScreen();
            for (float t = 0; t < 0.8f && !skip; t += Time.deltaTime) { FollowCamera(); yield return null; } // a breath on the doorstep

            if (arrive)
            {
                var pts = new List<Vector3>();
                if (!WWNav.FindPath(player.transform.position, arrive.position, pts)) { pts.Clear(); pts.Add(player.transform.position); pts.Add(arrive.position); }
                yield return WalkAlong(pts, 0.85f);
                if (skip) player.Teleport(arrive.position + Vector3.up * 0.1f);
            }

            // arrived: face Big Sun, camera behind, the player takes over
            float yaw = lookAt ? Yaw(lookAt.position - player.transform.position) : (player.model ? player.model.eulerAngles.y : 0f);
            if (player.model) player.model.rotation = Quaternion.Euler(0, yaw, 0);
            if (rig) rig.SnapBehind(yaw); else if (orbital) orbital.HorizontalAxis.Value = yaw;
            Pending = 0;
            WWSave.IntroDone = true;
            Lock(false);
            if (WWHud.I) WWHud.I.Show("Threadwell Green! Walk over to Big Sun and say hello.");
        }

        void OnDestroy() { if (running && player) player.InputLocked = false; if (inside == this) inside = null; }

        // ------------------------------------------------------------------ Wick asleep on the table
        void SleepWick()
        {
            var go = GameObject.Find("Wick_Companion"); if (!go || !wickSpot || WWStory.Has(WickJoined)) return;
            wick = go.transform; wickFollow = go.GetComponent<WWCompanionFollow>(); if (wickFollow) wickFollow.enabled = false;
            wickAsleep = true; // sleepy bob and tilt in Update; the objective card and a notice say he is asleep
        }
        void WakeWick()
        {
            wickAsleep = false; wickFlying = false; if (zzz) Destroy(zzz.gameObject);
            if (wick) wick.rotation = Quaternion.Euler(0, wick.eulerAngles.y, 0);
            if (wickFollow) wickFollow.enabled = true;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.9f);
            Vector3? prev = null;
            foreach (var w in walk) { if (!w) continue; Gizmos.DrawWireSphere(w.position, 0.25f); if (prev.HasValue) Gizmos.DrawLine(prev.Value, w.position); prev = w.position; }
            if (arrive) Gizmos.DrawWireSphere(arrive.position, 0.6f);
        }
    }
}
