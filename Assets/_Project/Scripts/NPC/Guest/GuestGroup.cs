using UnityEngine;

namespace TheLastGuest.NPC
{
    // S6: Sohbet eden konuk grubu (GDD 6.6). Boş bir objeye eklenir, konuklar bunun ÇOCUĞU olur.
    // Grup merkezi = bu objenin konumu. Mesafeler grup başına Inspector'dan ayarlanır.
    public class GuestGroup : MonoBehaviour
    {
        [Tooltip("Oyuncu merkeze bu kadar yaklaşırsa grup susar ve ona bakar")]
        [SerializeField] private float approachDistance = 3f;

        [Tooltip("Oyuncu bu kadar uzaklaşırsa grup yeniden konuşur. approachDistance'tan BÜYÜK olmalı, yoksa sınırda titrer.")]
        [SerializeField] private float leaveDistance = 5f;

        [Tooltip("Oyuncu uzaklaştıktan sonra konuşmaya dönmeden önceki bekleme (sn)")]
        [SerializeField] private float resumeDelay = 2f;

        public float ApproachDistance => approachDistance;
        public float LeaveDistance => leaveDistance;
        public float ResumeDelay => resumeDelay;
        public Vector3 Center => transform.position;
        public Transform Player { get; private set; }

        // Oyuncunun grup merkezine YATAY uzaklığı (yükseklik farkı önemsiz). Oyuncu yoksa çok büyük sayı.
        public float PlayerDistance
        {
            get
            {
                if (Player == null) return float.MaxValue;
                Vector3 offset = Player.position - Center;
                offset.y = 0f;
                return offset.magnitude;
            }
        }

        private void Awake()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) Player = playerObject.transform;
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok, grup oyuncuya tepki vermez.", this);
        }

        // Inspector'da yanlış değer girilirse düzelt: ayrılma mesafesi yaklaşmadan küçük olamaz
        private void OnValidate()
        {
            if (leaveDistance < approachDistance + 0.5f)
                leaveDistance = approachDistance + 0.5f;
        }

        // Scene'de iki halka: sarı = yaklaşma, gri = ayrılma
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, approachDistance);
            Gizmos.color = Color.gray;
            Gizmos.DrawWireSphere(transform.position, leaveDistance);
        }
    }
}