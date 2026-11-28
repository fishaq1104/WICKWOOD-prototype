// Wickwood - builds every screen in the felt storybook style:
// title screen (MainMenu), and in each gameplay scene the HUD, dialogue box, Case Board, World Map, pause menu and touch controls.
// Only the generated canvases (Menu_Canvas / HUD_Canvas) are replaced; scenes, cameras and gameplay are untouched.
// Menu: Wickwood > UI > 4. Build All Screens.
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Wickwood.EditorTools
{
    public static partial class WWUI
    {
        const string SceneDir = "Assets/_Wickwood/Scenes/";
        public static readonly string[] GameplayScenes = { "Village_Main", "Garden_Area", "Greenhouse_Area", "Forest_Area", "Cottage_Interior" };
        static readonly Color Yarn = new Color(0.80f, 0.24f, 0.24f), Dim = new Color(0.16f, 0.09f, 0.07f, 0.62f), Gold = new Color(1f, 0.82f, 0.42f);

        [MenuItem("Wickwood/UI/4. Build All Screens")]
        public static void BuildAllMenu() { Debug.Log("[Wickwood] " + BuildAll()); }

        public static string BuildAll()
        {
            ImportAll();
            foreach (var c in Cast) if (Portrait(c.prefab) == null) { Portraits(); break; }
            var log = BuildTitle() + "; ";
            foreach (var s in GameplayScenes) log += BuildGameplay(s) + "; ";
            return log;
        }

        // ================================================================== helpers
        static Canvas NewCanvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.6f;
            go.AddComponent<GraphicRaycaster>();
            return c;
        }
        static RectTransform Anchor(Component c, Vector2 anchor) { var rt = (RectTransform)c.transform; var p = rt.anchoredPosition; rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = p; return rt; }
        static CanvasGroup Group(Component c) { var g = c.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false; g.interactable = false; return g; }
        static Image Fill(Transform parent, string name, Color c, bool raycast = true)
        {
            var rt = Stretch(parent, name); var img = rt.gameObject.AddComponent<Image>(); img.color = c; img.raycastTarget = raycast; return img;
        }
        /// Shrinks 9-slice borders on small panels so the stitched edge never squashes.
        static void FitSlices(Transform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.type != Image.Type.Sliced || img.sprite == null) continue;
                var b = img.sprite.border; var s = img.rectTransform.sizeDelta;
                if (s.x <= 0 || s.y <= 0) continue;
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, (b.x + b.z) / (s.x * 0.98f), (b.y + b.w) / (s.y * 0.98f)); // keep round ends round
            }
        }
        static void TidyLabels(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t.name == "Label" && t.transform.parent && t.transform.parent.GetComponent<Button>())
                {
                    t.textWrappingMode = TextWrappingModes.NoWrap; if (!t.enableAutoSizing) { t.fontSizeMax = t.fontSize; t.fontSizeMin = 18; t.enableAutoSizing = true; }
                    var pb = (RectTransform)t.transform.parent; bool icons = pb.Find("Icon") != null;
                    if (icons) t.rectTransform.sizeDelta = new Vector2(pb.sizeDelta.x - 250, t.rectTransform.sizeDelta.y); // clear of the side icons
                }
            foreach (var n in new[] { "MapButton", "CaseBoardButton", "PauseButton", "JournalButton", "FriendsButton" })
            { var b = root.Find("SafeArea/" + n); if (b) b.GetComponent<Image>().color = new Color(0.86f, 0.92f, 0.76f); }
        }
        static Image Round(Transform parent, string name, Sprite pic, Vector2 pos, float size)
        {
            var frame = Img(parent, name, "UI_FeltCircle", new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var mask = Img(frame.transform, "Mask", "UI_FeltCircle", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.82f, size * 0.82f));
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var p = Img(mask.transform, "Pic", null, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.82f, size * 0.82f));
            p.sprite = pic; p.preserveAspect = true;
            return p;
        }
        static void EnsureEventSystem(Transform parent, GameObject first = null)
        {
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null) { var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)); go.transform.SetParent(parent, false); es = go.GetComponent<EventSystem>(); }
            if (first) es.firstSelectedGameObject = first;
        }

        static Slider FeltSlider(Transform p, string label, Vector2 pos, float min, float max)
        {
            T(p, label + "_Label", label, Display, 34, InkC, pos + new Vector2(-190, 0), new Vector2(330, 56), TextAlignmentOptions.Left);
            var root = R(p, label.Replace(" ", "") + "_Slider", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos + new Vector2(170, 0), new Vector2(380, 44));
            Img(root, "Track", "UI_FeltButton", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 40));
            var fa = Stretch(root, "Fill Area"); fa.offsetMin = new Vector2(8, 6); fa.offsetMax = new Vector2(-8, -6);
            var fill = Stretch(fa, "Fill"); var fi = fill.gameObject.AddComponent<Image>(); fi.sprite = S("UI_FeltButtonGreen"); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 4f; fi.raycastTarget = false;
            var ha = Stretch(root, "Handle Area"); ha.offsetMin = new Vector2(20, 0); ha.offsetMax = new Vector2(-20, 0);
            var h = Img(ha, "Handle", "UI_FeltCircle", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(62, 62), Color.white, true);
            var hr = h.rectTransform; hr.anchorMin = new Vector2(0, 0); hr.anchorMax = new Vector2(0, 1); hr.sizeDelta = new Vector2(62, 18);
            var s = root.gameObject.AddComponent<Slider>(); s.fillRect = fill; s.handleRect = hr; s.targetGraphic = h; s.minValue = min; s.maxValue = max;
            var cb = s.colors; cb.highlightedColor = new Color(1f, 0.92f, 0.76f); cb.selectedColor = new Color(1f, 0.88f, 0.7f); s.colors = cb;
            return s;
        }
        static Toggle FeltToggle(Transform p, string label, Vector2 pos)
        {
            var root = R(p, label.Replace(" ", "") + "_Toggle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(720, 64));
            var box = Img(root, "Box", "UI_FeltCircle", new Vector2(0, 0.5f), new Vector2(34, 0), new Vector2(62, 62), Color.white, true);
            var check = Img(box.transform, "Check", "Icon_Tick", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50, 50));
            T(root, "Label", label, Display, 32, InkC, new Vector2(56, 0), new Vector2(600, 60), TextAlignmentOptions.Left);
            var t = root.gameObject.AddComponent<Toggle>(); t.targetGraphic = box; t.graphic = check;
            var cb = t.colors; cb.highlightedColor = new Color(1f, 0.92f, 0.76f); cb.selectedColor = new Color(1f, 0.88f, 0.7f); t.colors = cb;
            root.gameObject.AddComponent<Wickwood.WWButtonFX>().grow = 1.03f;
            return t;
        }
        static Image Panel(Transform p, string name, Vector2 pos, Vector2 size, string title, out RectTransform body)
        {
            // same plaque as every other screen: leaf either side, hand-lettered title; a flower on the card's corners
            var card = Img(p, name, "UI_FeltPanel", new Vector2(0.5f, 0.5f), pos, size, Color.white, true);
            float w = Mathf.Max(380, title.Length * 30 + 180);
            var plaque = Img(card.transform, "TitleTag", "UI_MapTag", new Vector2(0.5f, 0.5f), new Vector2(0, size.y * 0.5f - 6), new Vector2(w, 110));
            Img(plaque.transform, "LeafL", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(-w * 0.5f + 54, 4), new Vector2(48, 48)).rectTransform.localEulerAngles = new Vector3(0, 0, 150);
            Img(plaque.transform, "LeafR", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(w * 0.5f - 54, 4), new Vector2(48, 48));
            T(plaque.transform, "Title", title, Display, 52, InkC, new Vector2(0, 3), new Vector2(w - 150, 90));
            Img(card.transform, "FlowerTL", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(-size.x * 0.5f + 34, size.y * 0.5f - 34), new Vector2(62, 62));
            Img(card.transform, "FlowerBR", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(size.x * 0.5f - 34, -size.y * 0.5f + 34), new Vector2(54, 54));
            body = card.rectTransform; return card;
        }

        // ================================================================== title screen
        public static string BuildTitle()
        {
            var scene = EditorSceneManager.OpenScene(SceneDir + "MainMenu.unity");
            var ui = GameObject.Find("UI"); if (ui == null) return "MainMenu: no UI root";
            var old = ui.transform.Find("Menu_Canvas"); if (old) Object.DestroyImmediate(old.gameObject);
            var first = BuildTitleUI(ui.transform);
            var friends = GameObject.Find("Title_Friends"); if (friends) Object.DestroyImmediate(friends); // (an earlier redesign; the original framing is back)
            // frame the diorama like the key art: mushroom house left, Big Sun to the right of the buttons, the well far right
            var mc = Object.FindFirstObjectByType<Wickwood.WWMenuCamera>();
            if (mc)
            {
                mc.center = new Vector3(0f, 3.4f, 0f); mc.height = 3.4f; mc.speed = 3f;
                mc.startAngle = 200f; mc.sway = 8f; mc.swaySpeed = 0.07f; mc.radius = 17f;
                float a = mc.startAngle * Mathf.Deg2Rad; var fwd = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)); var right = Vector3.Cross(Vector3.up, fwd).normalized;
                mc.lookOffset = -right * 5.0f + Vector3.up * 1.9f;
                EditorUtility.SetDirty(mc);
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return "title screen built" + (first ? "" : " (no buttons?)");
        }

        public static GameObject BuildTitleUI(Transform ui)
        {
            var c = NewCanvas(ui, "Menu_Canvas", 0); var root = c.transform;
            var menu = c.gameObject.AddComponent<Wickwood.WWMainMenu>();
            // soft warm shade behind the title so it reads over any sky
            Img(root, "TitleShade", "UI_Glow", new Vector2(0.5f, 1f), new Vector2(0, -200), new Vector2(2300, 640), new Color(0.32f, 0.16f, 0.2f, 0.42f));
            var title = Img(root, "Title", "UI_Title", new Vector2(0.5f, 0.5f), new Vector2(0, 352), new Vector2(1240, 202));
            var bob = title.gameObject.AddComponent<Wickwood.WWFloatBob>(); bob.target = title.transform; bob.bobHeight = 8f; bob.bobSpeed = 1.1f; bob.swayDegrees = 0.5f; bob.breathe = 0.006f; bob.lookDegrees = 0f;
            var sub = T(root, "Subtitle", "A cosy garden adventure", Comic, 54, CreamC, new Vector2(0, 222), new Vector2(1100, 80));
            sub.fontSharedMaterial = ShadowMat(Comic, new Color(0.33f, 0.17f, 0.12f), 0.16f);
            Img(root, "SubLeafL", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(-330, 220), new Vector2(54, 54)).rectTransform.localEulerAngles = new Vector3(0, 0, 150);
            Img(root, "SubLeafR", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(330, 220), new Vector2(54, 54));

            var main = R(root, "MainPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(640, 600));
            // Continue and New Adventure are always offered; Continue is greyed out when nothing is saved yet (WWMainMenu)
            var play = FeltButton(main, "Continue", new Vector2(0, 222), new Vector2(600, 104), menu.Play, 54, "Icon_Leaf");
            menu.playLabel = play.transform.Find("Label").GetComponent<TMP_Text>();
            menu.continueButton = play; menu.continueGroup = play.gameObject.AddComponent<CanvasGroup>();
            var newGame = FeltButton(main, "New Adventure", new Vector2(0, 112), new Vector2(600, 104), menu.NewAdventure, 50, "Icon_Flower");
            menu.newGameButton = newGame.gameObject; menu.firstNew = newGame;
            var set = FeltButton(main, "Settings", new Vector2(0, 2), new Vector2(600, 104), menu.OpenSettings, 52, "Icon_Leaf");
            FeltButton(main, "Credits", new Vector2(0, -108), new Vector2(600, 104), menu.OpenCredits, 52, "Icon_Flower");
            FeltButton(main, "Quit", new Vector2(0, -218), new Vector2(600, 104), menu.Quit, 52, "Icon_Leaf");

            // settings
            var setCard = Panel(root, "SettingsPanel", new Vector2(0, -70), new Vector2(940, 780), "Settings", out var sb);
            menu.volume = FeltSlider(sb, "Volume", new Vector2(-40, 230), 0f, 1f);
            menu.sensitivity = FeltSlider(sb, "Camera speed", new Vector2(-40, 140), 0.3f, 2f);
            menu.invertY = FeltToggle(sb, "Invert camera up / down", new Vector2(-40, 45));
            menu.touchControls = FeltToggle(sb, "Always show touch controls", new Vector2(-40, -40));
            menu.beautiful = FeltToggle(sb, "Beautiful graphics (off = faster)", new Vector2(-40, -125));
            var back1 = FeltButton(sb, "Back", new Vector2(0, -280), new Vector2(340, 104), menu.Back, 48, "Icon_Leaf");
            // credits
            var crCard = Panel(root, "CreditsPanel", new Vector2(0, -70), new Vector2(940, 780), "Credits", out var cb);
            T(cb, "Body", "<size=46><b>Wickwood</b></size>\nA university capstone project\n\n<b>Team</b>\n(add your names here)\n\n<b>Made with</b>\nUnity 6.3 LTS, URP & Cinemachine\n\nThank you for playing!", Poppins, 32, InkC, new Vector2(0, 20), new Vector2(780, 520));
            var back2 = FeltButton(cb, "Back", new Vector2(0, -280), new Vector2(340, 104), menu.Back, 48, "Icon_Leaf");

            var ver = T(root, "Version", "Capstone build  •  v0.6", Poppins, 22, CreamC, new Vector2(-24, 22), new Vector2(420, 36), TextAlignmentOptions.BottomRight);
            ver.fontSharedMaterial = ShadowMat(Poppins, new Color(0.3f, 0.16f, 0.12f), 0.12f);
            var vr = Anchor(ver, new Vector2(1, 0)); vr.pivot = new Vector2(1, 0); vr.anchoredPosition = new Vector2(-28, 22);

            // new adventure: ask before clearing a saved one
            var cfCard = Panel(root, "NewAdventurePanel", new Vector2(0, -70), new Vector2(900, 600), "New Adventure?", out var cfb);
            T(cfb, "Body", "Start again at the Mender's home?\n<size=28>Your journal, friends and map will start fresh.</size>", Poppins, 34, InkC, new Vector2(0, 110), new Vector2(760, 200));
            var yes = FeltButton(cfb, "Yes, start fresh", new Vector2(0, -40), new Vector2(560, 104), menu.StartNew, 44, "Icon_Leaf", true);
            var keep = FeltButton(cfb, "Keep my adventure", new Vector2(0, -170), new Vector2(560, 104), menu.Back, 44, "Icon_Flower");

            menu.mainPanel = main.gameObject; menu.settingsPanel = setCard.gameObject; menu.creditsPanel = crCard.gameObject; menu.confirmPanel = cfCard.gameObject;
            menu.firstMain = play; menu.firstSettings = menu.volume; menu.firstCredits = back2; menu.firstConfirm = keep;
            setCard.gameObject.SetActive(false); crCard.gameObject.SetActive(false); cfCard.gameObject.SetActive(false);
            TidyLabels(root);
            FitSlices(root);
            EnsureEventSystem(ui, play.gameObject);
            return play.gameObject;
        }

        // ================================================================== gameplay screens
        public static string BuildGameplay(string sceneName)
        {
            var scene = EditorSceneManager.OpenScene(SceneDir + sceneName + ".unity");
            var pc = Object.FindFirstObjectByType<Wickwood.WWPlayerController>();
            if (pc == null) return sceneName + ": no player";
            var oldHud = Object.FindFirstObjectByType<Wickwood.WWHud>();
            Transform parent = oldHud ? oldHud.transform.parent : (GameObject.Find("UI") ?? new GameObject("UI")).transform;
            if (oldHud) Object.DestroyImmediate(oldHud.gameObject);
            BuildHud(parent, pc.transform);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            return sceneName + ": HUD, dialogue, case board, map, journal, friends, guide, pause";
        }

        public static Canvas BuildHud(Transform parent, Transform player)
        {
            var c = NewCanvas(parent, "HUD_Canvas", 10); var cgo = c.gameObject;
            var hud = cgo.AddComponent<Wickwood.WWHud>(); hud.player = player;
            var safe = Stretch(c.transform, "SafeArea");
            var shadowCream = ShadowMat(Display, new Color(0.3f, 0.16f, 0.12f), 0.14f);

            // ---- area card + objective (top-left)
            var area = Img(safe, "AreaCard", "UI_MapTag", new Vector2(0, 1), new Vector2(256, -82), new Vector2(456, 132));
            Img(area.transform, "Leaf", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(-162, 2), new Vector2(58, 58));
            T(area.transform, "Title", "WICKWOOD", Display, 30, InkC, new Vector2(36, 20), new Vector2(300, 40), TextAlignmentOptions.Left);
            hud.areaText = T(area.transform, "Area", "Threadwell Green", Comic, 28, PlumC, new Vector2(36, -20), new Vector2(300, 40), TextAlignmentOptions.Left);
            ((TextMeshProUGUI)hud.areaText).textWrappingMode = TextWrappingModes.NoWrap; ((TextMeshProUGUI)hud.areaText).enableAutoSizing = true; ((TextMeshProUGUI)hud.areaText).fontSizeMin = 18; ((TextMeshProUGUI)hud.areaText).fontSizeMax = 28;
            var obj = Img(safe, "Objective", "UI_MapTag", new Vector2(0, 1), new Vector2(256, -208), new Vector2(456, 112));
            Img(obj.transform, "Flower", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(-162, 0), new Vector2(54, 54));
            var goalT = T(obj.transform, "Goal", "Help Big Sun bloom again", Display, 24, InkC, new Vector2(36, 13), new Vector2(300, 34), TextAlignmentOptions.Left);
            var subT = T(obj.transform, "Sub", "Find clues and listen to everyone", Poppins, 18, PlumC, new Vector2(36, -16), new Vector2(300, 28), TextAlignmentOptions.Left);
            foreach (var t in new[] { goalT, subT }) { t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = 13; }
            // ---- guide: next step in the Objective card + glowing trail to who to talk to (WWGuide.cs)
            var guide = cgo.AddComponent<Wickwood.WWGuide>(); guide.player = player; guide.goalText = goalT; guide.hintText = subT;
            guide.dotSprite = S("UI_Glow"); guide.glowSprite = S("UI_Glow"); guide.starSprite = S("Journal/Icon_JStar"); guide.coreSprite = S("UI_FeltCircle");

            // ---- top-right buttons: map, case board, pause
            var map = cgo.AddComponent<Wickwood.WWWorldMap>();
            var board = cgo.AddComponent<Wickwood.WWCaseBoard>();
            var pause = cgo.AddComponent<Wickwood.WWPauseMenu>();
            var journal = cgo.AddComponent<Wickwood.WWJournalUI>();
            var friends = cgo.AddComponent<Wickwood.WWFriendsUI>();
            TMP_Text Key(Button b)
            {
                var k = T(b.transform, "Key", "", Display, 26, CreamC, new Vector2(0, -74), new Vector2(120, 34)); k.fontSharedMaterial = shadowCream; return k;
            }
            var mb = CircleButton(safe, "MapButton", "Icon_Map", new Vector2(1, 1), new Vector2(-322, -78), 108, map.Toggle);
            var cbtn = CircleButton(safe, "CaseBoardButton", "Icon_CaseBoard", new Vector2(1, 1), new Vector2(-196, -78), 108, board.Toggle);
            var pb = CircleButton(safe, "PauseButton", "Icon_Pause", new Vector2(1, 1), new Vector2(-70, -78), 108, pause.Toggle);
            var jb = CircleButton(safe, "JournalButton", "Journal/Icon_JBook", new Vector2(1, 1), new Vector2(-448, -78), 108, journal.Toggle);
            var fb = CircleButton(safe, "FriendsButton", "Journal/Icon_JPeople", new Vector2(1, 1), new Vector2(-574, -78), 108, friends.Toggle);
            hud.mapKey = Key(mb); hud.caseKey = Key(cbtn); hud.pauseKey = Key(pb); hud.journalKey = Key(jb); hud.journalIcon = S("Journal/Icon_JBook");
            hud.friendsKey = Key(fb); hud.friendsIcon = S("Journal/Icon_JPeople"); hud.mapIcon = S("Icon_Map");
            var badge = Img(cbtn.transform, "Badge", "UI_FeltCircle", new Vector2(0.5f, 0.5f), new Vector2(42, 40), new Vector2(58, 58), new Color(0.78f, 0.46f, 0.6f));
            hud.caseCount = T(badge.transform, "Count", "0/10", Display, 19, CreamC, new Vector2(0, 1), new Vector2(56, 30));

            // ---- place banner (top-centre)
            var ban = Img(safe, "LocationBanner", "UI_MapTag", new Vector2(0.5f, 1), new Vector2(0, -98), new Vector2(820, 148));
            hud.banner = Group(ban);
            hud.bannerTitle = T(ban.transform, "Title", "Threadwell Green", Display, 50, InkC, new Vector2(0, 16), new Vector2(740, 62));
            hud.bannerSub = T(ban.transform, "Sub", "", Comic, 26, PlumC, new Vector2(0, -32), new Vector2(740, 38));

            // ---- clue toast (right, under the buttons)
            var toast = Img(safe, "ClueToast", "UI_FeltPanel", new Vector2(1, 1), new Vector2(-250, -262), new Vector2(440, 136));
            hud.toast = Group(toast);
            hud.toastIcon = Img(toast.transform, "Icon", "Icon_Tick", new Vector2(0.5f, 0.5f), new Vector2(-148, 0), new Vector2(92, 92));
            hud.toastTitle = T(toast.transform, "Title", "New clue found!", Display, 26, PlumC, new Vector2(50, 22), new Vector2(290, 38), TextAlignmentOptions.Left);
            hud.toastText = T(toast.transform, "Text", "", Poppins, 24, InkC, new Vector2(50, -20), new Vector2(290, 60), TextAlignmentOptions.Left);
            foreach (var tt in new[] { (TextMeshProUGUI)hud.toastTitle, (TextMeshProUGUI)hud.toastText }) { tt.textWrappingMode = TextWrappingModes.NoWrap; tt.enableAutoSizing = true; tt.fontSizeMax = tt.fontSize; tt.fontSizeMin = 14; } // long notices shrink to fit
            hud.talkIcon = S("Icon_Talk"); hud.tickIcon = S("Icon_Tick");

            // ---- interaction prompt + quick message
            var pr = Img(safe, "Prompt", "UI_FeltButton", new Vector2(0.5f, 0), new Vector2(0, 196), new Vector2(580, 100));
            hud.prompt = Group(pr);
            Img(pr.transform, "Icon", "Icon_Talk", new Vector2(0.5f, 0.5f), new Vector2(-230, 3), new Vector2(60, 60));
            hud.promptText = T(pr.transform, "Text", "E   Talk", Display, 36, InkC, new Vector2(30, 3), new Vector2(450, 80));
            { var pt = (TextMeshProUGUI)hud.promptText; pt.enableAutoSizing = true; pt.fontSizeMin = 22; pt.fontSizeMax = 36; pt.textWrappingMode = TextWrappingModes.NoWrap; } // long prompts shrink to fit on one line
            var msg = Img(safe, "Message", "UI_FeltPanel", new Vector2(0.5f, 0), new Vector2(0, 330), new Vector2(940, 150));
            hud.messageBox = Group(msg);
            hud.messageText = T(msg.transform, "Text", "", Comic, 32, InkC, Vector2.zero, new Vector2(860, 120));

            // ---- control hints (bottom)
            hud.hintText = T(safe, "Hint", "", Poppins, 22, CreamC, new Vector2(0, 30), new Vector2(1500, 40));
            hud.hintText.fontSharedMaterial = ShadowMat(Poppins, new Color(0.3f, 0.16f, 0.12f), 0.12f);
            Anchor(hud.hintText, new Vector2(0.5f, 0));

            // ---- touch controls
            var touch = Stretch(safe, "TouchControls"); hud.touchControls = touch.gameObject;
            var stick = Img(touch, "Joystick", "UI_FeltCircle", new Vector2(0, 0), new Vector2(230, 250), new Vector2(280, 280), new Color(1, 1, 1, 0.55f));
            var knob = Img(stick.transform, "Knob", "UI_FeltCircle", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(128, 128), Color.white, true);
            Img(knob.transform, "Leaf", "Icon_Leaf", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
            var os = knob.gameObject.AddComponent<OnScreenStick>(); os.controlPath = "<Gamepad>/leftStick"; os.movementRange = 95f;
            void TouchBtn(string n, string label, string icon, Vector2 pos, float size, string path)
            {
                var b = Img(touch, n, "UI_FeltCircle", new Vector2(1, 0), pos, new Vector2(size, size), new Color(1, 1, 1, 0.9f), true);
                if (icon != null) Img(b.transform, "Icon", icon, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(size * 0.42f, size * 0.42f));
                T(b.transform, "Label", label, Display, size * 0.17f, InkC, new Vector2(0, icon != null ? -size * 0.24f : 0), new Vector2(size, size * 0.3f));
                b.gameObject.AddComponent<OnScreenButton>().controlPath = path;
            }
            TouchBtn("JumpButton", "Jump", "Icon_Leaf", new Vector2(-190, 230), 170, "<Gamepad>/buttonSouth");
            TouchBtn("UseButton", "Talk", "Icon_Talk", new Vector2(-392, 150), 136, "<Gamepad>/buttonWest");
            touch.gameObject.SetActive(false);

            BuildDialogue(cgo, safe);
            BuildCaseBoard(board, c.transform);
            BuildMap(map, c.transform, player);
            WWJournalBuild.BuildUI(c.transform, journal); // Lantern Journal (WWJournalBuild.cs)
            WWFriendsBuild.BuildUI(c.transform, friends); // Friends of Wickwood (WWFriendsBuild.cs)
            BuildPause(pause, c.transform);
            TidyLabels(c.transform);
            // the HUD pieces live in "Chrome" so they can hide while a full-screen menu is open (no peeking behind the book)
            var chrome = Stretch(safe, "Chrome"); chrome.SetAsFirstSibling();
            foreach (var n in new[] { "AreaCard", "Objective", "FriendsButton", "JournalButton", "MapButton", "CaseBoardButton", "PauseButton", "LocationBanner", "ClueToast", "Prompt", "Message", "Hint" })
            { var t = safe.Find(n); if (t) t.SetParent(chrome, false); }
            hud.chrome = chrome.gameObject.AddComponent<CanvasGroup>();
            hud.screens = new[] { board.root, map.root, journal.root, friends.root, pause.panel };
            FitSlices(c.transform);
            EnsureEventSystem(parent);
            return c;
        }

        // ------------------------------------------------------------------ dialogue
        static void BuildDialogue(GameObject cgo, RectTransform safe)
        {
            var d = cgo.AddComponent<Wickwood.WWDialogue>();
            var root = R(safe, "Dialogue", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(1580, 330));
            d.root = root.gameObject;
            Img(root, "Panel", "UI_FeltPanel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1580, 330), Color.white, true);
            // portrait (left, rising above the panel a little)
            var pg = R(root, "Portrait", new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(160, 42), new Vector2(280, 280));
            d.portraitGroup = pg.gameObject;
            d.portraitImage = Round(pg, "Frame", null, Vector2.zero, 280);
            // name tag on the top edge
            var tag = Img(root, "NameTag", "UI_NameTag", new Vector2(0, 1), new Vector2(500, 2), new Vector2(400, 88));
            d.nameTag = tag.gameObject;
            d.nameText = T(tag.transform, "Name", "Wick", Display, 40, CreamC, new Vector2(0, 3), new Vector2(360, 70));
            ((TextMeshProUGUI)d.nameText).textWrappingMode = TextWrappingModes.NoWrap; // "Concerned Gardener" shrinks instead of wrapping
            ((TextMeshProUGUI)d.nameText).enableAutoSizing = true; ((TextMeshProUGUI)d.nameText).fontSizeMin = 24; ((TextMeshProUGUI)d.nameText).fontSizeMax = 40;
            // body
            var body = Stretch(root, "Body"); body.offsetMin = new Vector2(330, 52); body.offsetMax = new Vector2(-96, -62);
            var bt = body.gameObject.AddComponent<TextMeshProUGUI>(); bt.font = Comic; bt.fontSize = 38; bt.color = InkC; bt.alignment = TextAlignmentOptions.TopLeft; bt.raycastTarget = false;
            bt.textWrappingMode = TextWrappingModes.Normal; bt.lineSpacing = 6; bt.enableAutoSizing = true; bt.fontSizeMin = 26; bt.fontSizeMax = 38;
            bt.text = "Oh! You found me…";
            d.bodyText = bt; d.bodyRect = body;
            var cont = Img(root, "Continue", "Icon_Leaf", new Vector2(1, 0), new Vector2(-70, 54), new Vector2(58, 58));
            cont.rectTransform.localEulerAngles = new Vector3(0, 0, -90);
            d.continueMark = cont.rectTransform;
            // choices: stacked felt buttons above the panel on the right
            var ch = R(root, "Choices", new Vector2(1, 1), new Vector2(1, 0), new Vector2(-20, 14), new Vector2(1300, 360));
            d.choicesRoot = ch.gameObject;
            var buttons = new List<Button>(); var texts = new List<TMP_Text>();
            for (int i = 0; i < 3; i++)
            {
                var img = Img(ch, "Choice" + (i + 1), "UI_FeltButton", new Vector2(0.5f, 0.5f), new Vector2(0, 120 - i * 118), new Vector2(1300, 108), Color.white, true);
                var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img;
                var col = b.colors; col.highlightedColor = new Color(1f, 0.92f, 0.76f); col.selectedColor = new Color(1f, 0.88f, 0.7f); col.pressedColor = new Color(0.9f, 0.8f, 0.66f); b.colors = col;
                img.gameObject.AddComponent<Wickwood.WWButtonFX>().grow = 1.03f;
                var num = Img(img.transform, "Num", "UI_FeltCircle", new Vector2(0, 0.5f), new Vector2(66, 2), new Vector2(68, 68), new Color(0.62f, 0.74f, 0.5f));
                T(num.transform, "N", (i + 1).ToString(), Display, 34, CreamC, new Vector2(0, 2), new Vector2(60, 60));
                var t = T(img.transform, "Label", "…", Poppins, 28, InkC, new Vector2(50, 2), new Vector2(1100, 60), TextAlignmentOptions.Left);
                t.textWrappingMode = TextWrappingModes.NoWrap; t.enableAutoSizing = true; t.fontSizeMin = 16; t.fontSizeMax = 28;
                buttons.Add(b); texts.Add(t);
            }
            d.choiceButtons = buttons.ToArray(); d.choiceTexts = texts.ToArray();
            d.portraits = new List<Wickwood.WWDialogue.Portrait>();
            foreach (var cst in Cast) d.portraits.Add(new Wickwood.WWDialogue.Portrait { speaker = cst.speaker, sprite = Portrait(cst.prefab) });
            ch.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ case board
        static readonly Vector2[] CluePos = { new Vector2(-560, 222), new Vector2(-296, 238), new Vector2(296, 238), new Vector2(560, 222), new Vector2(-470, -150), new Vector2(470, -150) };
        static void BuildCaseBoard(Wickwood.WWCaseBoard cb, Transform canvas)
        {
            var root = Stretch(canvas, "CaseBoard"); cb.root = root.gameObject;
            Fill(root, "Dim", Dim);
            // shared storybook frame (WWUIFrame.cs): logo, title plaque, chapter, close
            var f = Spread(root);
            var board = Img(f, "Board", "UI_WoodBoard", new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(1520, 1010), Color.white, true);
            board.preserveAspect = false; board.rectTransform.localScale = Vector3.one * 0.84f; // leaves room for the frame
            Branding(f);
            TitlePlaque(f, "Case Board", "What happened to Big Sun? Pin every clue!");
            ChapterPill(f);
            CloseButton(f, "Close", cb.Close);
            KeyHint(f, "Find clues and talk to everyone  •  C to close", new Vector2(-40, -496), 600);
            var bt = board.transform;
            // threads first, so they sit behind the cards
            var threads = new RectTransform[6];
            for (int i = 0; i < 6; i++)
            {
                var th = R(bt, "Thread" + (i + 1), new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), CluePos[i], new Vector2(10, 6));
                var ti = th.gameObject.AddComponent<Image>(); ti.color = Yarn; ti.raycastTarget = false;
                var sh = th.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.2f, 0.06f, 0.05f, 0.45f); sh.effectDistance = new Vector2(2, -3);
                threads[i] = th; th.gameObject.SetActive(false);
            }
            // centre question card
            var center = Img(bt, "Center", "UI_ClueCard", new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(330, 372));
            cb.center = center.rectTransform;
            cb.centerIcon = Img(center.transform, "Icon", "Icon_Question", new Vector2(0.5f, 0.5f), new Vector2(0, 52), new Vector2(150, 150));
            cb.centerTitle = T(center.transform, "Title", "What happened to Big Sun?", Display, 30, InkC, new Vector2(0, -70), new Vector2(290, 80));
            cb.centerSub = T(center.transform, "Sub", "", Poppins, 21, PlumC, new Vector2(0, -138), new Vector2(290, 60));
            // clue cards
            int n = WWStoryClueCount();
            cb.cards = new RectTransform[n]; cb.cardIcons = new Image[n]; cb.cardTitles = new TMP_Text[n]; cb.cardTexts = new TMP_Text[n]; cb.cardGroups = new CanvasGroup[n]; cb.clueSprites = new Sprite[n];
            for (int i = 0; i < n; i++)
            {
                var cl = Wickwood.WWStory.Clues[i];
                var card = Img(bt, "Clue_" + cl.title.Replace(" ", "").Replace("'", ""), "UI_ClueCard", new Vector2(0.5f, 0.5f), CluePos[i], new Vector2(256, 296));
                card.rectTransform.localEulerAngles = new Vector3(0, 0, (i % 2 == 0 ? -1 : 1) * (2f + i % 3));
                cb.cards[i] = card.rectTransform; cb.cardGroups[i] = card.gameObject.AddComponent<CanvasGroup>();
                cb.cardIcons[i] = Img(card.transform, "Icon", "Icon_Question", new Vector2(0.5f, 0.5f), new Vector2(0, 52), new Vector2(118, 118));
                cb.cardTitles[i] = T(card.transform, "Title", cl.title, Display, 26, InkC, new Vector2(0, -34), new Vector2(214, 36));
                var ctt = (TextMeshProUGUI)cb.cardTitles[i]; ctt.textWrappingMode = TextWrappingModes.NoWrap; ctt.enableAutoSizing = true; ctt.fontSizeMin = 16; ctt.fontSizeMax = 26;
                cb.cardTexts[i] = T(card.transform, "Text", cl.text, Poppins, 17, PlumC, new Vector2(0, -88), new Vector2(206, 66));
                ((TextMeshProUGUI)cb.cardTexts[i]).enableAutoSizing = true; ((TextMeshProUGUI)cb.cardTexts[i]).fontSizeMin = 13; ((TextMeshProUGUI)cb.cardTexts[i]).fontSizeMax = 17;
                cb.clueSprites[i] = S(cl.icon);
            }
            cb.threads = threads;
            // the four people to talk to
            var talks = Wickwood.WWStory.Talks; cb.talkTicks = new Image[talks.Length]; cb.talkGroups = new CanvasGroup[talks.Length];
            T(bt, "TalkTitle", "Talk with everyone", Display, 28, CreamC, new Vector2(-230, -300), new Vector2(400, 40)).fontSharedMaterial = ShadowMat(Display, new Color(0.3f, 0.16f, 0.12f), 0.14f);
            for (int i = 0; i < talks.Length; i++)
            {
                var pos = new Vector2(-470 + i * 160, -385);
                var pic = Round(bt, "Talk_" + talks[i], Portrait(talks[i]), pos, 118);
                var frame = pic.transform.parent.parent;
                cb.talkGroups[i] = frame.gameObject.AddComponent<CanvasGroup>();
                cb.talkTicks[i] = Img(frame, "Tick", "Icon_Tick", new Vector2(0.5f, 0.5f), new Vector2(42, -40), new Vector2(50, 50));
                var nm = T(frame, "Name", talks[i], Display, 22, CreamC, new Vector2(0, -72), new Vector2(160, 30));
                nm.fontSharedMaterial = ShadowMat(Display, new Color(0.3f, 0.16f, 0.12f), 0.14f);
            }
            cb.question = S("Icon_Question"); cb.tick = S("Icon_Tick");
            cb.continueButton = FeltButton(bt, "Continue", new Vector2(470, -392), new Vector2(400, 104), null, 42, "Icon_Leaf", true);
            root.gameObject.SetActive(false);
        }
        static int WWStoryClueCount() => Mathf.Min(Wickwood.WWStory.Clues.Length, CluePos.Length);

        // ------------------------------------------------------------------ world map
        // Places come from WWFriendsContent.Places (shared with Friends of Wickwood > Locations).
        const string MapMatPath = "Assets/_Wickwood/Art/UI/Materials/M_MapReveal.mat";
        static Material MapRevealMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MapMatPath);
            if (m != null) return m;
            var sh = Shader.Find("Wickwood/UI Map Reveal"); if (sh == null) { Debug.LogWarning("[Wickwood] Map reveal shader missing: the map stays in full colour."); return null; }
            WWPaths.Ensure(System.IO.Path.GetDirectoryName(MapMatPath).Replace('\\', '/'));
            m = new Material(sh) { name = "M_MapReveal" }; AssetDatabase.CreateAsset(m, MapMatPath); return m;
        }
        static void BuildMap(Wickwood.WWWorldMap map, Transform canvas, Transform player)
        {
            var root = Stretch(canvas, "WorldMap"); map.root = root.gameObject; map.player = player;
            Fill(root, "Dim", Dim);
            // shared storybook frame (WWUIFrame.cs) + the map stitched into the same fabric cover as the journal
            var f = Spread(root);
            const float MW = 1170f, MH = 780f; // same shape as the village (150 x 100 m)
            var frame = Img(f, "Frame", "Journal/J_Cover", new Vector2(0.5f, 0.5f), new Vector2(-120, -20), new Vector2(MW + 150, MH + 130), Color.white, true);
            Img(frame.transform, "Mat", "Journal/J_Page", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MW + 44, MH + 44));
            Img(frame.transform, "FlowerTL", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(-(MW + 150) * 0.5f + 30, (MH + 130) * 0.5f - 30), new Vector2(70, 70));
            Img(frame.transform, "LeafTL", "Icon_Leaf", new Vector2(0.5f, 0.5f), new Vector2(-(MW + 150) * 0.5f + 84, (MH + 130) * 0.5f - 6), new Vector2(50, 50)).rectTransform.localEulerAngles = new Vector3(0, 0, 160);
            Img(frame.transform, "FlowerBR", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2((MW + 150) * 0.5f - 30, -(MH + 130) * 0.5f + 30), new Vector2(62, 62));
            var mimg = Img(frame.transform, "Map", "Map_Village", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MW, MH));
            mimg.preserveAspect = false; mimg.material = MapRevealMaterial(); map.mapImage = mimg;
            var mr = mimg.rectTransform; map.mapRect = mr; map.worldMin = MapMin; map.worldSize = MapSize;
            Vector2 ToMap(Vector2 xz) => new Vector2((xz.x - MapMin.x) / MapSize.x * MW - MW * 0.5f, (xz.y - MapMin.y) / MapSize.y * MH - MH * 0.5f);
            var labels = new List<Transform>(); var places = new List<Wickwood.WWWorldMap.MapPlace>();
            foreach (var p in WWFriendsContent.Places)
            {
                var at = ToMap(new Vector2(p.x, p.z));
                var mp = new Wickwood.WWWorldMap.MapPlace { id = p.id, world = new Vector2(p.x, p.z), radius = p.radius, scene = p.scene ?? "" };
                mp.spot = Img(mr, "Spot_" + p.mapName, "UI_Glow", new Vector2(0.5f, 0.5f), at, new Vector2(p.story ? 64 : 48, p.story ? 64 : 48), p.story ? Gold : new Color(1f, 0.95f, 0.8f, 0.85f));
                if (p.story) mp.flower = Img(mr, "Flower_" + p.mapName, "Icon_Flower", new Vector2(0.5f, 0.5f), at, new Vector2(40, 40));
                if (p.id == "menders_home") // the Mender's home: a felt house where the adventure starts
                {
                    var home = Img(mr, "HomeIcon", "UI_FeltCircle", new Vector2(0.5f, 0.5f), at, new Vector2(62, 62), new Color(1f, 0.93f, 0.8f));
                    Img(home.transform, "House", "Journal/Icon_JHome", new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(42, 42));
                    var tag = Img(mr, "StartTag", "UI_NameTag", new Vector2(0.5f, 0.5f), at + new Vector2(0, -52), new Vector2(190, 50));
                    var tt = T(tag.transform, "Text", "Start here!", Display, 22, CreamC, new Vector2(0, 2), new Vector2(170, 40));
                    tt.textWrappingMode = TextWrappingModes.NoWrap;
                    map.homeIcon = home.rectTransform; map.startTag = tag.gameObject;
                }
                float w = 40 + p.mapName.Length * 12.5f;
                mp.label = Img(mr, "Label_" + p.mapName, "UI_MapTag", new Vector2(0.5f, 0.5f), at + new Vector2(p.lx, p.ly), new Vector2(w, 52));
                mp.labelText = T(mp.label.transform, "Text", p.mapName, Display, 22, InkC, new Vector2(0, 2), new Vector2(w - 20, 44));
                labels.Add(mp.label.transform); places.Add(mp);
            }
            map.places = places.ToArray();
            foreach (var l in labels) l.SetAsLastSibling(); // labels above every glow
            if (map.homeIcon) { map.homeIcon.SetAsLastSibling(); map.startTag.transform.SetAsLastSibling(); }
            Img(mr, "Compass", "UI_Compass", new Vector2(0.5f, 0.5f), new Vector2(MW * 0.5f - 90, MH * 0.5f - 90), new Vector2(140, 140));
            // where the guide trail leads (WWGuide)
            var goal = R(mr, "GoalMarker", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90, 90));
            Img(goal, "Glow", "UI_Glow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130), new Color(1f, 0.85f, 0.4f, 0.9f));
            Img(goal, "Star", "Journal/Icon_JStar", new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(70, 70));
            map.goalMarker = goal;
            var glow = Img(mr, "MarkerGlow", "UI_Glow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150, 150), Gold);
            var marker = Img(mr, "Marker", "UI_PlayerMarker", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(66, 66));
            map.marker = marker.rectTransform; map.markerGlow = glow.rectTransform;
            // legend
            // legend (right of the map), text kept clear of the stitched edge
            var leg = Img(f, "Legend", "Journal/J_Page", new Vector2(0.5f, 0.5f), new Vector2(800, 34), new Vector2(290, 640));
            Img(leg.transform, "Flower", "Icon_Flower", new Vector2(0.5f, 0.5f), new Vector2(-112, 298), new Vector2(50, 50));
            T(leg.transform, "Title", "Legend", Display, 36, InkC, new Vector2(8, 240), new Vector2(190, 50));
            void Row(string icon, Color col, string text, float y, float sz)
            {
                Img(leg.transform, "Icon_" + text, icon, new Vector2(0.5f, 0.5f), new Vector2(-92, y), new Vector2(sz, sz), col);
                var t = T(leg.transform, "Text_" + text, text, Poppins, 20, InkC, new Vector2(20, y), new Vector2(148, 52), TextAlignmentOptions.Left);
                t.enableAutoSizing = true; t.fontSizeMax = 20; t.fontSizeMin = 14;
            }
            Row("UI_PlayerMarker", Color.white, "You are here", 190, 46);
            Row("Journal/Icon_JHome", Color.white, "My home", 136, 44);
            Row("Journal/Icon_JStar", Color.white, "Go here next", 82, 46);
            Row("Icon_Flower", Color.white, "Story spot", 28, 42);
            Row("UI_Glow", new Color(1f, 0.78f, 0.3f), "Place to visit", -26, 62);
            Row("UI_FeltCircle", new Color(0.72f, 0.7f, 0.66f), "Not explored yet", -80, 42);
            Row("Icon_Leaf", Color.white, "Paths", -134, 40);
            var ex = T(leg.transform, "Explored", "Explored 0 of 14 places", Display, 21, PlumC, new Vector2(0, -200), new Vector2(210, 60));
            ex.enableAutoSizing = true; ex.fontSizeMax = 21; ex.fontSizeMin = 14; map.exploredText = ex;
            var here = Img(f, "Here", "UI_NameTag", new Vector2(0.5f, 0.5f), new Vector2(-120, -466), new Vector2(700, 86));
            var ht = T(here.transform, "Text", "You are here:  <b>Threadwell Green</b>", Display, 30, CreamC, new Vector2(0, 3), new Vector2(640, 70));
            ht.textWrappingMode = TextWrappingModes.NoWrap; ht.enableAutoSizing = true; ht.fontSizeMax = 30; ht.fontSizeMin = 18; map.hereText = ht;
            map.closeButton = CloseButton(f, "Close", null, new Vector2(800, -400), 280); // WWWorldMap wires it
            KeyHint(f, "M to close", new Vector2(800, -488), 240);
            Branding(f); TitlePlaque(f, "World Map", "Grey places are still waiting to be explored!"); ChapterPill(f); // on top of the frame edge
            root.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ pause
        static void BuildPause(Wickwood.WWPauseMenu pause, Transform canvas)
        {
            var root = Stretch(canvas, "PausePanel");
            Fill(root, "Dim", Dim);
            var f = Spread(root); Branding(f); ChapterPill(f); // same frame as every menu
            var card = Panel(f, "Card", new Vector2(0, -20), new Vector2(640, 560), "Paused", out var cb);
            var resume = FeltButton(cb, "Resume", new Vector2(0, 70), new Vector2(460, 108), pause.Resume, 50, "Icon_Leaf");
            FeltButton(cb, "Main Menu", new Vector2(0, -60), new Vector2(460, 108), pause.MainMenu, 48, "Icon_Flower");
            T(cb, "Hint", "Esc / Start to resume", Poppins, 24, PlumC, new Vector2(0, -190), new Vector2(500, 40));
            pause.panel = root.gameObject; pause.firstButton = resume;
            root.gameObject.SetActive(false);
        }
    }
}
