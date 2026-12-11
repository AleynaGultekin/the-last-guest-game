using UnityEngine;

namespace TheLastGuest.NPC
{
    // Tüm NPC davranış değerleri burada. Personel, Güvenlik ve Murat için ayrı .asset dosyaları olacak.
    [CreateAssetMenu(fileName = "NPCBehaviour_", menuName = "The Last Guest/NPC Behaviour Settings")]
    public class NPCBehaviourSettings : ScriptableObject
    {
        [Header("Hareket")]
        public float walkSpeed = 1.5f;
        public float runSpeed = 4f;

        [Header("Idle")]
        public float idleMinTime = 2f;
        public float idleMaxTime = 5f;

        [Header("Wander")]
        public float wanderRadius = 8f;
        public int wanderPointAttempts = 10;
        public float arriveDistance = 0.5f;

        [Header("Takılma dedektörü")]
        public float stuckCheckInterval = 3f;
        public float stuckMinProgress = 0.3f;

        [Header("Görüş")]
        public float viewDistance = 10f;
        [Range(1f, 360f)] public float viewAngle = 100f;
        public float eyeHeight = 0.6f;
        public LayerMask obstacleMask;                    // Environment
        [Range(0f, 1f)] public float crouchViewMultiplier = 0.5f;   // Oyuncu eğilince görüş mesafesi çarpanı

        [Header("Observe / PlayerDetected")]
        public float turnSpeed = 5f;
        public float loseSightTime = 2f;

        // ---- S4a: YENİ ----
        [Header("Personel – Patrol")]
        public float patrolWaitMin = 2f;                  // Waypoint'te en az bekleme (sn)
        public float patrolWaitMax = 4f;                  // Waypoint'te en çok bekleme (sn)

        [Header("Personel – Investigate")]
        public float investigateTime = 5f;                // Ses noktasında etrafa bakma süresi (sn)

        [Header("Personel – Suspicious")]
        public float suspicionFillRate = 0.25f;           // Saniyede dolma (1 = dolu). 0.25 → 4 sn
        public float restrictedAreaMultiplier = 3f;       // Oyuncu yasak alandaysa çubuk kaç kat hızlı dolar
        public float runningMultiplier = 2f;              // Oyuncu koşuyorsa çubuk kaç kat hızlı dolar

        [Header("Duyma")]
        public float hearingMultiplier = 1f;              // Ses yarıçapı çarpanı (1 = olduğu gibi duyar)

        [Header("Alarm")]
        public float alertRadius = 15f;                   // NPCAlertBroadcaster bu yarıçaptaki NPC'lere haber verir

        [Header("Güvenlik – Search")]
        public int searchPointCount = 3;                  // Kontrol edilecek rastgele nokta sayısı
        public float searchRadius = 6f;                   // Bu noktalar alarm konumuna ne kadar uzak olabilir
        public float searchDuration = 15f;                // Arama toplam süresi (sn), sonra ClearAlarm

        [Header("Güvenlik – Chase / Escort")]
        public float chaseLoseSightTime = 4f;             // Bu kadar sn görmezse Search'e döner
        public float catchDistance = 1.2f;                // Bu mesafeye girince CatchPlayer
    }
}