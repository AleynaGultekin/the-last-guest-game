using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.Dialogue
{
    // Oyuncunun seçebileceği bir soru veya cevap seçeneği (GDD 4.6 ve 5.6 tabloları).
    // Normal sorular: successCondition boş → her zaman başarılı.
    // Riskli seçenekler: successCondition sağlanmazsa failAnswer + failOutcome (güvenlik / Game Over).
    [CreateAssetMenu(fileName = "Q_New", menuName = "The Last Guest/Dialogue Question")]
    public class DialogueQuestion : ScriptableObject
    {
        public string questionId = "Q_LEYLA_1";
        [TextArea(1, 3)] public string questionText;

        [Header("Ne zaman görünür?")]
        public StoryCondition showCondition = new StoryCondition();
        [Tooltip("Yüksek öncelikli sorular üstte gösterilir")]
        public int priority;
        [Tooltip("Başarıyla sorulunca bir daha gösterilmez (GDD 8.2)")]
        public bool hideAfterAsked = true;

        [Header("Cevap")]
        [TextArea(2, 6)] public string answerText;
        public LLMMode llmMode = LLMMode.Rephrase;
        [Tooltip("LLM cevabında bunların HEPSİ geçmeli. Alternatifler | ile: \"21:55|ona beş kala\". Kanıt taşıyan cevaplar için zorunlu.")]
        public string[] requiredKeywords = new string[0];

        [Header("Başarı sonucu")]
        public EvidenceData grantsEvidence;     // D1, D2, D3 gibi diyalog kanıtları
        public string[] setsFlags = new string[0];
        [Tooltip("0 = bölüm değişmez")]
        [Range(0, 5)] public int advanceToChapter;
        [Tooltip("Cevaptan sonra NPC bir soru sorar ve oyuncu bu karşılaşmanın seçeneklerinden birini seçer")]
        public DialogueEncounter nextEncounter;

        [Header("Riskli seçenek (successCondition boşsa ve alwaysFails kapalıysa her zaman başarılı)")]
        public StoryCondition successCondition = new StoryCondition();
        [Tooltip("Bu seçenek her zaman kaybettirir (örn. kapıda uydurma isim söylemek)")]
        public bool alwaysFails;
        [TextArea(2, 4)] public string failAnswerText;
        public FailMode failMode = FailMode.CallSecurity;
        public FailOutcome failOutcome;

        public bool IsRisky => failOutcome != null;

        public bool IsSuccessful() => !alwaysFails && successCondition.IsMet();
    }
}
