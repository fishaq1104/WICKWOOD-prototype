// Wickwood - world map: the painted village map, labelled places and a marker showing where the Mender is.
// Places the Mender has not explored yet are grey; they turn colourful once visited (and the ground the Mender
// has walked on is coloured in too). A gold star shows where to go next (from WWGuide).
// Opens with M / gamepad Select or the map button. Discovery is saved by WWProgress.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWWorldMap : MonoBehaviour
    {
        /// A labelled place on the map (built by WWUIScreens.BuildMap).
        [System.Serializable]
        public class MapPlace
        {
            public string id;                 // WWPlace.id ("brambles_shed")
            public Vector2 world;             // X / Z in Village_Main
            public float radius = 8f;         // walk this close to discover it
            public string scene;              // the place is a whole other area (e.g. Garden_Area)
            public Image label, spot, flower; public TMP_Text labelText;
        }

        public static WWWorldMap I { get; private set; }
        public GameObject root;
        public RectTransform mapRect, marker, markerGlow;
        public Vector2 worldMin = new Vector2(-83, -45), worldSize = new Vector2(150, 100);
        public TMP_Text hereText;
        public Button closeButton;
        public Transform player;

        [Header("Exploring")]
        public Image mapImage;                       // uses the "Wickwood/UI Map Reveal" material
        public MapPlace[] places = new MapPlace[0];
        [Tooltip("How far around a walked spot the map is coloured in (metres).")]
        public float walkRevealRadius = 9f;
        [Tooltip("Colour the map around a discovered place a little wider than its discovery radius.")]
        public float placeRevealScale = 1.5f;
        public Color unexploredLabel = new Color(0.82f, 0.8f, 0.76f), unexploredText = new Color(0.45f, 0.42f, 0.4f);
        public RectTransform goalMarker;             // star: where the guide trail leads
        public TMP_Text exploredText;                // "Explored 4 of 14 places"
        [Header("The Mender's home")]
        public RectTransform homeIcon;               // felt house on the Mender's home
        public GameObject startTag;                  // "Start here!" until the Mender reaches Threadwell Green

        bool open; float discoverCheck;
        Texture2D reveal; Material mapMat; bool revealDirty = true;
        Color labelColor = Color.white, textColor = new Color(0.36f, 0.22f, 0.15f);
        string sceneName;

        void Awake()
        {
            I = this; if (root) root.SetActive(false); if (closeButton) closeButton.onClick.AddListener(Close);
            sceneName = SceneManager.GetActiveScene().name;
            if (places.Length > 0 && places[0].label) labelColor = places[0].label.color;
            if (places.Length > 0 && places[0].labelText) textColor = places[0].labelText.color;
            if (mapImage && mapImage.material && mapImage.material.HasProperty("_RevealTex"))
            {
                mapMat = new Material(mapImage.material) { name = "MapReveal (runtime)" }; mapImage.material = mapMat;
                reveal = new Texture2D(150, 100, TextureFormat.R8, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "MapRevealMask" };
                mapMat.SetTexture("_RevealTex", reveal);
            }
            WWProgress.Changed += MarkDirty;
        }
        void OnDestroy() { WWProgress.Changed -= MarkDirty; if (reveal) Destroy(reveal); if (mapMat) Destroy(mapMat); if (I == this) I = null; }
        void MarkDirty() { revealDirty = true; }

        void Start()
        {
            // being in a separate area (gardens, woods, greenhouse, home) discovers that place
            foreach (var p in places) if (!string.IsNullOrEmpty(p.scene) && p.scene == sceneName) WWProgress.Visit(p.id);
        }

        public Vector2 ToMap(Vector2 xz)
        {
            var s = mapRect.rect.size;
            return new Vector2((xz.x - worldMin.x) / worldSize.x * s.x - s.x * 0.5f, (xz.y - worldMin.y) / worldSize.y * s.y - s.y * 0.5f);
        }

        // where to show the marker when the Mender is in another area
        static bool Elsewhere(out Vector2 at, out string name)
        {
            switch (SceneManager.GetActiveScene().name)
            {
                case "Garden_Area": at = new Vector2(46, -6); name = "The Sunny Gardens"; return true;
                case "Forest_Area": at = new Vector2(-59.5f, 10.5f); name = "Deep in the Whispering Woods"; return true;
                case "Greenhouse_Area": at = new Vector2(-24, 21); name = "The Great Greenhouse"; return true;
                case "Cottage_Interior": at = new Vector2(-15, 33.5f); name = "Inside the Mender’s Home"; return true;
            }
            at = Vector2.zero; name = null; return false;
        }

        public void Toggle() { if (open) Close(); else Open(); }
        public void Open()
        {
            if (open || WWUIState.AnyOpen) return;
            open = true; WWUIState.Push(); root.SetActive(true); Place(); Paint(); Goal();
            if (startTag) startTag.SetActive(!WWStory.Has("ArrivedThreadwell"));
            if (EventSystem.current && closeButton) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }
        public void Close() { if (!open) return; open = false; root.SetActive(false); WWUIState.Pop(); }

        void Place()
        {
            if (!player) { var pc = FindFirstObjectByType<WWPlayerController>(); if (pc) player = pc.transform; }
            string here;
            if (Elsewhere(out var at, out var nm)) { marker.anchoredPosition = ToMap(at); marker.localEulerAngles = Vector3.zero; here = nm; }
            else if (player)
            {
                marker.anchoredPosition = ToMap(new Vector2(player.position.x, player.position.z));
                var m = player.Find("Model"); var f = (m ? m : player).forward;
                marker.localEulerAngles = new Vector3(0, 0, -Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg);
                here = CurrentZone(player.position) ?? NearestPlace(new Vector2(player.position.x, player.position.z));
            }
            else here = "Threadwell";
            if (markerGlow) markerGlow.anchoredPosition = marker.anchoredPosition;
            if (hereText) hereText.text = "You are here:  <b>" + here + "</b>";
        }

        static string CurrentZone(Vector3 p)
        {
            WWZone best = null;
            foreach (var z in WWZone.All)
            {
                float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(z.transform.position.x, z.transform.position.z));
                if (d <= z.radius && (best == null || z.priority > best.priority || (z.priority == best.priority && z.radius < best.radius))) best = z;
            }
            return best ? best.displayName : null;
        }

        /// Between named areas: "near" the closest place on the map, so the label is never just "Wickwood".
        string NearestPlace(Vector2 xz)
        {
            MapPlace best = null; float bd = float.MaxValue;
            foreach (var p in places) { if (!string.IsNullOrEmpty(p.scene)) continue; float d = Vector2.Distance(xz, p.world); if (d < bd) { bd = d; best = p; } }
            if (best == null || !best.labelText) return "Wickwood";
            return bd <= best.radius ? best.labelText.text : "near " + best.labelText.text;
        }

        // ------------------------------------------------------------------ exploring
        bool InVillage => sceneName == "Village_Main";

        void Discover()
        {
            if (!player || !InVillage) return;
            var xz = new Vector2(player.position.x, player.position.z);
            WWProgress.Walk(xz);
            foreach (var p in places)
                if (string.IsNullOrEmpty(p.scene) && Vector2.Distance(xz, p.world) <= p.radius) WWProgress.Visit(p.id);
        }

        /// Paints the explored mask (1 pixel = 1 metre) and greys the labels of places not visited yet.
        void Paint()
        {
            int visitedN = 0;
            foreach (var p in places)
            {
                bool seen = WWProgress.HasVisited(p.id); if (seen) visitedN++;
                if (p.label) p.label.color = seen ? labelColor : unexploredLabel;
                if (p.labelText) p.labelText.color = seen ? textColor : unexploredText;
                if (p.spot) p.spot.canvasRenderer.SetAlpha(seen ? 1f : 0.35f);
            }
            if (exploredText) exploredText.text = "Explored <b>" + visitedN + "</b> of " + places.Length + " places";
            if (!reveal || !revealDirty) return;
            revealDirty = false;
            int w = reveal.width, h = reveal.height; var px = new byte[w * h];
            float sx = w / worldSize.x, sy = h / worldSize.y;
            void Circle(Vector2 world, float r)
            {
                float cx = (world.x - worldMin.x) * sx, cy = (world.y - worldMin.y) * sy, rr = r * sx, feather = Mathf.Max(2f, rr * 0.35f);
                int x0 = Mathf.Max(0, (int)(cx - rr - 1)), x1 = Mathf.Min(w - 1, (int)(cx + rr + 1)), y0 = Mathf.Max(0, (int)(cy - rr - 1)), y1 = Mathf.Min(h - 1, (int)(cy + rr + 1));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        float a = Mathf.Clamp01((rr - d) / feather); if (a <= 0f) continue;
                        byte v = (byte)(a * 255f); int i = y * w + x; if (v > px[i]) px[i] = v;
                    }
            }
            foreach (var p in places) if (WWProgress.HasVisited(p.id)) Circle(p.world, p.radius * placeRevealScale);
            int cxN = WWProgress.CellsX;
            foreach (var c in WWProgress.WalkedCells)
            {
                var center = new Vector2(WWProgress.WorldMin.x + (c % cxN + 0.5f) * WWProgress.CellSize, WWProgress.WorldMin.y + (c / cxN + 0.5f) * WWProgress.CellSize);
                Circle(center, walkRevealRadius);
            }
            reveal.SetPixelData(px, 0); reveal.Apply(false);
        }

        void Goal()
        {
            if (!goalMarker) return;
            var g = WWGuide.I; bool show = g != null && g.Target.HasValue && InVillage && !g.TargetIsTravel;
            goalMarker.gameObject.SetActive(show);
            if (show) goalMarker.anchoredPosition = ToMap(new Vector2(g.Target.Value.x, g.Target.Value.z));
        }

        void Update()
        {
            discoverCheck -= Time.unscaledDeltaTime;
            if (discoverCheck <= 0f) { discoverCheck = 0.3f; Discover(); }

            var inp = WWInput.I; if (inp == null) return;
            if (open)
            {
                if (markerGlow) markerGlow.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.12f);
                if (goalMarker) goalMarker.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.1f);
                if (revealDirty) Paint();
                if (inp.Pause.WasPressedThisFrame() || inp.Map.WasPressedThisFrame()) Close();
                return;
            }
            if (inp.Map.WasPressedThisFrame() && !WWUIState.AnyOpen && !WWUIState.JustClosed) Open();
        }
    }
}
