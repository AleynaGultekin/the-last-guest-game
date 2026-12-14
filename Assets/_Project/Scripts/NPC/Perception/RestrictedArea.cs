using UnityEngine;

namespace TheLastGuest.NPC
{
    // S5: Yasak alan (çalışma odası, personel koridoru). GDD 4.2: her bölümde yasak.
    // Box Collider (Is Trigger ✓) sadece alanın sınırını belirler.
    // Aleyna'nın HidingSpot'u gibi her karede "oyuncu kutunun içinde mi?" diye bakar.
    [RequireComponent(typeof(Collider))]
    public class RestrictedArea : MonoBehaviour
    {
        [Tooltip("Oyuncunun hangi noktası kontrol edilsin (ayak + bu kadar yukarı = gövde ortası)")]
        [SerializeField] private float playerCenterHeight = 0.9f;

        // Oyuncu kaç yasak alanın içinde? (Alanlar üst üste binebilir, o yüzden sayaç.)
        // static: tek bir sayı, tüm yasak alanlar ve tüm NPC'ler aynı sayıyı görür.
        private static int playerInsideCount;
        public static bool PlayerInside => playerInsideCount > 0;

        private Collider area;
        private Transform player;
        private bool playerInside;   // Oyuncu BU alanın içinde mi?

        // Component eklenince collider otomatik trigger olsun (oyuncuyu itmesin)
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
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok, yasak alan çalışmaz.", this);
        }

        private void Update()
        {
            if (player == null) return;

            bool inside = area.bounds.Contains(player.position + Vector3.up * playerCenterHeight);
            if (inside == playerInside) return;   // Değişiklik yoksa bir şey yapma

            playerInside = inside;
            if (inside)
            {
                playerInsideCount++;
                Debug.Log($"[{name}] Oyuncu YASAK ALANA girdi", this);
            }
            else
            {
                playerInsideCount = Mathf.Max(0, playerInsideCount - 1);
                Debug.Log($"[{name}] Oyuncu yasak alandan çıktı", this);
            }
        }

        // Alan kapanırsa (ya da Play durursa) sayaç yanlış kalmasın
        private void OnDisable()
        {
            if (playerInside) playerInsideCount = Mathf.Max(0, playerInsideCount - 1);
            playerInside = false;
        }

        // Scene'de kırmızı yarı saydam kutu olarak görünsün
        private void OnDrawGizmos()
        {
            Collider col = GetComponent<Collider>();
            if (col == null) return;
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.3f);
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}