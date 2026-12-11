using UnityEngine;

namespace TheLastGuest.Core
{
    // Dolap, perde arkası gibi saklanma alanı. "Is Trigger" işaretli bir Collider ile birlikte kullanılır.
    // Oyuncu içindeyken CaptureSystem.IsPlayerHidden true olur.
    [RequireComponent(typeof(Collider))]
    public class HidingSpot : MonoBehaviour
    {
        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) CaptureSystem.Instance?.EnterHidingSpot();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) CaptureSystem.Instance?.ExitHidingSpot();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.4f, 1f, 0.25f);
            Collider col = GetComponent<Collider>();
            if (col != null) Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}
