using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastGuest.UI
{
    // Ekranın altında altyazı: iç ses ve kulak misafiri olunan konuşmalar (GDD 4.3, 4.4).
    // Satırlar sıraya girer; her biri kendi süresi kadar kalır. Unscaled time kullanır.
    public class SubtitleUI : MonoBehaviour
    {
        public static SubtitleUI Instance { get; private set; }

        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float fadeSeconds = 0.25f;
        [Header("Okuma")]
        [SerializeField] private bool waitForKey = true;        // satır, F'ye basılana kadar kalır
        [SerializeField] private float maxWaitSeconds = 25f;    // F'ye basılmazsa en fazla bu kadar bekler
        [SerializeField] private float secondsPerChar = 0.06f;  // waitForKey kapalıyken okuma süresi
        [SerializeField] private string continueHint = "  <size=70%><color=#BBBBBB>[F] devam</color></size>";

        private readonly Queue<(string speaker, string text, float seconds)> queue = new Queue<(string, string, float)>();
        private Coroutine running;

        // Sırada ya da ekranda satır var mı? Konuşma scriptleri bir sonraki satırı göndermeden önce bunu bekler.
        public bool IsBusy => running != null || queue.Count > 0;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            panel.alpha = 0f;
        }

        public void Show(string speaker, string text, float seconds)
        {
            queue.Enqueue((speaker, text, seconds));
            if (running == null) running = StartCoroutine(Play());
        }

        public void ClearAll()
        {
            queue.Clear();
            if (running != null) StopCoroutine(running);
            running = null;
            panel.alpha = 0f;
        }

        private IEnumerator Play()
        {
            while (queue.Count > 0)
            {
                // Kanıt paneli / davetiye açıkken iç sesi beklet; kapanınca göster
                yield return null;
                while (EvidenceViewerUI.IsBlocking || IntroLetterUI.IsBlocking || ObjectiveUI.BannerBusy) yield return null;
                var (speaker, text, seconds) = queue.Dequeue();
                string line = string.IsNullOrEmpty(speaker) ? text : $"<color=#E8C46A>{speaker}:</color> {text}";
                label.text = waitForKey ? line + continueHint : line;
                yield return Fade(0f, 1f);
                if (waitForKey)
                {
                    float minShow = 0.4f;   // yanlışlıkla art arda basmayı önle
                    for (float t = 0f; t < maxWaitSeconds; t += Time.unscaledDeltaTime)
                    {
                        if (t > minShow && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) break;
                        yield return null;
                    }
                }
                else
                {
                    float readTime = Mathf.Max(seconds, 1.5f + text.Length * secondsPerChar);
                    yield return new WaitForSecondsRealtime(readTime);
                }
                yield return Fade(1f, 0f);
            }
            running = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                panel.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
                yield return null;
            }
            panel.alpha = to;
        }
    }
}
