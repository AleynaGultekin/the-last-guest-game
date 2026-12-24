using System;
using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.Evidence
{
    // Her kanıt toplandığında zincirleri kontrol eder; tamamlanan zincirin bayrağını yazar.
    // Diyalog soruları bu bayraklara bakar (örn. Murat'ın "Zincir A tamam" sorusu).
    public class EvidenceChainTracker : MonoBehaviour
    {
        [SerializeField] private ChainDefinition[] chains;

        [Header("Tüm zincirler bitince")]
        [Tooltip("Tüm zincirler tamamlanınca bu bölüm başlar (0 = kapalı)")]
        [SerializeField, Range(0, 5)] private int chapterWhenAllComplete = 5;
        [Tooltip("Ancak oyuncu en az bu bölümdeyse (zincirler erken biterse bu bölüme gelince geçer)")]
        [SerializeField, Range(1, 5)] private int minChapterToAdvance = 4;

        public event Action<ChainDefinition> OnChainCompleted;   // Kanıt Günlüğü / HUD dinleyebilir

        private void Start()
        {
            EvidenceManager.Instance.OnEvidenceCollected += HandleEvidenceCollected;
            if (ChapterManager.Instance != null) ChapterManager.Instance.OnChapterChanged += HandleChapterChanged;
        }

        private void OnDestroy()
        {
            if (EvidenceManager.Instance != null)
                EvidenceManager.Instance.OnEvidenceCollected -= HandleEvidenceCollected;
            if (ChapterManager.Instance != null)
                ChapterManager.Instance.OnChapterChanged -= HandleChapterChanged;
        }

        private void HandleChapterChanged(int _) => TryAdvanceChapter();

        private void TryAdvanceChapter()
        {
            if (chapterWhenAllComplete <= 0 || ChapterManager.Instance == null) return;
            int current = ChapterManager.Instance.CurrentChapter;
            if (current < minChapterToAdvance || current >= chapterWhenAllComplete) return;
            foreach (ChainDefinition chain in chains)
                if (!StoryFlags.Instance.Has(chain.completedFlag)) return;
            ChapterManager.Instance.SetChapter(chapterWhenAllComplete);
        }

        private void HandleEvidenceCollected(EvidenceData _)
        {
            foreach (ChainDefinition chain in chains)
            {
                if (StoryFlags.Instance.Has(chain.completedFlag)) continue;
                if (!IsComplete(chain)) continue;

                StoryFlags.Instance.Set(chain.completedFlag);
                Debug.Log($"[Zincir] {chain.displayName} tamamlandı");
                OnChainCompleted?.Invoke(chain);
            }
            TryAdvanceChapter();
        }

        public bool IsComplete(ChainDefinition chain)
        {
            foreach (string id in chain.evidenceIds)
            {
                if (!EvidenceManager.Instance.HasEvidence(id)) return false;
            }
            return true;
        }
    }
}
