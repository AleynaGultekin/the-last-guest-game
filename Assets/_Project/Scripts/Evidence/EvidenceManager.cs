using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastGuest.Evidence
{
    public class EvidenceManager : MonoBehaviour
    {
        public static EvidenceManager Instance { get; private set; }

        public event Action<EvidenceData> OnEvidenceCollected;

        private readonly List<EvidenceData> collected = new List<EvidenceData>();
        public IReadOnlyList<EvidenceData> Collected => collected;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public bool HasEvidence(string evidenceId)
        {
            return collected.Exists(e => e.evidenceId == evidenceId);
        }

        public void Collect(EvidenceData evidence)
        {
            if (evidence == null || HasEvidence(evidence.evidenceId)) return;
            collected.Add(evidence);
            Debug.Log($"Kanıt toplandı: {evidence.displayName}");
            OnEvidenceCollected?.Invoke(evidence);
        }
    }
}