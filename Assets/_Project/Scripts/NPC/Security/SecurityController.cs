using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Güvenlik NPC'si (GDD 6.3). NPCController'ın her şeyini miras alır,
    // alarmı dinler ve kendi durumlarını kurar.
    public class SecurityController : NPCController
    {
        [Header("GEÇİCİ TEST – S5'te gerçek kontrolle değişecek")]
        [SerializeField] private bool testPlayerInRestrictedArea = false;
        [SerializeField] private Vector3 testAlarmPosition = new Vector3(2f, 1f, -8f);

        public bool IsPlayerInRestrictedArea => testPlayerInRestrictedArea;

        // S4d-2: Şu an alarm var mı?
        public bool IsAlarmActive => CaptureSystem.Instance != null && CaptureSystem.Instance.AlarmActive;

        public GuardState Guard { get; private set; }
        public RespondState Respond { get; private set; }
        public SearchState Search { get; private set; }
        public ChaseState Chase { get; private set; }     // S4d-2
        public EscortState Escort { get; private set; }   // S4d-2

        protected override NPCState CreateStates()
        {
            Guard = new GuardState(this);
            Respond = new RespondState(this);
            Search = new SearchState(this);
            Chase = new ChaseState(this);       // S4d-2
            Escort = new EscortState(this);     // S4d-2
            return Guard;   // Güvenlik nöbetle başlar
        }

        // Aktif olunca: "ben güvenliğim" de ve alarmları dinlemeye başla
        private void OnEnable()
        {
            CaptureSystem.RegisterSecurity();             // Aleyna'nın yedek sayacı kapanır
            CaptureSystem.OnAlarmRaised += HandleAlarm;
        }

        private void OnDisable()
        {
            CaptureSystem.UnregisterSecurity();
            CaptureSystem.OnAlarmRaised -= HandleAlarm;
        }

        // Biri alarm verdi → oraya koş
        private void HandleAlarm(Vector3 position)
        {
            if (!enabled) return;   // ayar eksikse NPC kapalıdır

            // S4d-2: Zaten kovalıyor ya da yakalıyorsam alarmı umursama
            NPCState current = StateMachine.Current;
            if (current == Chase || current == Escort) return;

            Respond.Target = position;
            StateMachine.ChangeState(Respond);
        }

        [ContextMenu("Test: Alarm ver")]
        private void TestRaiseAlarm()
        {
            if (CaptureSystem.Instance == null)
            {
                Debug.LogWarning("Sahnede CaptureSystem yok.", this);
                return;
            }
            CaptureSystem.Instance.RaiseAlarm(testAlarmPosition, null);
        }
    }
}