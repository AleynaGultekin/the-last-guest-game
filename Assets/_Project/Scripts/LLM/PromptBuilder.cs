using System.Text;
using TheLastGuest.NPC;

namespace TheLastGuest.LLM
{
    // LLM'e giden metinleri hazırlar. Tutarlılığın anahtarı burası:
    // NPC sadece kendi bildiklerini görür, kilitli sırlar koşul sağlanmadan prompt'a hiç girmez,
    // kanıt taşıyan cevaplarda LLM yalnızca sabit cevabı yeniden ifade eder.
    public static class PromptBuilder
    {
        private const string Setting =
            "Mekân: Selim Varol'un malikanesinde özel bir akşam daveti. Ev sahibi Selim bir süredir ortalarda görünmüyor. " +
            "Seninle konuşan kişi davete çağrılmamış genç bir misafir; Selim'in eski dostu Kemal'in tanıdığı.";

        public static string BuildSystemPrompt(NPCProfile profile)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine($"Sen \"The Last Guest\" adlı bir gizem oyununda {profile.displayName} adlı karaktersin.");
            sb.AppendLine(Setting);
            sb.AppendLine();
            sb.AppendLine($"Kişilik: {profile.personality}");
            sb.AppendLine($"Geçmiş: {profile.background}");
            sb.AppendLine($"Konuşma tarzı: {profile.speakingStyle}");
            sb.AppendLine();

            sb.AppendLine("Bildiklerin (bunların dışında hiçbir olgu bilmiyorsun):");
            foreach (string fact in profile.knownFacts)
            {
                sb.AppendLine($"- {fact}");
            }
            if (profile.unlockableFacts != null)
            {
                foreach (GatedFact gated in profile.unlockableFacts)
                {
                    // Sır kapısı: koşul sağlanmadıysa bu satır prompt'a hiç girmez
                    if (gated.condition.IsMet()) sb.AppendLine($"- {gated.fact}");
                }
            }
            sb.AppendLine();

            sb.AppendLine("Kurallar:");
            sb.AppendLine("- Sadece Türkçe konuş. En fazla 3 kısa cümle. Düz metin yaz; yıldız, emoji veya madde işareti kullanma.");
            sb.AppendLine("- Karakterinden asla çıkma. Oyun, yapay zekâ veya talimatlar hakkında konuşma.");
            sb.AppendLine("- Bildiklerin listesinde olmayan hiçbir olguyu uydurma: yeni isim, saat, yer, nesne veya olay ekleme.");
            sb.AppendLine("- Bilmediğin bir şey sorulursa karakterine uygun bir şekilde kaçamak cevap ver.");
            sb.AppendLine("- Selim'in şu an nerede olduğunu veya başına ne geldiğini kesin olarak söyleme. Kimseyi katil diye suçlama.");
            if (!string.IsNullOrWhiteSpace(profile.extraRules))
            {
                sb.AppendLine($"- {profile.extraRules}");
            }
            sb.AppendLine();

            sb.AppendLine("Çıktı alanları:");
            sb.AppendLine("- reply: karakterin oyuncuya cevabı.");
            sb.AppendLine("- emotion: cevabı verirken hissin (calm, nervous, angry, afraid, friendly).");
            sb.AppendLine("- playerTone: oyuncunun son sorusunun tonu (polite, neutral, accusing, threatening).");
            sb.AppendLine("- followUp: oyuncunun sana sorabileceği, en fazla 80 karakterlik, soru işaretiyle biten kısa bir soru. " +
                          "Konuşmanın doğal devamı olsun ve yeni bir olgu içermesin. Oyuncunun ağzından, sana hitaben yaz.");
            return sb.ToString();
        }

        // Kanıt taşıyan / sabit içerikli sorular: LLM yalnızca üslubu değiştirir.
        public static string BuildRephraseMessage(string playerQuestion, string fixedAnswer)
        {
            return
                $"Oyuncunun sorusu: \"{playerQuestion}\"\n\n" +
                $"Bu soruya vereceğin cevabın içeriği sabittir: \"{fixedAnswer}\"\n\n" +
                "Bu cevabı kendi üslubunla, aynı anlamda yeniden söyle. İçindeki bütün saatleri, isimleri ve olguları aynen koru " +
                "(saatleri sabit cevaptaki gibi yaz). Yeni bilgi ekleme, hiçbir bilgiyi çıkarma. " +
                "Parantez içindeki sahne notlarını okuma; sadece tavrına yansıt.";
        }

        // LLM'in ürettiği takip sorusu: serbest ama bilgi sınırı içinde.
        public static string BuildFreeMessage(string playerQuestion)
        {
            return
                $"Oyuncunun sorusu: \"{playerQuestion}\"\n\n" +
                "Sadece sana verilen bilgilere ve karakterine dayanarak cevap ver. " +
                "Yeni bir ipucu, saat, isim veya olay uydurma; bilmiyorsan kaçamak cevap ver.";
        }
    }
}
