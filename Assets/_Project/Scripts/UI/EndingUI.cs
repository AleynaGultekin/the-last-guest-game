using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Final ekranı: siyah ekran, final adı, kapanış cümlesi, varsa başarım. Yavaşça belirir (unscaled time).
    public class EndingUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text achievementLabel;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private float fadeSeconds = 1.5f;

        private void Awake()
        {
            panel.alpha = 0f;
            panel.blocksRaycasts = false;
            panel.interactable = false;
            mainMenuButton.onClick.AddListener(GoToMainMenu);
        }

        public void Show(string title, string body, string achievement)
        {
            titleLabel.text = title;
            bodyLabel.text = body;
            achievementLabel.text = achievement;
            StartCoroutine(FadeIn());
        }

        private IEnumerator FadeIn()
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                panel.alpha = t / fadeSeconds;
                yield return null;
            }
            panel.alpha = 1f;
            panel.blocksRaycasts = true;
            panel.interactable = true;
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            // Ana menü sahnesi henüz Build Settings'te yoksa oyunu baştan yükle
            if (Application.CanStreamedLevelBeLoaded(mainMenuScene)) SceneManager.LoadScene(mainMenuScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
