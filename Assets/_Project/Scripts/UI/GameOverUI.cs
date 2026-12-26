using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Game Over ekranı: kısa bir kararma, başlık, açıklama, "Tekrar dene" ve "Ana menü".
    // Görünüm kodla kurulur (diğer panellerle aynı tarz: koyu ceviz, ince pirinç çerçeve, krem yazı).
    // Sahnedeki eski panel gizlenir; buton işlevleri aynı.
    public class GameOverUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir, silinmesine gerek yok)")]
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private float fadeSeconds = 1.2f;

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private string kickerText = "DOSYA KAPANDI";
        [SerializeField] private Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        [SerializeField] private Color bgSecond = new Color32(0x30, 0x22, 0x1B, 0xFF);
        [SerializeField] private Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        [SerializeField] private Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        [SerializeField] private Color textSecond = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private GameObject root;
        private CanvasGroup group;
        private TMP_Text title, message;
        private Button retry, menu;

        private void Awake()
        {
            if (panel != null)
            {
                panel.alpha = 0f;
                panel.interactable = false;
                panel.blocksRaycasts = false;
            }
            Build();
            Hide();
        }

        private void Start()
        {
            GameOverController.Instance.OnGameOver += Show;
            GameOverController.Instance.OnRetry += Hide;
            retry.onClick.AddListener(GameOverController.Instance.RetryFromCheckpoint);
            menu.onClick.AddListener(GameOverController.Instance.GoToMainMenu);
        }

        private void OnDestroy()
        {
            if (GameOverController.Instance == null) return;
            GameOverController.Instance.OnGameOver -= Show;
            GameOverController.Instance.OnRetry -= Hide;
        }

        private void Show(FailOutcome outcome)
        {
            if (panel != null) panel.gameObject.SetActive(false);
            title.text = outcome != null ? outcome.title : "Yakalandın";
            message.text = outcome != null ? outcome.message : "";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            root.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(FadeIn());
        }

        private void Hide()
        {
            StopAllCoroutines();
            if (group == null) return;
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            root.SetActive(false);
        }

        // Yakalanma anındaki ekran geçişi (GDD 8.1). timeScale 0 olduğu için unscaled time.
        private IEnumerator FadeIn()
        {
            group.interactable = false;
            group.blocksRaycasts = true;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / fadeSeconds;
                group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                yield return null;
            }
            group.interactable = true;
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("GameOverCanvasStyled", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            group = root.AddComponent<CanvasGroup>();

            // Arka plan: koyu, hafif kızıl-kahve kararma
            Stretch(NewImage("Dim", root.transform, new Color(0.06f, 0.025f, 0.02f, 0.82f)).rectTransform);

            // Ortadaki kart
            Image border = NewImage("CardBorder", root.transform, new Color(gold.r, gold.g, gold.b, 0.8f));
            border.raycastTarget = true;
            var br = border.rectTransform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(980, 440);
            Image card = NewImage("Card", border.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.97f));
            Inset(card.rectTransform, 2);
            Frame(card.transform, 12, new Color(gold.r, gold.g, gold.b, 0.35f), 1);
            Corners(card.transform, 12);

            TMP_Text kicker = NewText("Kicker", card.transform, 20, FontStyles.Normal, gold, headingFont);
            kicker.text = kickerText;
            kicker.characterSpacing = 12;
            Place(kicker.rectTransform, -56, 30);

            title = NewText("Title", card.transform, 64, FontStyles.Normal, cream, headingFont);
            title.characterSpacing = 2;
            Place(title.rectTransform, -96, 80);

            Image line = NewImage("Divider", card.transform, new Color(gold.r, gold.g, gold.b, 0.6f));
            var lr = line.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 1);
            lr.sizeDelta = new Vector2(320, 1);
            lr.anchoredPosition = new Vector2(0, -196);
            Diamond(card.transform, new Vector2(0, -196));

            message = NewText("Message", card.transform, 28, FontStyles.Italic, textSecond, bodyFont);
            message.lineSpacing = 6;
            var mr = message.rectTransform;
            mr.anchorMin = new Vector2(0, 1); mr.anchorMax = new Vector2(1, 1);
            mr.pivot = new Vector2(0.5f, 1);
            mr.sizeDelta = new Vector2(-140, 90);
            mr.anchoredPosition = new Vector2(0, -218);

            retry = StyledButton(card.transform, "TEKRAR DENE", new Vector2(-150, 70), true);
            menu = StyledButton(card.transform, "ANA MENÜ", new Vector2(150, 70), false);
        }

        private Button StyledButton(Transform parent, string label, Vector2 pos, bool primary)
        {
            var go = new GameObject(label, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0);
            r.sizeDelta = new Vector2(260, 62);
            r.anchoredPosition = pos;
            var borderImg = go.AddComponent<Image>();
            borderImg.color = primary ? gold : new Color(gold.r, gold.g, gold.b, 0.6f);
            Image fill = NewImage("Fill", go.transform, primary ? new Color(0.24f, 0.17f, 0.12f, 1f) : bgSecond);
            Inset(fill.rectTransform, 1.5f);
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = fill;
            var c = btn.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.5f, 1.35f, 1.05f, 1f);   // hafif altın parıltı
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.85f, 0.82f, 0.78f, 1f);
            c.colorMultiplier = 1.6f;
            c.fadeDuration = 0.12f;
            btn.colors = c;
            TMP_Text t = NewText("Label", go.transform, 22, FontStyles.Normal, cream, headingFont);
            t.text = label;
            t.characterSpacing = 8;
            Stretch(t.rectTransform);
            return btn;
        }

        private static void Place(RectTransform r, float y, float height)
        {
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
            r.pivot = new Vector2(0.5f, 1);
            r.sizeDelta = new Vector2(-80, height);
            r.anchoredPosition = new Vector2(0, y + height * 0f);
        }

        private void Frame(Transform parent, float inset, Color color, float thickness)
        {
            void Edge(Vector2 min, Vector2 max, Vector2 size, Vector2 pos)
            {
                Image e = NewImage("FrameLine", parent, color);
                var r = e.rectTransform;
                r.anchorMin = min; r.anchorMax = max;
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = size;
                r.anchoredPosition = pos;
            }
            Edge(new Vector2(0, 1), new Vector2(1, 1), new Vector2(-inset * 2, thickness), new Vector2(0, -inset));
            Edge(new Vector2(0, 0), new Vector2(1, 0), new Vector2(-inset * 2, thickness), new Vector2(0, inset));
            Edge(new Vector2(0, 0), new Vector2(0, 1), new Vector2(thickness, -inset * 2), new Vector2(inset, 0));
            Edge(new Vector2(1, 0), new Vector2(1, 1), new Vector2(thickness, -inset * 2), new Vector2(-inset, 0));
        }

        private void Corners(Transform parent, float inset)
        {
            Color c = new Color(gold.r, gold.g, gold.b, 0.85f);
            Vector2[] anchors = { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0), new Vector2(1, 1) };
            foreach (Vector2 a in anchors)
            {
                float sx = a.x == 0 ? 1 : -1, sy = a.y == 0 ? 1 : -1;
                Vector2 b = new Vector2(sx * (inset + 5), sy * (inset + 5));
                Bar(parent, a, b + new Vector2(sx * 18, 0), new Vector2(36, 2), c);
                Bar(parent, a, b + new Vector2(0, sy * 18), new Vector2(2, 36), c);
                Bar(parent, a, b + new Vector2(sx * 8, sy * 8), new Vector2(4, 4), c, 45f);
            }
        }

        private void Diamond(Transform parent, Vector2 pos)
        {
            Bar(parent, new Vector2(0.5f, 1), pos, new Vector2(9, 9), gold, 45f);
            Bar(parent, new Vector2(0.5f, 1), pos, new Vector2(4, 4), bgMain, 45f);
        }

        private void Bar(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color, float rot = 0f)
        {
            Image img = NewImage("Ornament", parent, color);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0, 0, rot);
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

        private static TMP_Text NewText(string name, Transform parent, float size, FontStyles style, Color color, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.font = font != null ? font : TMP_Settings.defaultFontAsset;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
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
