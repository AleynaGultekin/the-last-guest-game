using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.Dialogue
{
    // NPC'nin oyuncuya soru sorduğu riskli an (kapı görevlisi, Kemal'in kefaleti, Nermin'in anahtarı...).
    // Oyuncu seçeneklerden birini seçer; seçim sonrası görüşme biter.
    // Not: Riskli seçenekler sabittir, LLM bunları üretemez ve sonucunu değiştiremez (GDD 5.6).
    [CreateAssetMenu(fileName = "ENC_New", menuName = "The Last Guest/Dialogue Encounter")]
    public class DialogueEncounter : ScriptableObject
    {
        public string encounterId = "ENC_GUARD_GATE";
        [Tooltip("NPC'nin açılış sorusu (karşılaşma doğrudan başlatılırsa gösterilir)")]
        [TextArea(1, 3)] public string npcLine;
        [Tooltip("DialogueNPC'ye bağlıysa: bu şart sağlanınca normal sorular yerine bu karşılaşma başlar")]
        public StoryCondition startCondition = new StoryCondition();
        public DialogueQuestion[] options;
        [Tooltip("Başarılı bir seçimden sonra yazılır; startCondition.forbiddenFlags'e de eklenmeli ki tekrar başlamasın")]
        public string completedFlag;
    }
}
