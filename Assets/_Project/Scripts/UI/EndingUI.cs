using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Final ekranı. Kendi arayüzünü kodla kurar (sahnedeki eski panel kullanılmaz):
    // koyu arka plan + sıcak ışık, "Final A" etiketi, büyük başlık, altın çizgiler,
    // kapanış metni, başarım rozeti ve "Ana menü" butonu. Parçalar sırayla belirir (unscaled time).
    public class EndingUI : MonoBehaviour
    {
        [Header("Eski panel (varsa gizlenir)")]
        [SerializeField] private CanvasGroup panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private TMP_Text achievementLabel;
        [SerializeField] private Button mainMenuButton;

        [Header("Ayarlar")]
        [SerializeField] private string mainMenuScene = "MainMenu";
        [SerializeField] private string gameName = "THE LAST GUEST";
        [SerializeField] private Color gold = new Color(0.91f, 0.77f, 0.42f, 1f);
        [SerializeField] private Color textColor = new Color(0.88f, 0.85f, 0.80f, 1f);
        [SerializeField] private float stepSeconds = 0.9f;

        private CanvasGroup root;
        private CanvasGroup gTop, gTitle, gBody, gBadge, gButton;
        private TMP_Text kicker, title, body, badgeText;
        private GameObject badge;

        private void Awake()
        {
            if (panel != null)
            {
                panel.alpha = 0f;
                panel.blocksRaycasts = false;
                panel.interactable = false;
            }
            Build();
        }

        public void Show(string fullTitle, string bodyText, string achievement)
        {
            // "Final A – Gerçek" → üstte "FINAL A", büyük başlık "Gerçek"
            string top = "", main = fullTitle;
            int dash = fullTitle.IndexOf('–');
            if (dash < 0) dash = fullTitle.IndexOf('-');
            if (dash > 0)
            {
                top = fullTitle.Substring(0, dash).Trim();
                main = fullTitle.Substring(dash + 1).Trim();
            }
            kicker.text = string.IsNullOrEmpty(top) ? gameName : $"{gameName}   ·   {top.ToUpperInvariant()}";
            title.text = main;
            body.text = bodyText;
            bool hasBadge = !string.IsNullOrEmpty(achievement);
            badge.SetActive(hasBadge);
            if (hasBadge) badgeText.text = "" + achievement.Replace("Başarım:", "BAŞARIM ·").Trim();

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            root.gameObject.SetActive(true);
            StopAllCoroutines();
            StartCoroutine(Reveal());
        }

        private IEnumerator Reveal()
        {
            foreach (CanvasGroup g in new[] { gTop, gTitle, gBody, gBadge, gButton }) g.alpha = 0f;
            root.blocksRaycasts = true;
            yield return Fade(root, 0f, 1f, 1.2f);
            yield return Fade(gTop, 0f, 1f, stepSeconds * 0.6f);
            yield return Fade(gTitle, 0f, 1f, stepSeconds);
            yield return Fade(gBody, 0f, 1f, stepSeconds);
            if (badge.activeSelf) yield return Fade(gBadge, 0f, 1f, stepSeconds * 0.7f);
            yield return Fade(gButton, 0f, 1f, stepSeconds * 0.7f);
            root.interactable = true;
        }

        private static IEnumerator Fade(CanvasGroup g, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            g.alpha = to;
        }

        private void GoToMainMenu()
        {
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(mainMenuScene)) SceneManager.LoadScene(mainMenuScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            var canvasGo = new GameObject("EndingCanvas", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            root = canvasGo.AddComponent<CanvasGroup>();
            root.alpha = 0f;
            root.blocksRaycasts = false;
            root.interactable = false;

            // Arka plan: koyu zemin + ortada sıcak, yumuşak ışık
            Stretch(NewImage("Bg", canvasGo.transform, new Color(0.03f, 0.025f, 0.02f, 1f)).rectTransform);
            Image glow = NewImage("Glow", canvasGo.transform, new Color(0.55f, 0.35f, 0.15f, 0.22f));
            glow.sprite = RadialSprite();
            Stretch(glow.rectTransform);
            Image vignette = NewImage("Vignette", canvasGo.transform, new Color(0f, 0f, 0f, 0.85f));
            vignette.sprite = VignetteSprite();
            Stretch(vignette.rectTransform);

            // Orta sütun
            var col = new GameObject("Column", typeof(RectTransform));
            col.transform.SetParent(canvasGo.transform, false);
            var cr = (RectTransform)col.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(1200, 900);
            var v = col.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleCenter;
            v.spacing = 26;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            gTop = Group("Top", col.transform);
            kicker = NewText("Kicker", gTop.transform, 24, FontStyles.Normal, gold);
            kicker.characterSpacing = 12;
            Line(gTop.transform, 260);

            gTitle = Group("Title", col.transform);
            title = NewText("Title", gTitle.transform, 110, FontStyles.Bold, new Color(0.97f, 0.94f, 0.88f, 1f));
            title.characterSpacing = 4;

            gBody = Group("Body", col.transform);
            Line(gBody.transform, 120);
            body = NewText("Body", gBody.transform, 34, FontStyles.Italic, textColor);
            body.lineSpacing = 18;
            body.GetComponent<LayoutElement>().preferredWidth = 1000;

            gBadge = Group("Badge", col.transform);
            badge = new GameObject("Pill", typeof(RectTransform));
            badge.transform.SetParent(gBadge.transform, false);
            var border = badge.AddComponent<Image>();
            border.color = new Color(gold.r, gold.g, gold.b, 0.9f);
            var pillLe = badge.AddComponent<LayoutElement>();
            pillLe.preferredHeight = 64;
            pillLe.preferredWidth = 620;
            Image fill = NewImage("Fill", badge.transform, new Color(0.08f, 0.06f, 0.04f, 1f));
            Inset(fill.rectTransform, 2);
            badgeText = NewText("BadgeText", badge.transform, 26, FontStyles.Bold, gold);
            badgeText.characterSpacing = 4;
            badgeText.GetComponent<LayoutElement>().ignoreLayout = true;
            Stretch(badgeText.rectTransform);
            HorizontalCenter(gBadge.gameObject);

            gButton = Group("Button", col.transform);
            var btnGo = new GameObject("MainMenuButton", typeof(RectTransform));
            btnGo.transform.SetParent(gButton.transform, false);
            var btnBorder = btnGo.AddComponent<Image>();
            btnBorder.color = gold;
            var btnLe = btnGo.AddComponent<LayoutElement>();
            btnLe.preferredWidth = 360;
            btnLe.preferredHeight = 72;
            Image btnFill = NewImage("Fill", btnGo.transform, new Color(0.05f, 0.04f, 0.03f, 1f));
            Inset(btnFill.rectTransform, 2);
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = btnFill;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.6f, 1.4f, 1.1f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.colorMultiplier = 2f;
            btn.colors = colors;
            btn.onClick.AddListener(GoToMainMenu);
            TMP_Text btnText = NewText("Label", btnGo.transform, 28, FontStyles.Normal, gold);
            btnText.text = "ANA MENÜ";
            btnText.characterSpacing = 10;
            btnText.GetComponent<LayoutElement>().ignoreLayout = true;
            Stretch(btnText.rectTransform);
            HorizontalCenter(gButton.gameObject);
            gButton.GetComponent<LayoutElement>().minHeight = 120;

            root.gameObject.SetActive(false);
        }

        private CanvasGroup Group(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var vg = go.AddComponent<VerticalLayoutGroup>();
            vg.childAlignment = TextAnchor.MiddleCenter;
            vg.spacing = 18;
            vg.childControlWidth = vg.childControlHeight = true;
            vg.childForceExpandWidth = false;
            vg.childForceExpandHeight = false;
            go.AddComponent<LayoutElement>();
            return go.AddComponent<CanvasGroup>();
        }

        private static void HorizontalCenter(GameObject go)
        {
            var vg = go.GetComponent<VerticalLayoutGroup>();
            vg.childAlignment = TextAnchor.MiddleCenter;
        }

        private void Line(Transform parent, float width)
        {
            Image img = NewImage("Line", parent, new Color(gold.r, gold.g, gold.b, 0.6f));
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = 2;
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

        private static TMP_Text NewText(string name, Transform parent, float size, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            go.AddComponent<LayoutElement>();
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

        // Ortada parlak, kenara doğru sönen yuvarlak doku
        private static Sprite RadialSprite()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        // Ortası şeffaf, kenarları koyu doku
        private static Sprite VignetteSprite()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                    float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.75f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
