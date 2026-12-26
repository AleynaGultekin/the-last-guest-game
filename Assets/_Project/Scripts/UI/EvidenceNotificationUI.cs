using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Kanıt toplanınca veya zincir tamamlanınca ekranın üstünde kısa bir bildirim (GDD 5.1).
    // Event ile çalışır; art arda gelen bildirimler sıraya girer.
    // Görünüm kodla kurulur (diğer panellerle aynı tarz: koyu ceviz plaka, ince pirinç çerçeve).
    public class EvidenceNotificationUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir)")]
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text label;

        [SerializeField] private EvidenceChainTracker chainTracker;
        [SerializeField] private float showSeconds = 2.5f;
        [SerializeField] private float fadeSeconds = 0.3f;
        [SerializeField] private AudioSource paperSound;   // İsteğe bağlı: kâğıt sesi

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        [SerializeField] private Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        [SerializeField] private Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);

        private readonly Queue<(string kicker, string text, bool chain)> queue = new Queue<(string, string, bool)>();
        private bool showing;

        private CanvasGroup group;
        private RectTransform plate;
        private TMP_Text kickerText, nameText;
        private Image border;

        private void Start()
        {
            if (panel != null) { panel.alpha = 0f; panel.blocksRaycasts = false; }
            Build();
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
            Enqueue("YENİ KANIT", evidence.displayName, false);
        }

        private void HandleChain(ChainDefinition chain)
        {
            Enqueue("ZİNCİR TAMAMLANDI", chain.displayName, true);
        }

        private void Enqueue(string kicker, string text, bool chain)
        {
            queue.Enqueue((kicker, text, chain));
            if (!showing) StartCoroutine(ShowQueue());
        }

        // Diyalogda timeScale 0 olduğundan (D1–D3 diyalogda gelir) unscaled time kullanılır
        private IEnumerator ShowQueue()
        {
            showing = true;
            while (queue.Count > 0)
            {
                var (kicker, text, chain) = queue.Dequeue();
                kickerText.text = kicker;
                nameText.text = text;
                // Zincir tamamlanınca çerçeve biraz daha parlak
                border.color = new Color(gold.r, gold.g, gold.b, chain ? 1f : 0.75f);
                // Genişliği metne göre ayarla
                float w = Mathf.Clamp(text.Length * 15f + 140f, 420f, 1100f);
                plate.sizeDelta = new Vector2(w, plate.sizeDelta.y);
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
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                group.alpha = Mathf.Lerp(from, to, k);
                // Hafif aşağı kayarak belirsin
                plate.anchoredPosition = new Vector2(0, Mathf.Lerp(-70f, -84f, from < to ? k : 1f - k));
                yield return null;
            }
            group.alpha = to;
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            var root = new GameObject("EvidenceNotificationCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 260;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            border = NewImage("Border", root.transform, gold);
            plate = border.rectTransform;
            plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 1f);
            plate.pivot = new Vector2(0.5f, 1f);
            plate.sizeDelta = new Vector2(560, 92);
            plate.anchoredPosition = new Vector2(0, -84);

            Image bg = NewImage("Bg", plate, new Color(bgMain.r, bgMain.g, bgMain.b, 0.96f));
            Inset(bg.rectTransform, 1.5f);

            // İç ince çizgi ve yanlarda küçük elmaslar
            Image inner = NewImage("Inner", bg.transform, new Color(gold.r, gold.g, gold.b, 0.3f));
            Inset(inner.rectTransform, 6);
            Image innerBg = NewImage("InnerBg", inner.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 1f));
            Inset(innerBg.rectTransform, 1);
            Diamond(bg.transform, new Vector2(0, 0.5f), new Vector2(6, 0));
            Diamond(bg.transform, new Vector2(1, 0.5f), new Vector2(-6, 0));

            kickerText = NewText("Kicker", bg.transform, 16, gold, headingFont);
            kickerText.characterSpacing = 12;
            var kr = kickerText.rectTransform;
            kr.anchorMin = new Vector2(0, 1); kr.anchorMax = new Vector2(1, 1);
            kr.pivot = new Vector2(0.5f, 1);
            kr.sizeDelta = new Vector2(0, 26);
            kr.anchoredPosition = new Vector2(0, -14);

            nameText = NewText("Name", bg.transform, 28, cream, bodyFont);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            var nr = nameText.rectTransform;
            nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(1, 0);
            nr.pivot = new Vector2(0.5f, 0);
            nr.sizeDelta = new Vector2(-60, 44);
            nr.anchoredPosition = new Vector2(0, 12);
        }

        private void Diamond(Transform parent, Vector2 anchor, Vector2 pos)
        {
            Image d = NewImage("Diamond", parent, gold);
            var r = d.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = new Vector2(8, 8);
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text NewText(string name, Transform parent, float size, Color color, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font != null ? font : TMP_Settings.defaultFontAsset;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static void Inset(RectTransform rt, float px)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(px, px);
            rt.offsetMax = new Vector2(-px, -px);
        }
    }
}
