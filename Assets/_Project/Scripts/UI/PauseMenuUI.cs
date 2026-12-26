using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Esc: oyunu durdurur (GameState.Paused). Devam, Ayarlar, Ana menü.
    // Kanıt Günlüğü de Paused kullanır; bu yüzden durum değiştiği karede Esc yok sayılır (günlüğü kapatan Esc menüyü açmasın).
    public class PauseMenuUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private GameObject mainButtons;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private string mainMenuScene = "MainMenu";

        private bool isOpen;
        private ControlsPanel controls;
        private int stateChangedFrame = -1;

        private void Start()
        {
            panel.SetActive(false);
            // Kontroller butonu ve paneli (Ayarlar'ın altına)
            controls = ControlsPanel.Create(gameObject);
            Button controlsButton = ControlsPanel.AddMenuButton(settingsButton, settingsButton, new[] { mainMenuButton }, "Kontroller");
            controlsButton.onClick.AddListener(() => { mainButtons.SetActive(false); controls.Open(); });
            controls.OnClosed += () => mainButtons.SetActive(true);
            ArchiveButtonStyle.Apply(controlsButton);

            ArchiveButtonStyle.Apply(resumeButton, true);
            ArchiveButtonStyle.Apply(settingsButton);
            ArchiveButtonStyle.Apply(mainMenuButton);

            resumeButton.onClick.AddListener(Close);
            settingsButton.onClick.AddListener(() => { mainButtons.SetActive(false); settings.Open(); });
            mainMenuButton.onClick.AddListener(GoToMainMenu);
            settings.OnClosed += () => mainButtons.SetActive(true);
            GameManager.Instance.OnStateChanged += _ => stateChangedFrame = Time.frameCount;
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (stateChangedFrame == Time.frameCount) return;

            if (isOpen)
            {
                if (settings.IsOpen) settings.Close();
                else if (controls != null && controls.IsOpen) controls.Close();
                else Close();
            }
            else if (GameManager.Instance.State == GameState.Playing)
            {
                Open();
            }
        }

        private void Open()
        {
            isOpen = true;
            panel.SetActive(true);
            mainButtons.SetActive(true);
            GameManager.Instance.SetState(GameState.Paused);
        }

        private void Close()
        {
            isOpen = false;
            settings.Close();
            if (controls != null) controls.Close();
            panel.SetActive(false);
            if (GameManager.Instance.State == GameState.Paused)
                GameManager.Instance.SetState(GameState.Playing);
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }
    }
}
