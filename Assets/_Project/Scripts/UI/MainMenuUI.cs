using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // MainMenu sahnesi: Başla, Ayarlar, Çıkış.
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private string gameScene = "Mansion";
        [SerializeField] private GameObject mainButtons;
        [SerializeField] private Button startButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private SettingsPanel settings;

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Kontroller butonu ve paneli (Ayarlar'ın altına)
            ControlsPanel controls = ControlsPanel.Create(gameObject);
            Button controlsButton = ControlsPanel.AddMenuButton(settingsButton, settingsButton, new[] { quitButton }, "Kontroller");
            controlsButton.onClick.AddListener(() => { mainButtons.SetActive(false); controls.Open(); });
            controls.OnClosed += () => mainButtons.SetActive(true);
            ArchiveButtonStyle.Apply(controlsButton);

            ArchiveButtonStyle.Apply(startButton, true);
            ArchiveButtonStyle.Apply(settingsButton);
            ArchiveButtonStyle.Apply(quitButton);

            startButton.onClick.AddListener(() => SceneManager.LoadScene(gameScene));
            settingsButton.onClick.AddListener(() => { mainButtons.SetActive(false); settings.Open(); });
            quitButton.onClick.AddListener(Quit);
            settings.OnClosed += () => mainButtons.SetActive(true);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
