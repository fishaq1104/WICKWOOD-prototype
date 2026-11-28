// Wickwood - pause menu (Esc / Start / pause button): Resume, Main Menu.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Wickwood
{
    public class WWPauseMenu : MonoBehaviour
    {
        public GameObject panel;
        public Selectable firstButton;
        public bool Paused { get; private set; }

        void Start() { if (panel) panel.SetActive(false); }

        void Update()
        {
            var input = WWInput.I;
            if (input == null || !input.Pause.WasPressedThisFrame()) return;
            if (!Paused && (WWUIState.AnyOpen || WWUIState.JustClosed)) return; // Esc closes the map / board / dialogue first
            Toggle();
        }

        public void Toggle() { if (Paused) Resume(); else Pause(); }

        public void Pause()
        {
            Paused = true; Time.timeScale = 0f;
            if (panel) panel.SetActive(true);
            if (firstButton && EventSystem.current) EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
        }

        public void Resume()
        {
            Paused = false; Time.timeScale = 1f;
            if (panel) panel.SetActive(false);
        }

        public void MainMenu() { Time.timeScale = 1f; WWSceneLoader.Load("MainMenu"); }
    }
}
