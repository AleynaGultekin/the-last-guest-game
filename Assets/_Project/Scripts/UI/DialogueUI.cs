using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.NPC;

namespace TheLastGuest.UI
{
    // Alt diyalog paneli: portre, isim, daktilo efektli metin, 1–9 tuşlu seçenekler, yükleniyor göstergesi.
    // Sadece gösterir; kuralları DialogueManager uygular. Diyalogda Time.timeScale = 0 olduğu için unscaled time.
    // Görünüm kodla kurulur (suçlama paneliyle aynı tarz: koyu ceviz/deri, ince pirinç çerçeve, arşiv kartı seçenekler).
    // Seçenekler panelin içinde, konuşma metninin altında durur; panel seçenek sayısına göre büyür.
    // Sahnedeki eski panel gizlenir; Inspector alanları geriye dönük uyumluluk için duruyor.
    public class DialogueUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir, silinmesine gerek yok)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text lineLabel;
        [SerializeField] private GameObject loadingIndicator;
        [SerializeField] private Transform optionsContainer;
        [SerializeField] private DialogueOptionButton optionPrefab;

        [Header("Daktilo")]
        [SerializeField] private float charactersPerSecond = 45f;
        [SerializeField] private bool waitAfterLine = true;   // satır bitince oyuncu basana kadar bekle
        [SerializeField] private string continueHint = "";    // eski alan, kullanılmıyor

        [Header("Yazı tipleri (isteğe bağlı: Cinzel gibi bir TMP Font Asset)")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        [Header("Renkler")]
        [SerializeField] private Color bgMain = Hex("#211713");
        [SerializeField] private Color bgSecond = Hex("#30221B");
        [SerializeField] private Color cardBg = Hex("#3A2A20");
        [SerializeField] private Color gold = Hex("#B3945D");
        [SerializeField] private Color cream = Hex("#E4D5B8");
        [SerializeField] private Color textSecond = Hex("#A99A83");

        private const float BasePanelHeight = 260f;
        private const float CardSpacing = 6f;

        private readonly List<GameObject> spawnedOptions = new List<GameObject>();
        private Action<int> onOptionChosen;

        // Serbest soru kutusu (Sinem, S21)
        private Action<string> onFreeText;
        private GameObject freeCard;
        private TMP_InputField freeInput;

        // Yeni arayüz
        private GameObject root;
        private Image portraitImg;
        private GameObject portraitFrame;
        private TMP_Text nameText, lineText, loadingText;
        private RectTransform panelRect, textArea, lineRect, nameRect, optionsBox;
        private string hint;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (loadingIndicator != null) loadingIndicator.SetActive(false);
            hint = $"  <size=70%><color=#{ColorUtility.ToHtmlStringRGB(textSecond)}>» Boşluk / F / Tık</color></size>";
            Build();
        }

        public void Open(NPCProfile profile)
        {
            if (panel != null) panel.SetActive(false);
            root.SetActive(true);
            nameText.text = profile.displayName.ToUpperInvariant();
            lineText.text = "";

            bool hasPortrait = profile.portrait != null;
            portraitFrame.SetActive(hasPortrait);
            portraitImg.sprite = profile.portrait;
            textArea.offsetMin = new Vector2(hasPortrait ? 250 : 56, textArea.offsetMin.y);
            ClearOptions();
        }

        public void Close()
        {
            ClearOptions();
            SetLoading(false);
            root.SetActive(false);
        }

        public void SetLoading(bool isLoading)
        {
            loadingText.gameObject.SetActive(isLoading);
            if (isLoading) lineText.text = "";
        }

        // Metni harf harf yazar. Boşluk, F veya sol tık ile tamamı hemen gösterilir.
        public IEnumerator TypeLine(string text)
        {
            lineText.text = text;
            lineText.maxVisibleCharacters = 0;
            lineText.ForceMeshUpdate();
            int total = lineText.textInfo.characterCount;

            yield return null;   // Seçeneği seçen tıklama bu metni atlatmasın

            float shown = 0f;
            while (lineText.maxVisibleCharacters < total)
            {
                if (SkipPressed()) break;
                shown += charactersPerSecond * Time.unscaledDeltaTime;
                lineText.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                yield return null;
            }
            lineText.maxVisibleCharacters = total;

            if (!waitAfterLine) yield break;
            yield return null;   // metni tamamlatan basış bekleme adımını geçmesin
            lineText.text = text + hint;
            lineText.maxVisibleCharacters = 99999;
            while (!SkipPressed()) yield return null;
            lineText.text = text;
        }

        public void ShowOptions(List<string> labels, Action<int> onChosen)
        {
            ClearOptions();
            onOptionChosen = onChosen;
            for (int i = 0; i < labels.Count; i++)
            {
                int index = i;   // Lambda için kopya
                spawnedOptions.Add(OptionCard(i + 1, labels[i], () => Choose(index)));
            }
            optionsBox.gameObject.SetActive(labels.Count > 0);
            FitPanel();
        }

        public void ClearOptions()
        {
            foreach (GameObject go in spawnedOptions)
            {
                if (go != null) Destroy(go);
            }
            spawnedOptions.Clear();
            onOptionChosen = null;
            onFreeText = null;
            if (freeCard != null) Destroy(freeCard);
            freeCard = null;
            freeInput = null;
            if (optionsBox != null)
            {
                optionsBox.gameObject.SetActive(false);
                FitPanel();
            }
        }

        // Seçenek sayısına göre paneli büyütür: konuşma metni üstte, kartlar altta
        private void FitPanel()
        {
            float optionsHeight = 0f;
            foreach (GameObject go in spawnedOptions)
            {
                if (go == null) continue;
                optionsHeight += go.GetComponent<LayoutElement>().minHeight + CardSpacing;
            }
            if (freeCard != null) optionsHeight += freeCard.GetComponent<LayoutElement>().minHeight + CardSpacing;
            bool hasOptions = optionsHeight > 0f;
            // Soru solda, cevaplar sağda: panel yalnızca cevaplar sığmazsa büyür
            float height = hasOptions ? Mathf.Max(BasePanelHeight, optionsHeight + 26f + 26f + 4f) : BasePanelHeight;
            panelRect.sizeDelta = new Vector2(0, height);
            lineRect.anchorMax = new Vector2(hasOptions ? 0.46f : 1f, 1f);
            nameRect.anchorMax = new Vector2(hasOptions ? 0.46f : 1f, 1f);
        }

        private void Update()
        {
            if (freeInput != null && freeInput.isFocused) return;   // S21: yazı yazılırken kısayollar kapalı
            if (onOptionChosen == null || Keyboard.current == null) return;

            // 1–9 tuşları seçenekleri seçer
            for (int i = 0; i < spawnedOptions.Count && i < 9; i++)
            {
                if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame)
                {
                    Choose(i);
                    return;
                }
            }
        }

        private void Choose(int index)
        {
            Action<int> callback = onOptionChosen;
            onOptionChosen = null;   // Aynı anda iki seçim olmasın
            callback?.Invoke(index);
        }

        // ---------- Serbest soru kutusu (Sinem, S21) ----------

        // Seçenek kartlarının altına yazı kutusu ekler. Oyuncu yazıp Enter'a basınca metin onSubmit ile geri döner.
        public void ShowFreeInput(Action<string> onSubmit)
        {
            onFreeText = onSubmit;

            freeCard = new GameObject("FreeQuestion", typeof(RectTransform));
            freeCard.SetActive(false);   // InputField'ın alanları dolmadan çalışmasın
            freeCard.transform.SetParent(optionsBox, false);
            freeCard.AddComponent<LayoutElement>().minHeight = 52f;

            Image bg = NewImage("Bg", freeCard.transform, cardBg);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);

            var area = new GameObject("TextArea", typeof(RectTransform), typeof(RectMask2D));
            area.transform.SetParent(freeCard.transform, false);
            var ar = (RectTransform)area.transform;
            Stretch(ar);
            ar.offsetMin = new Vector2(16, 6); ar.offsetMax = new Vector2(-16, -6);

            TMP_Text placeholder = NewText("Placeholder", area.transform, 22, FontStyles.Italic, textSecond, bodyFont);
            placeholder.text = "Kendi sorunu yaz ve Enter'a bas...";
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(placeholder.rectTransform);

            TMP_Text typed = NewText("Text", area.transform, 22, FontStyles.Normal, cream, bodyFont);
            typed.alignment = TextAlignmentOptions.MidlineLeft;
            Stretch(typed.rectTransform);

            freeInput = freeCard.AddComponent<TMP_InputField>();
            freeInput.textViewport = ar;
            freeInput.textComponent = typed;
            freeInput.placeholder = placeholder;
            freeInput.targetGraphic = bg;
            freeInput.lineType = TMP_InputField.LineType.SingleLine;   // Enter = gönder
            freeInput.characterLimit = 120;
            freeInput.onSubmit.AddListener(SubmitFree);

            freeCard.SetActive(true);
            FitPanel();
        }

        private void SubmitFree(string text)
        {
            text = text.Trim();
            if (text.Length == 0) return;   // boş soru gönderilmez
            Action<string> callback = onFreeText;
            onFreeText = null;
            onOptionChosen = null;          // aynı anda hem seçenek hem yazı olmasın
            callback?.Invoke(text);
        }

        private static bool SkipPressed()
        {
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool f = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            return space || click || f;
        }

        // ---------- Seçenek kartı (arşiv kartı) ----------

        private GameObject OptionCard(int number, string text, Action onClick)
        {
            var card = new GameObject($"Option_{number}", typeof(RectTransform));
            card.transform.SetParent(optionsBox, false);
            var le = card.AddComponent<LayoutElement>();
            // Uzun seçenekler iki-üç satıra insin: yaklaşık satır sayısına göre yükseklik
            int lines = Mathf.Max(1, Mathf.CeilToInt(text.Length / 44f));
            le.minHeight = Mathf.Max(46f, 18f + lines * 28f);

            Image bg = NewImage("Bg", card.transform, cardBg);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);

            Image tab = NewImage("Tab", card.transform, new Color(gold.r, gold.g, gold.b, 0.55f));
            var tr = tab.rectTransform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1);
            tr.pivot = new Vector2(0, 0.5f);
            tr.sizeDelta = new Vector2(4, 0);

            Image edge = NewImage("Edge", card.transform, new Color(0, 0, 0, 0.45f));
            var er = edge.rectTransform;
            er.anchorMin = new Vector2(0, 0); er.anchorMax = new Vector2(1, 0);
            er.pivot = new Vector2(0.5f, 0);
            er.sizeDelta = new Vector2(0, 2);

            TMP_Text num = NewText("Number", card.transform, 20, FontStyles.Normal, gold, headingFont);
            num.text = number.ToString();
            num.alignment = TextAlignmentOptions.Midline;
            var nr = num.rectTransform;
            nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(0, 1);
            nr.pivot = new Vector2(0, 0.5f);
            nr.sizeDelta = new Vector2(44, 0);
            nr.anchoredPosition = new Vector2(12, 0);

            TMP_Text label = NewText("Label", card.transform, 22, FontStyles.Normal, cream, bodyFont);
            label.text = text;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.margin = new Vector4(0, 6, 0, 6);
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(64, 0); lr.offsetMax = new Vector2(-16, 0);

            var btn = card.AddComponent<Button>();
            btn.targetGraphic = bg;
            var c = btn.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.25f, 1.2f, 1.12f, 1f);
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.85f, 0.82f, 0.78f, 1f);
            c.colorMultiplier = 1.3f;
            c.fadeDuration = 0.12f;
            btn.colors = c;
            btn.onClick.AddListener(() => onClick());
            return card;
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            // Bağımsız (en üst düzey) Canvas: iç içe Canvas ölçeklenmez ve 100x100'e sıkışır
            root = new GameObject("DialogueCanvasStyled", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            // Alt panel
            Image outer = NewImage("PanelBorder", root.transform, new Color(gold.r, gold.g, gold.b, 0.75f));
            panelRect = outer.rectTransform;
            panelRect.anchorMin = new Vector2(0.12f, 0); panelRect.anchorMax = new Vector2(0.88f, 0);
            panelRect.pivot = new Vector2(0.5f, 0);
            panelRect.sizeDelta = new Vector2(0, BasePanelHeight);
            panelRect.anchoredPosition = new Vector2(0, 36);
            outer.raycastTarget = true;

            Image bg = NewImage("PanelBg", outer.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.96f));
            Inset(bg.rectTransform, 2);
            Image leather = NewImage("Leather", bg.transform, new Color(1f, 0.92f, 0.8f, 0.05f));
            leather.sprite = NoiseSprite();
            leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);
            Image vig = NewImage("Vignette", bg.transform, new Color(0, 0, 0, 0.5f));
            vig.sprite = VignetteSprite();
            Stretch(vig.rectTransform);
            Frame(bg.transform, 10, new Color(gold.r, gold.g, gold.b, 0.35f), 1);
            Corners(bg.transform, 10);

            // Portre (varsa): ince altın çerçeveli, üstte
            portraitFrame = new GameObject("PortraitFrame", typeof(RectTransform));
            portraitFrame.transform.SetParent(bg.transform, false);
            var pfr = (RectTransform)portraitFrame.transform;
            pfr.anchorMin = pfr.anchorMax = new Vector2(0, 1);
            pfr.pivot = new Vector2(0, 1);
            pfr.sizeDelta = new Vector2(170, 190);
            pfr.anchoredPosition = new Vector2(44, -34);
            portraitFrame.AddComponent<Image>().color = gold;
            Image pBg = NewImage("PortraitBg", portraitFrame.transform, bgSecond);
            Inset(pBg.rectTransform, 2);
            portraitImg = NewImage("Portrait", portraitFrame.transform, Color.white);
            portraitImg.preserveAspect = true;
            Inset(portraitImg.rectTransform, 6);

            // Metin alanı
            var ta = new GameObject("TextArea", typeof(RectTransform));
            ta.transform.SetParent(bg.transform, false);
            textArea = (RectTransform)ta.transform;
            textArea.anchorMin = Vector2.zero; textArea.anchorMax = Vector2.one;
            textArea.offsetMin = new Vector2(250, 26); textArea.offsetMax = new Vector2(-56, -26);

            nameText = NewText("Name", ta.transform, 24, FontStyles.Normal, gold, headingFont);
            nameText.characterSpacing = 10;
            nameText.alignment = TextAlignmentOptions.TopLeft;
            nameRect = nameText.rectTransform;
            nameRect.anchorMin = new Vector2(0, 1); nameRect.anchorMax = new Vector2(1, 1);
            nameRect.pivot = new Vector2(0, 1);
            nameRect.sizeDelta = new Vector2(0, 34);

            Image line = NewImage("NameLine", ta.transform, new Color(gold.r, gold.g, gold.b, 0.5f));
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0, 1); lr.anchorMax = new Vector2(0, 1);
            lr.pivot = new Vector2(0, 0.5f);
            lr.sizeDelta = new Vector2(220, 1);
            lr.anchoredPosition = new Vector2(0, -42);

            lineText = NewText("Line", ta.transform, 28, FontStyles.Normal, cream, bodyFont);
            lineText.alignment = TextAlignmentOptions.TopLeft;
            lineText.lineSpacing = 8;
            lineRect = lineText.rectTransform;
            lineRect.anchorMin = Vector2.zero; lineRect.anchorMax = Vector2.one;
            lineRect.offsetMin = Vector2.zero; lineRect.offsetMax = new Vector2(0, -58);

            loadingText = NewText("Loading", ta.transform, 40, FontStyles.Normal, gold, headingFont);
            loadingText.text = "…";
            loadingText.alignment = TextAlignmentOptions.TopLeft;
            var lor = loadingText.rectTransform;
            lor.anchorMin = Vector2.zero; lor.anchorMax = Vector2.one;
            lor.offsetMin = Vector2.zero; lor.offsetMax = new Vector2(0, -52);
            loadingText.gameObject.SetActive(false);

            // Seçenekler: panelin sağ yarısında, sorunun yanında
            var ob = new GameObject("Options", typeof(RectTransform));
            ob.transform.SetParent(ta.transform, false);
            optionsBox = (RectTransform)ob.transform;
            optionsBox.anchorMin = new Vector2(0.5f, 0); optionsBox.anchorMax = new Vector2(1, 1);
            optionsBox.offsetMin = optionsBox.offsetMax = Vector2.zero;
            var vl = ob.AddComponent<VerticalLayoutGroup>();
            vl.spacing = CardSpacing;
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            Image sep = NewImage("Separator", ob.transform, new Color(gold.r, gold.g, gold.b, 0.35f));
            sep.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sr = sep.rectTransform;
            sr.anchorMin = new Vector2(0, 0.05f); sr.anchorMax = new Vector2(0, 0.95f);
            sr.pivot = new Vector2(0.5f, 0.5f);
            sr.sizeDelta = new Vector2(1, 0);
            sr.anchoredPosition = new Vector2(-24, 0);
            ob.SetActive(false);

            root.SetActive(false);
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
                Bar(parent, a, b + new Vector2(sx * 16, 0), new Vector2(32, 2), c);
                Bar(parent, a, b + new Vector2(0, sy * 16), new Vector2(2, 32), c);
                Bar(parent, a, b + new Vector2(sx * 8, sy * 8), new Vector2(4, 4), c, 45f);
            }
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

        // ---------- Yardımcılar ----------

        private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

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

        private static Sprite noise, vignette;

        private static Sprite NoiseSprite()
        {
            if (noise != null) return noise;
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var rnd = new System.Random(7);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float p = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.3f
                              + (float)rnd.NextDouble() * 0.1f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, p));
                }
            tex.Apply();
            noise = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            return noise;
        }

        private static Sprite VignetteSprite()
        {
            if (vignette != null) return vignette;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                    float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.5f) / 0.8f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            vignette = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
            return vignette;
        }
    }
}
