// Wickwood - builds the Lantern Journal: memory assets + database, the felt kite, snapshot pictures,
// card prefabs and the scrapbook screen inside each gameplay HUD_Canvas.
// Menu: Wickwood > Journal > Build Everything   (safe to re-run: existing memory assets and snapshots are kept)
//       Wickwood > Journal > Re-render Snapshots
//       Wickwood > Journal > Clear Saved Journal (this computer)
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using G = Wickwood.EditorTools.WWMeshGen;
using U = Wickwood.EditorTools.WWUI;

namespace Wickwood.EditorTools
{
    public static class WWJournalBuild
    {
        public const string DataDir = "Assets/_Wickwood/Data/Memories";
        public const string DbPath = "Assets/_Wickwood/Resources/WickwoodJournalDB.asset";
        public const string SnapDir = "Assets/_Wickwood/Art/UI/Journal/Snapshots";
        public const string PrefabDir = "Assets/_Wickwood/Prefabs/UI/Journal";
        static readonly Color Ink = U.InkC, Plum = U.PlumC;

        [MenuItem("Wickwood/Journal/Build Everything")]
        public static void BuildEverythingMenu() { Debug.Log("[Wickwood] " + BuildEverything(false)); }
        [MenuItem("Wickwood/Journal/Re-render Snapshots")]
        public static void SnapshotsMenu() { Debug.Log("[Wickwood] " + RenderSnapshots(true)); }
        [MenuItem("Wickwood/Journal/Clear Saved Journal (this computer)")]
        public static void ClearSaved()
        {
            if (File.Exists(WWJournal.SavePath)) File.Delete(WWJournal.SavePath);
            Debug.Log("[Wickwood] Journal save removed: " + WWJournal.SavePath);
        }

        public static string BuildEverything(bool forceSnapshots)
        {
            U.ImportAll();
            Kites();
            var snaps = RenderSnapshots(forceSnapshots);
            var db = Data();
            Prefabs();
            string ui = "";
            foreach (var s in U.GameplayScenes) ui += U.BuildGameplay(s) + "; "; // BuildHud adds the journal (see WWUIScreens)
            return snaps + " | database: " + db.memories.Count + " memories, " + db.characters.Count + " characters, " + db.snapshots.Count + " snapshots | " + ui;
        }

        // ================================================================== data
        public static WWJournalDatabase Data()
        {
            WWPaths.Ensure(DataDir); WWPaths.Ensure(Path.GetDirectoryName(DbPath));
            var db = AssetDatabase.LoadAssetAtPath<WWJournalDatabase>(DbPath);
            if (db == null) { db = ScriptableObject.CreateInstance<WWJournalDatabase>(); AssetDatabase.CreateAsset(db, DbPath); }
            // memories: create the authored ones that don't exist yet (never overwrite an edited asset)
            foreach (var d in WWJournalContent.Memories)
            {
                string p = DataDir + "/" + d.id + ".asset";
                if (AssetDatabase.LoadAssetAtPath<WWMemoryDef>(p) != null) continue;
                var def = ScriptableObject.CreateInstance<WWMemoryDef>();
                def.memory = new WWMemory { id = d.id, title = d.title, chapter = d.chapter, location = d.location, description = d.description, playerChoice = d.choice ?? "", outcome = d.outcome, snapshot = d.snapshot, category = d.category };
                foreach (var c in d.cast) def.memory.characters.Add(new WWMemoryCharacter { characterId = c.who, role = c.role });
                def.triggerFlag = d.trigger ?? ""; def.useLastDialogueChoice = d.useChoice; def.isSample = d.sample;
                AssetDatabase.CreateAsset(def, p);
            }
            // the database lists every memory asset in the folder, in authored order first
            var list = new List<WWMemoryDef>();
            foreach (var d in WWJournalContent.Memories) { var a = AssetDatabase.LoadAssetAtPath<WWMemoryDef>(DataDir + "/" + d.id + ".asset"); if (a) list.Add(a); }
            foreach (var g in AssetDatabase.FindAssets("t:WWMemoryDef", new[] { DataDir })) { var a = AssetDatabase.LoadAssetAtPath<WWMemoryDef>(AssetDatabase.GUIDToAssetPath(g)); if (a && !list.Contains(a)) list.Add(a); }
            db.memories = list;
            foreach (var p in WWJournalContent.People)
            {
                var c = db.Character(p.id);
                if (c == null) { c = new WWJournalCharacter { id = p.id, displayName = p.name, bio = p.bio }; db.characters.Add(c); }
                if (c.portrait == null) c.portrait = U.Portrait(p.prefab);
            }
            db.snapshots.Clear();
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { SnapDir })) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g)); if (s) db.snapshots.Add(s); }
            EditorUtility.SetDirty(db); AssetDatabase.SaveAssets();
            return db;
        }

        // ================================================================== felt kite (only used for the sample pictures)
        static void Kites() { Kite("Felt_Kite", false); Kite("Felt_Kite_Torn", true); }
        static void Kite(string name, bool torn)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(WWPaths.Prefabs + "/Props/" + name + ".prefab") != null) return;
            var md = new WWModel { palette = WWMat.Get("M_Palette") };
            var diamond = G.RoundedBox(new Vector3(0.78f, 0.78f, 0.05f), 0.05f);
            Matrix4x4 D(float s, float z) => Matrix4x4.Translate(new Vector3(0, 0.75f, z)) * Matrix4x4.Scale(new Vector3(0.72f * s, 1f * s, 1)) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 45));
            md.Add(diamond, D(1f, 0), "petal_red");
            md.Add(diamond, D(0.62f, -0.03f), "sun_petal");
            md.Add(G.Icosphere(1), Matrix4x4.TRS(new Vector3(0, 0.75f, -0.07f), Quaternion.identity, Vector3.one * 0.09f), "hat_plum");
            md.Add(G.Box(new Vector3(0.03f, 1.1f, 0.03f)), Matrix4x4.Translate(new Vector3(0, 0.75f, 0.04f)), "wood");
            md.Add(G.Box(new Vector3(0.8f, 0.03f, 0.03f)), Matrix4x4.Translate(new Vector3(0, 0.85f, 0.04f)), "wood");
            if (torn) md.Add(G.Blob(51, 2, 0.25f, 3f), Matrix4x4.TRS(new Vector3(0.18f, 0.98f, -0.04f), Quaternion.identity, new Vector3(0.14f, 0.12f, 0.03f)), "soil");
            var tail = G.Curve(new[] { new Vector3(0, 0.2f, 0), new Vector3(0.12f, torn ? 0.05f : -0.2f, 0), new Vector3(-0.08f, torn ? -0.02f : -0.6f, 0), new Vector3(0.1f, torn ? -0.05f : -1.0f, 0) }, 4);
            md.Add(G.Tube(tail, G.Taper(tail.Length, 0.012f, 0.01f), 5), Vector3.zero, Vector3.zero, Vector3.one, "metal_beige");
            string[] bow = { "flower_pink", "hat_blue", "flower_yellow", "fen_leaf" };
            for (int i = 1; i < (torn ? 2 : 5); i++)
            {
                var p = tail[Mathf.Min(tail.Length - 1, i * tail.Length / 5)];
                foreach (float sx in new[] { -1f, 1f }) md.Add(G.Blob(60 + i, 1, 0.1f, 2f), Matrix4x4.TRS(p + new Vector3(sx * 0.05f, 0, 0), Quaternion.Euler(0, 0, sx * 25), new Vector3(0.06f, 0.035f, 0.02f)), bow[i - 1]);
            }
            var go = md.Build(name, WWPaths.Models + "/Story");
            WWAssets.SavePrefab(go, WWPaths.Prefabs + "/Props/" + name + ".prefab");
        }

        // ================================================================== snapshot pictures (rendered from the real village)
        struct Actor { public string prefab; public Vector2 at; public Vector3 lift; public float yaw; public bool faceCam; public Actor(string p, float x, float z, bool face = true, float yaw = 0, float lift = 0) { prefab = p; at = new Vector2(x, z); faceCam = face; this.yaw = yaw; this.lift = new Vector3(0, lift, 0); } }
        struct Shot { public string name; public Vector3 cam, look; public float fov; public Actor[] actors; }
        static Shot S(string n, Vector3 cam, Vector3 look, float fov, params Actor[] a) => new Shot { name = n, cam = cam, look = look, fov = fov, actors = a };
        static Actor A(string p, float x, float z, bool face = true, float yaw = 0, float lift = 0) => new Actor(p, x, z, face, yaw, lift);

        static readonly Shot[] Shots =
        {
            S("Snap_BigSun",      new Vector3(1.2f, 3.0f, -7.8f), new Vector3(0, 3.6f, 0), 46, A("Characters/Hero_Placeholder", 0.9f, -4.6f), A("Characters/Wick", 1.7f, -4.9f, true, 0, 0.5f)),
            S("Snap_Checklist",   new Vector3(-5.6f, 2.9f, 4.9f), new Vector3(-7.4f, 2.6f, 7.6f), 42, A("Characters/Hero_Placeholder", -6.4f, 6.3f)),
            S("Snap_Bramble",     new Vector3(-2.0f, 2.6f, 1.3f), new Vector3(-4.3f, 2.3f, 3.6f), 40, A("Characters/Hero_Placeholder", -3.2f, 2.4f, false, 45)),
            S("Snap_Fen",         new Vector3(-0.4f, 2.9f, 0.4f), new Vector3(-0.4f, 2.3f, 4.0f), 50, A("Characters/Hero_Placeholder", -0.5f, 1.6f, false, 0)),
            S("Snap_FenTalk",     new Vector3(1.6f, 2.6f, 2.2f), new Vector3(3.4f, 2.3f, 4.4f), 40, A("Characters/Hero_Placeholder", 2.5f, 3.2f, false, 40)),
            S("Snap_WateringCan", new Vector3(1.9f, 2.9f, -5.0f), new Vector3(3.3f, 2.2f, -3.2f), 38, A("Characters/Hero_Placeholder", 2.6f, -4.1f, false, 40)),
            S("Snap_Tracks",      new Vector3(4.6f, 3.6f, -9.0f), new Vector3(8.6f, 1.9f, -14.0f), 44),
            S("Snap_Footprints",  new Vector3(-4.2f, 3.4f, 1.8f), new Vector3(-10.5f, 2.2f, 7.4f), 44),
            S("Snap_Pip",         new Vector3(6.4f, 2.6f, -1.4f), new Vector3(4.9f, 2.3f, 0.6f), 40, A("Characters/Hero_Placeholder", 5.9f, 0.0f, false, -30)),
            S("Snap_Rook",        new Vector3(8.3f, 2.6f, -12.6f), new Vector3(10.3f, 2.1f, -15.0f), 40, A("Characters/Hero_Placeholder", 9.2f, -13.8f, false, 140)),
            S("Snap_Shed",        new Vector3(-9.0f, 3.0f, 3.2f), new Vector3(-13.0f, 2.8f, 9.0f), 46, A("Characters/Bramble", -11.0f, 6.0f), A("Characters/Hero_Placeholder", -10.0f, 5.0f, false, -30)),
            S("Snap_Gathering",   new Vector3(0.0f, 4.6f, -9.5f), new Vector3(0, 2.6f, 1.0f), 48, A("Characters/Hero_Placeholder", 0.3f, -3.4f, false, 0), A("Characters/Rook", -1.4f, -2.8f), A("Characters/Wick", 1.3f, -3.6f, true, 0, 0.5f)),
            S("Snap_Bees",        new Vector3(-9.0f, 2.9f, -17.2f), new Vector3(-11.8f, 2.3f, -13.4f), 42, A("Characters/Hero_Placeholder", -10.2f, -15.4f, false, -20)),
            S("Snap_Mud",         new Vector3(12.4f, 2.9f, -24.8f), new Vector3(14.4f, 2.2f, -21.2f), 42, A("Characters/Hero_Placeholder", 14.4f, -22.8f, false, 0)),
            // kite meadow (sample memories): temporary actors near Pip's treehouse
            S("Snap_KiteFriend",  new Vector3(19.4f, 3.0f, -4.2f), new Vector3(24.5f, 3.4f, 1.6f), 46, A("Characters/Pip", 22.8f, -1.0f), A("Characters/Hero_Placeholder", 21.6f, -1.8f, false, 50), A("Characters/Wick", 21.0f, -1.2f, true, 0, 0.6f)),
            S("Snap_KiteHelp",    new Vector3(-8.8f, 2.8f, -17.6f), new Vector3(-11.4f, 2.4f, -13.6f), 42, A("Characters/Hero_Placeholder", -10.0f, -15.6f, false, -30), A("Props/Flowerpot_Purple", -9.6f, -14.6f), A("Props/Flowerpot_Small", -10.6f, -14.4f)),
            S("Snap_KiteBroken",  new Vector3(19.0f, 2.7f, -6.6f), new Vector3(22.6f, 2.0f, -3.6f), 44, A("Props/Felt_Kite_Torn", 22.6f, -3.4f, false, 0, 0.05f), A("Characters/Pip", 23.8f, -2.6f), A("Characters/Hero_Placeholder", 21.2f, -4.6f, false, 50), A("Characters/Wick", 20.6f, -4.0f, true, 0, 0.6f)),
            S("Snap_KiteMend",    new Vector3(19.2f, 2.8f, -6.4f), new Vector3(22.6f, 2.4f, -3.4f), 44, A("Props/Felt_Kite", 22.6f, -3.2f, true, 0, 0.1f), A("Characters/Pip", 23.8f, -3.6f), A("Characters/Fen", 21.4f, -2.6f), A("Characters/Hero_Placeholder", 21.6f, -4.6f, false, 40)),
            S("Snap_KiteFly",     new Vector3(18.6f, 2.3f, -7.0f), new Vector3(23.4f, 5.6f, -1.8f), 52, A("Props/Felt_Kite", 24.0f, -1.2f, true, 0, 4.6f), A("Characters/Pip", 21.8f, -4.2f), A("Characters/Fen", 22.8f, -4.6f), A("Characters/Hero_Placeholder", 20.8f, -4.8f, false, 30)),
        };

        static float Ground(float x, float z)
        {
            var t = Object.FindFirstObjectByType<Terrain>();
            float th = t ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f, best = th;
            foreach (var h in Physics.RaycastAll(new Vector3(x, th + 6f, z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y <= th + 0.5f && h.point.y > best && h.collider.GetComponentInParent<Wickwood.WWPlayerController>() == null) best = h.point.y;
            return best;
        }

        public static string RenderSnapshots(bool force)
        {
            WWPaths.Ensure(SnapDir);
            var todo = new List<Shot>();
            foreach (var s in Shots) if (force || !File.Exists(SnapDir + "/" + s.name + ".png")) todo.Add(s);
            if (todo.Count == 0) return "snapshots: up to date";
            string back = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/Village_Main.unity");
            Physics.SyncTransforms();
            var player = Object.FindFirstObjectByType<Wickwood.WWPlayerController>(); if (player) player.gameObject.SetActive(false);
            var comp = GameObject.Find("Wick_Companion"); if (comp) comp.SetActive(false);
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0);
            var camGo = new GameObject("SnapshotCam"); var cam = camGo.AddComponent<Camera>();
            var ud = cam.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ud.antialiasingQuality = AntialiasingQuality.High;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            const int W = 1280, H = 800;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = W / (float)H;
            int n = 0;
            foreach (var s in todo)
            {
                var temp = new List<GameObject>();
                cam.transform.position = s.cam; cam.transform.LookAt(s.look); cam.fieldOfView = s.fov;
                foreach (var a in s.actors)
                {
                    var pf = WWAssets.LoadPrefab(a.prefab); if (pf == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(pf); temp.Add(go);
                    go.transform.position = new Vector3(a.at.x, Ground(a.at.x, a.at.y), a.at.y) + a.lift;
                    var away = go.transform.position - s.cam; away.y = 0; // character fronts face -Z: point +Z away from the camera to face it
                    go.transform.rotation = a.faceCam ? Quaternion.LookRotation(away.normalized) : Quaternion.Euler(0, a.yaw, 0);
                }
                cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(SnapDir + "/" + s.name + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
                foreach (var t in temp) Object.DestroyImmediate(t);
                n++;
            }
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
            // reopen without saving: nothing from the photo shoot stays in the village
            EditorSceneManager.OpenScene(string.IsNullOrEmpty(back) ? "Assets/_Wickwood/Scenes/Village_Main.unity" : back);
            AssetDatabase.Refresh();
            foreach (var s in todo)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(SnapDir + "/" + s.name + ".png"); if (imp == null) continue;
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.mipmapEnabled = false;
                imp.maxTextureSize = 1024; imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.SaveAndReimport();
            }
            return "snapshots rendered: " + n;
        }

        // ================================================================== small UI helpers
        static RectTransform R(Transform p, string n, Vector2 pos, Vector2 size) => U.R(p, n, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        static Image Img(Transform p, string n, string sprite, Vector2 pos, Vector2 size, Color? c = null, bool ray = false) => U.Img(p, n, sprite, new Vector2(0.5f, 0.5f), pos, size, c, ray);
        static TextMeshProUGUI Txt(Transform p, string n, string text, TMP_FontAsset f, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions al = TextAlignmentOptions.Center, float min = 0, bool wrap = true)
        {
            var t = U.T(p, n, text, f, size, c, pos, box, al);
            if (!wrap) t.textWrappingMode = TextWrappingModes.NoWrap;
            if (min > 0) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = min; }
            t.overflowMode = TextOverflowModes.Ellipsis;
            return t;
        }
        static Button Btn(Image img, float grow = 1.05f)
        {
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            var cb = b.colors; cb.highlightedColor = new Color(1f, 0.94f, 0.82f); cb.selectedColor = new Color(1f, 0.9f, 0.74f); cb.pressedColor = new Color(0.88f, 0.8f, 0.7f); cb.disabledColor = new Color(0.8f, 0.78f, 0.74f, 0.55f); cb.fadeDuration = 0.08f; b.colors = cb;
            img.gameObject.AddComponent<Wickwood.WWButtonFX>().grow = grow;
            return b;
        }
        /// Rounded photo: felt frame + rounded mask + picture that fills it (envelope).
        static Image Photo(Transform p, string n, Vector2 pos, Vector2 size, float border = 16)
        {
            var frame = Img(p, n, "UI_FeltPanel", pos, size + new Vector2(border * 2, border * 2));
            var mask = Img(frame.transform, "Mask", "Journal/J_RoundMask", Vector2.zero, size);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; mask.color = new Color(0.96f, 0.91f, 0.82f); // same cream as the portraits
            var pic = U.Stretch(mask.transform, "Picture").gameObject.AddComponent<Image>(); pic.raycastTarget = false; pic.preserveAspect = false;
            var fit = pic.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1.6f;
            return pic;
        }
        /// Round felt portrait.
        static Image Circle(Transform p, string n, Vector2 pos, float size)
        {
            var frame = Img(p, n, "UI_FeltCircle", pos, new Vector2(size, size));
            var mask = Img(frame.transform, "Mask", "UI_FeltCircle", Vector2.zero, new Vector2(size * 0.84f, size * 0.84f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; mask.color = new Color(0.96f, 0.91f, 0.82f);
            var pic = U.Stretch(mask.transform, "Picture").gameObject.AddComponent<Image>(); pic.raycastTarget = false; pic.preserveAspect = true;
            return pic;
        }
        static void Heading(Transform p, string text, Vector2 pos, float size = 34)
        {
            Img(p, "Leaf_" + text, "Icon_Leaf", pos + new Vector2(-282, 2), new Vector2(40, 40));
            Txt(p, "H_" + text, text, U.Comic, size, Ink, pos + new Vector2(10, 0), new Vector2(560, 48), TextAlignmentOptions.Left, 0, false);
        }

        // ================================================================== prefabs (cards + chips)
        static GameObject Save(GameObject go, string name) { WWPaths.Ensure(PrefabDir); return WWAssets.SavePrefab(go, PrefabDir + "/" + name + ".prefab"); }
        static GameObject Root(string name, Vector2 size, out RectTransform rt)
        {
            var go = new GameObject(name, typeof(RectTransform)); rt = (RectTransform)go.transform; rt.sizeDelta = size; return go;
        }

        public static void Prefabs()
        {
            // --- Journey memory card
            {
                var go = Root("Card_Memory", new Vector2(286, 336), out var rt);
                var bg = Img(rt, "Background", "Journal/J_Page", Vector2.zero, new Vector2(286, 336), new Color(1f, 0.96f, 0.88f)); var card = go.AddComponent<Wickwood.WWJournalCard>(); card.button = Btn(bg, 1.04f);
                card.picture = Photo(rt, "Photo", new Vector2(0, 68), new Vector2(240, 148), 10);
                var badge = Img(rt, "Badge", "UI_FeltCircle", new Vector2(-110, 140), new Vector2(68, 68), new Color(0.98f, 0.8f, 0.45f));
                card.number = Txt(badge.transform, "Number", "#1", U.Display, 22, Ink, new Vector2(0, 2), new Vector2(60, 40), TextAlignmentOptions.Center, 14, false);
                card.title = Txt(rt, "Title", "Title", U.Comic, 26, Ink, new Vector2(0, -46), new Vector2(220, 38), TextAlignmentOptions.Center, 16, false);
                Img(rt, "BookIcon", "Journal/Icon_JBook", new Vector2(-92, -84), new Vector2(24, 24));
                card.line1 = Txt(rt, "Chapter", "", U.Poppins, 15, Plum, new Vector2(16, -84), new Vector2(180, 28), TextAlignmentOptions.Left, 11, false);
                Img(rt, "PinIcon", "Journal/Icon_JPin", new Vector2(-92, -112), new Vector2(24, 24));
                card.line2 = Txt(rt, "Location", "", U.Poppins, 15, Plum, new Vector2(16, -112), new Vector2(180, 28), TextAlignmentOptions.Left, 11, false);
                FitCard(rt); Save(go, "Card_Memory");
            }
            // --- Discovery card
            {
                var go = Root("Card_Discovery", new Vector2(286, 336), out var rt);
                var bg = Img(rt, "Background", "Journal/J_Page", Vector2.zero, new Vector2(286, 336), new Color(1f, 0.93f, 0.82f)); var card = go.AddComponent<Wickwood.WWJournalCard>(); card.button = Btn(bg, 1.04f);
                card.picture = Photo(rt, "Photo", new Vector2(0, 76), new Vector2(226, 124), 10);
                Img(rt, "Star", "Journal/Icon_JStar", new Vector2(-112, 140), new Vector2(70, 70));
                card.title = Txt(rt, "Title", "Title", U.Comic, 25, Ink, new Vector2(0, -20), new Vector2(220, 36), TextAlignmentOptions.Center, 16, false);
                Img(rt, "PinIcon", "Journal/Icon_JPin", new Vector2(-92, -52), new Vector2(24, 24));
                card.line1 = Txt(rt, "Location", "", U.Poppins, 15, Plum, new Vector2(16, -52), new Vector2(180, 26), TextAlignmentOptions.Left, 11, false);
                card.line2 = Txt(rt, "Text", "", U.Poppins, 14, Ink, new Vector2(0, -100), new Vector2(206, 62), TextAlignmentOptions.Top, 11);
                FitCard(rt); Save(go, "Card_Discovery");
            }
            // --- Encounter card
            {
                var go = Root("Card_Encounter", new Vector2(286, 336), out var rt);
                var bg = Img(rt, "Background", "Journal/J_Page", Vector2.zero, new Vector2(286, 336), new Color(1f, 0.96f, 0.88f)); var card = go.AddComponent<Wickwood.WWJournalCard>(); card.button = Btn(bg, 1.04f);
                card.picture = Circle(rt, "Portrait", new Vector2(0, 78), 150);
                Img(rt, "Heart", "Journal/Icon_JHeart", new Vector2(-112, 140), new Vector2(54, 54));
                card.title = Txt(rt, "Name", "Name", U.Comic, 28, Ink, new Vector2(0, -22), new Vector2(214, 38), TextAlignmentOptions.Center, 16, false);
                card.line1 = Txt(rt, "FirstMet", "", U.Poppins, 14, Ink, new Vector2(0, -58), new Vector2(212, 34), TextAlignmentOptions.Center, 10);
                card.line2 = Txt(rt, "Count", "", U.Display, 17, Plum, new Vector2(0, -90), new Vector2(212, 26), TextAlignmentOptions.Center, 12, false);
                card.line3 = Txt(rt, "Role", "", U.Poppins, 14, Plum, new Vector2(0, -118), new Vector2(206, 26), TextAlignmentOptions.Center, 10, false);
                card.line3.fontStyle = FontStyles.Italic;
                FitCard(rt); Save(go, "Card_Encounter");
            }
            // --- Mini portrait (for choice rows) + chip ("Who was there?")
            {
                var go = Root("Chip_Mini", new Vector2(50, 50), out var rt); var chip = go.AddComponent<Wickwood.WWJournalChip>();
                chip.portrait = Circle(rt, "Portrait", Vector2.zero, 50); Save(go, "Chip_Mini");
            }
            {
                var go = Root("Chip_Character", new Vector2(190, 226), out var rt); var chip = go.AddComponent<Wickwood.WWJournalChip>();
                chip.portrait = Circle(rt, "Portrait", new Vector2(0, 50), 128);
                var tag = Img(rt, "Tag", "UI_FeltPanel", new Vector2(0, -44), new Vector2(196, 74));
                chip.nameText = Txt(tag.transform, "Name", "Name", U.Comic, 23, Ink, new Vector2(0, 1), new Vector2(150, 32), TextAlignmentOptions.Center, 13, false);
                chip.roleText = Txt(tag.transform, "Role", "", U.Poppins, 13, Plum, new Vector2(0, -16), new Vector2(146, 30), TextAlignmentOptions.Center, 10);
                chip.roleText.gameObject.SetActive(false); // name only: the role line was too small to read
                FitCard(rt); Save(go, "Chip_Character");
            }
            // --- Choice row
            {
                var go = Root("Card_Choice", new Vector2(600, 264), out var rt);
                var bg = Img(rt, "Background", "Journal/J_Page", Vector2.zero, new Vector2(600, 264), new Color(1f, 0.96f, 0.88f)); var card = go.AddComponent<Wickwood.WWJournalCard>(); card.button = Btn(bg, 1.025f);
                card.picture = Photo(rt, "Photo", new Vector2(-188, 0), new Vector2(140, 140), 8);
                card.title = Txt(rt, "Title", "Title", U.Comic, 25, Ink, new Vector2(16, 84), new Vector2(222, 36), TextAlignmentOptions.Left, 15, false);
                var chips = R(rt, "Chips", new Vector2(192, 84), new Vector2(126, 46));
                var h = chips.gameObject.AddComponent<HorizontalLayoutGroup>(); h.childAlignment = TextAnchor.MiddleRight; h.spacing = -10; h.childControlWidth = h.childControlHeight = false; h.childForceExpandWidth = h.childForceExpandHeight = false; h.reverseArrangement = false;
                card.chips = chips;
                card.line1 = Txt(rt, "Situation", "", U.Poppins, 15, Ink, new Vector2(78, 36), new Vector2(352, 48), TextAlignmentOptions.TopLeft, 11);
                card.line1.gameObject.SetActive(false); // the full story is on the memory page
                var pill = Img(rt, "ChoicePill", "UI_FeltButton", new Vector2(78, 20), new Vector2(360, 82), new Color(0.98f, 0.76f, 0.78f));
                Img(pill.transform, "Star", "Journal/Icon_JStar", new Vector2(-150, 1), new Vector2(32, 32));
                card.line2 = Txt(pill.transform, "Choice", "", U.Comic, 18, Ink, new Vector2(18, 1), new Vector2(270, 50), TextAlignmentOptions.Left, 13);
                card.line3 = Txt(rt, "Outcome", "", U.Poppins, 15, Plum, new Vector2(78, -62), new Vector2(352, 44), TextAlignmentOptions.TopLeft, 11);
                card.line3.fontStyle = FontStyles.Italic;
                FitCard(rt); Save(go, "Card_Choice");
            }
            AssetDatabase.SaveAssets();
        }
        static void FitCard(Transform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.type != Image.Type.Sliced || img.sprite == null) continue;
                var b = img.sprite.border; var s = img.rectTransform.sizeDelta; if (s.x <= 0 || s.y <= 0) continue;
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, (b.x + b.z) / (s.x * 0.98f), (b.y + b.w) / (s.y * 0.98f));
            }
        }
        static T P<T>(string n) where T : Component { var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + n + ".prefab"); return go ? go.GetComponent<T>() : null; }

        // ================================================================== the journal screen
        /// Builds the journal under a HUD canvas and wires every reference. Returns the controller.
        public static Wickwood.WWJournalUI BuildUI(Transform canvas, Wickwood.WWJournalUI ui)
        {
            if (P<Wickwood.WWJournalCard>("Card_Memory") == null) Prefabs();
            var root = U.Stretch(canvas, "Journal"); ui.root = root.gameObject;
            var dim = U.Stretch(root, "Dim").gameObject.AddComponent<Image>(); dim.color = new Color(0.16f, 0.09f, 0.07f, 0.66f); dim.raycastTarget = true;
            var f = R(root, "Spread", Vector2.zero, new Vector2(1920, 1080)); f.gameObject.AddComponent<Wickwood.WWFitInside>();

            // ---- tabs (behind the book so they look tucked into the pages)
            string[] tabNames = { "My Journey", "My Choices", "My Encounters", "My Discoveries" };
            string[] tabIcons = { "Journal/Icon_JBook", "Journal/Icon_JChoices", "Journal/Icon_JPeople", "Journal/Icon_JStar" };
            var tabs = R(f, "Tabs", Vector2.zero, new Vector2(1920, 1080));
            ui.tabButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                var t = Img(tabs, "Tab_" + tabNames[i].Replace(" ", ""), "Journal/J_Tab", new Vector2(-790, 250 - i * 165), new Vector2(300, 166), ui.tabColors[i]);
                ui.tabButtons[i] = Btn(t, 1.0f);
                Img(t.transform, "TabIcon", tabIcons[i], new Vector2(-26, 34), new Vector2(56, 56));
                Txt(t.transform, "TabLabel", tabNames[i], U.Comic, 26, Ink, new Vector2(-20, -14), new Vector2(170, 36), TextAlignmentOptions.Center, 16, false); // above the tab's stitched bottom edge
            }

            // ---- the book
            var book = Img(f, "Book", "Journal/J_Cover", new Vector2(40, -12), new Vector2(1480, 880));
            var left = Img(book.transform, "LeftPage", "Journal/J_Page", new Vector2(-347, 0), new Vector2(700, 800)).transform;
            var right = Img(book.transform, "RightPage", "Journal/J_Page", new Vector2(347, 0), new Vector2(700, 800)).transform;
            var spine = Img(book.transform, "Spine", "Journal/J_Spine", Vector2.zero, new Vector2(120, 800)); spine.preserveAspect = false;
            Img(book.transform, "FlowerTL", "Icon_Flower", new Vector2(-705, 405), new Vector2(76, 76));
            Img(book.transform, "LeafTL", "Icon_Leaf", new Vector2(-655, 430), new Vector2(54, 54)).rectTransform.localEulerAngles = new Vector3(0, 0, 160);
            Img(book.transform, "FlowerBR", "Icon_Flower", new Vector2(705, -405), new Vector2(66, 66));
            Img(book.transform, "LeafBR", "Icon_Leaf", new Vector2(660, -428), new Vector2(50, 50));

            // ---- LEFT PAGE: list mode (tab header, feature picture, empty note)
            var ll = R(left, "ListMode", Vector2.zero, new Vector2(700, 800)); ui.leftList = ll.gameObject;
            var hdr = Img(ll, "Header", "UI_MapTag", new Vector2(0, 314), new Vector2(600, 152));
            Img(hdr.transform, "Leaf", "Icon_Leaf", new Vector2(-250, 20), new Vector2(56, 56));
            ui.listTitle = Txt(hdr.transform, "Title", "My Journey", U.Comic, 52, Ink, new Vector2(14, 22), new Vector2(430, 62), TextAlignmentOptions.Center, 30, false);
            ui.listSubtitle = Txt(hdr.transform, "Subtitle", "", U.Poppins, 20, Plum, new Vector2(0, -26), new Vector2(480, 30), TextAlignmentOptions.Center, 13, false);
            var feat = R(ll, "Feature", Vector2.zero, new Vector2(700, 800)); ui.featureGroup = feat.gameObject;
            ui.featureImage = Photo(feat, "FeaturePhoto", new Vector2(0, 0), new Vector2(570, 380));
            ui.featureButton = Btn(ui.featureImage.transform.parent.parent.GetComponent<Image>(), 1.02f);
            Img(feat, "Flower", "Icon_Flower", new Vector2(-292, 196), new Vector2(64, 64));
            var cap = Img(feat, "Caption", "UI_FeltPanel", new Vector2(0, -268), new Vector2(560, 100));
            ui.featureCaption = Txt(cap.transform, "Text", "Latest:", U.Comic, 28, Ink, new Vector2(0, 2), new Vector2(500, 70), TextAlignmentOptions.Center, 16, false);
            Txt(feat, "Hint", "Tap the picture to open it", U.Poppins, 18, Plum, new Vector2(0, -340), new Vector2(500, 30));
            var note = Img(ll, "EmptyNote", "UI_ClueCard", new Vector2(0, -50), new Vector2(440, 500)); note.rectTransform.localEulerAngles = new Vector3(0, 0, -2); ui.emptyNote = note.gameObject;
            Img(note.transform, "Sprout", "Journal/Icon_JSprout", new Vector2(0, 90), new Vector2(130, 130));
            ui.emptyText = Txt(note.transform, "Text", "No memories yet!", U.Comic, 28, Ink, new Vector2(0, -80), new Vector2(370, 220), TextAlignmentOptions.Center, 18);

            // ---- LEFT PAGE: memory mode (snapshot + caption)
            var ld = R(left, "MemoryMode", Vector2.zero, new Vector2(700, 800)); ui.leftDetail = ld.gameObject;
            var hdr2 = Img(ld, "Header", "UI_MapTag", new Vector2(0, 314), new Vector2(600, 152));
            Img(hdr2.transform, "Leaf", "Icon_Leaf", new Vector2(-250, 20), new Vector2(56, 56));
            Img(hdr2.transform, "Flower", "Icon_Flower", new Vector2(256, -18), new Vector2(46, 46));
            Txt(hdr2.transform, "Title", "My Journal", U.Comic, 54, Ink, new Vector2(14, 22), new Vector2(430, 62), TextAlignmentOptions.Center, 30, false);
            Txt(hdr2.transform, "Subtitle", "A little book of my adventures!", U.Comic, 22, Plum, new Vector2(0, -26), new Vector2(470, 30), TextAlignmentOptions.Center, 13, false);
            ui.snapshot = Photo(ld, "Snapshot", new Vector2(0, 28), new Vector2(580, 380));
            var ph = R(ui.snapshot.transform.parent, "Placeholder", Vector2.zero, new Vector2(580, 380)); ui.snapshotPlaceholder = ph.gameObject;
            Img(ph, "Sprout", "Journal/Icon_JSprout", new Vector2(0, 30), new Vector2(120, 120));
            Txt(ph, "Text", "No picture for this memory", U.Comic, 26, Plum, new Vector2(0, -70), new Vector2(500, 40));
            ph.SetAsFirstSibling();
            Img(ld, "Flower", "Icon_Flower", new Vector2(-296, 222), new Vector2(64, 64));
            var cc = Img(ld, "Caption", "UI_FeltPanel", new Vector2(26, -258), new Vector2(580, 196)); cc.rectTransform.localEulerAngles = new Vector3(0, 0, -1f);
            ui.memoryNumber = Txt(cc.transform, "Number", "Memory #1", U.Poppins, 18, Plum, new Vector2(0, 40), new Vector2(440, 24));
            ui.memoryTitle = Txt(cc.transform, "Title", "– Title –", U.Comic, 38, Ink, new Vector2(0, 4), new Vector2(470, 48), TextAlignmentOptions.Center, 22, false);
            Img(cc.transform, "BookIcon", "Journal/Icon_JBook", new Vector2(-206, -40), new Vector2(26, 26));
            ui.memoryChapter = Txt(cc.transform, "Chapter", "", U.Poppins, 17, Ink, new Vector2(-96, -40), new Vector2(188, 28), TextAlignmentOptions.Left, 11, false);
            Img(cc.transform, "PinIcon", "Journal/Icon_JPin", new Vector2(22, -40), new Vector2(26, 26));
            ui.memoryLocation = Txt(cc.transform, "Location", "", U.Poppins, 17, Ink, new Vector2(130, -40), new Vector2(188, 28), TextAlignmentOptions.Left, 11, false);
            var back = Img(ld, "AllMemories", "UI_FeltButton", new Vector2(-206, -366), new Vector2(240, 64)); ui.backToList = Btn(back, 1.05f);
            Img(back.transform, "Arrow", "Journal/Icon_JArrowL", new Vector2(-84, 1), new Vector2(30, 30));
            Txt(back.transform, "Label", "All memories", U.Comic, 22, Ink, new Vector2(14, 2), new Vector2(160, 40), TextAlignmentOptions.Center, 14, false);

            // ---- RIGHT PAGE: list mode (scrollable cards)
            var rl = R(right, "ListMode", Vector2.zero, new Vector2(700, 800)); ui.rightList = rl.gameObject;
            var sv = R(rl, "Scroll", new Vector2(-10, 0), new Vector2(630, 730));
            var scroll = sv.gameObject.AddComponent<ScrollRect>(); ui.scroll = scroll;
            var vp = U.Stretch(sv, "Viewport"); vp.gameObject.AddComponent<RectMask2D>(); var vpi = vp.gameObject.AddComponent<Image>(); vpi.color = new Color(1, 1, 1, 0); vpi.raycastTarget = true;
            var content = U.R(vp, "Content", new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(610, 0)); ui.listContent = content;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>(); grid.cellSize = new Vector2(286, 336); grid.spacing = new Vector2(16, 18); grid.padding = new RectOffset(4, 4, 10, 16);
            grid.childAlignment = TextAnchor.UpperCenter; grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2; ui.listGrid = grid;
            var csf = content.gameObject.AddComponent<ContentSizeFitter>(); csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vp; scroll.content = content; scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Elastic; scroll.scrollSensitivity = 40; scroll.inertia = true;
            var sbr = R(rl, "Scrollbar", new Vector2(316, 0), new Vector2(26, 680));
            var sbi = sbr.gameObject.AddComponent<Image>(); sbi.sprite = U.S("UI_FeltButton"); sbi.type = Image.Type.Sliced; sbi.pixelsPerUnitMultiplier = 8f; sbi.color = new Color(0.86f, 0.8f, 0.72f);
            var area = U.Stretch(sbr, "Sliding Area"); area.offsetMin = new Vector2(2, 4); area.offsetMax = new Vector2(-2, -4);
            var handle = U.Stretch(area, "Handle"); var hi = handle.gameObject.AddComponent<Image>(); hi.sprite = U.S("UI_FeltButtonGreen"); hi.type = Image.Type.Sliced; hi.pixelsPerUnitMultiplier = 8f;
            var sb = sbr.gameObject.AddComponent<Scrollbar>(); sb.handleRect = handle; sb.targetGraphic = hi; sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            // ---- RIGHT PAGE: memory mode (what happened / my choice / who was there / what happened next)
            var rd = R(right, "MemoryMode", Vector2.zero, new Vector2(700, 800)); ui.rightDetail = rd.gameObject;
            Heading(rd, "What happened?", new Vector2(0, 340));
            ui.whatText = Txt(rd, "WhatText", "", U.Poppins, 23, Ink, new Vector2(10, 258), new Vector2(590, 116), TextAlignmentOptions.TopLeft, 15);
            Heading(rd, "My choice…", new Vector2(0, 172));
            ui.choicePill = Img(rd, "ChoicePill", "UI_FeltButton", new Vector2(0, 106), new Vector2(610, 100), ui.choicePillColor);
            ui.choiceStar = Img(ui.choicePill.transform, "Star", "Journal/Icon_JStar", new Vector2(-252, 2), new Vector2(52, 52)).gameObject;
            ui.choiceText = Txt(ui.choicePill.transform, "Text", "", U.Comic, 23, Ink, new Vector2(26, 2), new Vector2(460, 56), TextAlignmentOptions.Left, 14);
            Heading(rd, "Who was there?", new Vector2(0, 36));
            var chips = R(rd, "Chips", new Vector2(0, -98), new Vector2(620, 226)); ui.chipsRoot = chips;
            var hl = chips.gameObject.AddComponent<HorizontalLayoutGroup>(); hl.childAlignment = TextAnchor.MiddleCenter; hl.spacing = 18; hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            ui.whoEmpty = Txt(rd, "WhoEmpty", "Just me and my thoughts.", U.Poppins, 22, Plum, new Vector2(0, -98), new Vector2(560, 40)); ui.whoEmpty.fontStyle = FontStyles.Italic;
            ui.whoGroup = chips.gameObject;
            Heading(rd, "What happened next?", new Vector2(0, -236));
            ui.nextText = Txt(rd, "NextText", "", U.Poppins, 23, Ink, new Vector2(10, -312), new Vector2(590, 112), TextAlignmentOptions.TopLeft, 15);

            // ---- top: branding, chapter, home
            var brand = Img(f, "Branding", "UI_FeltPanelDark", new Vector2(-714, 466), new Vector2(460, 118), new Color(0.86f, 0.66f, 0.5f));
            Img(brand.transform, "Title", "UI_Title", new Vector2(0, 2), new Vector2(380, 62));
            Img(brand.transform, "Flower", "Icon_Flower", new Vector2(-214, 36), new Vector2(50, 50));
            Img(brand.transform, "Flower2", "Icon_Flower", new Vector2(214, -34), new Vector2(42, 42));
            var chap = Img(f, "Chapter", "UI_MapTag", new Vector2(548, 470), new Vector2(560, 96));
            Img(chap.transform, "Star", "Journal/Icon_JStar", new Vector2(-232, 2), new Vector2(58, 58));
            ui.chapterText = Txt(chap.transform, "Text", "Glow One • Threadwell Green", U.Comic, 30, Ink, new Vector2(30, 2), new Vector2(430, 60), TextAlignmentOptions.Center, 16, false);
            ui.homeButton = Btn(Img(f, "HomeButton", "UI_FeltCircle", new Vector2(880, 470), new Vector2(104, 104)), 1.08f);
            Img(ui.homeButton.transform, "Icon", "Journal/Icon_JHome", new Vector2(0, 2), new Vector2(58, 58));

            // ---- progress card (right)
            var prog = Img(f, "Progress", "Journal/J_Page", new Vector2(-800, -418), new Vector2(270, 206)); prog.rectTransform.localEulerAngles = new Vector3(0, 0, 3);
            Img(prog.transform, "Pin", "Icon_Flower", new Vector2(0, 98), new Vector2(46, 46));
            Img(prog.transform, "Sprout", "Journal/Icon_JSprout", new Vector2(-76, 56), new Vector2(46, 46));
            Txt(prog.transform, "Title", "Progress", U.Comic, 28, Ink, new Vector2(16, 56), new Vector2(150, 38), TextAlignmentOptions.Center, 16, false);
            ui.progressText = Txt(prog.transform, "Count", "0 / 0", U.Display, 42, Ink, new Vector2(0, 10), new Vector2(200, 52), TextAlignmentOptions.Center, 24, false);
            Txt(prog.transform, "Label", "Memories unlocked", U.Poppins, 17, Plum, new Vector2(0, -30), new Vector2(210, 28), TextAlignmentOptions.Center, 11, false);
            var bar = Img(prog.transform, "Bar", "UI_FeltButton", new Vector2(0, -68), new Vector2(190, 32), new Color(0.9f, 0.85f, 0.78f));
            var fill = U.Stretch(bar.transform, "Fill"); fill.offsetMin = new Vector2(4, 4); fill.offsetMax = new Vector2(-4, -4); fill.anchorMax = new Vector2(0.3f, 1);
            var fi = fill.gameObject.AddComponent<Image>(); fi.sprite = U.S("UI_FeltButtonGreen"); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 6f; fi.raycastTarget = false;
            ui.progressFill = fill;

            // ---- note: "your story is growing"

            // ---- bottom bar
            ui.prevButton = Btn(Img(f, "PrevButton", "UI_FeltCircle", new Vector2(-196, -488), new Vector2(104, 104)), 1.08f);
            Img(ui.prevButton.transform, "Icon", "Journal/Icon_JArrowL", new Vector2(-2, 2), new Vector2(56, 56));
            var ctr = Img(f, "Counter", "UI_MapTag", new Vector2(40, -488), new Vector2(380, 90));
            ui.counterText = Txt(ctr.transform, "Text", "Memory 1 of 1", U.Display, 30, Ink, new Vector2(0, 2), new Vector2(330, 60), TextAlignmentOptions.Center, 16, false);
            ui.nextButton = Btn(Img(f, "NextButton", "UI_FeltCircle", new Vector2(276, -488), new Vector2(104, 104)), 1.08f);
            Img(ui.nextButton.transform, "Icon", "Journal/Icon_JArrowR", new Vector2(2, 2), new Vector2(56, 56));
            var close = Img(f, "CloseButton", "UI_FeltButton", new Vector2(780, -488), new Vector2(320, 96)); ui.closeButton = Btn(close, 1.05f);
            Img(close.transform, "Icon", "Journal/Icon_JClose", new Vector2(-112, 2), new Vector2(46, 46));
            Txt(close.transform, "Text", "Close Journal", U.Comic, 30, Ink, new Vector2(26, 2), new Vector2(210, 56), TextAlignmentOptions.Center, 16, false);

            // ---- prefabs
            ui.journeyCard = P<Wickwood.WWJournalCard>("Card_Memory"); ui.choiceCard = P<Wickwood.WWJournalCard>("Card_Choice");
            ui.encounterCard = P<Wickwood.WWJournalCard>("Card_Encounter"); ui.discoveryCard = P<Wickwood.WWJournalCard>("Card_Discovery");
            ui.chipPrefab = P<Wickwood.WWJournalChip>("Chip_Character"); ui.miniPortraitPrefab = P<Wickwood.WWJournalChip>("Chip_Mini");

            ld.gameObject.SetActive(false); rd.gameObject.SetActive(false); note.gameObject.SetActive(false);
            FitCard(root);
            root.gameObject.SetActive(false);
            return ui;
        }
    }
}
