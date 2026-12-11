using UnityEngine;

namespace TheLastGuest.NPC
{
    // GEÇİCİ TEST: Inspector'dan bulunduğu yerde gürültü çıkarır.
    public class NoiseTestEmitter : MonoBehaviour
    {
        [SerializeField] private float radius = 6f;

        [ContextMenu("Test: Gürültü çıkar")]
        public void EmitNoise()
        {
            Debug.Log($"[NoiseTest] {radius} m'lik gürültü", this);
            NoiseSystem.Emit(transform.position, radius);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}