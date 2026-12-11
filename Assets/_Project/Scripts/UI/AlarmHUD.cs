using TMPro;
using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Güvenlik çağrılınca ekranın üstünde uyarı. Event ile açılır/kapanır.
    public class AlarmHUD : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string alarmText = "Güvenlik çağrıldı! Saklan ya da uzaklaş.";
        [SerializeField] private string hiddenText = "Saklanıyorsun...";

        private float secondsLeft = -1f;

        private void Start()
        {
            root.SetActive(false);
            CaptureSystem.OnAlarmRaised += HandleAlarm;
            CaptureSystem.Instance.OnAlarmCountdown += HandleCountdown;
            CaptureSystem.Instance.OnAlarmCleared += HandleCleared;
            GameOverController.Instance.OnGameOver += HandleGameOver;
        }

        private void OnDestroy()
        {
            CaptureSystem.OnAlarmRaised -= HandleAlarm;
            if (CaptureSystem.Instance != null)
            {
                CaptureSystem.Instance.OnAlarmCountdown -= HandleCountdown;
                CaptureSystem.Instance.OnAlarmCleared -= HandleCleared;
            }
            if (GameOverController.Instance != null)
                GameOverController.Instance.OnGameOver -= HandleGameOver;
        }

        private void HandleAlarm(Vector3 _)
        {
            secondsLeft = -1f;
            root.SetActive(true);
        }

        private void HandleCountdown(float remaining)
        {
            secondsLeft = remaining;
        }

        private void HandleCleared()
        {
            root.SetActive(false);
        }

        private void HandleGameOver(FailOutcome _)
        {
            root.SetActive(false);
        }

        private void Update()
        {
            // Uyarı açıkken oyuncu saklanınca/çıkınca yazı değişsin
            if (root.activeSelf) Refresh();
        }

        private void Refresh()
        {
            string text = CaptureSystem.Instance.IsPlayerHidden ? hiddenText : alarmText;
            if (secondsLeft >= 0f) text += $"  {Mathf.CeilToInt(secondsLeft)}";
            label.text = text;
        }
    }
}
