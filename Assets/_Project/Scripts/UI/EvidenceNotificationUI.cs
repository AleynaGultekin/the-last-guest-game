using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Kanıt toplanınca veya zincir tamamlanınca ekranda kısa bir bildirim (GDD 5.1).
    // Event ile çalışır; art arda gelen bildirimler sıraya girer.
    public class EvidenceNotificationUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private EvidenceChainTracker chainTracker;
        [SerializeField] private float showSeconds = 2.5f;
        [SerializeField] private float fadeSeconds = 0.3f;
        [SerializeField] private AudioSource paperSound;   // İsteğe bağlı: kâğıt sesi

        private readonly Queue<string> queue = new Queue<string>();
        private bool showing;

        private void Start()
        {
            panel.alpha = 0f;
            EvidenceManager.Instance.OnEvidenceCollected += HandleEvidence;
            if (chainTracker != null) chainTracker.OnChainCompleted += HandleChain;
        }

        private void OnDestroy()
        {
            if (EvidenceManager.Instance != null) EvidenceManager.Instance.OnEvidenceCollected -= HandleEvidence;
            if (chainTracker != null) chainTracker.OnChainCompleted -= HandleChain;
        }

        private void HandleEvidence(EvidenceData evidence)
        {
            Enqueue($"Kanıt bulundu: <b>{evidence.displayName}</b>");
        }

        private void HandleChain(ChainDefinition chain)
        {
            Enqueue($"<color=#E8C46A>{chain.displayName} tamamlandı</color>");
        }

        private void Enqueue(string message)
        {
            queue.Enqueue(message);
            if (!showing) StartCoroutine(ShowQueue());
        }

        // Diyalogda timeScale 0 olduğundan (D1–D3 diyalogda gelir) unscaled time kullanılır
        private IEnumerator ShowQueue()
        {
            showing = true;
            while (queue.Count > 0)
            {
                label.text = queue.Dequeue();
                if (paperSound != null) paperSound.Play();

                yield return Fade(0f, 1f);
                yield return new WaitForSecondsRealtime(showSeconds);
                yield return Fade(1f, 0f);
            }
            showing = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / fadeSeconds;
                panel.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
        }
    }
}
