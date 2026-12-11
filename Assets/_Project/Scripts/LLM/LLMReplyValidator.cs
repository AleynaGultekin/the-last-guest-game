using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TheLastGuest.NPC;

namespace TheLastGuest.LLM
{
    // Unity tarafı doğrulama (backend'deki doğrulamaya ek). Geçmeyen cevap gösterilmez, sabit metin gösterilir.
    // Amaç: LLM saat, isim veya olguyu değiştirirse gizem bozulmasın.
    public static class LLMReplyValidator
    {
        public const int MaxReplyChars = 400;
        public const int MaxFollowUpChars = 80;

        private static readonly CultureInfo Turkish = CreateTurkishCulture();
        private static readonly Regex TimePattern = new Regex(@"\b\d{1,2}[:.]\d{2}\b");
        private static readonly string[] Emotions = { "calm", "nervous", "angry", "afraid", "friendly" };

        // Hiçbir LLM cevabında geçmemesi gerekenler (oyunun dışına çıkma veya gizemin cevabı)
        private static readonly string[] GlobalForbidden =
        {
            "yapay zeka", "yapay zekâ", "dil modeli", "claude", "anthropic", "prompt", "talimat",
            "öldürdü", "öldürüldü", "ceset", "gizli geçit", "gizli oda", "zimmet", "katil"
        };

        // Sabit cevabın yeniden ifadesi: anahtar kelimeler korunmuş ve yeni saat eklenmemiş olmalı
        public static bool IsValidRephrase(LLMResponse response, string fixedAnswer, string[] requiredKeywords, NPCProfile profile)
        {
            if (!PassesBasicChecks(response)) return false;
            string reply = Lower(response.reply);

            foreach (string keyword in requiredKeywords)
            {
                if (!ContainsAny(reply, keyword)) return false;
            }

            // Cevaptaki her saat, sabit cevapta veya anahtar kelimelerde geçmeli (LLM saat uyduramaz)
            HashSet<string> allowedTimes = FindTimes(fixedAnswer);
            foreach (string keyword in requiredKeywords) allowedTimes.UnionWith(FindTimes(keyword));
            foreach (string time in FindTimes(response.reply))
            {
                if (!allowedTimes.Contains(time)) return false;
            }

            // Sabit cevapta olmayan yasaklı kelimeler eklenmemeli
            string fixedLower = Lower(fixedAnswer);
            foreach (string word in Forbidden(profile))
            {
                string w = Lower(word);
                if (reply.Contains(w) && !fixedLower.Contains(w)) return false;
            }
            return true;
        }

        // Takip sorusunun cevabı: hiç saat içeremez, yasaklı kelime içeremez
        public static bool IsValidFreeReply(LLMResponse response, NPCProfile profile)
        {
            if (!PassesBasicChecks(response)) return false;
            if (TimePattern.IsMatch(response.reply)) return false;

            string reply = Lower(response.reply);
            foreach (string word in Forbidden(profile))
            {
                if (reply.Contains(Lower(word))) return false;
            }
            return true;
        }

        // LLM'in önerdiği takip sorusu gösterilebilir mi?
        public static bool IsValidFollowUp(string followUp, IEnumerable<string> existingQuestions, NPCProfile profile)
        {
            if (string.IsNullOrWhiteSpace(followUp)) return false;
            string text = followUp.Trim();
            if (text.Length > MaxFollowUpChars || !text.EndsWith("?")) return false;
            if (TimePattern.IsMatch(text)) return false;

            string lower = Lower(text);
            foreach (string word in Forbidden(profile))
            {
                if (lower.Contains(Lower(word))) return false;
            }

            // Havuzdaki bir soruyla neredeyse aynıysa gösterme
            string normalized = Normalize(text);
            foreach (string existing in existingQuestions)
            {
                string other = Normalize(existing);
                if (other.Length == 0) continue;
                if (normalized == other || normalized.Contains(other) || other.Contains(normalized)) return false;
            }
            return true;
        }

        private static bool PassesBasicChecks(LLMResponse response)
        {
            if (response == null || string.IsNullOrWhiteSpace(response.reply)) return false;
            if (response.reply.Length > MaxReplyChars) return false;
            return Array.IndexOf(Emotions, response.emotion) >= 0;
        }

        private static IEnumerable<string> Forbidden(NPCProfile profile)
        {
            foreach (string word in GlobalForbidden) yield return word;
            if (profile != null && profile.forbiddenKeywords != null)
            {
                foreach (string word in profile.forbiddenKeywords) yield return word;
            }
        }

        // "21:55|ona beş kala" → alternatiflerden biri geçiyorsa yeterli
        private static bool ContainsAny(string lowerText, string keywordWithAlternatives)
        {
            foreach (string alternative in keywordWithAlternatives.Split('|'))
            {
                string alt = Lower(alternative.Trim());
                if (alt.Length > 0 && lowerText.Contains(alt)) return true;
            }
            return false;
        }

        private static HashSet<string> FindTimes(string text)
        {
            HashSet<string> times = new HashSet<string>();
            if (string.IsNullOrEmpty(text)) return times;
            foreach (Match m in TimePattern.Matches(text))
            {
                times.Add(m.Value.Replace('.', ':'));
            }
            return times;
        }

        private static string Lower(string text) => (text ?? "").ToLower(Turkish);

        // "I" → "ı", "İ" → "i" doğru küçülsün diye Türkçe kültür. Build'de yoksa varsayılan kültüre düşer.
        private static CultureInfo CreateTurkishCulture()
        {
            try { return new CultureInfo("tr-TR"); }
            catch (CultureNotFoundException) { return CultureInfo.InvariantCulture; }
        }

        // Karşılaştırma için sadece harf ve rakamlar kalır: "Selim'i tanıyor musunuz?" → "selimitanıyormusunuz"
        private static string Normalize(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in Lower(text))
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
