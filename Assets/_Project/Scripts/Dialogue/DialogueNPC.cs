using System.Collections.Generic;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Interaction;
using TheLastGuest.NPC;

namespace TheLastGuest.Dialogue
{
    // Konuşulabilen her NPC'ye eklenir (NPCController ile aynı objeye). E'ye basınca diyaloğu başlatır.
    // AI (NPCController) ile diyalog verisi ayrı bileşenlerde: her biri tek iş yapar.
    public class DialogueNPC : MonoBehaviour, IInteractable
    {
        [SerializeField] private NPCProfile profile;
        [SerializeField] private List<DialogueQuestion> questions = new List<DialogueQuestion>();
        [Tooltip("Doluysa ilk konuşmada sadece bu soru çıkar (örn. 'Kimsiniz?'); sorulunca diğer sorular açılır")]
        [SerializeField] private DialogueQuestion introQuestion;
        [Tooltip("Şartı sağlanan ilk karşılaşma, normal sorulardan önce başlar")]
        [SerializeField] private List<DialogueEncounter> encounters = new List<DialogueEncounter>();
        [Tooltip("Bu şart sağlanmazsa NPC konuşmaz, sadece kısa bir söz (bark) söyler")]
        [SerializeField] private StoryCondition talkCondition = new StoryCondition();

        public NPCProfile Profile => profile;
        public IReadOnlyList<DialogueQuestion> Questions => questions;
        public DialogueQuestion IntroQuestion => introQuestion;
        public bool CanTalk => talkCondition.IsMet();

        // DialogueManager doldurur: 2 soru sonrası bekleme (GDD 4.6)
        public float CooldownEndTime { get; set; } = -1f;
        public int EvidenceCountAtClose { get; set; }

        public string GetPromptText() => $"E – Konuş: {profile.displayName}";

        public void Interact(GameObject interactor)
        {
            DialogueManager.Instance.StartConversation(this);
        }

        public DialogueEncounter FindActiveEncounter()
        {
            foreach (DialogueEncounter encounter in encounters)
            {
                if (encounter != null && encounter.startCondition.IsMet()) return encounter;
            }
            return null;
        }
    }
}
