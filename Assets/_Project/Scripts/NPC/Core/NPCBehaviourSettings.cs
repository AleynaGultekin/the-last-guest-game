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
        public float wanderRadius = 8f;        // Başlangıç noktası etrafında kaç metre dolaşsın
        public int wanderPointAttempts = 10;   // Geçerli nokta bulmak için kaç deneme
        public float arriveDistance = 0.5f;    // Hedefe bu kadar yaklaşınca "vardı" say

        [Header("Takılma dedektörü")]
        public float stuckCheckInterval = 3f;  // Kaç saniyede bir kontrol edilsin
        public float stuckMinProgress = 0.3f;  // Bu sürede en az kaç metre ilerlemeli
    }
}
