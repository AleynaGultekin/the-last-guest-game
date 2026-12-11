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

        public event Action<ChainDefinition> OnChainCompleted;   // Kanıt Günlüğü / HUD dinleyebilir

        private void Start()
        {
            EvidenceManager.Instance.OnEvidenceCollected += HandleEvidenceCollected;
        }

        private void OnDestroy()
        {
            if (EvidenceManager.Instance != null)
                EvidenceManager.Instance.OnEvidenceCollected -= HandleEvidenceCollected;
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
