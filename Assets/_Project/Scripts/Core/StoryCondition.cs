using System;
using UnityEngine;
using TheLastGuest.Evidence;

namespace TheLastGuest.Core
{
    // "Bu soru / seçenek / alan ne zaman açık?" sorusunun cevabı.
    // Boş bırakılan her alan "şart yok" demektir. Tüm dolu şartlar aynı anda sağlanmalıdır.
    [Serializable]
    public class StoryCondition
    {
        [Tooltip("0 = alt sınır yok")]
        [Range(0, 5)] public int minChapter;
        [Tooltip("0 = üst sınır yok")]
        [Range(0, 5)] public int maxChapter;

        [Tooltip("Bunların HEPSİ olmalı")]
        public string[] requiredFlags = new string[0];
        [Tooltip("Bunlardan EN AZ BİRİ olmalı (boşsa şart yok)")]
        public string[] requiredAnyFlags = new string[0];
        [Tooltip("Bunların HİÇBİRİ olmamalı")]
        public string[] forbiddenFlags = new string[0];

        [Tooltip("Bu kanıtların HEPSİ toplanmış olmalı (evidenceId)")]
        public string[] requiredEvidence = new string[0];
        [Tooltip("Bu kanıtlardan EN AZ BİRİ toplanmış olmalı (boşsa şart yok)")]
        public string[] requiredAnyEvidence = new string[0];

        public bool IsMet()
        {
            int chapter = ChapterManager.Instance != null ? ChapterManager.Instance.CurrentChapter : 1;
            if (minChapter > 0 && chapter < minChapter) return false;
            if (maxChapter > 0 && chapter > maxChapter) return false;

            foreach (string flag in requiredFlags)
                if (!HasFlag(flag)) return false;

            foreach (string flag in forbiddenFlags)
                if (HasFlag(flag)) return false;

            foreach (string id in requiredEvidence)
                if (!HasEvidence(id)) return false;

            if (requiredAnyFlags.Length > 0 && !Array.Exists(requiredAnyFlags, HasFlag)) return false;
            if (requiredAnyEvidence.Length > 0 && !Array.Exists(requiredAnyEvidence, HasEvidence)) return false;

            return true;
        }

        private static bool HasFlag(string flag)
        {
            return StoryFlags.Instance != null && StoryFlags.Instance.Has(flag);
        }

        private static bool HasEvidence(string evidenceId)
        {
            return EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence(evidenceId);
        }
    }
}
