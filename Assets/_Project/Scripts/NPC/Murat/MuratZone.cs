using UnityEngine;

namespace TheLastGuest.NPC
{
    public enum MuratZoneType { SecretPassage, Study }

    // S7-3: Murat için özel alanlar (gizli geçit, çalışma odası).
    // RestrictedArea ile aynı yöntem: Box Collider (Is Trigger ✓) alanın sınırını belirler,
    // her karede "oyuncu kutunun içinde mi?" diye bakılır.
    [RequireComponent(typeof(Collider))]
    public class MuratZone : MonoBehaviour
    {
        [SerializeField] private MuratZoneType zoneType = MuratZoneType.SecretPassage;
        [Tooltip("Oyuncunun hangi noktası kontrol edilsin (ayak + bu kadar yukarı = gövde ortası)")]
        [SerializeField] private float playerCenterHeight = 0.9f;

        // Her tür için ayrı sayaç (alanlar üst üste binebilir). static: tüm alanlar aynı sayıyı görür.
        private static int passageCount;
        private static int studyCount;
        public static bool PlayerInSecretPassage => passageCount > 0;
        public static bool PlayerInStudy => studyCount > 0;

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
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok, Murat alanı çalışmaz.", this);
        }

        private void Update()
        {
            if (player == null) return;

            bool inside = area.bounds.Contains(player.position + Vector3.up * playerCenterHeight);
            if (inside == playerInside) return;   // Değişiklik yoksa bir şey yapma

            playerInside = inside;
            ChangeCount(inside ? 1 : -1);

            if (inside) Debug.Log($"[{name}] Oyuncu {zoneType} alanına girdi", this);
            else Debug.Log($"[{name}] Oyuncu {zoneType} alanından çıktı", this);
        }

        private void ChangeCount(int delta)
        {
            if (zoneType == MuratZoneType.SecretPassage)
                passageCount = Mathf.Max(0, passageCount + delta);
            else
                studyCount = Mathf.Max(0, studyCount + delta);
        }

        // Alan kapanırsa (ya da Play durursa) sayaç yanlış kalmasın
        private void OnDisable()
        {
            if (playerInside) ChangeCount(-1);
            playerInside = false;
        }

        // Scene'de mor yarı saydam kutu olarak görünsün
        private void OnDrawGizmos()
        {
            Collider col = GetComponent<Collider>();
            if (col == null) return;
            Gizmos.color = new Color(0.6f, 0.2f, 1f, 0.3f);
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}
