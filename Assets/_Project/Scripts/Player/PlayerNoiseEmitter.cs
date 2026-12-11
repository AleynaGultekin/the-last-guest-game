using UnityEngine;
using TheLastGuest.NPC;

namespace TheLastGuest.Player
{
    // Oyuncu koşarken belirli aralıklarla gürültü yayar; NPC'lerin HearingSensor'ı bunu duyar (GDD 6.1).
    // Yürümek ve eğilmek ses çıkarmaz.
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        [Tooltip("Koşma sesi kaç metreden duyulur")]
        [SerializeField] private float sprintNoiseRadius = 6f;
        [Tooltip("Koşarken kaç saniyede bir ses yayılır (adım sesi gibi)")]
        [SerializeField] private float emitInterval = 0.5f;
        [Tooltip("Bu hızın altındaysa (duvara takılmışsa) ses yok")]
        [SerializeField] private float minSpeed = 1f;

        private PlayerMovement movement;
        private float timer;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            bool makingNoise = movement.IsSprinting && movement.IsGrounded && movement.CurrentSpeed >= minSpeed;
            if (!makingNoise)
            {
                timer = 0f;   // Koşmaya başlar başlamaz ilk ses hemen çıksın
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                NoiseSystem.Emit(transform.position, sprintNoiseRadius);
                timer = emitInterval;
            }
        }
    }
}
