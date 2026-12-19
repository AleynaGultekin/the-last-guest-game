using UnityEngine;
using UnityEngine.AI;

namespace TheLastGuest.NPC
{
    // S8a: NavMeshAgent'ın gerçek hızını Animator'a iletir (Idle/Walk/Run).
    // S8b: FSM durumuna göre aksiyon animasyonlarını açar (Talk/LookAround/Point).
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCAnimatorBridge : MonoBehaviour
    {
        [Tooltip("Boş bırakılırsa çocuk objelerde (Model) aranır")]
        [SerializeField] private Animator animator;

        [Tooltip("Hız değişince animasyonun ne kadar yumuşak geçeceği (saniye)")]
        [SerializeField] private float dampTime = 0.1f;

        // Parametre adlarını bir kez sayıya çeviriyoruz (her karede metin aramasın)
        private static readonly int SpeedHash        = Animator.StringToHash("Speed");
        private static readonly int IsTalkingHash    = Animator.StringToHash("IsTalking");
        private static readonly int IsSuspiciousHash = Animator.StringToHash("IsSuspicious");
        private static readonly int PointHash        = Animator.StringToHash("Point");

        private NavMeshAgent agent;
        private NPCController npc;
        private string lastStateName;   // durum değişti mi diye karşılaştırmak için

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            npc = GetComponent<NPCController>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) Debug.LogWarning($"[{name}] Animator bulunamadı, animasyon oynamayacak.", this);
        }

        private void Update()
        {
            if (animator == null) return;

            // 1) Hareket: velocity = ajanın bu karedeki gerçek hızı (m/sn)
            float speed = agent.velocity.magnitude;
            animator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);

            // 2) Aksiyon: FSM'in şu anki durum adını oku
            if (npc == null || npc.StateMachine == null || npc.StateMachine.Current == null) return;

            string stateName = npc.StateMachine.Current.Name;
            if (stateName == lastStateName) return;   // değişmediyse bir şey yapma
            lastStateName = stateName;

            bool talking    = stateName == "Talking" || stateName == "Talk";
            bool suspicious = stateName == "Suspicious" || stateName == "LookAtNoise";
            animator.SetBool(IsTalkingHash, talking);
            animator.SetBool(IsSuspiciousHash, suspicious);

            // Point bir kez oynar: duruma girildiği anda tetiklenir
            if (stateName == "AlertSecurity" || stateName == "Escort" || stateName == "Confront")
                animator.SetTrigger(PointHash);
        }
    }
}