// Wickwood editor toolkit - player, Cinemachine third-person camera, input, HUD and touch controls.
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Wickwood.EditorTools
{
    public static class WWGameplay
    {
        static readonly Color Cream = new Color(0.995f, 0.97f, 0.92f, 0.94f);
        static readonly Color Ink = new Color(0.30f, 0.20f, 0.24f);
        static readonly Color Plum = new Color(0.58f, 0.30f, 0.46f);

        public static void Build(Vector3 spawn, float spawnYaw, bool interior = false)
        {
            var gameplay = GameObject.Find("Gameplay");
            var ui = GameObject.Find("UI");
            if (gameplay == null || ui == null) { Debug.LogError("[Wickwood] Open Village_Main first."); return; }
            foreach (var n in new[] { "Player", "CM_PlayerCamera", "Systems" }) { var t = gameplay.transform.Find(n); if (t) Object.DestroyImmediate(t.gameObject); }
            for (int i = ui.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(ui.transform.GetChild(i).gameObject);

            // ---- systems
            var sys = new GameObject("Systems"); sys.transform.SetParent(gameplay.transform, false);
            sys.AddComponent<Wickwood.WWInput>();
            var plat = sys.AddComponent<Wickwood.WWPlatformSettings>();
            plat.terrain = Object.FindFirstObjectByType<Terrain>();

            // ---- player
            var player = new GameObject("Player"); player.tag = "Player";
            player.transform.SetParent(gameplay.transform, false);
            player.transform.position = spawn; player.transform.rotation = Quaternion.Euler(0, spawnYaw, 0);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.05f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.56f, 0); cc.stepOffset = 0.35f; cc.slopeLimit = 50f; cc.skinWidth = 0.04f;
            var model = new GameObject("Model"); model.transform.SetParent(player.transform, false);
            var heroPf = WWAssets.LoadPrefab("Characters/Hero_Placeholder");
            var hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPf);
            hero.transform.SetParent(model.transform, false); hero.transform.localEulerAngles = new Vector3(0, 180, 0);
            foreach (var t in player.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Player";
            var camTarget = new GameObject("CameraTarget"); camTarget.transform.SetParent(player.transform, false); camTarget.transform.localPosition = new Vector3(0, 0.95f, 0);
            var pc = player.AddComponent<Wickwood.WWPlayerController>(); pc.model = model.transform;
            var anim = player.AddComponent<Wickwood.WWCharacterAnimator>(); anim.player = pc;
            Transform F(string n) { foreach (var t in hero.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            anim.body = F("Body"); anim.tail = F("Tail"); anim.earL = F("EarL"); anim.earR = F("EarR"); anim.footL = F("FootL"); anim.footR = F("FootR");

            // ---- camera
            var mainCam = Camera.main;
            if (mainCam == null) { var cgo = new GameObject("Main Camera"); cgo.tag = "MainCamera"; cgo.transform.SetParent(gameplay.transform); mainCam = cgo.AddComponent<Camera>(); }
            mainCam.nearClipPlane = 0.15f; mainCam.farClipPlane = 600f;
            if (mainCam.GetComponent<CinemachineBrain>() == null) mainCam.gameObject.AddComponent<CinemachineBrain>();
            pc.cameraTransform = mainCam.transform;
            var cmGo = new GameObject("CM_PlayerCamera"); cmGo.transform.SetParent(gameplay.transform, false);
            var cm = cmGo.AddComponent<CinemachineCamera>();
            cm.Target.TrackingTarget = camTarget.transform;
            var lens = cm.Lens; lens.FieldOfView = 46f; lens.NearClipPlane = 0.15f; lens.FarClipPlane = 600f; cm.Lens = lens;
            var orb = cmGo.AddComponent<CinemachineOrbitalFollow>();
            orb.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orb.Radius = interior ? 3.4f : 6.8f;
            var ts = orb.TrackerSettings; ts.BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace; ts.PositionDamping = new Vector3(0.35f, 0.3f, 0.35f); orb.TrackerSettings = ts;
            orb.HorizontalAxis.Range = new Vector2(-180, 180); orb.HorizontalAxis.Wrap = true; orb.HorizontalAxis.Value = spawnYaw;
            orb.VerticalAxis.Range = new Vector2(-10, 70); orb.VerticalAxis.Value = interior ? 20f : 22f;
            orb.RadialAxis.Range = new Vector2(0.4f, 2f); orb.RadialAxis.Value = 1f;
            var comp = cmGo.AddComponent<CinemachineRotationComposer>(); comp.Damping = new Vector2(0.35f, 0.35f);
            comp.TargetOffset = new Vector3(0, 0.35f, 0);
            var deocc = cmGo.AddComponent<CinemachineDeoccluder>();
            deocc.CollideAgainst = LayerMask.GetMask("Default"); deocc.IgnoreTag = "Player"; deocc.MinimumDistanceFromTarget = 0.6f;
            var av = deocc.AvoidObstacles; av.Enabled = true; av.CameraRadius = 0.25f; av.SmoothingTime = 0.25f; av.Damping = 0.35f; av.DampingWhenOccluded = 0.12f; deocc.AvoidObstacles = av;
            var rig = cmGo.AddComponent<Wickwood.WWCameraRig>(); rig.orbital = orb;
            if (interior) { rig.pitchLimits = new Vector2(-5f, 42f); rig.zoomLimits = new Vector2(0.6f, 1.3f); deocc.MinimumDistanceFromTarget = 0.4f; }

            // ---- UI
            BuildUI(ui, player.transform);
            EditorSceneManager.MarkSceneDirty(player.scene);
        }

        // ------------------------------------------------------------------ UI
        static Sprite Rounded => AssetDatabase.LoadAssetAtPath<Sprite>(WWPaths.Tex + "/UI_Rounded.png") ?? WWTextures.RoundedSprite("UI_Rounded", 96, 36);
        static Sprite Circle => AssetDatabase.LoadAssetAtPath<Sprite>(WWPaths.Tex + "/UI_Circle.png") ?? WWTextures.RoundedSprite("UI_Circle", 128, 64);

        static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false); rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c, Sprite s = null)
        {
            var rt = Rect(parent, name, anchor, pivot, pos, size);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = s ?? Rounded; img.type = Image.Type.Sliced; img.color = c; img.raycastTarget = false;
            var sh = rt.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0.25f, 0.12f, 0.2f, 0.18f); sh.effectDistance = new Vector2(0, -4);
            return img;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string txt, float size, Color c, TextAlignmentOptions align, Vector2 pos, Vector2 sz, FontStyles style = FontStyles.Normal)
        {
            var rt = Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, sz);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = txt; t.fontSize = size; t.color = c; t.alignment = align; t.fontStyle = style; t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        static CanvasGroup Group(GameObject g) { var cg = g.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false; cg.interactable = false; return cg; }

        static void BuildUI(GameObject uiRoot, Transform player)
        {
            WWUI.BuildHud(uiRoot.transform, player); return; // felt storybook screens (WWUIScreens.cs)
#pragma warning disable CS0162
            var canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform));
            canvasGo.transform.SetParent(uiRoot.transform, false);
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.6f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<Wickwood.WWHud>(); hud.player = player;
            var safe = Rect(canvasGo.transform, "SafeArea", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.sizeDelta = Vector2.zero;

            // area card (top-left), like the reference: WICKWOOD / area name
            var card = Panel(safe, "AreaCard", new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(400, 104), Cream);
            Text(card.transform, "Title", "WICKWOOD", 40, Ink, TextAlignmentOptions.Left, new Vector2(0, 18), new Vector2(350, 50), FontStyles.Bold);
            hud.areaText = Text(card.transform, "Area", "Threadwell Green", 24, Plum, TextAlignmentOptions.Left, new Vector2(0, -24), new Vector2(350, 34), FontStyles.Bold);

            // location banner (top-centre)
            var ban = Panel(safe, "LocationBanner", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(760, 132), Cream);
            hud.banner = Group(ban.gameObject);
            hud.bannerTitle = Text(ban.transform, "Title", "Threadwell Green", 50, Ink, TextAlignmentOptions.Center, new Vector2(0, 20), new Vector2(720, 62), FontStyles.Bold);
            hud.bannerSub = Text(ban.transform, "Sub", "", 26, Plum, TextAlignmentOptions.Center, new Vector2(0, -32), new Vector2(720, 40), FontStyles.Italic);

            // interaction prompt + message
            var pr = Panel(safe, "Prompt", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(420, 70), Cream);
            hud.prompt = Group(pr.gameObject);
            hud.promptText = Text(pr.transform, "Text", "E   Open", 30, Ink, TextAlignmentOptions.Center, Vector2.zero, new Vector2(400, 60));
            var msg = Panel(safe, "Message", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 240), new Vector2(900, 120), Cream);
            hud.messageBox = Group(msg.gameObject);
            hud.messageText = Text(msg.transform, "Text", "", 32, Ink, TextAlignmentOptions.Center, Vector2.zero, new Vector2(860, 110));

            // hint bar
            var hint = Panel(safe, "HintBar", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 26), new Vector2(1180, 54), new Color(1f, 0.98f, 0.94f, 0.88f));
            hud.hintText = Text(hint.transform, "Text", "Drag to look around  •  Scroll to zoom  •  WASD or arrow keys to walk", 23, Ink, TextAlignmentOptions.Center, Vector2.zero, new Vector2(1150, 50));

            // ---- touch controls
            var touch = Rect(safe, "TouchControls", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            touch.anchorMin = Vector2.zero; touch.anchorMax = Vector2.one;
            hud.touchControls = touch.gameObject;
            var stickBg = Panel(touch, "Joystick", new Vector2(0, 0), new Vector2(0.5f, 0.5f), new Vector2(230, 250), new Vector2(280, 280), new Color(1f, 0.97f, 0.92f, 0.45f), Circle);
            var knob = Panel(stickBg.transform, "Knob", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130, 130), new Color(1f, 0.97f, 0.92f, 0.95f), Circle);
            knob.raycastTarget = true;
            var stick = knob.gameObject.AddComponent<OnScreenStick>(); stick.controlPath = "<Gamepad>/leftStick"; stick.movementRange = 95f;
            Button(touch, "JumpButton", new Vector2(-190, 210), 170, "Jump", "<Gamepad>/buttonSouth");
            Button(touch, "UseButton", new Vector2(-390, 140), 130, "Use", "<Gamepad>/buttonWest");
            touch.gameObject.SetActive(false);

            // ---- pause button + pause menu
            var pause = canvasGo.AddComponent<Wickwood.WWPauseMenu>();
            var pb = WWScenes.MenuButton(safe, "II", Vector2.zero, new Vector2(84, 84), pause.Toggle, 34);
            var pbr = pb.GetComponent<RectTransform>(); pbr.anchorMin = pbr.anchorMax = new Vector2(1, 1); pbr.anchoredPosition = new Vector2(-70, -70);
            var dim = Rect(safe, "PausePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
            var dimImg = dim.gameObject.AddComponent<Image>(); dimImg.color = new Color(0.2f, 0.1f, 0.18f, 0.45f);
            var pcard = Panel(dim, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560, 470), Cream);
            Text(pcard.transform, "Title", "Paused", 60, Ink, TextAlignmentOptions.Center, new Vector2(0, 160), new Vector2(500, 80), FontStyles.Bold);
            var resume = WWScenes.MenuButton(pcard.transform, "Resume", new Vector2(0, 40), new Vector2(400, 96), pause.Resume, 42);
            WWScenes.MenuButton(pcard.transform, "Main Menu", new Vector2(0, -80), new Vector2(400, 96), pause.MainMenu, 42);
            Text(pcard.transform, "Hint", "Esc / Start to resume", 24, Plum, TextAlignmentOptions.Center, new Vector2(0, -180), new Vector2(500, 40), FontStyles.Italic);
            pause.panel = dim.gameObject; pause.firstButton = resume;

            // event system for UI + on-screen controls
            var es = Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.transform.SetParent(uiRoot.transform, false);
            }
        }

        static void Button(Transform parent, string name, Vector2 pos, float size, string label, string path)
        {
            var b = Panel(parent, name, new Vector2(1, 0), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size), new Color(1f, 0.97f, 0.92f, 0.8f), Circle);
            b.raycastTarget = true;
            Text(b.transform, "Label", label, size * 0.2f, Ink, TextAlignmentOptions.Center, Vector2.zero, new Vector2(size, size * 0.5f), FontStyles.Bold);
            var osb = b.gameObject.AddComponent<OnScreenButton>(); osb.controlPath = path;
        }
    }
}
