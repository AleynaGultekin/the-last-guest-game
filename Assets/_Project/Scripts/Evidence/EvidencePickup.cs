using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Interaction;
using TheLastGuest.Story;
using TheLastGuest.UI;

namespace TheLastGuest.Evidence
{
    // Sahnedeki kanıt objesine eklenir. E'ye basınca toplanır.
    // Koşul doluysa (örn. K1 çekmecesi K2'deki anahtarı ister) sağlanana kadar kilitli kalır.
    // Ceset gibi kaybolmaması gereken kanıtlarda Hide On Collect kapatılır; toplanınca etkileşim biter.
    public class EvidencePickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private EvidenceData evidence;

        [Header("Kilit (boşsa her zaman alınabilir)")]
        [SerializeField] private StoryCondition condition = new StoryCondition();
        [SerializeField] private string lockedPrompt = "Kilitli";

        [Header("Toplanınca")]
        [SerializeField] private bool hideOnCollect = true;
        [SerializeField] private string[] setFlagsOnCollect = new string[0];
        [SerializeField] private SpokenLine innerVoice;     // İsteğe bağlı, örn. "Demek buradaydın..."
        [SerializeField] private AudioSource collectSound;  // İsteğe bağlı

        private bool collected;

        public string GetPromptText()
        {
            if (collected) return "";
            return condition.IsMet() ? $"E – İncele: {evidence.displayName}" : lockedPrompt;
        }

        public void Interact(GameObject interactor)
        {
            if (collected || !condition.IsMet()) return;
            collected = true;

            EvidenceManager.Instance.Collect(evidence);
            foreach (string flag in setFlagsOnCollect) StoryFlags.Instance.Set(flag);
            if (innerVoice != null && !string.IsNullOrEmpty(innerVoice.text))
                SubtitleUI.Instance?.Show(innerVoice.speaker, innerVoice.text, innerVoice.seconds);
            if (collectSound != null) collectSound.Play();

            if (hideOnCollect) gameObject.SetActive(false);
            else gameObject.layer = 0;   // Default layer: artık bakınca "E" çıkmaz
        }
    }
}
