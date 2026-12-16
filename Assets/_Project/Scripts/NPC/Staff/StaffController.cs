using UnityEngine;
using TheLastGuest.Core;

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

        [Header("Davetsiz oyuncu (GDD 4.5)")]
        [Tooltip("Bu bölümden itibaren oyuncu davetli sayılır (Bölüm 3: Kemal kefil olur, ortak alanlar serbest)")]
        [SerializeField, Range(1, 5)] private int invitedFromChapter = 3;
        [Tooltip("SADECE sahnede ChapterManager yoksa kullanılır (sandbox testi)")]
        [SerializeField] private bool testPlayerUninvited = false;

        public Transform[] PatrolPoints => patrolPoints;

        // 0 = hiç şüphe yok, 1 = güvenliği çağır
        public float Suspicion
        {
            get => suspicion;
            set => suspicion = Mathf.Clamp01(value);
        }

        // S5: Gerçek kontrol – oyuncu herhangi bir yasak alanın içinde mi?
        public bool IsPlayerInRestrictedArea => RestrictedArea.PlayerInside;

        // S5: Bölüm 3'ten önce oyuncu davetsiz, ortak alanda görülmesi de şüpheli
        public bool IsPlayerUninvited
        {
            get
            {
                if (ChapterManager.Instance == null) return testPlayerUninvited;   // sandbox
                return ChapterManager.Instance.CurrentChapter < invitedFromChapter;
            }
        }

        public bool IsPlayerSuspect => IsPlayerUninvited || IsPlayerInRestrictedArea;

        // S5: Masum oyuncuya baktıktan sonra bir süre onu tekrar "fark etmesin".
        // Yoksa Patrol'a döner dönmez yine görür ve durup bakma döngüsüne girer.
        // Şüpheli olursa (yasak alana girerse) bu süre beklenmez.
        private float ignoreInnocentUntil;

        public void IgnoreInnocentPlayer() => ignoreInnocentUntil = Time.time + Settings.ignoreInnocentTime;

        public bool NoticesPlayer => CanSeePlayer && (IsPlayerSuspect || Time.time >= ignoreInnocentUntil);

        public override void ResetToCheckpoint()
        {
            ignoreInnocentUntil = 0f;
            base.ResetToCheckpoint();
        }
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

        // S7-2: Başka bir NPC (ör. Murat) "oyuncu burada" derse: devriyedeysem gidip bakarım.
        // Zaten bir şeyle meşgulsem (şüpheleniyor, uyarıyor...) işimi bırakmam.
        public override void ReceiveAlert(Vector3 playerPosition, NPCController sender)
        {
            if (StateMachine.Current != Patrol) return;

            Debug.Log($"[{name}] {sender.name} uyardı, bakmaya gidiyor", this);
            Investigate.Target = playerPosition;
            StateMachine.ChangeState(Investigate);
        }
    }
}