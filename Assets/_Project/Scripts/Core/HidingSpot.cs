using UnityEngine;

namespace TheLastGuest.Core
{
    // Dolap, perde arkası gibi saklanma alanı. Bir Box Collider (Is Trigger ✓) ile birlikte kullanılır;
    // collider sadece alanın sınırını belirler.
    // Fizik trigger olaylarına güvenmek yerine her karede "oyuncu kutunun içinde mi?" diye bakar:
    // CharacterController + trigger kombinasyonunda olay kaçırma riski yok, davranış her zaman aynı.
    [RequireComponent(typeof(Collider))]
    public class HidingSpot : MonoBehaviour
    {
        [Tooltip("Oyuncunun hangi noktası kontrol edilsin (ayak + bu kadar yukarı = gövde ortası)")]
        [SerializeField] private float playerCenterHeight = 0.9f;

        private Collider area;
        private Transform player;
        private bool playerInside;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void Awake()
        {
            area = GetComponent<Collider>();
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok, saklanma alanı çalışmaz.", this);
        }

        private void Update()
        {
            if (player == null || CaptureSystem.Instance == null) return;

            bool inside = area.bounds.Contains(player.position + Vector3.up * playerCenterHeight);
            if (inside == playerInside) return;   // Değişiklik yoksa bir şey yapma

            playerInside = inside;
            if (inside) CaptureSystem.Instance.EnterHidingSpot();
            else CaptureSystem.Instance.ExitHidingSpot();
        }

        private void OnDisable()
        {
            if (playerInside && CaptureSystem.Instance != null) CaptureSystem.Instance.ExitHidingSpot();
            playerInside = false;
        }

        private void OnDrawGizmos()
        {
            Collider col = GetComponent<Collider>();
            if (col == null) return;
            Gizmos.color = new Color(0.2f, 0.4f, 1f, 0.35f);
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}
