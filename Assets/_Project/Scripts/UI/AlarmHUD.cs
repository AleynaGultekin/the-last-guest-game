using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Güvenlik çağrılınca ekranın üstünde uyarı. Event ile açılır/kapanır.
    // Görünüm kodla kurulur: alarmda kırmızı plaka + yanıp sönen kızıl kenar + boşalan geri sayım halkası,
    // saklanınca sakin altın tona döner. Eski uyarı objesi gizlenir.
    public class AlarmHUD : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir)")]
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text label;

        [SerializeField] private string alarmText = "Güvenlik çağrıldı! Saklan ya da uzaklaş.";
        [SerializeField] private string hiddenText = "Kıpırdama… güvenlik uzaklaşana kadar bekle.";
        [SerializeField] private string alarmKicker = "ALARM";
        [SerializeField] private string hiddenKicker = "SAKLANIYORSUN";

        private static readonly Color red = new Color32(0xC4, 0x3A, 0x2C, 0xFF);
        private static readonly Color redHi = new Color32(0xF0, 0x6E, 0x50, 0xFF);
        private static readonly Color redBg = new Color32(0x28, 0x0D, 0x0B, 0xF5);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color goldHi = new Color32(0xF6, 0xE2, 0xAA, 0xFF);
        private static readonly Color brownBg = new Color32(0x21, 0x17, 0x13, 0xF0);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);

        private float secondsLeft = -1f, secondsMax = -1f;
        private bool active;

        private GameObject ui;
        private CanvasGroup group;
        private Image edgeGlow, plateBorder, plateBg, innerLine, plateGlow;
        private Image ringBg, ring;
        private GameObject alarmIcon, eyeIcon, ringBox;
        private TMP_Text kickerText, msgText, countText, unitText;

        private void Start()
        {
            if (root != null) root.SetActive(false);
            Build();
            ui.SetActive(false);
            CaptureSystem.OnAlarmRaised += HandleAlarm;
            CaptureSystem.Instance.OnAlarmCountdown += HandleCountdown;
            CaptureSystem.Instance.OnAlarmCleared += HandleCleared;
            GameOverController.Instance.OnGameOver += HandleGameOver;
        }

        private void OnDestroy()
        {
            CaptureSystem.OnAlarmRaised -= HandleAlarm;
            if (CaptureSystem.Instance != null)
            {
                CaptureSystem.Instance.OnAlarmCountdown -= HandleCountdown;
                CaptureSystem.Instance.OnAlarmCleared -= HandleCleared;
            }
            if (GameOverController.Instance != null)
                GameOverController.Instance.OnGameOver -= HandleGameOver;
        }

        private void HandleAlarm(Vector3 _)
        {
            secondsLeft = -1f; secondsMax = -1f;
            active = true;
            ui.SetActive(true);
            group.alpha = 0f;
        }

        private void HandleCountdown(float remaining)
        {
            if (secondsMax < remaining) secondsMax = remaining;
            secondsLeft = remaining;
        }

        private void HandleCleared() { active = false; ui.SetActive(false); }
        private void HandleGameOver(FailOutcome _) { active = false; ui.SetActive(false); }

        private void Update()
        {
            if (!active) return;
            group.alpha = Mathf.MoveTowards(group.alpha, 1f, Time.unscaledDeltaTime * 4f);

            bool hidden = CaptureSystem.Instance.IsPlayerHidden;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);

            kickerText.text = hidden ? hiddenKicker : alarmKicker;
            msgText.text = hidden ? hiddenText : alarmText;
            msgText.fontStyle = hidden ? FontStyles.Italic : FontStyles.Normal;
            alarmIcon.SetActive(!hidden);
            eyeIcon.SetActive(hidden);

            Color accent = hidden ? gold : red;
            Color accentHi = hidden ? goldHi : redHi;
            plateBorder.color = accent;
            plateBg.color = hidden ? brownBg : redBg;
            innerLine.color = new Color(accent.r, accent.g, accent.b, 0.4f);
            kickerText.color = hidden ? gold : redHi;
            plateGlow.color = hidden ? new Color(0, 0, 0, 0) : new Color(0.67f, 0.12f, 0.08f, 0.35f + 0.25f * pulse);
            edgeGlow.color = hidden ? new Color(0, 0, 0, 0) : new Color(0.47f, 0.04f, 0.02f, 0.35f + 0.3f * pulse);

            ringBox.SetActive(secondsLeft >= 0f);
            if (secondsLeft >= 0f)
            {
                countText.text = Mathf.CeilToInt(secondsLeft).ToString();
                countText.color = hidden ? goldHi : cream;
                unitText.color = hidden ? gold : new Color(0.86f, 0.67f, 0.59f);
                ringBg.color = accent;
                ring.color = accentHi;
                ring.fillAmount = secondsMax > 0 ? Mathf.Clamp01(secondsLeft / secondsMax) : 1f;
            }
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            ui = new GameObject("AlarmCanvas", typeof(RectTransform));
            var canvas = ui.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 140;
            var scaler = ui.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            group = ui.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            // Ekran kenarında kızıl parıltı
            edgeGlow = NewImage("EdgeGlow", ui.transform, Color.clear);
            edgeGlow.sprite = EdgeSprite();
            Stretch(edgeGlow.rectTransform);

            // Plaka
            var plate = new GameObject("Plate", typeof(RectTransform));
            plate.transform.SetParent(ui.transform, false);
            var pr = (RectTransform)plate.transform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 1);
            pr.pivot = new Vector2(0.5f, 1);
            pr.sizeDelta = new Vector2(980, 118);
            pr.anchoredPosition = new Vector2(0, -60);

            plateGlow = NewImage("Glow", plate.transform, Color.clear);
            plateGlow.sprite = SoftRectSprite();
            var gr = plateGlow.rectTransform;
            gr.anchorMin = Vector2.zero; gr.anchorMax = Vector2.one;
            gr.offsetMin = new Vector2(-50, -50); gr.offsetMax = new Vector2(50, 50);

            plateBorder = NewImage("Border", plate.transform, red);
            Stretch(plateBorder.rectTransform);
            plateBg = NewImage("Bg", plateBorder.transform, redBg);
            Inset(plateBg.rectTransform, 2);
            innerLine = NewImage("Inner", plateBg.transform, Color.clear);
            Inset(innerLine.rectTransform, 5);
            MakeOutline(innerLine);

            Transform p = plateBg.transform;

            // Sol: uyarı elması (!)
            alarmIcon = new GameObject("AlarmIcon", typeof(RectTransform));
            alarmIcon.transform.SetParent(p, false);
            var ar = (RectTransform)alarmIcon.transform;
            ar.anchorMin = ar.anchorMax = new Vector2(0, 0.5f);
            ar.sizeDelta = new Vector2(80, 80); ar.anchoredPosition = new Vector2(68, 0);
            Diamond(alarmIcon.transform, 54, red);
            Diamond(alarmIcon.transform, 47, redBg);
            Diamond(alarmIcon.transform, 41, redHi);
            TMP_Text bang = NewText("Bang", alarmIcon.transform, 38, FontStyles.Bold, redBg);
            bang.text = "!";
            Stretch(bang.rectTransform);

            // Sol: kapalı göz (saklanınca)
            eyeIcon = new GameObject("EyeIcon", typeof(RectTransform));
            eyeIcon.transform.SetParent(p, false);
            var er = (RectTransform)eyeIcon.transform;
            er.anchorMin = er.anchorMax = new Vector2(0, 0.5f);
            er.sizeDelta = new Vector2(80, 80); er.anchoredPosition = new Vector2(68, 0);
            Image lid = NewImage("Lid", eyeIcon.transform, goldHi);
            lid.sprite = ArcSprite();
            lid.rectTransform.sizeDelta = new Vector2(56, 28);
            lid.rectTransform.anchoredPosition = new Vector2(0, 4);
            for (int i = 0; i < 4; i++)
            {
                Image lash = NewImage("Lash", eyeIcon.transform, goldHi);
                var lr = lash.rectTransform;
                lr.sizeDelta = new Vector2(2.5f, 11);
                float x = -18 + i * 12;
                lr.anchoredPosition = new Vector2(x * 1.05f, -14);
                lr.localRotation = Quaternion.Euler(0, 0, -x * 0.9f);
            }
            eyeIcon.SetActive(false);

            // Yazılar
            kickerText = NewText("Kicker", p, 16, FontStyles.Bold, redHi);
            kickerText.characterSpacing = 30;
            kickerText.alignment = TextAlignmentOptions.Left;
            var kr = kickerText.rectTransform;
            kr.anchorMin = new Vector2(0, 1); kr.anchorMax = new Vector2(1, 1);
            kr.pivot = new Vector2(0, 1);
            kr.offsetMin = new Vector2(128, -52); kr.offsetMax = new Vector2(-150, -20);

            msgText = NewText("Message", p, 30, FontStyles.Normal, cream);
            msgText.alignment = TextAlignmentOptions.Left;
            msgText.textWrappingMode = TextWrappingModes.NoWrap;
            msgText.overflowMode = TextOverflowModes.Ellipsis;
            var mr = msgText.rectTransform;
            mr.anchorMin = new Vector2(0, 0); mr.anchorMax = new Vector2(1, 0);
            mr.pivot = new Vector2(0, 0);
            mr.offsetMin = new Vector2(128, 18); mr.offsetMax = new Vector2(-150, 62);

            // Ayraç
            Image sep = NewImage("Sep", p, new Color(red.r, red.g, red.b, 0.45f));
            var sr = sep.rectTransform;
            sr.anchorMin = new Vector2(1, 0); sr.anchorMax = new Vector2(1, 1);
            sr.sizeDelta = new Vector2(1, -48); sr.anchoredPosition = new Vector2(-130, 0);

            // Sağ: geri sayım halkası
            ringBox = new GameObject("Countdown", typeof(RectTransform));
            ringBox.transform.SetParent(p, false);
            var rb = (RectTransform)ringBox.transform;
            rb.anchorMin = rb.anchorMax = new Vector2(1, 0.5f);
            rb.sizeDelta = new Vector2(88, 88); rb.anchoredPosition = new Vector2(-66, 0);
            ringBg = NewImage("RingBg", ringBox.transform, red);
            ringBg.sprite = CircleSprite(false);
            Stretch(ringBg.rectTransform);
            Image disc = NewImage("Disc", ringBox.transform, new Color32(0x1E, 0x0A, 0x08, 0xFF));
            disc.sprite = CircleSprite(false);
            Inset(disc.rectTransform, 3);
            ring = NewImage("Ring", ringBox.transform, redHi);
            ring.sprite = CircleSprite(true);
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = false;
            Inset(ring.rectTransform, 3);
            countText = NewText("Count", ringBox.transform, 36, FontStyles.Bold, cream);
            var cr = countText.rectTransform;
            Stretch(cr); cr.offsetMin = new Vector2(0, 10);
            unitText = NewText("Unit", ringBox.transform, 11, FontStyles.Bold, cream);
            unitText.text = "SN";
            unitText.characterSpacing = 20;
            var ur = unitText.rectTransform;
            ur.anchorMin = ur.anchorMax = new Vector2(0.5f, 0);
            ur.sizeDelta = new Vector2(60, 16); ur.anchoredPosition = new Vector2(0, 20);
        }

        // İç ince çizgiyi çerçeve gibi çizmek için: dolu kutuyu 4 kenar çizgisine çevir
        private static void MakeOutline(Image box)
        {
            box.enabled = false;
            void Edge(Vector2 min, Vector2 max, Vector2 size)
            {
                Image e = NewImage("Edge", box.transform, Color.white);
                var r = e.rectTransform;
                r.anchorMin = min; r.anchorMax = max; r.sizeDelta = size;
                e.gameObject.AddComponent<FollowColor>().source = box;
            }
            Edge(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1));
            Edge(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1));
            Edge(new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 0));
            Edge(new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0));
        }

        // Kapalı Image'ın rengini kenar çizgilerine aktarır
        private class FollowColor : MonoBehaviour
        {
            public Image source;
            private Image self;
            private void Awake() { self = GetComponent<Image>(); }
            private void LateUpdate() { if (source != null) self.color = source.color; }
        }

        // ---------- Yardımcılar ----------

        private static Image Diamond(Transform parent, float size, Color c)
        {
            Image d = NewImage("Diamond", parent, c);
            var r = d.rectTransform;
            r.sizeDelta = new Vector2(size, size);
            r.localRotation = Quaternion.Euler(0, 0, 45);
            return d;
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
            t.font = TMP_Settings.defaultFontAsset;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void Inset(RectTransform rt, float px)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(px, px); rt.offsetMax = new Vector2(-px, -px);
        }

        // Kenarlarda yoğun, ortada şeffaf
        private static Sprite EdgeSprite()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Abs(x - n / 2f) / (n / 2f), dy = Mathf.Abs(y - n / 2f) / (n / 2f);
                    float d = Mathf.Max(dx, dy);
                    float a = Mathf.Clamp01((d - 0.6f) / 0.4f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        // Kenarları yumuşak dikdörtgen (plaka parıltısı)
        private static Sprite SoftRectSprite()
        {
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ax = Mathf.Clamp01(Mathf.Min(x, w - 1 - x) / 20f);
                    float ay = Mathf.Clamp01(Mathf.Min(y, h - 1 - y) / 20f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, ax * ay)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        // Dolu daire ya da halka
        private static Sprite CircleSprite(bool ringOnly)
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float rOut = n / 2f - 1, rIn = rOut - 6;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    float a = Mathf.Clamp01(rOut - d + 0.5f);
                    if (ringOnly) a *= Mathf.Clamp01(d - rIn + 0.5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        // Kapalı göz kapağı yayı
        private static Sprite ArcSprite()
        {
            const int w = 112, h = 56;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Vector2 c = new Vector2(w / 2f, h);
            float r = w / 2f - 2;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    float a = Mathf.Clamp01(1 - Mathf.Abs(d - r) / 3f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }
    }
}
