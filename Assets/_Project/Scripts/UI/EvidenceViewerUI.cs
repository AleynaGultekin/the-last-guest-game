using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Kanıt toplanınca içeriğini (resim + yazı) tam ekran bir kâğıt panelde gösterir.
    // Arayüzü kendisi kurar: sahnede herhangi bir objeye (örn. GameManager) eklemek yeterli.
    // Açıkken oyun durur (GameState.Dialogue), E / Boşluk / Sol tık / Esc ile kapanır.
    // Diyalog sırasında toplanan kanıtlar sıraya girer, oyuna dönülünce gösterilir.
    public class EvidenceViewerUI : MonoBehaviour
    {
        [SerializeField] private Color paperColor = new Color(0.93f, 0.89f, 0.80f, 1f);
        [SerializeField] private Color inkColor = new Color(0.16f, 0.12f, 0.09f, 1f);
        [SerializeField] private float inputDelay = 0.3f;   // kanıtı alan E basışı paneli hemen kapatmasın

        private readonly Queue<EvidenceData> queue = new Queue<EvidenceData>();
        private GameObject root;
        private Image picture;
        private LayoutElement pictureLayout;
        private TMP_Text title;
        private TMP_Text body;
        private bool open;
        private static EvidenceViewerUI inst;
        /// <summary>Kanıt paneli açıkken ya da açılmayı beklerken true (iç ses bunu bekler).</summary>
        public static bool IsBlocking => inst != null && (inst.open || inst.queue.Count > 0);
        private bool subscribed;
        private float openedAt;

        private void Awake() { inst = this; }

        private void Start()
        {
            Build();
            TrySubscribe();
        }

        private void OnDestroy()
        {
            if (inst == this) inst = null;
            if (subscribed && EvidenceManager.Instance != null)
                EvidenceManager.Instance.OnEvidenceCollected -= HandleEvidence;
        }

        private void TrySubscribe()
        {
            if (subscribed || EvidenceManager.Instance == null) return;
            EvidenceManager.Instance.OnEvidenceCollected += HandleEvidence;
            subscribed = true;
        }

        private void HandleEvidence(EvidenceData evidence)
        {
            if (evidence != null) queue.Enqueue(evidence);
        }

        private void Update()
        {
            TrySubscribe();
            GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Playing;

            if (!open)
            {
                if (queue.Count > 0 && state == GameState.Playing) Show(queue.Dequeue());
                return;
            }

            if (Time.unscaledTime - openedAt < inputDelay) return;
            bool close =
                (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame ||
                                              Keyboard.current.spaceKey.wasPressedThisFrame ||
                                              Keyboard.current.escapeKey.wasPressedThisFrame ||
                                              Keyboard.current.enterKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (close) Hide();
        }

        private void Show(EvidenceData e)
        {
            title.text = string.IsNullOrEmpty(e.displayName) ? "Kanıt" : e.displayName;
            body.text = string.IsNullOrEmpty(e.description) ? "" : e.description;
            bool hasImage = e.image != null;
            picture.sprite = e.image;
            picture.gameObject.SetActive(hasImage);
            root.SetActive(true);
            open = true;
            openedAt = Time.unscaledTime;
            if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.Dialogue);
        }

        private void Hide()
        {
            root.SetActive(false);
            open = false;
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Dialogue)
                GameManager.Instance.SetState(GameState.Playing);
        }

        // ---------- Arayüzü koddan kur ----------
        private void Build()
        {
            root = new GameObject("EvidenceViewerCanvas");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Karartma
            Image dim = NewImage("Dim", root.transform, new Color(0f, 0f, 0f, 0.75f));
            Stretch(dim.rectTransform, Vector2.zero, Vector2.one);

            // Kâğıt panel: üstte resim, altta başlık ve yazı
            Image paper = NewImage("Paper", root.transform, paperColor);
            RectTransform pr = paper.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(1200, 800);
            var col = paper.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(40, 40, 28, 64);
            col.spacing = 14;
            col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = true;
            col.childForceExpandHeight = false;

            title = NewText("Title", paper.transform, 40, FontStyles.Bold);
            title.alignment = TextAlignmentOptions.Center;

            // Resim (varsa): kalan dikey alanı doldurur, oranı korunur
            picture = NewImage("Picture", paper.transform, Color.white);
            picture.preserveAspect = true;
            pictureLayout = picture.gameObject.AddComponent<LayoutElement>();
            pictureLayout.minHeight = 460;
            pictureLayout.flexibleHeight = 1;

            body = NewText("Body", paper.transform, 28, FontStyles.Normal);
            body.alignment = TextAlignmentOptions.Center;

            // Kapatma ipucu
            TMP_Text hint = NewText("Hint", paper.transform, 22, FontStyles.Italic);
            hint.GetComponent<LayoutElement>().ignoreLayout = true;
            hint.alignment = TextAlignmentOptions.Bottom;
            hint.text = "E / Boşluk / Tıkla – Kapat";
            hint.color = new Color(inkColor.r, inkColor.g, inkColor.b, 0.6f);
            Stretch(hint.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f));
            hint.rectTransform.sizeDelta = new Vector2(0, 60);
            hint.rectTransform.anchoredPosition = new Vector2(0, 20);
            hint.rectTransform.pivot = new Vector2(0.5f, 0f);

            root.SetActive(false);
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        private TMP_Text NewText(string name, Transform parent, float size, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = inkColor;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.alignment = TextAlignmentOptions.TopLeft;
            go.AddComponent<LayoutElement>();
            return t;
        }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
