using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Kontroller paneli: tuş takımı listesi. Ana menü ve durdurma menüsü kodla ekler.
    // Görünüm kodla kurulur (arşiv tarzı). Menüye "KONTROLLER" butonunu da ekleyebilir (AddMenuButton).
    public class ControlsPanel : MonoBehaviour
    {
        private static readonly (string key, string action)[] explore =
        {
            ("W A S D", "Yürü"),
            ("FARE", "Etrafına bak"),
            ("SHIFT", "Koş"),
            ("SPACE", "Zıpla"),
            ("L", "Feneri aç / kapat"),
        };

        private static readonly (string key, string action)[] investigate =
        {
            ("E", "Konuş · kanıt al · kapı aç · saklan"),
            ("TAB", "Kanıt günlüğü"),
            ("SPACE / F / TIK", "Konuşmayı ilerlet"),
            ("1 – 9", "Seçenek / kanıt seç"),
            ("ESC", "Durdur · menü"),
        };

        private static readonly Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        private static readonly Color bgCard = new Color32(0x30, 0x22, 0x1B, 0xFF);
        private static readonly Color bgHover = new Color32(0x3A, 0x2A, 0x20, 0xFF);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color goldHi = new Color32(0xF6, 0xE2, 0xAA, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        private static readonly Color muted = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private GameObject root;
        public bool IsOpen => root != null && root.activeSelf;
        public event Action OnClosed;

        public static ControlsPanel Create(GameObject host)
        {
            var p = host.AddComponent<ControlsPanel>();
            p.Build();
            p.root.SetActive(false);
            return p;
        }

        public void Open() => root.SetActive(true);

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            OnClosed?.Invoke();
        }

        // Menüdeki bir butonun kopyasıyla "KONTROLLER" butonu ekler; 'after' butonunun hemen altına yerleşir.
        public static Button AddMenuButton(Button template, Button after, Button[] below, string text)
        {
            Button b = Instantiate(template, template.transform.parent);
            b.name = "ControlsButton";
            b.onClick = new Button.ButtonClickedEvent();
            var tmp = b.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = text;
            var legacy = tmp == null ? b.GetComponentInChildren<Text>(true) : null;
            if (legacy != null) legacy.text = text;

            b.transform.SetSiblingIndex(after.transform.GetSiblingIndex() + 1);
            if (b.transform.parent.GetComponent<LayoutGroup>() == null)
            {
                // Düzen grubu yoksa: yeni butonu 'after'ın altına koy, alttakileri bir sıra aşağı kaydır
                var ar = (RectTransform)after.transform;
                var br = (RectTransform)b.transform;
                float step = below.Length > 0
                    ? Mathf.Abs(((RectTransform)below[0].transform).anchoredPosition.y - ar.anchoredPosition.y)
                    : ar.rect.height + 16f;
                br.anchoredPosition = ar.anchoredPosition - new Vector2(0, step);
                foreach (Button x in below)
                {
                    var xr = (RectTransform)x.transform;
                    xr.anchoredPosition -= new Vector2(0, step);
                }
            }
            return b;
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("ControlsCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 350;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", root.transform, new Color(0.04f, 0.025f, 0.02f, 0.75f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image border = NewImage("Border", root.transform, new Color(gold.r, gold.g, gold.b, 0.85f));
            var pr = border.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f);
            pr.sizeDelta = new Vector2(1240, 640);
            pr.anchoredPosition = new Vector2(0, -40);
            Image bg = NewImage("Bg", border.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.98f));
            Inset(bg.rectTransform, 2);
            Image leather = NewImage("Leather", bg.transform, new Color(0.55f, 0.38f, 0.26f, 0.10f));
            leather.sprite = NoiseSprite(); leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);
            Frame(bg.transform, 12, new Color(gold.r, gold.g, gold.b, 0.3f), 1);
            Corners(bg.transform, 12);
            Transform p = bg.transform;

            TMP_Text kicker = NewText("Kicker", p, 14, FontStyles.Normal, gold);
            kicker.text = "THE LAST GUEST";
            kicker.characterSpacing = 16;
            Top(kicker.rectTransform, new Vector2(0, -44), new Vector2(600, 22));

            TMP_Text title = NewText("Title", p, 44, FontStyles.Normal, cream);
            title.text = "KONTROLLER";
            title.characterSpacing = 12;
            Top(title.rectTransform, new Vector2(0, -70), new Vector2(700, 56));

            Bar(p, new Vector2(0.5f, 1), new Vector2(-120, -140), new Vector2(180, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(120, -140), new Vector2(180, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(9, 9), gold, 45f);
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(4, 4), bgMain, 45f);

            Column(p, 0.04f, 0.48f, "KEŞİF", explore);
            Column(p, 0.52f, 0.96f, "SORUŞTURMA", investigate);

            // Orta ayraç
            Image sep = NewImage("Sep", p, new Color(gold.r, gold.g, gold.b, 0.3f));
            var sr = sep.rectTransform;
            sr.anchorMin = new Vector2(0.5f, 0); sr.anchorMax = new Vector2(0.5f, 1);
            sr.offsetMin = new Vector2(0, 130); sr.offsetMax = new Vector2(1, -180);

            ButtonGold(p, "GERİ", new Vector2(0, 46));
        }

        private void Column(Transform p, float x0, float x1, string heading, (string key, string action)[] rows)
        {
            var col = new GameObject(heading, typeof(RectTransform));
            col.transform.SetParent(p, false);
            var cr = (RectTransform)col.transform;
            cr.anchorMin = new Vector2(x0, 1); cr.anchorMax = new Vector2(x1, 1);
            cr.pivot = new Vector2(0.5f, 1);
            cr.sizeDelta = new Vector2(0, 360);
            cr.anchoredPosition = new Vector2(0, -170);

            TMP_Text h = NewText("Heading", col.transform, 18, FontStyles.Normal, gold);
            h.text = heading;
            h.characterSpacing = 10;
            h.alignment = TextAlignmentOptions.Left;
            var hr = h.rectTransform;
            hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1);
            hr.pivot = new Vector2(0.5f, 1);
            hr.sizeDelta = new Vector2(0, 28); hr.anchoredPosition = Vector2.zero;
            Image hl = NewImage("Line", col.transform, new Color(gold.r, gold.g, gold.b, 0.35f));
            var hlr = hl.rectTransform;
            hlr.anchorMin = new Vector2(0, 1); hlr.anchorMax = new Vector2(1, 1);
            hlr.sizeDelta = new Vector2(0, 1); hlr.anchoredPosition = new Vector2(0, -34);

            float y = -50;
            foreach (var (key, action) in rows)
            {
                Image row = NewImage("Row", col.transform, bgCard);
                var rr = row.rectTransform;
                rr.anchorMin = new Vector2(0, 1); rr.anchorMax = new Vector2(1, 1);
                rr.pivot = new Vector2(0.5f, 1);
                rr.sizeDelta = new Vector2(0, 52); rr.anchoredPosition = new Vector2(0, y);

                Image tab = NewImage("Tab", row.transform, gold);
                var tr = tab.rectTransform;
                tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1);
                tr.pivot = new Vector2(0, 0.5f);
                tr.sizeDelta = new Vector2(3, -12); tr.anchoredPosition = Vector2.zero;

                // Tuş rozeti
                float w = Mathf.Max(52, key.Length * 13 + 30);
                Image badge = NewImage("Key", row.transform, new Color(gold.r, gold.g, gold.b, 0.85f));
                var br = badge.rectTransform;
                br.anchorMin = br.anchorMax = new Vector2(0, 0.5f);
                br.pivot = new Vector2(0, 0.5f);
                br.sizeDelta = new Vector2(w, 34);
                br.anchoredPosition = new Vector2(18, 0);
                Image bIn = NewImage("In", badge.transform, bgMain);
                Inset(bIn.rectTransform, 1);
                TMP_Text kt = NewText("Text", badge.transform, 16, FontStyles.Normal, goldHi);
                kt.text = key;
                kt.characterSpacing = 4;
                Stretch(kt.rectTransform);

                TMP_Text at = NewText("Action", row.transform, 20, FontStyles.Normal, cream);
                at.text = action;
                at.alignment = TextAlignmentOptions.Left;
                var ar = at.rectTransform;
                ar.anchorMin = Vector2.zero; ar.anchorMax = Vector2.one;
                ar.offsetMin = new Vector2(18 + w + 20, 0); ar.offsetMax = new Vector2(-12, 0);

                y -= 60;
            }
        }

        private void ButtonGold(Transform p, string text, Vector2 pos)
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
            TMP_Text t = NewText("Text", go.transform, 18, FontStyles.Normal, cream);
            t.text = text;
            t.characterSpacing = 12;
            Stretch(t.rectTransform);
            Bar(go.transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(8, 8), gold, 45f);
            Bar(go.transform, new Vector2(1, 0.5f), Vector2.zero, new Vector2(8, 8), gold, 45f);

            var b = go.AddComponent<Button>();
            b.targetGraphic = border;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(Close);
            var trig = go.AddComponent<EventTrigger>();
            var e1 = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            e1.callback.AddListener(_ => { inner.color = bgHover; t.color = goldHi; });
            var e2 = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            e2.callback.AddListener(_ => { inner.color = bgCard; t.color = cream; });
            trig.triggers.Add(e1); trig.triggers.Add(e2);
        }

        // ---------- Süsler / yardımcılar ----------

        private void Frame(Transform parent, float inset, Color color, float thickness)
        {
            void Edge(Vector2 min, Vector2 max, Vector2 size, Vector2 pos)
            {
                Image e = NewImage("FrameLine", parent, color);
                var r = e.rectTransform;
                r.anchorMin = min; r.anchorMax = max;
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
            r.sizeDelta = size;
            r.anchoredPosition = pos;
            r.localRotation = Quaternion.Euler(0, 0, rot);
        }

        private static void Top(RectTransform r, Vector2 pos, Vector2 size)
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
