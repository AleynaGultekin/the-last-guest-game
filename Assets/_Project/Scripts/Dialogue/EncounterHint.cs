using System.Collections;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.UI;

namespace TheLastGuest.Dialogue
{
    // Oyuncu bir konuşmada takıldıysa (örn. Nermin anahtarı vermedi) konuşma bitince iç sesle ipucu verir.
    // Sahnede boş bir objeye eklenir. Tetik bayraklarından biri bu konuşmada set edildiyse
    // ve gereken kanıt yoksa, konuşma kapanınca iç ses satırları gösterilir.
    public class EncounterHint : MonoBehaviour
    {
        [Tooltip("Bunlardan biri set edilince ipucu sıraya girer (örn. asked:Q_NERMIN_KEY, asked:OPT_NERMIN_LEAVE)")]
        [SerializeField] private string[] triggerFlags =
        {
            "asked:Q_NERMIN_KEY", "asked:OPT_NERMIN_LEAVE", "asked:OPT_NERMIN_SUSPECT", "asked:OPT_NERMIN_THREAT"
        };
        [Tooltip("Bu kanıt varsa ipucu gösterilmez (Ayşe'nin ifadesi)")]
        [SerializeField] private string requiredEvidence = "D2";
        [Tooltip("Bu bayrak varsa ipucu gösterilmez (anahtar zaten alındı)")]
        [SerializeField] private string skipIfFlag = "hasStudyKey";

        [SerializeField] private string speaker = "İç ses";
        [SerializeField, TextArea(1, 3)] private string[] lines =
        {
            "Nermin anahtarı öylece vermeyecek… Onu ikna edecek bir şeye ihtiyacım var.",
            "Acaba bu gece çalışma odasının yakınlarında birini gören oldu mu?",
        };
        [SerializeField] private float secondsPerLine = 4.5f;
        [SerializeField] private bool showOnlyOnce = true;

        private bool pending, shown;

        private void Start()
        {
            StoryFlags.Instance.OnFlagSet += HandleFlag;
            DialogueManager.Instance.OnConversationEnded += HandleEnded;
        }

        private void OnDestroy()
        {
            if (StoryFlags.Instance != null) StoryFlags.Instance.OnFlagSet -= HandleFlag;
            if (DialogueManager.Instance != null) DialogueManager.Instance.OnConversationEnded -= HandleEnded;
        }

        private void HandleFlag(string flag)
        {
            if (shown && showOnlyOnce) return;
            foreach (string t in triggerFlags)
                if (t == flag) { pending = true; return; }
        }

        private void HandleEnded(string _)
        {
            if (!pending) return;
            pending = false;
            if (EvidenceManager.Instance != null && EvidenceManager.Instance.HasEvidence(requiredEvidence)) return;
            if (!string.IsNullOrEmpty(skipIfFlag) && StoryFlags.Instance.Has(skipIfFlag)) return;
            shown = true;
            StartCoroutine(ShowLines());
        }

        private IEnumerator ShowLines()
        {
            yield return new WaitForSecondsRealtime(0.4f);   // diyalog paneli kapansın
            if (SubtitleUI.Instance == null) yield break;
            foreach (string line in lines)
                SubtitleUI.Instance.Show(speaker, line, secondsPerLine);
        }
    }
}
