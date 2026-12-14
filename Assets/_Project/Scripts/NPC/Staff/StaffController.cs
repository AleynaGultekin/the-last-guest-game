using UnityEngine;

namespace TheLastGuest.NPC
{
    // Personel NPC'si (garson, hizmetli). NPCController'ın her şeyini miras alır
    // (Agent, görüş, duyma, FSM, checkpoint) ve sadece kendi durumlarını kurar.
    public class StaffController : NPCController
    {
        [Tooltip("Sırayla dolaşılacak noktalar. Sahnede atanır (Mansion'da Aleyna).")]
        [SerializeField] private Transform[] patrolPoints;

        [Header("Şüphe (Inspector'da izlemek için)")]
        [SerializeField, Range(0f, 1f)] private float suspicion;

        [Header("GEÇİCİ TEST – S5'te gerçek kontrolle değişecek")]
        [SerializeField] private bool testPlayerUninvited = false;
        [SerializeField] private bool testPlayerInRestrictedArea = false;

        public Transform[] PatrolPoints => patrolPoints;

        // 0 = hiç şüphe yok, 1 = güvenliği çağır
        public float Suspicion
        {
            get => suspicion;
            set => suspicion = Mathf.Clamp01(value);
        }

        public bool IsPlayerInRestrictedArea => testPlayerInRestrictedArea;
        public bool IsPlayerSuspect => testPlayerUninvited || IsPlayerInRestrictedArea;

        public PatrolState Patrol { get; private set; }
        public InvestigateState Investigate { get; private set; }
        public PlayerDetectedState PlayerDetected { get; private set; }
        public SuspiciousState Suspicious { get; private set; }
        public AlertSecurityState AlertSecurity { get; private set; }

        protected override NPCState CreateStates()
        {
            Patrol = new PatrolState(this);
            Investigate = new InvestigateState(this);
            PlayerDetected = new PlayerDetectedState(this);
            Suspicious = new SuspiciousState(this);
            AlertSecurity = new AlertSecurityState(this);
            return Patrol;   // Personel devriyeyle başlar
        }
    }
}