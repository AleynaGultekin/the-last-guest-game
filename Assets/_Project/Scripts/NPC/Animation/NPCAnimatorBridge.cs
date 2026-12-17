using UnityEngine;
using UnityEngine.AI;

namespace TheLastGuest.NPC
{
    // S8: NavMeshAgent'ın gerçek hızını Animator'a iletir.
    // Durumlar (Patrol, Chase...) hızı belirler; bu bileşen sadece
    // "şu an ne kadar hızlı gidiyorum" bilgisini animasyona taşır.
    [RequireComponent(typeof(NavMeshAgent))]
    public class NPCAnimatorBridge : MonoBehaviour
    {
        [Tooltip("Boş bırakılırsa çocuk objelerde (Model) aranır")]
        [SerializeField] private Animator animator;

        [Tooltip("Hız değişince animasyonun ne kadar yumuşak geçeceği (saniye)")]
        [SerializeField] private float dampTime = 0.1f;

        // "Speed" yazısını her karede aramamak için bir kez sayıya çeviriyoruz
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private NavMeshAgent agent;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null) Debug.LogWarning($"[{name}] Animator bulunamadı, animasyon oynamayacak.", this);
        }

        private void Update()
        {
            if (animator == null) return;

            // velocity = ajanın bu karedeki gerçek hareketi (m/sn)
            float speed = agent.velocity.magnitude;
            animator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);
        }
    }
}