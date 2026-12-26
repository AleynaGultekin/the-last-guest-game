using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Yüzleşme ekranı. Akışı ConfrontationController yönetir; bu sadece gösterir ve tıklamayı haber verir.
    // Görünüm kodla kurulur (arşiv tarzı: ceviz/deri panel, pirinç çerçeve). Eski panel gizlenir.
    public class ConfrontationUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text lineLabel;
        [SerializeField] private TMP_Text strikesLabel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Transform optionsContainer;
        [SerializeField] private DialogueOptionButton optionPrefab;

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private string kicker = "YÜZLEŞME";

        public event Action OnContinue;
        public event Action<EvidenceData> OnEvidencePicked;

        private static readonly Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        private static readonly Color bgCard = new Color32(0x30, 0x22, 0x1B, 0xFF);
        private static readonly Color bgHover = new Color32(0x3A, 0x2A, 0x20, 0xFF);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        private static readonly Color muted = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<EvidenceData> shownEvidence = new List<EvidenceData>();
        private bool lineShowing, choosing;

        private GameObject root;
        private TMP_Text nameText, lineText, promptText;
        private RectTransform strikesBox, optionsGrid;
        private GameObject continueGo;
        private int maxStrikes = -1;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
            Build();
            root.SetActive(false);
        }

        private void Start()
        {
            GameManager.Instance.OnStateChanged += state =>
            {
                if (state == GameState.GameOver || state == GameState.Playing) Close();
            };
        }

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (lineShowing && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame))
                Continue();
            else if (choosing)
            {
                // 1-9 tuşlarıyla kanıt seç
                for (int i = 0; i < shownEvidence.Count && i < 9; i++)
                {
                    var key = Keyboard.current[Key.Digit1 + i];
                    if (key != null && key.wasPressedThisFrame) { Pick(shownEvidence[i]); break; }
                }
            }
        }

        public void Open() => root.SetActive(true);

        public void Close()
        {
            Clear();
            lineShowing = false;
            choosing = false;
            if (root != null) root.SetActive(false);
        }

        public void SetStrikes(int left)
        {
            if (maxStrikes < left) maxStrikes = left;
            foreach (Transform c in strikesBox) Destroy(c.gameObject);
            for (int i = 0; i < maxStrikes; i++)
            {
                bool full = i < left;
                Image d = NewImage("Strike", strikesBox, full ? gold : new Color(gold.r, gold.g, gold.b, 0.35f));
                var r = d.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(1, 0.5f);
                r.sizeDelta = new Vector2(14, 14);
                r.anchoredPosition = new Vector2(-10 - i * 26, 0);
                r.localRotation = Quaternion.Euler(0, 0, 45);
                if (!full)
                {
                    Image hole = NewImage("Hole", d.transform, bgMain);
                    Inset(hole.rectTransform, 2);
                }
            }
        }

        public void ShowLine(string speaker, string text)
        {
            Clear();
            choosing = false;
            SetSpeaker(speaker);
            lineText.text = text;
            promptText.gameObject.SetActive(false);
            optionsGrid.gameObject.SetActive(false);
            continueGo.SetActive(true);
            lineShowing = true;
        }

        public void ShowEvidenceChoice(string speaker, string objection, IReadOnlyList<EvidenceData> evidence)
        {
            Clear();
            lineShowing = false;
            continueGo.SetActive(false);
            SetSpeaker(speaker);
            lineText.text = objection;
            promptText.gameObject.SetActive(true);
            optionsGrid.gameObject.SetActive(true);

            foreach (EvidenceData e in evidence) Card(e, shownEvidence.Count + 1);
            choosing = true;
        }

        private void SetSpeaker(string speaker)
        {
            nameText.text = string.IsNullOrEmpty(speaker) ? "" : speaker.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            bool inner = speaker == "Sen" || speaker == "İç ses";
            lineText.fontStyle = inner ? FontStyles.Italic : FontStyles.Normal;
        }

        private void Pick(EvidenceData e)
        {
            if (!choosing) return;
            choosing = false;
            OnEvidencePicked?.Invoke(e);
        }

        private void Continue()
        {
            if (!lineShowing) return;
            lineShowing = false;
            OnContinue?.Invoke();
        }

        private void Clear()
        {
            foreach (GameObject go in spawned) Destroy(go);
            spawned.Clear();
            shownEvidence.Clear();
        }

        // ---------- Kanıt kartı ----------

        private void Card(EvidenceData e, int number)
        {
            var go = new GameObject("EvidenceCard", typeof(RectTransform));
            go.transform.SetParent(optionsGrid, false);
            Image bg = go.AddComponent<Image>();
            bg.color = bgCard;

            Image tab = NewImage("Tab", go.transform, gold);
            var tr = tab.rectTransform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1);
            tr.pivot = new Vector2(0, 0.5f);
            tr.sizeDelta = new Vector2(3, -12); tr.anchoredPosition = Vector2.zero;

            TMP_Text num = NewText("No", go.transform, 16, FontStyles.Normal, gold, headingFont);
            num.text = number.ToString("00");
            num.alignment = TextAlignmentOptions.Left;
            var nr = num.rectTransform;
            nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(0, 1);
            nr.pivot = new Vector2(0, 0.5f);
            nr.sizeDelta = new Vector2(40, 0); nr.anchoredPosition = new Vector2(18, 0);

            TMP_Text label = NewText("Name", go.transform, 20, FontStyles.Normal, cream, bodyFont);
            label.text = e.displayName;
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(64, 0); lr.offsetMax = new Vector2(-14, 0);

            var frame = new GameObject("Hover", typeof(RectTransform));
            frame.transform.SetParent(go.transform, false);
            Stretch((RectTransform)frame.transform);
            Frame(frame.transform, 0, new Color(gold.r, gold.g, gold.b, 0.85f), 1);
            frame.SetActive(false);

            Button b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            EvidenceData chosen = e;
            b.onClick.AddListener(() => Pick(chosen));

            var trig = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { bg.color = bgHover; frame.SetActive(true); });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { bg.color = bgCard; frame.SetActive(false); });
            trig.triggers.Add(enter); trig.triggers.Add(exit);

            spawned.Add(go);
            shownEvidence.Add(e);
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("ConfrontationCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 220;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", root.transform, new Color(0.04f, 0.025f, 0.02f, 0.72f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            Image vign = NewImage("Vignette", root.transform, new Color(0, 0, 0, 0.6f));
            vign.sprite = VignetteSprite();
            Stretch(vign.rectTransform);

            Image border = NewImage("Border", root.transform, new Color(gold.r, gold.g, gold.b, 0.8f));
            var pr = border.rectTransform;
            pr.anchorMin = new Vector2(0.13f, 0.12f); pr.anchorMax = new Vector2(0.87f, 0.88f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            Image bg = NewImage("Bg", border.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.97f));
            Inset(bg.rectTransform, 2);
            Image leather = NewImage("Leather", bg.transform, new Color(0.55f, 0.38f, 0.26f, 0.10f));
            leather.sprite = NoiseSprite(); leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);
            Frame(bg.transform, 12, new Color(gold.r, gold.g, gold.b, 0.3f), 1);
            Corners(bg.transform, 12);
            Transform p = bg.transform;

            // Üst şerit: kicker solda, kalan hak sağda
            TMP_Text k = NewText("Kicker", p, 15, FontStyles.Normal, gold, headingFont);
            k.text = kicker;
            k.characterSpacing = 14;
            k.alignment = TextAlignmentOptions.Left;
            TopRow(k.rectTransform, new Vector2(60, -44), new Vector2(-60, 24));

            TMP_Text strikeLbl = NewText("StrikesLabel", p, 14, FontStyles.Normal, muted, headingFont);
            strikeLbl.text = "KALAN HAK";
            strikeLbl.characterSpacing = 10;
            strikeLbl.alignment = TextAlignmentOptions.Right;
            TopRow(strikeLbl.rectTransform, new Vector2(60, -44), new Vector2(-150, 24));

            var sb = new GameObject("Strikes", typeof(RectTransform));
            sb.transform.SetParent(p, false);
            strikesBox = (RectTransform)sb.transform;
            strikesBox.anchorMin = strikesBox.anchorMax = new Vector2(1, 1);
            strikesBox.pivot = new Vector2(1, 1);
            strikesBox.sizeDelta = new Vector2(90, 24);
            strikesBox.anchoredPosition = new Vector2(-56, -44);

            Image topLine = NewImage("TopLine", p, new Color(gold.r, gold.g, gold.b, 0.35f));
            TopRow(topLine.rectTransform, new Vector2(60, -82), new Vector2(-60, 1));

            // Konuşan
            nameText = NewText("Name", p, 30, FontStyles.Normal, gold, headingFont);
            nameText.characterSpacing = 8;
            nameText.alignment = TextAlignmentOptions.Left;
            TopRow(nameText.rectTransform, new Vector2(60, -112), new Vector2(-60, 44));
            Image nameLine = NewImage("NameLine", p, new Color(gold.r, gold.g, gold.b, 0.7f));
            var nl = nameLine.rectTransform;
            nl.anchorMin = nl.anchorMax = new Vector2(0, 1);
            nl.pivot = new Vector2(0, 1);
            nl.sizeDelta = new Vector2(160, 1); nl.anchoredPosition = new Vector2(60, -162);
            Bar(p, new Vector2(0, 1), new Vector2(228, -162), new Vector2(7, 7), gold, 45f);

            // Replik
            lineText = NewText("Line", p, 30, FontStyles.Normal, cream, bodyFont);
            lineText.alignment = TextAlignmentOptions.TopLeft;
            lineText.lineSpacing = 10;
            TopRow(lineText.rectTransform, new Vector2(60, -190), new Vector2(-60, 150));

            // Kanıt sorusu
            promptText = NewText("Prompt", p, 16, FontStyles.Normal, gold, headingFont);
            promptText.text = "HANGİ KANITI GÖSTERİYORSUN?";
            promptText.characterSpacing = 10;
            promptText.alignment = TextAlignmentOptions.Left;
            TopRow(promptText.rectTransform, new Vector2(60, -350), new Vector2(-60, 26));

            // Kanıt kartları (3 sütun)
            var grid = new GameObject("Options", typeof(RectTransform));
            grid.transform.SetParent(p, false);
            optionsGrid = (RectTransform)grid.transform;
            optionsGrid.anchorMin = new Vector2(0, 0); optionsGrid.anchorMax = new Vector2(1, 1);
            optionsGrid.offsetMin = new Vector2(60, 70); optionsGrid.offsetMax = new Vector2(-60, -392);
            var gl = grid.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(390, 50);
            gl.spacing = new Vector2(16, 10);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            grid.AddComponent<GridWidthFitter>().Init(gl, 16);

            // Devam butonu
            continueGo = new GameObject("Continue", typeof(RectTransform));
            continueGo.transform.SetParent(p, false);
            var cr = (RectTransform)continueGo.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(1, 0);
            cr.pivot = new Vector2(1, 0);
            cr.sizeDelta = new Vector2(260, 54);
            cr.anchoredPosition = new Vector2(-60, 50);
            Image cBorder = continueGo.AddComponent<Image>();
            cBorder.color = new Color(gold.r, gold.g, gold.b, 0.8f);
            Image cBg = NewImage("Bg", continueGo.transform, bgCard);
            Inset(cBg.rectTransform, 1);
            TMP_Text cText = NewText("Text", continueGo.transform, 17, FontStyles.Normal, cream, headingFont);
            cText.text = "DEVAM  <color=#B3945D>»</color>  <size=75%><color=#A99A83>SPACE</color></size>";
            cText.characterSpacing = 8;
            Stretch(cText.rectTransform);
            Button cb = continueGo.AddComponent<Button>();
            cb.targetGraphic = cBorder;
            cb.transition = Selectable.Transition.None;
            cb.onClick.AddListener(Continue);
            var ct = continueGo.AddComponent<EventTrigger>();
            var ce = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            ce.callback.AddListener(_ => cBg.color = bgHover);
            var cx = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            cx.callback.AddListener(_ => cBg.color = bgCard);
            ct.triggers.Add(ce); ct.triggers.Add(cx);
        }

        // Grid hücre genişliğini panel genişliğine göre ayarlar (3 sütun)
        private class GridWidthFitter : MonoBehaviour
        {
            private GridLayoutGroup grid; private float gap;
            public void Init(GridLayoutGroup g, float spacing) { grid = g; gap = spacing; }
            private void LateUpdate()
            {
                float w = ((RectTransform)transform).rect.width;
                if (w <= 0) return;
                float cell = (w - gap * 2f) / 3f;
                if (Mathf.Abs(grid.cellSize.x - cell) > 0.5f) grid.cellSize = new Vector2(cell, grid.cellSize.y);
            }
        }

        // ---------- Süsler ----------

        private static void TopRow(RectTransform r, Vector2 leftTop, Vector2 rightAndHeight)
        {
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
            r.pivot = new Vector2(0.5f, 1);
            r.offsetMin = new Vector2(leftTop.x, leftTop.y - rightAndHeight.y);
            r.offsetMax = new Vector2(rightAndHeight.x, leftTop.y);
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

        private static Sprite VignetteSprite()
        {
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
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }
    }
}
