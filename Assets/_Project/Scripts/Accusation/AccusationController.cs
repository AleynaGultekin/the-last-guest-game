using System;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.NPC;

namespace TheLastGuest.Accusation
{
    // Suçlama kuralı (GDD 5.3): şüpheli + motif kanıtı + fırsat kanıtı.
    // Doğru: Murat + (K1, K3 veya D1) + (K2, D2 veya D3). Yanlış şüpheli veya yanlış kanıt → Yanlış suçlama Game Over.
    // Zincirler tamamlanmadan da suçlanabilir; risk oyuncunun.
    public class AccusationController : MonoBehaviour
    {
        public static AccusationController Instance { get; private set; }

        [Header("Şüpheliler (sırayla ekranda görünür)")]
        [SerializeField] private NPCProfile[] suspects;
        [SerializeField] private string culpritId = "murat";

        [Header("Kabul edilen kanıtlar (evidenceId)")]
        [SerializeField] private string[] validMotiveIds = { "K1", "K3", "D1" };
        [SerializeField] private string[] validOpportunityIds = { "K2", "D2", "D3" };

        [Header("Sonuç")]
        [SerializeField] private FailOutcome wrongAccusationOutcome;

        public const string AccusedCulpritFlag = "accusedCulprit";

        public NPCProfile[] Suspects => suspects;

        public event Action OnAccusationStarted;     // AccusationUI dinler
        public event Action OnCorrectAccusation;     // Yüzleşme (M5-3) dinleyecek

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Begin()
        {
            if (GameManager.Instance.State != GameState.Playing) return;
            GameManager.Instance.SetState(GameState.Accusation);
            OnAccusationStarted?.Invoke();
        }

        public void Cancel()
        {
            if (GameManager.Instance.State == GameState.Accusation)
                GameManager.Instance.SetState(GameState.Playing);
        }

        public static bool IsCorrect(string suspectId, string motiveId, string opportunityId,
                                     string culpritId, string[] motiveIds, string[] opportunityIds)
        {
            return suspectId == culpritId
                && Array.IndexOf(motiveIds, motiveId) >= 0
                && Array.IndexOf(opportunityIds, opportunityId) >= 0;
        }

        public void Submit(NPCProfile suspect, EvidenceData motive, EvidenceData opportunity)
        {
            bool correct = suspect != null && motive != null && opportunity != null
                && IsCorrect(suspect.npcId, motive.evidenceId, opportunity.evidenceId,
                             culpritId, validMotiveIds, validOpportunityIds);

            Debug.Log($"[Suçlama] {suspect?.displayName} + {motive?.evidenceId} + {opportunity?.evidenceId} → {(correct ? "DOĞRU" : "YANLIŞ")}");

            if (correct)
            {
                StoryFlags.Instance.Set(AccusedCulpritFlag);
                OnCorrectAccusation?.Invoke();
            }
            else
            {
                GameOverController.Instance.TriggerGameOver(wrongAccusationOutcome);
            }
        }
    }
}
