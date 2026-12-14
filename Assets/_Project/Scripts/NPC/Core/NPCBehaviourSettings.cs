using UnityEngine;

namespace TheLastGuest.NPC
{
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
        public LayerMask obstacleMask;
        [Range(0f, 1f)] public float crouchViewMultiplier = 0.5f;

        [Header("Observe / PlayerDetected")]
        public float turnSpeed = 5f;
        public float loseSightTime = 2f;
        public float detectReactionTime = 1f;          // S4c: "?" sonrası şüphelenmeden önceki tepki süresi
        public float glanceTime = 3f;            // S5: masum (davetli) oyuncuya kaç sn bakıp işine döner
        public float ignoreInnocentTime = 10f;   // S5: baktıktan sonra masum oyuncuyu kaç sn görmezden gelir
        [Header("Personel – Patrol")]
        public float patrolWaitMin = 2f;
        public float patrolWaitMax = 4f;

        [Header("Personel – Investigate")]
        public float investigateTime = 5f;
        public float investigateTurnSpeed = 60f;   // S4c: etrafa bakarken dönüş hızı (derece/sn)

        [Header("Personel – Suspicious")]
        public float suspicionFillRate = 0.25f;
        public float restrictedAreaMultiplier = 3f;
        public float runningMultiplier = 2f;
        public float playerRunSpeedThreshold = 3f;     // S4c: oyuncu bundan hızlıysa "koşuyor" sayılır (m/sn)

        [Header("Duyma")]
        public float hearingMultiplier = 1f;

        [Header("Alarm")]
        public float alertRadius = 15f;
        public float alertDuration = 2f;
        [Tooltip("S4e: Kovalarken oyuncu görüldükçe kaç saniyede bir yakındakilere konum yayılsın")]
        public float alertRepeatInterval = 2f;              // S4c: "!" gösterip bekleme süresi
       
        [Header("Güvenlik – Guard")]
        public float guardScanAngle = 45f;   // S4d: sağa-sola tarama açısı (derece)
        public float guardScanSpeed = 1f;    // S4d: tarama hızı
       
        [Header("Güvenlik – Search")]
        public int searchPointCount = 3;
        public float searchRadius = 6f;
        public float searchDuration = 15f;

        [Header("Güvenlik – Chase / Escort")]
        public float chaseLoseSightTime = 4f;
        public float catchDistance = 1.2f;
    }
}