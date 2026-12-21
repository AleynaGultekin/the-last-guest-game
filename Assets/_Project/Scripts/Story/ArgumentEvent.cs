using System.Collections;
using TMPro;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.UI;

namespace TheLastGuest.Story
{
    // Bölüm 2 özel sahnesi (GDD 4.4): çalışma odasının kapısında tartışma duyulur, sonra kapıya ayak sesleri yaklaşır.
    // Oyuncu escapeSeconds içinde tehlike alanından çıkmalı ya da saklanmalı.
    // Kaçarsa bayrak yazılır (salona dönünce Bölüm 3 başlar). Kaçamazsa FO_ArgumentCaught Game Over'ı.
    // Bu kısım NPC değil, senaryo olayıdır: kapının arkasındaki kişi görünmez.
    [RequireComponent(typeof(Collider))]
    public class ArgumentEvent : MonoBehaviour, IResettable
    {
        [SerializeField] private StoryCondition condition = new StoryCondition();

        [Header("Tartışma (altyazı)")]
        [SerializeField] private SpokenLine[] argumentLines;
        [SerializeField] private AudioSource voices;      // İsteğe bağlı: boğuk konuşma (3D, kapının arkasında)
        [SerializeField] private AudioSource thud;        // İsteğe bağlı: "bir gürültü"
        [SerializeField] private float silenceSeconds = 1.5f;

        [Header("Kaçış")]
        [SerializeField] private SpokenLine innerVoice;
        [SerializeField] private AudioSource footsteps;   // İsteğe bağlı: kapıya yaklaşan adımlar (3D)
        [SerializeField] private Collider dangerZone;     // Bu alanda kalırsan görülürsün
        [SerializeField] private float escapeSeconds = 8f;
        [SerializeField] private TMP_Text countdownLabel; // İsteğe bağlı
        [SerializeField] private float playerCenterHeight = 0.9f;

        [Header("Sonuç")]
        [SerializeField] private string[] setFlagsOnEscape = { "heardStudyArgument" };
        [SerializeField] private FailOutcome caughtOutcome;   // FO_ArgumentCaught

        private Transform player;
        private bool done;
        private Coroutine running;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (done || running != null || !other.CompareTag("Player") || !condition.IsMet()) return;
            running = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            Debug.Log("[Tartışma] Başladı");
            if (voices != null) voices.Play();
            foreach (SpokenLine line in argumentLines)
            {
                SubtitleUI.Instance?.Show(line.speaker, line.text, line.seconds);
                yield return new WaitUntil(() => SubtitleUI.Instance == null || !SubtitleUI.Instance.IsBusy);
            }
            if (voices != null) voices.Stop();
            if (thud != null) thud.Play();
            yield return new WaitForSeconds(silenceSeconds);

            // Ayak sesleri: kaç!
            if (footsteps != null) footsteps.Play();
            if (innerVoice != null && !string.IsNullOrEmpty(innerVoice.text))
                SubtitleUI.Instance?.Show(innerVoice.speaker, innerVoice.text, innerVoice.seconds);
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(true);

            for (float t = escapeSeconds; t > 0f; t -= Time.deltaTime)
            {
                if (countdownLabel != null) countdownLabel.text = Mathf.CeilToInt(t).ToString();
                yield return null;
            }
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
            if (footsteps != null) footsteps.Stop();

            bool hidden = CaptureSystem.Instance != null && CaptureSystem.Instance.IsPlayerHidden;
            bool inDanger = player != null && dangerZone != null &&
                            dangerZone.bounds.Contains(player.position + Vector3.up * playerCenterHeight);
            running = null;

            if (inDanger && !hidden)
            {
                Debug.Log("[Tartışma] Yakalandın");
                GameOverController.Instance?.TriggerGameOver(caughtOutcome);
                yield break;
            }

            Debug.Log("[Tartışma] Kaçtın");
            foreach (string flag in setFlagsOnEscape) StoryFlags.Instance.Set(flag);
            done = true;
        }

        // Game Over'dan sonra olay tekrar oynayabilsin
        public void ResetToCheckpoint()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            if (voices != null) voices.Stop();
            if (footsteps != null) footsteps.Stop();
            if (countdownLabel != null) countdownLabel.gameObject.SetActive(false);
        }
    }
}
