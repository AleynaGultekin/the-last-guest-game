using System;
using System.Collections;
using UnityEngine;

namespace TheLastGuest.Core
{
    // Yakalanma akışı (GDD 5.6): yanlış seçim → NPC güvenliği çağırır → güvenlik yakalarsa Game Over.
    // Oyuncu saklanırsa (HidingSpot) kurtulabilir.
    //
    // Güvenlik NPC'si (Sinem) şunları kullanır:
    //   CaptureSystem.OnAlarmRaised += konuma koş   (Respond durumu)
    //   CaptureSystem.Instance.CatchPlayer()       (Escort durumu, oyuncuya 1,2 m'den yakın)
    //   CaptureSystem.Instance.ClearAlarm()        (Search bitti, oyuncu bulunamadı)
    //   CaptureSystem.Instance.IsPlayerHidden      (saklanan oyuncu görülmez)
    // Sahnede güvenlik NPC'si yokken (veya testte) "yedek güvenlik" sayacı aynı kuralı uygular.
    public class CaptureSystem : MonoBehaviour, IResettable
    {
        public static CaptureSystem Instance { get; private set; }

        [SerializeField] private FailOutcome defaultCaughtOutcome;   // FO_Ejected

        [Header("Yedek güvenlik (Güvenlik NPC'si yokken)")]
        [Tooltip("Açıksa ve kayıtlı güvenlik NPC'si yoksa: sayaç biter ve oyuncu saklanmıyorsa yakalanır")]
        [SerializeField] private bool useFallbackSecurity = true;
        [SerializeField] private float fallbackSearchSeconds = 12f;

        public static event Action<Vector3> OnAlarmRaised;    // Konum: alarmın verildiği yer
        public event Action<float> OnAlarmCountdown;          // Kalan saniye (HUD)
        public event Action OnAlarmCleared;

        public bool AlarmActive { get; private set; }
        public bool IsPlayerHidden => hidingSpotCount > 0;
        public static int SecurityResponderCount { get; private set; }

        private FailOutcome pendingOutcome;
        private int hidingSpotCount;
        private Coroutine fallbackRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // Güvenlik NPC'leri OnEnable'da Register, OnDisable'da Unregister çağırır
        public static void RegisterSecurity() => SecurityResponderCount++;
        public static void UnregisterSecurity() => SecurityResponderCount = Mathf.Max(0, SecurityResponderCount - 1);

        public void RaiseAlarm(Vector3 position, FailOutcome outcome)
        {
            pendingOutcome = outcome != null ? outcome : defaultCaughtOutcome;
            AlarmActive = true;
            Debug.Log($"[Capture] Güvenlik çağrıldı ({position})");
            OnAlarmRaised?.Invoke(position);

            if (useFallbackSecurity && SecurityResponderCount == 0)
            {
                if (fallbackRoutine != null) StopCoroutine(fallbackRoutine);
                fallbackRoutine = StartCoroutine(FallbackSecurityRoutine());
            }
        }

        // Yakalandı: Game Over. outcome boşsa alarmdaki sonuç, o da yoksa varsayılan kullanılır.
        public void CatchPlayer(FailOutcome outcome = null)
        {
            FailOutcome result = outcome != null ? outcome : (pendingOutcome != null ? pendingOutcome : defaultCaughtOutcome);
            StopAlarm();
            if (GameOverController.Instance != null) GameOverController.Instance.TriggerGameOver(result);
            else Debug.Log($"[Capture] Yakalandı ({(result != null ? result.title : "?")}). Sahnede GameOverController yok (test sahnesi).");
        }

        public void ClearAlarm()
        {
            if (!AlarmActive) return;
            Debug.Log("[Capture] Alarm bitti, oyuncu kurtuldu");
            StopAlarm();
            OnAlarmCleared?.Invoke();
        }

        public void EnterHidingSpot() => hidingSpotCount++;
        public void ExitHidingSpot() => hidingSpotCount = Mathf.Max(0, hidingSpotCount - 1);

        public void ResetToCheckpoint()
        {
            StopAlarm();
            hidingSpotCount = 0;
            OnAlarmCleared?.Invoke();
        }

        private void StopAlarm()
        {
            AlarmActive = false;
            pendingOutcome = null;
            if (fallbackRoutine != null)
            {
                StopCoroutine(fallbackRoutine);
                fallbackRoutine = null;
            }
        }

        private IEnumerator FallbackSecurityRoutine()
        {
            float remaining = fallbackSearchSeconds;
            while (remaining > 0f)
            {
                // Diyalog veya pause sırasında sayaç durur (timeScale 0 → deltaTime 0)
                remaining -= Time.deltaTime;
                OnAlarmCountdown?.Invoke(remaining);
                yield return null;
            }

            fallbackRoutine = null;
            if (IsPlayerHidden) ClearAlarm();
            else CatchPlayer();
        }
    }
}
