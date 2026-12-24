using System.Collections.Generic;
using System.Linq;
using TheLastGuest.Core;

namespace TheLastGuest.Dialogue
{
    // Bir NPC'de şu an hangi sorular seçilebilir? Sadece seçer, hiçbir şeyi değiştirmez.
    public static class DialogueOptionProvider
    {
        public static List<DialogueQuestion> GetAvailableQuestions(DialogueNPC npc, int maxCount)
        {
            List<DialogueQuestion> result = new List<DialogueQuestion>();

            // Tanışma sorusu (örn. "Kimsiniz?") sorulmadan diğer sorular çıkmaz
            DialogueQuestion intro = npc.IntroQuestion;
            if (intro != null && !StoryFlags.Instance.Has(StoryFlagIds.Asked(intro.questionId)))
            {
                result.Add(intro);
                return result;
            }

            foreach (DialogueQuestion q in npc.Questions)
            {
                if (q == null) continue;
                if (q.hideAfterAsked && StoryFlags.Instance.Has(StoryFlagIds.Asked(q.questionId))) continue;
                if (!q.showCondition.IsMet()) continue;
                result.Add(q);
            }

            // Normal sorular: önce yüksek öncelik, en fazla maxCount tane (OrderBy kararlıdır, eşitse Inspector sırası korunur)
            List<DialogueQuestion> normal = result.Where(q => !q.IsRisky)
                                                  .OrderByDescending(q => q.priority)
                                                  .Take(maxCount)
                                                  .ToList();

            // Riskli seçenekler (örn. Murat'a "[Baskı yap]") sınırdan bağımsız her zaman en altta görünür (GDD 5.6)
            normal.AddRange(result.Where(q => q.IsRisky));
            return normal;
        }

        public static List<DialogueQuestion> GetEncounterOptions(DialogueEncounter encounter)
        {
            List<DialogueQuestion> result = new List<DialogueQuestion>();
            foreach (DialogueQuestion q in encounter.options)
            {
                if (q != null && q.showCondition.IsMet()) result.Add(q);
            }
            return result;
        }
    }
}
