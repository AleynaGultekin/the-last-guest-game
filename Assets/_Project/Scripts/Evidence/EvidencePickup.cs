using UnityEngine;
using TheLastGuest.Interaction;

namespace TheLastGuest.Evidence
{
    // Sahnedeki kanıt objesine eklenir. E'ye basınca toplanır ve kaybolur.
    public class EvidencePickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private EvidenceData evidence;

        public string GetPromptText() => $"E – Al: {evidence.displayName}";

        public void Interact(GameObject interactor)
        {
            EvidenceManager.Instance.Collect(evidence);
            gameObject.SetActive(false);
        }
    }
}