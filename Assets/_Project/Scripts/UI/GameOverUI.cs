using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Game Over ekranı: kısa bir kararma, başlık, açıklama, "Bölüm başından tekrar" ve "Ana menü".
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private float fadeSeconds = 1.2f;

        private void Awake()
        {
            Hide();
        }

        private void Start()
        {
            GameOverController.Instance.OnGameOver += Show;
            GameOverController.Instance.OnRetry += Hide;
            retryButton.onClick.AddListener(GameOverController.Instance.RetryFromCheckpoint);
            mainMenuButton.onClick.AddListener(GameOverController.Instance.GoToMainMenu);
        }

        private void OnDestroy()
        {
            if (GameOverController.Instance == null) return;
            GameOverController.Instance.OnGameOver -= Show;
            GameOverController.Instance.OnRetry -= Hide;
        }

        private void Show(FailOutcome outcome)
        {
            titleLabel.text = outcome != null ? outcome.title : "Yakalandın";
            messageLabel.text = outcome != null ? outcome.message : "";
            panel.gameObject.SetActive(true);
            StartCoroutine(FadeIn());
        }

        private void Hide()
        {
            StopAllCoroutines();
            panel.alpha = 0f;
            panel.interactable = false;
            panel.blocksRaycasts = false;
            panel.gameObject.SetActive(false);
        }

        // Yakalanma anındaki ekran geçişi (GDD 8.1). timeScale 0 olduğu için unscaled time.
        private IEnumerator FadeIn()
        {
            panel.interactable = false;
            panel.blocksRaycasts = true;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / fadeSeconds;
                panel.alpha = Mathf.Clamp01(t);
                yield return null;
            }
            panel.interactable = true;
        }
    }
}
