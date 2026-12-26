using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Ekranın altında altyazı: iç ses ve kulak misafiri olunan konuşmalar (GDD 4.3, 4.4).
    // Satırlar sıraya girer; her biri kendi süresi kadar kalır. Unscaled time kullanır.
    // Görünüm kodla kurulur (suçlama/diyalog panelleriyle aynı tarz). Sahnedeki eski panel gizlenir.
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
        [SerializeField] private string continueHint = "";   // eski alan, kullanılmıyor

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        [SerializeField] private Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        [SerializeField] private Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        [SerializeField] private Color textSecond = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private CanvasGroup group;
        private TMP_Text speakerText, lineText, hintText;

        private readonly Queue<(string speaker, string text, float seconds)> queue = new Queue<(string, string, float)>();
        private Coroutine running;

        // Sırada ya da ekranda satır var mı? Konuşma scriptleri bir sonraki satırı göndermeden önce bunu bekler.
        public bool IsBusy => running != null || queue.Count > 0;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (panel != null) { panel.alpha = 0f; panel.blocksRaycasts = false; }
            Build();
            group.alpha = 0f;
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
            group.alpha = 0f;
        }

        private IEnumerator Play()
        {
            while (queue.Count > 0)
            {
                // Kanıt paneli / davetiye açıkken iç sesi beklet; kapanınca göster
                yield return null;
                while (EvidenceViewerUI.IsBlocking || IntroLetterUI.IsBlocking || ObjectiveUI.BannerBusy) yield return null;
                var (speaker, text, seconds) = queue.Dequeue();
                bool hasSpeaker = !string.IsNullOrEmpty(speaker);
                speakerText.gameObject.SetActive(hasSpeaker);
                speakerText.text = hasSpeaker ? speaker.ToUpperInvariant() : "";
                bool inner = hasSpeaker && speaker.ToLowerInvariant().Contains("iç ses");
                lineText.fontStyle = inner ? FontStyles.Italic : FontStyles.Normal;
                lineText.text = inner ? $"“{text}”" : text;
                hintText.gameObject.SetActive(waitForKey);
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
                group.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
                yield return null;
            }
            group.alpha = to;
        }

        // ---------- Görünüm ----------

        private void Build()
        {
            var root = new GameObject("SubtitleCanvasStyled", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Ortada, altta; yüksekliği metne göre büyüyen koyu şerit
            var box = new GameObject("Box", typeof(RectTransform));
            box.transform.SetParent(root.transform, false);
            var br = (RectTransform)box.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f);
            br.pivot = new Vector2(0.5f, 0f);
            br.anchoredPosition = new Vector2(0, 70);
            var bg = box.AddComponent<Image>();
            bg.color = new Color(bgMain.r, bgMain.g, bgMain.b, 0.88f);
            bg.raycastTarget = false;
            var v = box.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(56, 56, 22, 22);
            v.spacing = 8;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var fit = box.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            br.sizeDelta = new Vector2(1100, 0);

            // Üstte ve altta ince altın çizgiler, ortalarında küçük elmas
            GoldLine(box.transform, 1f);
            GoldLine(box.transform, 0f);

            speakerText = Text(box.transform, 20, gold, headingFont);
            speakerText.characterSpacing = 10;

            lineText = Text(box.transform, 30, cream, bodyFont);
            lineText.lineSpacing = 6;

            hintText = Text(box.transform, 18, textSecond, bodyFont);
            hintText.text = "» F";
            hintText.alignment = TextAlignmentOptions.Right;
        }

        private TMP_Text Text(Transform parent, float size, Color color, TMP_FontAsset font)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font != null ? font : TMP_Settings.defaultFontAsset;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        private void GoldLine(Transform parent, float anchorY)
        {
            var go = new GameObject("GoldLine", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            var img = go.AddComponent<Image>();
            img.color = new Color(gold.r, gold.g, gold.b, 0.7f);
            img.raycastTarget = false;
            var r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(0.08f, anchorY); r.anchorMax = new Vector2(0.92f, anchorY);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(0, 1);
            r.anchoredPosition = Vector2.zero;

            var d = new GameObject("Diamond", typeof(RectTransform));
            d.transform.SetParent(parent, false);
            d.AddComponent<LayoutElement>().ignoreLayout = true;
            var di = d.AddComponent<Image>();
            di.color = gold;
            di.raycastTarget = false;
            var dr = (RectTransform)d.transform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, anchorY);
            dr.sizeDelta = new Vector2(7, 7);
            dr.localRotation = Quaternion.Euler(0, 0, 45);
        }
    }
}
