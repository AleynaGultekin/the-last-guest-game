using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.LLM;

namespace TheLastGuest.UI
{
    // Ayarlar paneli: ses, fare hassasiyeti, çevrimdışı mod. Ana menüde ve pause menüsünde aynı panel kullanılır.
    // Görünüm kodla kurulur (arşiv tarzı: ceviz/deri panel, pirinç çerçeve). Eski panel gizlenir.
    public class SettingsPanel : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Toggle offlineToggle;
        [SerializeField] private Button backButton;

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        private static readonly Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        private static readonly Color bgCard = new Color32(0x30, 0x22, 0x1B, 0xFF);
        private static readonly Color bgHover = new Color32(0x3A, 0x2A, 0x20, 0xFF);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color goldHi = new Color32(0xF6, 0xE2, 0xAA, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        private static readonly Color muted = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private GameObject root;
        private Slider vol, sens;
        private Toggle offline;
        private TMP_Text volValue, sensValue;

        public bool IsOpen => root != null && root.activeSelf;
        public event Action OnClosed;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            Build();
            root.SetActive(false);

            vol.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; UpdateValues(); });
            sens.onValueChanged.AddListener(v => { GameSettings.MouseSensitivity = v; UpdateValues(); });
            offline.onValueChanged.AddListener(v => LLMSettings.OfflineMode = v);
        }

        public void Open()
        {
            vol.SetValueWithoutNotify(GameSettings.MasterVolume);
            sens.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            offline.SetIsOnWithoutNotify(LLMSettings.OfflineMode);
            UpdateValues();
            root.SetActive(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            OnClosed?.Invoke();
        }

        private void UpdateValues()
        {
            volValue.text = $"%{Mathf.RoundToInt(vol.value * 100)}";
            sensValue.text = $"{sens.value:0.0}x";
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("SettingsCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 350;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", root.transform, new Color(0.04f, 0.025f, 0.02f, 0.7f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image border = NewImage("Border", root.transform, new Color(gold.r, gold.g, gold.b, 0.85f));
            var pr = border.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(860, 600);
            pr.anchoredPosition = new Vector2(0, -50);
            Image bg = NewImage("Bg", border.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.98f));
            Inset(bg.rectTransform, 2);
            Image leather = NewImage("Leather", bg.transform, new Color(0.55f, 0.38f, 0.26f, 0.10f));
            leather.sprite = NoiseSprite(); leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);
            Frame(bg.transform, 12, new Color(gold.r, gold.g, gold.b, 0.3f), 1);
            Corners(bg.transform, 12);
            Transform p = bg.transform;

            // Başlık
            TMP_Text kicker = NewText("Kicker", p, 14, FontStyles.Normal, gold, headingFont);
            kicker.text = "THE LAST GUEST";
            kicker.characterSpacing = 16;
            Place(kicker.rectTransform, new Vector2(0, -44), new Vector2(600, 22));

            TMP_Text title = NewText("Title", p, 44, FontStyles.Normal, cream, headingFont);
            title.text = "AYARLAR";
            title.characterSpacing = 12;
            Place(title.rectTransform, new Vector2(0, -70), new Vector2(600, 56));

            Bar(p, new Vector2(0.5f, 1), new Vector2(-110, -140), new Vector2(170, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(110, -140), new Vector2(170, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(9, 9), gold, 45f);
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(4, 4), bgMain, 45f);

            // Satırlar
            vol = SliderRow(p, -190, "SES", 0f, 1f, out volValue);
            sens = SliderRow(p, -280, "FARE HASSASİYETİ", 0.2f, 3f, out sensValue);
            offline = ToggleRow(p, -370, "ÇEVRİMDIŞI MOD", "Yapay zekâ kapalı; konuklar hazır cevaplarla konuşur");

            // Geri butonu
            ButtonGold(p, "GERİ", new Vector2(0, 52), Close);
        }

        private Slider SliderRow(Transform p, float y, string label, float min, float max, out TMP_Text valueText)
        {
            var row = Row(p, y, label);

            var go = new GameObject("Slider", typeof(RectTransform));
            go.transform.SetParent(row, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(0.42f, 0.5f); r.anchorMax = new Vector2(0.86f, 0.5f);
            r.sizeDelta = new Vector2(0, 30); r.anchoredPosition = Vector2.zero;

            // Ray
            Image track = NewImage("Track", go.transform, new Color(gold.r, gold.g, gold.b, 0.35f));
            var tr = track.rectTransform;
            tr.anchorMin = new Vector2(0, 0.5f); tr.anchorMax = new Vector2(1, 0.5f);
            tr.sizeDelta = new Vector2(0, 2);
            track.raycastTarget = true;

            var fillArea = new GameObject("FillArea", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            var far = (RectTransform)fillArea.transform;
            far.anchorMin = new Vector2(0, 0.5f); far.anchorMax = new Vector2(1, 0.5f);
            far.sizeDelta = new Vector2(0, 4);
            Image fill = NewImage("Fill", fillArea.transform, gold);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = new GameObject("HandleArea", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            Stretch((RectTransform)handleArea.transform);
            Image handle = NewImage("Handle", handleArea.transform, goldHi);
            handle.raycastTarget = true;
            var hr = handle.rectTransform;
            hr.sizeDelta = new Vector2(16, 16);
            hr.localRotation = Quaternion.Euler(0, 0, 45);
            Image hole = NewImage("Hole", handle.transform, bgMain);
            Inset(hole.rectTransform, 4);

            var s = go.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = hr;
            s.targetGraphic = handle;
            s.transition = Selectable.Transition.None;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max;
            s.navigation = new Navigation { mode = Navigation.Mode.None };

            // Hızlı tıklama için görünmez geniş alan
            Image hit = go.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);

            valueText = NewText("Value", row, 20, FontStyles.Normal, gold, headingFont);
            valueText.alignment = TextAlignmentOptions.Right;
            var vr = valueText.rectTransform;
            vr.anchorMin = new Vector2(0.86f, 0); vr.anchorMax = new Vector2(1, 1);
            vr.offsetMin = Vector2.zero; vr.offsetMax = new Vector2(-24, 0);
            return s;
        }

        private Toggle ToggleRow(Transform p, float y, string label, string hint)
        {
            var row = Row(p, y, label);
            var lbl = row.Find("Label") as RectTransform;
            lbl.offsetMax = new Vector2(lbl.offsetMax.x, -8);
            lbl.GetComponent<TMP_Text>().alignment = TextAlignmentOptions.TopLeft;

            TMP_Text h = NewText("Hint", row, 15, FontStyles.Italic, muted, bodyFont);
            h.text = hint;
            h.alignment = TextAlignmentOptions.BottomLeft;
            var hrt = h.rectTransform;
            hrt.anchorMin = Vector2.zero; hrt.anchorMax = new Vector2(0.86f, 1);
            hrt.offsetMin = new Vector2(24, 12); hrt.offsetMax = Vector2.zero;

            var go = new GameObject("Toggle", typeof(RectTransform));
            go.transform.SetParent(row, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(1, 0.5f);
            r.pivot = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(30, 30);
            r.anchoredPosition = new Vector2(-28, 0);
            Image box = go.AddComponent<Image>();
            box.color = gold;
            Image boxIn = NewImage("In", go.transform, bgMain);
            Inset(boxIn.rectTransform, 1.5f);
            Image check = NewImage("Check", go.transform, goldHi);
            var cr = check.rectTransform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(12, 12);
            cr.localRotation = Quaternion.Euler(0, 0, 45);

            var t = go.AddComponent<Toggle>();
            t.targetGraphic = box;
            t.graphic = check;
            t.transition = Selectable.Transition.None;
            t.navigation = new Navigation { mode = Navigation.Mode.None };

            // Satırın tamamına tıklanınca da değişsin
            Image rowHit = row.GetComponent<Image>();
            rowHit.raycastTarget = true;
            var rb = row.gameObject.AddComponent<Button>();
            rb.transition = Selectable.Transition.None;
            rb.navigation = new Navigation { mode = Navigation.Mode.None };
            rb.onClick.AddListener(() => t.isOn = !t.isOn);
            return t;
        }

        // Koyu kart satırı: solda pirinç sekme ve etiket
        private RectTransform Row(Transform p, float y, string label)
        {
            Image bg = NewImage("Row", p, bgCard);
            var r = bg.rectTransform;
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
            r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(60, y - 72); r.offsetMax = new Vector2(-60, y);
            Frame(bg.transform, 0, new Color(gold.r, gold.g, gold.b, 0.2f), 1);

            Image tab = NewImage("Tab", bg.transform, gold);
            var tr = tab.rectTransform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1);
            tr.pivot = new Vector2(0, 0.5f);
            tr.sizeDelta = new Vector2(3, -16); tr.anchoredPosition = Vector2.zero;

            TMP_Text l = NewText("Label", bg.transform, 19, FontStyles.Normal, cream, headingFont);
            l.text = label;
            l.characterSpacing = 8;
            l.alignment = TextAlignmentOptions.Left;
            var lr = l.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = new Vector2(0.42f, 1);
            lr.offsetMin = new Vector2(24, 0); lr.offsetMax = Vector2.zero;
            return r;
        }

        private void ButtonGold(Transform p, string text, Vector2 pos, Action onClick)
        {
            var go = new GameObject("Button", typeof(RectTransform));
            go.transform.SetParent(p, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0);
            r.pivot = new Vector2(0.5f, 0);
            r.sizeDelta = new Vector2(260, 54);
            r.anchoredPosition = pos;
            Image border = go.AddComponent<Image>();
            border.color = new Color(gold.r, gold.g, gold.b, 0.85f);
            Image inner = NewImage("Bg", go.transform, bgCard);
            Inset(inner.rectTransform, 1);
            TMP_Text t = NewText("Text", go.transform, 18, FontStyles.Normal, cream, headingFont);
            t.text = text;
            t.characterSpacing = 12;
            Stretch(t.rectTransform);
            Bar(go.transform, new Vector2(0, 0.5f), new Vector2(0, 0), new Vector2(8, 8), gold, 45f);
            Bar(go.transform, new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(8, 8), gold, 45f);

            var b = go.AddComponent<Button>();
            b.targetGraphic = border;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick());
            var trig = go.AddComponent<EventTrigger>();
            var e1 = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            e1.callback.AddListener(_ => { inner.color = bgHover; t.color = goldHi; });
            var e2 = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            e2.callback.AddListener(_ => { inner.color = bgCard; t.color = cream; });
            trig.triggers.Add(e1); trig.triggers.Add(e2);
        }

        // ---------- Süsler ----------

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
                Vector2 basePos = new Vector2(sx * (inset + 6), sy * (inset + 6));
                Bar(parent, a, basePos + new Vector2(sx * 22, 0), new Vector2(44, 2), c);
                Bar(parent, a, basePos + new Vector2(0, sy * 22), new Vector2(2, 44), c);
                Bar(parent, a, basePos + new Vector2(sx * 10, sy * 10), new Vector2(5, 5), c, 45f);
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

        private static void Place(RectTransform r, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1);
            r.pivot = new Vector2(0.5f, 1);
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
            t.textWrappingMode = TextWrappingModes.NoWrap;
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
    }
}
