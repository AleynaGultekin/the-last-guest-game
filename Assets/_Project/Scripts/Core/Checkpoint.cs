using UnityEngine;

namespace TheLastGuest.Core
{
    // Sahnede boş bir objeye eklenir. Oyuncu Game Over'dan sonra buraya döner.
    // Objenin mavi oku (Z ekseni) oyuncunun bakacağı yöndür.
    public class Checkpoint : MonoBehaviour
    {
        [SerializeField] private string checkpointId = "CP1";
        [SerializeField, Range(1, 5)] private int chapter = 1;

        public string Id => checkpointId;
        public int Chapter => chapter;

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.4f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.9f, transform.position + Vector3.up * 0.9f + transform.forward);
        }
    }
}
