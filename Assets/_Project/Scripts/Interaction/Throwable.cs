using UnityEngine;
using TheLastGuest.NPC;

namespace TheLastGuest.Interaction
{
    // Vazo, kitap gibi fırlatılabilir nesne. Bir yere sertçe çarpınca gürültü yayar (GDD 6.1: 8 m),
    // personel bu sesi duyup Investigate durumuna geçer. Fırlatma mekaniği ayrı bir adımda eklenecek.
    [RequireComponent(typeof(Rigidbody))]
    public class Throwable : MonoBehaviour
    {
        [SerializeField] private float noiseRadius = 8f;
        [Tooltip("Bundan yavaş çarpmalar (yere bırakmak, yuvarlanmak) ses çıkarmaz (m/sn)")]
        [SerializeField] private float minImpactSpeed = 2f;
        [Tooltip("Zıplayarak art arda çarpınca her seferinde ses çıkmasın")]
        [SerializeField] private float noiseCooldown = 0.5f;

        private float lastNoiseTime = -10f;

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;
            if (Time.time - lastNoiseTime < noiseCooldown) return;

            lastNoiseTime = Time.time;
            NoiseSystem.Emit(collision.GetContact(0).point, noiseRadius);
        }
    }
}
