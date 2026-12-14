using UnityEngine;

namespace TheLastGuest.NPC
{
    // S6: Sohbet eden konuk grubu (GDD 6.6). Boş bir objeye eklenir, konuklar bunun ÇOCUĞU olur.
    // Grup merkezi = bu objenin konumu. Mesafeler grup başına Inspector'dan ayarlanır.
    // S6-2b: Grubun sohbet sesi (uğultu) de burada çalar; en az bir konuk konuşuyorsa açık, yoksa kısık.
    public class GuestGroup : MonoBehaviour
    {
        [Tooltip("Oyuncu merkeze bu kadar yaklaşırsa grup susar ve ona bakar")]
        [SerializeField] private float approachDistance = 3f;

        [Tooltip("Oyuncu bu kadar uzaklaşırsa grup yeniden konuşur. approachDistance'tan BÜYÜK olmalı, yoksa sınırda titrer.")]
        [SerializeField] private float leaveDistance = 5f;

        [Tooltip("Oyuncu uzaklaştıktan sonra konuşmaya dönmeden önceki bekleme (sn)")]
        [SerializeField] private float resumeDelay = 2f;

        [Header("Sohbet sesi (S6-2b)")]
        [SerializeField] private AudioSource chatterSource;
        [SerializeField] private AudioClip chatterClip;
        [SerializeField, Range(0f, 1f)] private float chatterVolume = 0.6f;
        [Tooltip("Saniyede ne kadar açılıp kısılsın (2 = yarım saniyede tamamen)")]
        [SerializeField] private float fadeSpeed = 2f;
        [Tooltip("Bu mesafeye kadar ses tam duyulur (m)")]
        [SerializeField] private float chatterFullDistance = 2f;
        [Tooltip("Bu mesafeden sonra hiç duyulmaz (m)")]
        [SerializeField] private float chatterMaxDistance = 20f;

        private GuestController[] guests;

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

        private void Start()
        {
            // Çocuklardaki konukları bul (ses kararını onlara bakarak vereceğiz)
            guests = GetComponentsInChildren<GuestController>();

            if (chatterSource == null) chatterSource = GetComponent<AudioSource>();
            if (chatterSource == null || chatterClip == null) return;

            // Ses ayarlarını kod yapar, Inspector'da unutulan bir şey kalmasın
            chatterSource.clip = chatterClip;
            chatterSource.loop = true;
            chatterSource.spatialBlend = 1f;                          // 3D: uzaklaştıkça kısılır
            chatterSource.rolloffMode = AudioRolloffMode.Linear;      // doğrusal kısılma: odanın öbür ucundan da duyulur
            chatterSource.minDistance = chatterFullDistance;
            chatterSource.maxDistance = chatterMaxDistance;
            chatterSource.volume = 0f;                                // sessiz başla, Update açar
            // Her grup sesin farklı yerinden başlasın, yoksa iki grup aynı anda aynı cümleyi "söyler"
            chatterSource.time = Random.Range(0f, chatterClip.length);
            chatterSource.Play();
        }

        private void Update()
        {
            if (chatterSource == null || guests == null) return;

            // En az bir konuk sohbet ediyorsa ses açık
            bool anyChatting = false;
            foreach (GuestController guest in guests)
            {
                if (guest.IsChatting) { anyChatting = true; break; }
            }

            // Sesi aniden kesme, hedefe doğru yumuşakça yaklaş
            float target = anyChatting ? chatterVolume : 0f;
            chatterSource.volume = Mathf.MoveTowards(chatterSource.volume, target, fadeSpeed * Time.deltaTime);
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
