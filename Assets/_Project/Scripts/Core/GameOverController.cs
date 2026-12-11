using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastGuest.Core
{
    // Game Over durumunu yönetir: ekranı açtırır, "Bölüm başından tekrar" ve "Ana menü" butonlarını çalıştırır.
    public class GameOverController : MonoBehaviour
    {
        public static GameOverController Instance { get; private set; }

        [SerializeField] private string mainMenuScene = "MainMenu";

        public event Action<FailOutcome> OnGameOver;   // GameOverUI dinler
        public event Action OnRetry;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void TriggerGameOver(FailOutcome outcome)
        {
            if (GameManager.Instance.State == GameState.GameOver) return;   // İki kez tetiklenmesin
            Debug.Log($"[GameOver] {(outcome != null ? outcome.title : "?")}");
            GameManager.Instance.SetState(GameState.GameOver);
            OnGameOver?.Invoke(outcome);
        }

        // Game Over ekranındaki "Bölüm başından tekrar" butonu
        public void RetryFromCheckpoint()
        {
            CheckpointManager.Instance.RespawnAtCurrent();
            GameManager.Instance.SetState(GameState.Playing);
            OnRetry?.Invoke();
        }

        // Game Over ekranındaki "Ana menü" butonu
        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuScene);
        }
    }
}
