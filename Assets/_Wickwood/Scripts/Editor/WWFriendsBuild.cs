// Wickwood - builds Friends of Wickwood (same felt scrapbook as the Lantern Journal), the place pictures,
// the grid-slot prefab, and the walkable paths the guide trail follows.
// Menu: Wickwood > Friends > Build Everything   (fills the database, renders missing pictures, rebuilds every HUD, bakes paths)
//       Wickwood > Friends > Re-render Place Pictures
//       Wickwood > Guide > Bake Paths (all gameplay scenes)
//       Wickwood > Clear Saved Progress (this computer)   - friends met, places visited, map colours
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using U = Wickwood.EditorTools.WWUI;

namespace Wickwood.EditorTools
{
    public static class WWFriendsBuild
    {
        const string PrefabDir = WWJournalBuild.PrefabDir;
        const string NavDir = "Assets/_Wickwood/Data/NavMesh";
        static readonly Color Ink = U.InkC, Plum = U.PlumC;

        [MenuItem("Wickwood/Friends/Build Everything")]
        public static void BuildEverythingMenu() { Debug.Log("[Wickwood] " + BuildEverything(false)); }
        [MenuItem("Wickwood/Friends/Re-render Place Pictures")]
        public static void ShotsMenu() { Debug.Log("[Wickwood] " + RenderShots(true)); Data(); }
        [MenuItem("Wickwood/Guide/Bake Paths (all gameplay scenes)")]
        public static void BakeMenu() { Debug.Log("[Wickwood] " + BakeAll()); }
        [MenuItem("Wickwood/Clear Saved Progress (this computer)")]
        public static void ClearProgress()
        {
            if (File.Exists(WWProgress.SavePath)) File.Delete(WWProgress.SavePath);
            Debug.Log("[Wickwood] Friends met, places visited and map colours cleared: " + WWProgress.SavePath);
        }

        public static string BuildEverything(bool forceShots)
        {
            U.ImportAll();
            var shots = RenderShots(forceShots);
            WWJournalBuild.Data();
            var db = Data();
            SlotPrefab();
            string ui = ""; foreach (var s in U.GameplayScenes) ui += U.BuildGameplay(s) + "; ";
            return shots + " | " + db.characters.Count + " characters, " + db.places.Count + " places | " + ui + " | " + BakeAll();
        }

        // ================================================================== data (into the journal database)
        public static WWJournalDatabase Data()
        {
            var db = AssetDatabase.LoadAssetAtPath<WWJournalDatabase>(WWJournalBuild.DbPath);
            if (db == null) db = WWJournalBuild.Data();
            foreach (var f in WWFriendsContent.Friends)
            {
                var c = db.Character(f.id); if (c == null) continue;
                if (string.IsNullOrEmpty(c.tagline)) c.tagline = f.tagline;
                if (c.traits == null || c.traits.Length == 0) c.traits = f.traits;
                if (string.IsNullOrEmpty(c.home)) c.home = f.home;
                if (string.IsNullOrEmpty(c.relationshipKey)) c.relationshipKey = f.rel ?? "";
                c.companion = f.companion;
            }
            foreach (var p in WWFriendsContent.Places)
            {
                var w = db.Place(p.id);
                if (w == null) { w = new WWPlace { id = p.id }; db.places.Add(w); }
                if (string.IsNullOrEmpty(w.displayName)) w.displayName = p.name;
                if (string.IsNullOrEmpty(w.tagline)) w.tagline = p.tagline;
                if (string.IsNullOrEmpty(w.description)) w.description = p.description;
                if (string.IsNullOrEmpty(w.snapshot)) w.snapshot = p.snapshot;
                if (w.residents == null || w.residents.Length == 0) w.residents = p.residents;
                if (w.memoryLocations == null || w.memoryLocations.Length == 0) w.memoryLocations = p.memories;
                w.mapPosition = new Vector2(p.x, p.z); w.radius = p.radius; w.scene = p.scene ?? "";
            }
            // the place pictures live with the memory snapshots so the database finds them by name
            db.snapshots.Clear();
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { WWJournalBuild.SnapDir })) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(g)); if (s) db.snapshots.Add(s); }
            EditorUtility.SetDirty(db); AssetDatabase.SaveAssets();
            return db;
        }

        // ================================================================== place pictures (rendered from the real village)
        /// Ground height (terrain, or a path / deck just above it), never a roof or tree top.
        static float GroundAt(float x, float z)
        {
            var t = Object.FindFirstObjectByType<Terrain>();
            float th = t ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f, best = th;
            foreach (var h in Physics.RaycastAll(new Vector3(x, th + 6f, z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                if (h.point.y <= th + 0.5f && h.point.y > best && h.collider.GetComponentInParent<Wickwood.WWPlayerController>() == null) best = h.point.y;
            return best;
        }

        public static string RenderShots(bool force)
        {
            WWPaths.Ensure(WWJournalBuild.SnapDir);
            var todo = new List<WWFriendsContent.Shot>();
            foreach (var s in WWFriendsContent.Shots) if (force || !File.Exists(WWJournalBuild.SnapDir + "/" + s.name + ".png")) todo.Add(s);
            if (todo.Count == 0) return "place pictures: up to date";
            string back = EditorSceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/Village_Main.unity");
            Physics.SyncTransforms();
            var player = Object.FindFirstObjectByType<Wickwood.WWPlayerController>(); if (player) player.gameObject.SetActive(false);
            var comp = GameObject.Find("Wick_Companion"); if (comp) comp.SetActive(false);
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None)) g.ForceLOD(0);
            var cam = new GameObject("SnapshotCam").AddComponent<Camera>();
            var ud = cam.GetUniversalAdditionalCameraData(); ud.renderPostProcessing = true; ud.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; ud.antialiasingQuality = AntialiasingQuality.High;
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 400f;
            const int W = 1280, H = 800;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; cam.aspect = W / (float)H;
            foreach (var s in todo)
            {
                cam.transform.position = new Vector3(s.cx, GroundAt(s.cx, s.cz) + s.ch, s.cz);
                cam.transform.LookAt(new Vector3(s.lx, GroundAt(s.lx, s.lz) + s.lh, s.lz)); cam.fieldOfView = s.fov;
                cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(WWJournalBuild.SnapDir + "/" + s.name + ".png", tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(cam.gameObject);
            EditorSceneManager.OpenScene(string.IsNullOrEmpty(back) ? "Assets/_Wickwood/Scenes/Village_Main.unity" : back); // nothing from the photo shoot is kept
            AssetDatabase.Refresh();
            foreach (var s in todo)
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(WWJournalBuild.SnapDir + "/" + s.name + ".png");
                imp.textureType = TextureImporterType.Sprite; imp.spriteImportMode = SpriteImportMode.Single; imp.mipmapEnabled = false;
                imp.maxTextureSize = 2048; imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            return "place pictures rendered: " + todo.Count;
        }

        // ================================================================== walkable paths for the guide trail
        public static string BakeAll()
        {
            string log = "paths:";
            foreach (var s in U.GameplayScenes) log += " " + Bake(s) + ";";
            return log;
        }

        public static string Bake(string sceneName)
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Wickwood/Scenes/" + sceneName + ".unity");
            var go = GameObject.Find("GuidePaths") ?? new GameObject("GuidePaths");
            var gameplay = GameObject.Find("Gameplay"); if (gameplay && go.transform.parent == null) go.transform.SetParent(gameplay.transform, false);
            var surf = go.GetComponent<NavMeshSurface>() ?? go.AddComponent<NavMeshSurface>();
            surf.collectObjects = CollectObjects.All; surf.useGeometry = NavMeshCollectGeometry.PhysicsColliders; surf.layerMask = ~0;
            surf.overrideVoxelSize = true; surf.voxelSize = 0.2f; surf.overrideTileSize = true; surf.tileSize = 128;
            // the Mender (and Wick) must not punch a hole in the paths
            var pc = Object.FindFirstObjectByType<Wickwood.WWPlayerController>();
            if (pc) { var m = pc.GetComponent<NavMeshModifier>() ?? pc.gameObject.AddComponent<NavMeshModifier>(); m.ignoreFromBuild = true; }
            var comp = GameObject.Find("Wick_Companion"); if (comp) { var m = comp.GetComponent<NavMeshModifier>() ?? comp.AddComponent<NavMeshModifier>(); m.ignoreFromBuild = true; }
            NamePathArea();
            int marked = PathAreas(go.transform); // the painted garden paths: the trail and the intro walk prefer these
            surf.BuildNavMesh();
            if (surf.navMeshData == null) return sceneName + " (nothing to walk on?)";
            WWPaths.Ensure(NavDir);
            string path = NavDir + "/" + sceneName + "_GuidePaths.asset";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surf.navMeshData, path);
            surf.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path); surf.AddData();
            EditorUtility.SetDirty(surf);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            var tri = NavMesh.CalculateTriangulation();
            return sceneName + " " + tri.indices.Length / 3 + " triangles, " + marked + " path strips";
        }

        /// Names NavMesh area 3 "Path" (Project Settings > Navigation > Areas) so it reads well in the Inspector.
        static void NamePathArea()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset"); if (assets.Length == 0) return;
            var so = new SerializedObject(assets[0]); var areas = so.FindProperty("areas"); if (areas == null || areas.arraySize <= Wickwood.WWNav.PathArea) return;
            var a = areas.GetArrayElementAtIndex(Wickwood.WWNav.PathArea);
            a.FindPropertyRelative("name").stringValue = "Path"; a.FindPropertyRelative("cost").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Marks the painted dirt / stone paths on the terrain as the "Path" area, with strips of NavMeshModifierVolume
        /// (one per row of path cells). Re-run Wickwood > Guide > Bake Paths after repainting the paths.
        static int PathAreas(Transform parent)
        {
            var old = parent.Find("PathAreas"); if (old) Object.DestroyImmediate(old.gameObject);
            var terrain = Object.FindFirstObjectByType<Terrain>(); if (terrain == null) return 0;
            var td = terrain.terrainData; var layers = td.terrainLayers; var pathLayers = new List<int>();
            for (int i = 0; i < layers.Length; i++) if (layers[i] && (layers[i].name.Contains("Dirt") || layers[i].name.Contains("Stone"))) pathLayers.Add(i);
            if (pathLayers.Count == 0) return 0;
            var root = new GameObject("PathAreas").transform; root.SetParent(parent, false);
            var map = td.GetAlphamaps(0, 0, td.alphamapWidth, td.alphamapHeight);
            const float cell = 1.5f; Vector3 o = terrain.transform.position; int nx = Mathf.FloorToInt(td.size.x / cell), nz = Mathf.FloorToInt(td.size.z / cell), strips = 0;
            bool IsPath(int x, int z)
            {
                int ax = Mathf.Clamp(Mathf.FloorToInt((x + 0.5f) * cell / td.size.x * td.alphamapWidth), 0, td.alphamapWidth - 1);
                int az = Mathf.Clamp(Mathf.FloorToInt((z + 0.5f) * cell / td.size.z * td.alphamapHeight), 0, td.alphamapHeight - 1);
                float w = 0; foreach (var l in pathLayers) w += map[az, ax, l]; return w > 0.45f;
            }
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    if (!IsPath(x, z)) continue;
                    int x0 = x; while (x + 1 < nx && x - x0 < 11 && IsPath(x + 1, z)) x++; // short strips follow the ground on slopes
                    float cx = o.x + (x0 + x + 1) * 0.5f * cell, cz = o.z + (z + 0.5f) * cell;
                    var go = new GameObject("Path_" + strips); go.transform.SetParent(root, false);
                    go.transform.position = new Vector3(cx, terrain.SampleHeight(new Vector3(cx, 0, cz)) + o.y, cz);
                    var v = go.AddComponent<NavMeshModifierVolume>(); v.size = new Vector3((x - x0 + 1) * cell, 6f, cell); v.center = Vector3.zero; v.area = Wickwood.WWNav.PathArea;
                    strips++;
                }
            return strips;
        }

        // ================================================================== small UI helpers (same look as the journal)
        static RectTransform R(Transform p, string n, Vector2 pos, Vector2 size) => U.R(p, n, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
        static Image Img(Transform p, string n, string sprite, Vector2 pos, Vector2 size, Color? c = null) => U.Img(p, n, sprite, new Vector2(0.5f, 0.5f), pos, size, c, false);
        static TextMeshProUGUI Txt(Transform p, string n, string text, TMP_FontAsset f, float size, Color c, Vector2 pos, Vector2 box, TextAlignmentOptions al = TextAlignmentOptions.Center, float min = 0, bool wrap = true)
        {
            var t = U.T(p, n, text, f, size, c, pos, box, al);
            if (!wrap) t.textWrappingMode = TextWrappingModes.NoWrap;
            if (min > 0) { t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = min; }
            t.overflowMode = min > 0 ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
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
        /// Rounded photo: felt frame + rounded mask + picture that fills it.
        static Image Photo(Transform p, string n, Vector2 pos, Vector2 size, float border = 14)
        {
            var frame = Img(p, n, "UI_FeltPanel", pos, size + new Vector2(border * 2, border * 2));
            var mask = Img(frame.transform, "Mask", "Journal/J_RoundMask", Vector2.zero, size);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = true; mask.color = new Color(0.93f, 0.89f, 0.8f);
            var pic = U.Stretch(mask.transform, "Picture").gameObject.AddComponent<Image>(); pic.raycastTarget = false; pic.preserveAspect = false;
            var fit = pic.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 1.6f;
            return pic;
        }
        static void Fit(Transform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.type != Image.Type.Sliced || img.sprite == null) continue;
                var b = img.sprite.border; var s = img.rectTransform.sizeDelta; if (s.x <= 0 || s.y <= 0) continue;
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, (b.x + b.z) / (s.x * 0.98f), (b.y + b.w) / (s.y * 0.98f));
            }
        }
        static Image[] LeafRow(Transform p, string n, Vector2 pos, float size, float gap)
        {
            var row = R(p, n, pos, new Vector2(4 * size + 3 * gap, size)); var l = new Image[4];
            for (int i = 0; i < 4; i++) { l[i] = Img(row, "Leaf" + (i + 1), "Icon_Leaf", new Vector2((i - 1.5f) * (size + gap), 0), new Vector2(size, size)); l[i].rectTransform.localEulerAngles = new Vector3(0, 0, -20 + i * 4); }
            return l;
        }

        // ================================================================== grid slot prefab
        public static Wickwood.WWFriendSlot SlotPrefab()
        {
            WWPaths.Ensure(PrefabDir);
            var go = new GameObject("Slot_Friend", typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.sizeDelta = new Vector2(206, 222);
            var s = go.AddComponent<Wickwood.WWFriendSlot>();
            var glow = Img(rt, "Selected", "UI_Glow", Vector2.zero, new Vector2(300, 320), new Color(1f, 0.82f, 0.4f, 0.9f)); s.selected = glow.gameObject;
            var bg = Img(rt, "Background", "UI_FeltPanel", Vector2.zero, new Vector2(206, 222)); s.button = Btn(bg, 1.05f);
            s.picture = Photo(rt, "Photo", new Vector2(0, 20), new Vector2(166, 140), 10);
            // unknown: felt "?" over a soft brown patch
            var lk = R(rt, "Locked", new Vector2(0, 20), new Vector2(166, 140)); s.locked = lk.gameObject;
            Img(lk, "Patch", "Journal/J_RoundMask", Vector2.zero, new Vector2(166, 140), new Color(0.78f, 0.7f, 0.6f));
            Img(lk, "Question", "Icon_Question", new Vector2(0, 4), new Vector2(96, 96), new Color(0.55f, 0.44f, 0.38f));
            Img(lk, "Lock", "Icon_Lock", new Vector2(66, -52), new Vector2(46, 46));
            var tag = Img(rt, "NameTag", "UI_MapTag", new Vector2(0, -78), new Vector2(190, 58));
            s.nameText = Txt(tag.transform, "Name", "Name", U.Comic, 26, Ink, new Vector2(0, 2), new Vector2(160, 44), TextAlignmentOptions.Center, 14, false);
            s.tick = Img(rt, "Tick", "Icon_Tick", new Vector2(76, -44), new Vector2(50, 50)).gameObject;
            var pill = Img(rt, "LeafPill", "UI_FeltButton", new Vector2(0, -38), new Vector2(136, 40), new Color(1f, 0.97f, 0.9f));
            s.leaves = LeafRow(pill.transform, "Leaves", Vector2.zero, 26, 4); s.leafPill = pill.gameObject;
            glow.transform.SetAsFirstSibling();
            Fit(rt);
            var prefab = WWAssets.SavePrefab(go, PrefabDir + "/Slot_Friend.prefab");
            return prefab.GetComponent<Wickwood.WWFriendSlot>();
        }

        // ================================================================== the Friends of Wickwood screen
        public static Wickwood.WWFriendsUI BuildUI(Transform canvas, Wickwood.WWFriendsUI ui)
        {
            var slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Slot_Friend.prefab");
            if (slotPrefab == null) SlotPrefab();
            slotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/Slot_Friend.prefab");

            var root = U.Stretch(canvas, "Friends"); ui.root = root.gameObject;
            var dim = U.Stretch(root, "Dim").gameObject.AddComponent<Image>(); dim.color = new Color(0.16f, 0.09f, 0.07f, 0.66f); dim.raycastTarget = true;
            var f = R(root, "Spread", Vector2.zero, new Vector2(1920, 1080)); f.gameObject.AddComponent<Wickwood.WWFitInside>();

            // ---- tabs (tucked behind the book, like the journal)
            string[] tabNames = { "Characters", "Relationships", "Locations", "Collections" };
            string[] tabIcons = { "Journal/Icon_JPeople", "Journal/Icon_JHeart", "Journal/Icon_JHome", "Journal/Icon_JStar" };
            var tabs = R(f, "Tabs", Vector2.zero, new Vector2(1920, 1080));
            ui.tabButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                var t = Img(tabs, "Tab_" + tabNames[i], "Journal/J_Tab", new Vector2(-790, 250 - i * 165), new Vector2(300, 166), ui.tabColors[i]);
                ui.tabButtons[i] = Btn(t, 1.0f);
                Img(t.transform, "TabIcon", tabIcons[i], new Vector2(-24, 34), new Vector2(58, 58));
                Txt(t.transform, "TabLabel", tabNames[i], U.Comic, 28, Ink, new Vector2(-14, -14), new Vector2(206, 36), TextAlignmentOptions.Center, 16, false); // above the tab's stitched bottom edge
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
            Img(left, "FlowerBL", "Icon_Flower", new Vector2(-300, -330), new Vector2(54, 54));
            Img(right, "FlowerTR", "Icon_Flower", new Vector2(296, 330), new Vector2(54, 54));

            // ---- LEFT PAGE: 3 x 3 grid + pager
            var grid = R(left, "Grid", new Vector2(0, 30), new Vector2(640, 700));
            ui.slots = new Wickwood.WWFriendSlot[9];
            for (int i = 0; i < 9; i++)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(slotPrefab, grid);
                var srt = (RectTransform)inst.transform; srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
                srt.anchoredPosition = new Vector2((i % 3 - 1) * 214, 236 - (i / 3) * 236); inst.name = "Slot" + (i + 1);
                ui.slots[i] = inst.GetComponent<Wickwood.WWFriendSlot>();
            }
            ui.prevPage = Btn(Img(left, "PrevPage", "UI_FeltCircle", new Vector2(-150, -352), new Vector2(84, 84)), 1.08f);
            Img(ui.prevPage.transform, "Icon", "Journal/Icon_JArrowL", new Vector2(-2, 2), new Vector2(44, 44));
            var pg = Img(left, "PageTag", "UI_MapTag", new Vector2(0, -352), new Vector2(190, 70));
            ui.pageText = Txt(pg.transform, "Text", "Page 1 / 1", U.Comic, 26, Ink, new Vector2(0, 2), new Vector2(160, 50), TextAlignmentOptions.Center, 14, false);
            ui.nextPage = Btn(Img(left, "NextPage", "UI_FeltCircle", new Vector2(150, -352), new Vector2(84, 84)), 1.08f);
            Img(ui.nextPage.transform, "Icon", "Journal/Icon_JArrowR", new Vector2(2, 2), new Vector2(44, 44));

            // ---- RIGHT PAGE: details
            var d = R(right, "Details", Vector2.zero, new Vector2(700, 800)); ui.detailGroup = d.gameObject;
            var plaque = Img(d, "NamePlaque", "UI_MapTag", new Vector2(0, 334), new Vector2(460, 100));
            Img(plaque.transform, "LeafL", "Icon_Leaf", new Vector2(-190, 4), new Vector2(46, 46)).rectTransform.localEulerAngles = new Vector3(0, 0, 150);
            Img(plaque.transform, "LeafR", "Icon_Leaf", new Vector2(190, 4), new Vector2(46, 46));
            ui.detailName = Txt(plaque.transform, "Name", "Name", U.Comic, 52, Ink, new Vector2(0, 3), new Vector2(330, 74), TextAlignmentOptions.Center, 24, false);
            ui.picture = Photo(d, "Picture", new Vector2(-150, 128), new Vector2(300, 272));
            Img(d, "PicFlower", "Icon_Flower", new Vector2(-298, 262), new Vector2(54, 54));
            Img(d, "PicLeaf", "Icon_Leaf", new Vector2(-300, -4), new Vector2(44, 44)).rectTransform.localEulerAngles = new Vector3(0, 0, 120);
            var tb = Img(d, "TaglineBox", "Journal/J_Page", new Vector2(168, 226), new Vector2(300, 120));
            ui.tagline = Txt(tb.transform, "Text", "", U.Comic, 23, Ink, new Vector2(0, 0), new Vector2(236, 84), TextAlignmentOptions.Center, 14);
            var db = Img(d, "DescriptionBox", "Journal/J_Page", new Vector2(168, 74), new Vector2(300, 172));
            ui.description = Txt(db.transform, "Text", "", U.Poppins, 19, Ink, new Vector2(0, 0), new Vector2(232, 128), TextAlignmentOptions.Center, 13);
            ui.traits = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var row = Img(d, "Trait" + (i + 1), "UI_FeltButton", new Vector2(168, -44 - i * 42), new Vector2(292, 40), new Color(1f, 0.97f, 0.9f));
                Img(row.transform, "Leaf", "Icon_Leaf", new Vector2(-122, 1), new Vector2(28, 28));
                ui.traits[i] = Txt(row.transform, "Text", "", U.Comic, 22, Ink, new Vector2(14, 1), new Vector2(236, 34), TextAlignmentOptions.Left, 12, false);
            }
            var sec = Img(d, "JourneyPanel", "Journal/J_Page", new Vector2(0, -258), new Vector2(624, 196));
            var sh = Img(sec.transform, "Header", "UI_MapTag", new Vector2(-150, 96), new Vector2(300, 54));
            ui.sectionTitle = Txt(sh.transform, "Text", "Our Journey Together", U.Comic, 25, Ink, new Vector2(0, 2), new Vector2(270, 44), TextAlignmentOptions.Center, 14, false);
            Img(sec.transform, "Thread", null, new Vector2(-262, -12), new Vector2(4, 96), new Color(0.55f, 0.66f, 0.4f));
            ui.bullets = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var b = R(sec.transform, "Bullet" + (i + 1), new Vector2(-60, 40 - i * 44), new Vector2(430, 40));
                Img(b, "Dot", "Icon_Leaf", new Vector2(-202, 0), new Vector2(28, 28));
                ui.bullets[i] = Txt(b, "Text", "", U.Poppins, 19, Ink, new Vector2(16, 0), new Vector2(372, 42), TextAlignmentOptions.Left, 12);
            }
            var pol = Img(sec.transform, "Polaroid", "UI_FeltPanel", new Vector2(222, -8), new Vector2(150, 128), new Color(1f, 0.99f, 0.96f));
            pol.rectTransform.localEulerAngles = new Vector3(0, 0, -4); ui.polaroidGroup = pol.gameObject;
            ui.polaroid = Photo(pol.transform, "Photo", new Vector2(0, 4), new Vector2(118, 94), 4);
            ui.footerLabel = Txt(d, "FooterLabel", "Friendship:", U.Display, 24, Ink, new Vector2(-196, -376), new Vector2(200, 44), TextAlignmentOptions.Right, 14, false);
            ui.leaves = LeafRow(d, "FooterLeaves", new Vector2(-14, -376), 38, 6);
            ui.footerStatus = Txt(d, "FooterStatus", "", U.Comic, 26, Plum, new Vector2(206, -376), new Vector2(240, 44), TextAlignmentOptions.Left, 14, false);

            // ---- RIGHT PAGE: someone (or somewhere) not found yet
            var lk = R(right, "Locked", Vector2.zero, new Vector2(700, 800)); ui.lockedGroup = lk.gameObject;
            var circ = Img(lk, "Circle", "UI_FeltCircle", new Vector2(0, 110), new Vector2(300, 300), new Color(0.9f, 0.84f, 0.76f));
            Img(circ.transform, "Question", "Icon_Question", new Vector2(0, 6), new Vector2(170, 170), new Color(0.55f, 0.44f, 0.38f));
            Img(circ.transform, "Lock", "Icon_Lock", new Vector2(104, -104), new Vector2(80, 80));
            ui.lockedTitle = Txt(lk, "Title", "???", U.Comic, 64, Ink, new Vector2(0, -92), new Vector2(500, 110));
            var ln = Img(lk, "Note", "UI_FeltPanel", new Vector2(0, -248), new Vector2(540, 170)); ln.rectTransform.localEulerAngles = new Vector3(0, 0, -1.5f);
            ui.lockedText = Txt(ln.transform, "Text", "", U.Comic, 26, Ink, new Vector2(0, 0), new Vector2(450, 130), TextAlignmentOptions.Center, 16);

            // ---- top: branding, title, chapter, home (same places as the journal)
            var brand = Img(f, "Branding", "UI_FeltPanelDark", new Vector2(-714, 466), new Vector2(460, 118), new Color(0.86f, 0.66f, 0.5f));
            Img(brand.transform, "Title", "UI_Title", new Vector2(0, 2), new Vector2(380, 62));
            Img(brand.transform, "Flower", "Icon_Flower", new Vector2(-214, 36), new Vector2(50, 50));
            Img(brand.transform, "Flower2", "Icon_Flower", new Vector2(214, -34), new Vector2(42, 42));
            var title = Img(f, "TitlePlaque", "UI_MapTag", new Vector2(-96, 462), new Vector2(620, 138));
            Img(title.transform, "LeafL", "Icon_Leaf", new Vector2(-256, 10), new Vector2(52, 52)).rectTransform.localEulerAngles = new Vector3(0, 0, 150);
            Img(title.transform, "LeafR", "Icon_Leaf", new Vector2(256, 10), new Vector2(52, 52));
            ui.titleText = Txt(title.transform, "Title", "Friends of Wickwood", U.Comic, 48, Ink, new Vector2(0, 20), new Vector2(440, 62), TextAlignmentOptions.Center, 26, false);
            ui.subtitleText = Txt(title.transform, "Subtitle", "Meet the kind residents of our world!", U.Comic, 23, Plum, new Vector2(0, -26), new Vector2(460, 36), TextAlignmentOptions.Center, 14, false);
            var chap = Img(f, "Chapter", "UI_MapTag", new Vector2(548, 470), new Vector2(560, 96));
            Img(chap.transform, "Star", "Journal/Icon_JStar", new Vector2(-232, 2), new Vector2(58, 58));
            ui.chapterText = Txt(chap.transform, "Text", "Glow One • Threadwell Green", U.Comic, 30, Ink, new Vector2(30, 2), new Vector2(430, 60), TextAlignmentOptions.Center, 16, false);
            chap.gameObject.AddComponent<Wickwood.WWChapterLabel>().text = ui.chapterText;
            ui.homeButton = Btn(Img(f, "HomeButton", "UI_FeltCircle", new Vector2(880, 470), new Vector2(104, 104)), 1.08f);
            Img(ui.homeButton.transform, "Icon", "Journal/Icon_JHome", new Vector2(0, 2), new Vector2(58, 58));

            // ---- bottom: close
            var close = Img(f, "CloseButton", "UI_FeltButton", new Vector2(780, -488), new Vector2(300, 96)); ui.closeButton = Btn(close, 1.05f);
            Img(close.transform, "Icon", "Journal/Icon_JClose", new Vector2(-100, 2), new Vector2(46, 46));
            Txt(close.transform, "Text", "Close", U.Comic, 32, Ink, new Vector2(26, 2), new Vector2(180, 56), TextAlignmentOptions.Center, 16, false);
            var hint = Img(f, "KeyHint", "UI_MapTag", new Vector2(40, -488), new Vector2(560, 70));
            Txt(hint.transform, "Text", "Pick a picture to learn more  •  F to close", U.Poppins, 21, Plum, new Vector2(0, 2), new Vector2(520, 50), TextAlignmentOptions.Center, 13, false);

            // ---- data the screen needs
            ui.questionSprite = U.S("Icon_Question");
            var icons = new List<Sprite>(); foreach (var c in Wickwood.WWStory.Clues) { var s = U.S(c.icon); if (s) icons.Add(s); }
            ui.clueIcons = icons.ToArray();

            lk.gameObject.SetActive(false);
            Fit(root);
            root.gameObject.SetActive(false);
            return ui;
        }
    }
}
