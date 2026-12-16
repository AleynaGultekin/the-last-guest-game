using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Dialogue;

namespace TheLastGuest.NPC
{
    // S7: Murat (GDD 6.4). Salonda konuk grupları arasında dolaşır (Socialize).
    // muratWatching bayrağı varsa oyuncuyu uzaktan izler (Observe).
    // Oyuncu onunla konuşurken durur ve oyuncuya döner (Talk).
    // S7-2'de Follow, S7-3'te Confront ve çalışma odası eklenecek.
    public class MuratController : NPCController
    {
        [Tooltip("NPC_murat profilindeki npcId. DialogueManager konuşmayı bu kimlikle bildirir.")]
        [SerializeField] private string npcId = "murat";

        [Tooltip("Salonda gezeceği noktalar (konuk gruplarının yanı). Boşsa yerinde durur.")]
        [SerializeField] private Transform[] socializePoints;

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
        public MuratTalkState Talk { get; private set; }

        protected override NPCState CreateStates()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null) Player = playerObject.transform;
            else Debug.LogWarning($"[{name}] 'Player' tag'li obje yok.", this);

            Socialize = new SocializeState(this);
            Watch = new MuratObserveState(this);
            Talk = new MuratTalkState(this);
            return Socialize;   // Murat salonda dolaşarak başlar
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
