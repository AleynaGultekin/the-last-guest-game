using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Dialogue;

namespace TheLastGuest.NPC
{
    // S7: Murat (GDD 6.4). Salonda konuk grupları arasında dolaşır (Socialize).
    // muratWatching bayrağı varsa oyuncuyu uzaktan izler (Observe).
    // Oyuncu yasak alana girerse mesafeli takip eder ve personeli uyarır (Follow).
    // Oyuncuyu gizli geçitte görürse 3 sn içinde kaçmazsa yakalar (Confront).
    // Oyuncu onunla konuşurken durur ve oyuncuya döner (Talk).
    // S7-3b'de çalışma odası karşılaşması eklenecek.
    public class MuratController : NPCController
    {
        private const float WarnCooldown = 10f;   // personeli en fazla 10 sn'de bir uyar

        [Tooltip("NPC_murat profilindeki npcId. DialogueManager konuşmayı bu kimlikle bildirir.")]
        [SerializeField] private string npcId = "murat";

        [Tooltip("Salonda gezeceği noktalar (konuk gruplarının yanı). Boşsa yerinde durur.")]
        [SerializeField] private Transform[] socializePoints;

        [Tooltip("Gizli geçitte yakalanınca gösterilecek kaybetme sonu (Data/Outcomes/FO_MuratCaught)")]
        [SerializeField] private FailOutcome muratCaughtOutcome;

        private float nextWarnTime;

        public Transform[] SocializePoints => socializePoints;
        public Transform Player { get; private set; }

        // Hikâye bayrağı: Zincir B sorusu sorulunca Aleyna'nın sistemi bunu açar
        public bool IsWatching =>
            StoryFlags.Instance != null && StoryFlags.Instance.Has(StoryFlagIds.MuratWatching);

        // Oyuncu şu an Murat'la mı konuşuyor?
        public bool IsTalkingToPlayer =>
            DialogueManager.Instance != null && DialogueManager.Instance.CurrentNpcId == npcId;

        public SocializeState Socialize { get; private set; }
        public MuratObserveState Watch { get; private set; }
        public MuratFollowState Follow { get; private set; }
        public MuratConfrontState Confront { get; private set; }
        public MuratTalkState Talk { get; private set; }

        protected override NPCState CreateStates()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) Player = playerObject.transform;
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok.", this);

            Socialize = new SocializeState(this);
            Watch = new MuratObserveState(this);
            Follow = new MuratFollowState(this);
            Confront = new MuratConfrontState(this);
            Talk = new MuratTalkState(this);
            return Socialize;   // Murat salonda dolaşarak başlar
        }

        // S7-3: Tehlikeli alanlar her durumdan önce kontrol edilir.
        // Gizli geçit için bayrak gerekmez: orada görülmek zaten yeterince şüpheli.
        // Bir tepki verdiyse true döner; çağıran durum o karede başka bir şey yapmaz.
        public bool CheckDangerZones()
        {
            if (!CanSeePlayer) return false;

            if (MuratZone.PlayerInSecretPassage)
            {
                StateMachine.ChangeState(Confront);
                return true;
            }

            return false;   // S7-3b: çalışma odası karşılaşması buraya eklenecek
        }

        // Yakındaki NPC'lere "oyuncu burada" der. Çok sık tekrarlamasın diye bekleme süresi var.
        public void WarnStaff(Vector3 playerPosition)
        {
            if (Time.time < nextWarnTime) return;
            nextWarnTime = Time.time + WarnCooldown;

            Debug.Log($"[{name}] Oyuncu yasak alanda, personeli uyarıyor", this);
            NPCAlertBroadcaster.Broadcast(this, playerPosition);
        }

        // Confront 3 sn dolunca çağırır: Game Over (FO_MuratCaught)
        public void CatchPlayer()
        {
            Debug.Log($"[{name}] OYUNCUYU YAKALADI (gizli geçit)", this);

            if (muratCaughtOutcome == null)
                Debug.LogWarning($"[{name}] Murat Caught Outcome boş! Varsayılan son gösterilecek.", this);

            if (CaptureSystem.Instance == null)
            {
                Debug.LogWarning($"[{name}] Sahnede CaptureSystem yok, yakalama yapılamadı.", this);
                return;
            }
            CaptureSystem.Instance.CatchPlayer(muratCaughtOutcome);
        }

        // Test için: Inspector'da bileşenin ⋮ menüsünden çalıştır (Play açıkken)
        [ContextMenu("Test: muratWatching bayrağını aç")]
        private void TestSetWatching()
        {
            if (StoryFlags.Instance == null)
            {
                Debug.LogWarning("Sahnede StoryFlags yok, bayrak açılamadı.", this);
                return;
            }
            StoryFlags.Instance.Set(StoryFlagIds.MuratWatching);
            Debug.Log($"[{name}] muratWatching bayrağı açıldı", this);
        }
    }
}
