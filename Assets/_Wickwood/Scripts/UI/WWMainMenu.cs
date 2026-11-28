// Wickwood - main menu: Play / Continue, New Adventure, Settings, Credits, Quit. Works with mouse, touch and gamepad.
// Both choices are always on the title screen:
//   "Continue"      - back to where the Mender was (WWSave). Greyed out (with a note) when nothing is saved yet.
//   "New Adventure" - plays the opening cinematic (WWOpening), or the wake-up at home (WWHomeIntro) if it is not built;
//                     asks first when it would replace a saved adventure.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWMainMenu : MonoBehaviour
    {
        public GameObject mainPanel, settingsPanel, creditsPanel, confirmPanel;
        public Selectable firstMain, firstSettings, firstCredits, firstConfirm;
        [Header("Continue / New Adventure")]
        public TMP_Text playLabel;          // "Continue"
        public GameObject newGameButton;    // always shown
        public Button continueButton;       // greyed out when there is nothing to continue
        public TMP_Text continueInfo;       // "Glow One • Threadwell Green · 3 of 7 friends met" / "No saved adventure yet"
        public CanvasGroup continueGroup;
        public Selectable firstNew;         // selected first when there is nothing to continue
        public Slider sensitivity, volume;
        public Toggle invertY, touchControls, beautiful;
        public string firstScene = "Village_Main";

        void Start()
        {
            WWSettings.Apply();
            if (sensitivity) { sensitivity.SetValueWithoutNotify(WWSettings.CameraSensitivity); sensitivity.onValueChanged.AddListener(v => WWSettings.CameraSensitivity = v); }
            if (volume) { volume.SetValueWithoutNotify(WWSettings.Volume); volume.onValueChanged.AddListener(v => WWSettings.Volume = v); }
            if (invertY) { invertY.SetIsOnWithoutNotify(WWSettings.InvertY); invertY.onValueChanged.AddListener(v => WWSettings.InvertY = v); }
            if (touchControls) { touchControls.SetIsOnWithoutNotify(WWSettings.TouchControls); touchControls.onValueChanged.AddListener(v => WWSettings.TouchControls = v); }
            if (beautiful) { beautiful.SetIsOnWithoutNotify(WWSettings.Graphics == 1); beautiful.onValueChanged.AddListener(v => WWSettings.Graphics = v ? 1 : 0); }
            bool saved = WWSave.HasGame;
            if (playLabel) playLabel.text = "Continue";
            if (newGameButton) newGameButton.SetActive(true);
            if (continueButton) continueButton.interactable = saved;
            if (continueGroup) continueGroup.alpha = saved ? 1f : 0.55f;
            if (continueInfo) continueInfo.text = saved ? SaveSummary() : "No saved adventure yet";
            Show(mainPanel, saved || firstNew == null ? firstMain : firstNew);
        }

        /// Where the saved adventure is up to, in a few words.
        static string SaveSummary()
        {
            int met = 0; foreach (var id in WWGlowOne.Tour) if (WWGlowOne.HasMet(id)) met++;
            string where = !WWSave.IntroDone ? "The Mender's home" : "Threadwell Green";
            return where + "  •  " + met + " of " + WWGlowOne.Tour.Length + " friends met";
        }

        /// Continue the saved adventure (or start one if there is none).
        public void Play()
        {
            if (!WWSave.HasGame) { StartNew(); return; }
            if (!WWSave.IntroDone) { WWOpening.StartNewAdventure(); return; } // the adventure has not really begun yet: play the start again (keeps the journal)
            WWSceneLoader.Load(WWSave.Scene, WWSave.ResumeSpawn);
        }
        /// New Adventure: asks first when there is something to lose.
        public void NewAdventure() { if (WWSave.HasGame && confirmPanel) Show(confirmPanel, firstConfirm); else StartNew(); }
        /// "Yes, start fresh".
        public void StartNew() { WWSave.NewGame(); WWOpening.StartNewAdventure(); } // the opening cinematic (or the wake-up at home)
        public void OpenSettings() { Show(settingsPanel, firstSettings); }
        public void OpenCredits() { Show(creditsPanel, firstCredits); }
        public void Back() { Show(mainPanel, continueButton != null && !continueButton.interactable && firstNew != null ? firstNew : firstMain); }
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Show(GameObject panel, Selectable first)
        {
            foreach (var p in new[] { mainPanel, settingsPanel, creditsPanel, confirmPanel }) if (p) p.SetActive(p == panel);
            if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        void Update()
        {
            // Esc / gamepad B goes back
            var input = WWInput.I;
            if (input != null && input.Pause.WasPressedThisFrame() && !mainPanel.activeSelf) Back();
        }
    }
}
