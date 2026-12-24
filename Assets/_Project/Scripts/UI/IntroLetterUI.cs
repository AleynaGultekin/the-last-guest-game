using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Oyun başında davet mektubunu tam ekran gösterir. Arayüzünü kendisi kurar:
    // sahnede herhangi bir objeye (örn. GameManager) eklemek yeterli. Yazılar Inspector'dan değiştirilir.
    // Açıkken oyun durur; E / Boşluk / Enter / Sol tık ile kapanır. Bir oturumda yalnızca bir kez gösterilir.
    public class IntroLetterUI : MonoBehaviour
    {
        [Header("İçerik")]
        [SerializeField] private string heading = "Davetiye";
        [TextArea(6, 20)]
        [SerializeField] private string letterText =
            "Sayın Misafirimiz,\n\n" +
            "Bu akşam malikanemde vereceğim küçük davete sizi de aramızda görmekten onur duyarım. " +
            "Eski dostlar, yeni yüzler, iyi müzik ve unutulmaz bir gece sizi bekliyor.\n\n" +
            "Lütfen bu mektubu kapıdaki görevliye gösteriniz.\n\n" +
            "Saygılarımla,\nSelim";
        [SerializeField] private Sprite paperImage;            // isteğe bağlı: eski kâğıt dokusu
        [SerializeField] private float delayBeforeShow = 0.5f;

        [Header("Görünüm")]
        [SerializeField] private Color paperColor = new Color(0.94f, 0.90f, 0.80f, 1f);
        [SerializeField] private Color inkColor = new Color(0.18f, 0.12f, 0.08f, 1f);

        private static bool shownThisSession;
        /// <summary>Davetiye henüz gösterilmediyse ya da açıksa true (iç ses bunu bekler).</summary>
        public static bool IsBlocking { get; private set; }
        private GameObject root;
        private bool open;
        private float openedAt;
        private float startedAt;

        private void Start()
        {
            startedAt = Time.unscaledTime;
            IsBlocking = !shownThisSession;
            Build();
        }

        private void Update()
        {
            if (!open)
            {
                if (shownThisSession) return;
                if (Time.unscaledTime - startedAt < delayBeforeShow) return;
                if (GameManager.Instance != null && GameManager.Instance.State != GameState.Playing) return;
                Show();
                return;
            }

            if (Time.unscaledTime - openedAt < 0.4f) return;
            bool close =
                (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame ||
                                              Keyboard.current.spaceKey.wasPressedThisFrame ||
                                              Keyboard.current.enterKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (close) Hide();
        }

        private void Show()
        {
            shownThisSession = true;
            open = true;
            openedAt = Time.unscaledTime;
            root.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Dialogue);
        }

        private void OnDestroy() { IsBlocking = false; }

        private void Hide()
        {
            open = false;
            IsBlocking = false;
            root.SetActive(false);
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Dialogue)
                GameManager.Instance.SetState(GameState.Playing);
        }

        private void Build()
        {
            root = new GameObject("IntroLetterCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Image dim = NewImage("Dim", root.transform, new Color(0f, 0f, 0f, 0.85f));
            Fill(dim.rectTransform);

            Image paper = NewImage("Paper", root.transform, paperImage != null ? Color.white : paperColor);
            paper.sprite = paperImage;
            RectTransform pr = paper.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(900, 980);

            TMP_Text title = NewText("Heading", paper.transform, 52, FontStyles.Bold | FontStyles.Italic, TextAlignmentOptions.Top);
            title.text = heading;
            Place(title.rectTransform, new Vector2(70, -60), new Vector2(-70, -60), 80, true);

            TMP_Text body = NewText("Body", paper.transform, 32, FontStyles.Italic, TextAlignmentOptions.TopLeft);
            body.text = letterText;
            body.lineSpacing = 12;
            RectTransform br = body.rectTransform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one;
            br.offsetMin = new Vector2(80, 110); br.offsetMax = new Vector2(-80, -170);

            TMP_Text hint = NewText("Hint", paper.transform, 22, FontStyles.Normal, TextAlignmentOptions.Bottom);
            hint.text = "E / Boşluk / Tıkla – Devam";
            hint.color = new Color(inkColor.r, inkColor.g, inkColor.b, 0.55f);
            Place(hint.rectTransform, new Vector2(70, 40), new Vector2(-70, 40), 50, false);

            root.SetActive(false);
        }

        private static Image NewImage(string name, Transform parent, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            return img;
        }

        private TMP_Text NewText(string name, Transform parent, float size, FontStyles style, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = inkColor;
            t.alignment = align;
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        private static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Üste ya da alta yapışık, yatayda kenarlardan boşluklu şerit
        private static void Place(RectTransform rt, Vector2 left, Vector2 right, float height, bool top)
        {
            float y = top ? 1f : 0f;
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(-(left.x - right.x), height);
            rt.anchoredPosition = new Vector2((left.x + right.x) / 2f, left.y);
        }
    }
}
