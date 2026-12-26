using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Sol üstte o anki görev. Bölüm değişince güncellenir ve kısa süre ekranın ortasında da görünür.
    // Bölüm yazısı kodla kurulur: koyu şerit, "BÖLÜM", parlayan altın Roma rakamı, yaldız süsler ve görev metni.
    public class ObjectiveUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text cornerLabel;
        [Header("Eski bölüm yazısı (gizlenir)")]
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private TMP_Text bannerLabel;
        [SerializeField] private float bannerSeconds = 3.5f;

        [Tooltip("Sırayla Bölüm 1..5 görevleri")]
        [SerializeField, TextArea(1, 2)] private string[] objectives =
        {
            "Malikaneye gir. Kemal'in neden çağrıldığını öğren.",
            "Kemal'i ve Selim'i bul.",
            "Selim'in nerede olduğunu öğren. Konuklarla konuş.",
            "Çalışma odasını ve kütüphaneyi araştır. İki kanıt zincirini tamamla.",
            "Suçluyu belirle. Salondaki sarkaçlı saatin önüne git.",
        };

        [Header("Görünüm")]
        [Tooltip("Tırnaklı bir yazı tipi (örn. Cinzel) atanırsa rakam ve BÖLÜM onunla yazılır")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        private static readonly Color goldHi = new Color32(0xF6, 0xE2, 0xAA, 0xFF);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color goldLo = new Color32(0x86, 0x5E, 0x2E, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        private static readonly Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);

        /// <summary>Bölüm yazısı gösterilirken ya da sırada beklerken true (iç ses bunu bekler).</summary>
        public static bool BannerBusy { get; private set; }

        private CanvasGroup group;
        private TMP_Text numeral, numeralGlow, objectiveText;
        private RectTransform numeralBox, topLeft, topRight, botLeft, botRight;

        private void OnDestroy() { BannerBusy = false; }

        private void Start()
        {
            if (bannerGroup != null) bannerGroup.alpha = 0f;
            Build();
            ChapterManager.Instance.OnChapterChanged += chapter => Set(chapter, true);
            Set(ChapterManager.Instance.CurrentChapter, true);
        }

        private void Set(int chapter, bool showBanner)
        {
            int i = Mathf.Clamp(chapter - 1, 0, objectives.Length - 1);
            cornerLabel.text = $"<b>Görev:</b> {objectives[i]}";
            if (showBanner)
            {
                StopAllCoroutines();
                BannerBusy = true;
                StartCoroutine(Banner(chapter, objectives[i]));
            }
        }

        private static string Roman(int n)
        {
            string[] r = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };
            return n >= 1 && n < r.Length ? r[n] : n.ToString();
        }

        private IEnumerator Banner(int chapter, string objective)
        {
            group.alpha = 0f;
            // Davetiye / kanıt paneli açıkken bekle, kapanınca göster
            yield return null;
            while (IntroLetterUI.IsBlocking || EvidenceViewerUI.IsBlocking) yield return null;

            numeral.text = numeralGlow.text = Roman(chapter);
            objectiveText.text = objective;

            // Belirme: şerit ve yazı açılır, rakam hafifçe küçülerek yerine oturur, çizgiler uzar
            const float inTime = 0.9f;
            for (float t = 0; t < inTime; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0, 1, t / inTime);
                Animate(k, 1f);
                yield return null;
            }
            Animate(1f, 1f);

            // Bekleme: parıltı hafifçe nabız gibi atar
            for (float t = 0; t < bannerSeconds; t += Time.unscaledDeltaTime)
            {
                numeralGlow.alpha = 0.75f + 0.25f * Mathf.Sin(t * 2.2f);
                yield return null;
            }

            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.8f;
                yield return null;
            }
            group.alpha = 0f;
            BannerBusy = false;
        }

        private void Animate(float k, float glow)
        {
            group.alpha = k;
            float s = Mathf.Lerp(1.18f, 1f, k);
            numeralBox.localScale = new Vector3(s, s, 1);
            numeralGlow.alpha = glow * k;
            float w1 = Mathf.Lerp(0, 190, k), w2 = Mathf.Lerp(0, 520, k);
            topLeft.sizeDelta = new Vector2(w1, 2); topRight.sizeDelta = new Vector2(w1, 2);
            botLeft.sizeDelta = new Vector2(w2, 3); botRight.sizeDelta = new Vector2(w2, 3);
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            var root = new GameObject("ChapterBannerCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            // Koyu şerit (kenarlara doğru kaybolur)
            // Ekranı hafifçe karart, ortada koyu kahverengi bir duvar şeridi
            Image dim = NewImage("Dim", root.transform, new Color(0, 0, 0, 0.35f));
            Stretch(dim.rectTransform);

            Image band = NewImage("Band", root.transform, new Color32(0x2A, 0x1C, 0x15, 0xFA));
            band.sprite = BandSprite();
            var br = band.rectTransform;
            br.anchorMin = new Vector2(0, 0.5f); br.anchorMax = new Vector2(1, 0.5f);
            br.sizeDelta = new Vector2(0, 470); br.anchoredPosition = new Vector2(0, -5);

            // Duvar dokusu ve üst/alt ince altın kenar
            Image grain = NewImage("Grain", band.transform, new Color(0.55f, 0.38f, 0.26f, 0.12f));
            grain.sprite = NoiseSprite(); grain.type = Image.Type.Tiled;
            Stretch(grain.rectTransform);
            for (int s = -1; s <= 1; s += 2)
            {
                Image edge = NewImage("Edge", root.transform, gold);
                edge.sprite = EdgeSprite();
                var er = edge.rectTransform;
                er.anchorMin = new Vector2(0, 0.5f); er.anchorMax = new Vector2(1, 0.5f);
                er.sizeDelta = new Vector2(0, 2); er.anchoredPosition = new Vector2(0, -5 + s * 235);
            }

            // Üst: BÖLÜM + çizgiler + yaldız noktaları
            float topY = 150;
            TMP_Text kicker = NewText("Kicker", root.transform, 30, goldHi, headingFont);
            kicker.text = "BÖLÜM";
            kicker.characterSpacing = 40;
            kicker.fontStyle = FontStyles.Bold;
            Gradient(kicker);
            Shadow(kicker);
            Place(kicker.rectTransform, new Vector2(0, topY), new Vector2(400, 44));

            topLeft = FadeLine(root.transform, new Vector2(-118, topY), true);
            topRight = FadeLine(root.transform, new Vector2(118, topY), false);
            for (int s = -1; s <= 1; s += 2)
            {
                Diamond(root.transform, new Vector2(s * 318, topY), 10, gold);
                Diamond(root.transform, new Vector2(s * 352, topY), 6, gold);
                Diamond(root.transform, new Vector2(s * 380, topY), 4, new Color(gold.r, gold.g, gold.b, 0.8f));
                Diamond(root.transform, new Vector2(s * 402, topY), 3, new Color(gold.r, gold.g, gold.b, 0.6f));
            }

            // Rakam: arkada geniş sıcak hale, yumuşak parıltı kopyası, önde altın gradyan
            var nb = new GameObject("Numeral", typeof(RectTransform));
            nb.transform.SetParent(root.transform, false);
            numeralBox = (RectTransform)nb.transform;
            Place(numeralBox, new Vector2(0, 20), new Vector2(700, 220));

            Image halo = NewImage("Halo", numeralBox, new Color(0.85f, 0.6f, 0.25f, 0.45f));
            halo.sprite = RadialSprite();
            var hr = halo.rectTransform;
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f);
            hr.sizeDelta = new Vector2(620, 360);

            numeralGlow = NewText("Glow", numeralBox, 190, new Color(1f, 0.82f, 0.45f, 1f), headingFont);
            numeralGlow.fontStyle = FontStyles.Bold;
            numeralGlow.characterSpacing = 6;
            Stretch(numeralGlow.rectTransform);
            Underlay(numeralGlow, new Color(1f, 0.72f, 0.3f, 0.9f), 0.6f, 1f, 0);

            numeral = NewText("Text", numeralBox, 190, goldHi, headingFont);
            numeral.fontStyle = FontStyles.Bold;
            numeral.characterSpacing = 6;
            Gradient(numeral);
            Stretch(numeral.rectTransform);
            Underlay(numeral, new Color(0, 0, 0, 0.75f), 0.1f, 0.4f, -2);

            // Alt süs: incelerek kaybolan çizgiler, ortada büyük elmas
            float botY = -118;
            botLeft = FadeLine(root.transform, new Vector2(-46, botY), true);
            botRight = FadeLine(root.transform, new Vector2(46, botY), false);
            for (int s = -1; s <= 1; s += 2)
            {
                Diamond(root.transform, new Vector2(s * 34, botY), 10, goldHi);
                Bar(root.transform, new Vector2(s * 80, botY - 12), new Vector2(60, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            }
            Diamond(root.transform, new Vector2(0, botY), 22, goldHi);
            Diamond(root.transform, new Vector2(0, botY), 14, bgMain);
            Diamond(root.transform, new Vector2(0, botY), 7, goldHi);

            // Görev metni
            objectiveText = NewText("Objective", root.transform, 32, cream, bodyFont);
            objectiveText.fontStyle = FontStyles.Italic;
            Underlay(objectiveText, new Color(0, 0, 0, 0.8f), 0.2f, 0.5f, -1);
            Place(objectiveText.rectTransform, new Vector2(0, -172), new Vector2(1300, 50));
        }

        // ---------- Yardımcılar ----------

        private static void Gradient(TMP_Text t)
        {
            t.enableVertexGradient = true;
            t.color = Color.white;
            t.colorGradient = new VertexGradient(goldHi, goldHi, goldLo, goldLo);
        }

        private static void Shadow(TMP_Text t) => Underlay(t, new Color(0, 0, 0, 0.7f), 0.1f, 0.4f, -1);

        // TMP alt katmanı: gölge ya da parıltı. Malzeme kopyası sadece bu yazıya uygulanır.
        private static void Underlay(TMP_Text t, Color c, float dilate, float softness, float offsetY)
        {
            Material m = t.fontMaterial;   // örnek kopya
            m.EnableKeyword("UNDERLAY_ON");
            m.SetColor("_UnderlayColor", c);
            m.SetFloat("_UnderlayDilate", dilate);
            m.SetFloat("_UnderlaySoftness", softness);
            m.SetFloat("_UnderlayOffsetX", 0);
            m.SetFloat("_UnderlayOffsetY", offsetY);
            t.fontMaterial = m;
        }

        private static RectTransform FadeLine(Transform parent, Vector2 pos, bool toLeft)
        {
            Image img = NewImage("Line", parent, gold);
            img.sprite = LineSprite(toLeft);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(toLeft ? 1 : 0, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(0, 2);
            return r;
        }

        private static void Diamond(Transform parent, Vector2 pos, float size, Color c)
        {
            Image d = Bar(parent, pos, new Vector2(size, size), c);
            d.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private static Image Bar(Transform parent, Vector2 pos, Vector2 size, Color c)
        {
            Image img = NewImage("Ornament", parent, c);
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            return img;
        }

        private static void Place(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = size;
            r.anchoredPosition = pos;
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
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Ortası dolu, sağa-sola ve yukarı-aşağı yumuşakça kaybolan şerit
        private static Sprite BandSprite()
        {
            const int w = 256, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - w / 2f) / (w / 2f), dy = Mathf.Abs(y - h / 2f) / (h / 2f);
                    float ax = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - dx) / 0.35f));
                    float ay = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - dy) / 0.12f));
                    tex.SetPixel(x, y, new Color(1, 1, 1, ax * ay));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        // Kenarlara doğru solan yatay altın çizgi
        private static Sprite EdgeSprite()
        {
            const int w = 256;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float dx = Mathf.Abs(x - w / 2f) / (w / 2f);
                tex.SetPixel(x, 0, new Color(1, 1, 1, 0.7f * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - dx) / 0.4f))));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
        }

        private static Sprite NoiseSprite()
        {
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            var rnd = new System.Random(7);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float v = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.6f + Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.3f
                              + (float)rnd.NextDouble() * 0.1f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, v));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        private static Sprite RadialSprite()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - n / 2f) / (n / 2f), dy = (y - n / 2f) / (n / 2f);
                    float a = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        // Bir uçtan diğerine doğru solan çizgi
        private static Sprite LineSprite(bool fadeToLeft)
        {
            const int w = 128;
            var tex = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float a = fadeToLeft ? t : 1 - t;
                tex.SetPixel(x, 0, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 1), new Vector2(0.5f, 0.5f));
        }
    }
}
