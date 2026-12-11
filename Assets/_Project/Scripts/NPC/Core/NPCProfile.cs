using System;
using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.NPC
{
    // Bir NPC'nin kimliği ve bildikleri. Diyalog sistemi ve LLM prompt'u buradan beslenir.
    // Bilgi sınırı (GDD 7.4): knownFacts'e sadece bu karakterin GERÇEKTEN bildiği satırlar yazılır.
    [CreateAssetMenu(fileName = "NPC_New", menuName = "The Last Guest/NPC Profile")]
    public class NPCProfile : ScriptableObject
    {
        public string npcId = "leyla";
        public string displayName = "Leyla";
        public Sprite portrait;

        [Header("Karakter (LLM prompt'una girer)")]
        [TextArea(2, 5)] public string personality;
        [TextArea(2, 5)] public string background;
        [Tooltip("Konuşma tarzı: hitap şekli, cümle uzunluğu, tavır")]
        [TextArea(2, 4)] public string speakingStyle;
        [Tooltip("Karaktere özel ek kural (örn. Murat: inkâr et, Baran'ı işaret et)")]
        [TextArea(2, 5)] public string extraRules;

        [Header("Bilgi sınırı")]
        [TextArea(1, 3)] public string[] knownFacts;
        [Tooltip("Sır kapısı: koşul sağlanmadıkça prompt'a HİÇ girmez")]
        public GatedFact[] unlockableFacts;
        [Tooltip("Serbest (LLM) cevaplarda geçerse cevap reddedilir ve sabit metin gösterilir")]
        public string[] forbiddenKeywords;

        [Header("Sabit repliklar")]
        [Tooltip("2 soru sorulunca görüşmeyi kapatan replik")]
        public string closingLine = "Şimdi müsaadenizle.";
        [Tooltip("Bekleme süresi dolmadan tekrar konuşmaya gelinirse")]
        public string busyLine = "Biraz önce konuştuk. Sonra gelin lütfen.";
        [Tooltip("LLM yoksa veya takip sorusu cevabı geçersizse")]
        public string[] deflectLines = { "Bu konuda söyleyebileceğim bir şey yok." };
        [Tooltip("Sorulacak soru kalmadıysa veya konuşulamıyorsa söylenen kısa sözler")]
        public string[] barks = { "İyi akşamlar." };
    }

    [Serializable]
    public class GatedFact
    {
        [TextArea(1, 3)] public string fact;
        public StoryCondition condition = new StoryCondition();
    }
}
