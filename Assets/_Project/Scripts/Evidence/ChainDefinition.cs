using UnityEngine;

namespace TheLastGuest.Evidence
{
    // Kanıt zinciri: listedeki kanıtların hepsi toplanınca zincir tamamlanır (GDD 5.1).
    [CreateAssetMenu(fileName = "CH_New", menuName = "The Last Guest/Evidence Chain")]
    public class ChainDefinition : ScriptableObject
    {
        public string chainId = "A";
        public string displayName = "Zincir A – Motif";
        public string[] evidenceIds;
        [Tooltip("Tamamlanınca yazılacak hikâye bayrağı (örn. motiveChainCompleted)")]
        public string completedFlag;
    }
}
