using UnityEngine;

namespace TheLastGuest.Evidence
{
    [CreateAssetMenu(fileName = "EV_New", menuName = "The Last Guest/Evidence")]
    public class EvidenceData : ScriptableObject
    {
        public string evidenceId;            // örn. "EV_01_Letter"
        public string displayName;
        [TextArea(3, 6)] public string description;
        public Sprite image;
        public string location;
        [Range(0, 10)] public int storyRelevance;
        public string[] relatedNpcIds;       // örn. "impostor"
    }
}