using UnityEngine;

namespace TheLastGuest.NPC
{
    // Tüm NPC davranış değerleri burada. Kodda "sihirli sayı" yok.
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

        // ---- S2: YENİ ----
        [Header("Görüş")]
        public float viewDistance = 10f;                  // Kaç metreye kadar görür
        [Range(1f, 360f)] public float viewAngle = 100f;  // Koninin toplam açısı (derece)
        public float eyeHeight = 0.6f;                    // Göz, NPC'nin merkezinden kaç metre yukarıda
        public LayerMask obstacleMask;                    // Görüşü kesen katmanlar → Environment

        [Header("Observe")]
        public float turnSpeed = 5f;                      // Oyuncuya dönme hızı
        public float loseSightTime = 2f;                  // Oyuncuyu kaç sn görmezse vazgeçsin
    }
}