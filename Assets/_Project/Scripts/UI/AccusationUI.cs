using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Accusation;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.NPC;

namespace TheLastGuest.UI
{
    // Suçlama ekranı: 1) şüpheli, 2) motif kanıtı, 3) fırsat kanıtı, 4) onay.
    // Oyun mantığı eskisiyle aynı. Görünüm kodla kurulur: koyu ceviz/deri panel, ince pirinç çerçeve,
    // solda arşiv kartı gibi kanıt listesi, sağda başlık ve Şüpheli/Motif/Fırsat alanları.
    // Sahnedeki eski panel (Inspector alanları) gizlenir; Back butonunun işlevi korunur.
    public class AccusationUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir, silinmesine gerek yok)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text summaryLabel;
        [SerializeField] private Transform optionsContainer;
        [SerializeField] private DialogueOptionButton optionPrefab;
        [SerializeField] private Button backButton;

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

        private enum Step { Suspect, Motive, Opportunity, Confirm, Result }

        private Step step;
        private NPCProfile suspect;
        private EvidenceData motive;
        private EvidenceData opportunity;
        private readonly List<GameObject> spawned = new List<GameObject>();

        // Yeni arayüz parçaları
        private GameObject root;
        private RectTransform listContent;
        private ScrollRect listScroll;
        private TMP_Text title, hint, backLabel;
        private TMP_Text suspectValue, motiveValue, opportunityValue;
        private Button back;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            Build();

            AccusationController.Instance.OnAccusationStarted += Open;
            AccusationController.Instance.OnCorrectAccusation += ShowCorrect;
            GameManager.Instance.OnStateChanged += state =>
            {
                if (state != GameState.Accusation) root.SetActive(false);
            };
            back.onClick.AddListener(Back);
        }

        private void Open()
        {
            if (panel != null) panel.SetActive(false);
            suspect = null; motive = null; opportunity = null;
            root.SetActive(true);
            Show(Step.Suspect);
        }

        private void Back()
        {
            switch (step)
            {
                case Step.Suspect:
                case Step.Result: AccusationController.Instance.Cancel(); break;
                case Step.Motive: Show(Step.Suspect); break;
                case Step.Opportunity: Show(Step.Motive); break;
                case Step.Confirm: Show(Step.Opportunity); break;
            }
        }

        private void Show(Step newStep)
        {
            step = newStep;
            Clear();
            back.gameObject.SetActive(true);
            backLabel.text = step == Step.Suspect ? "VAZGEÇ" : "GERİ";

            switch (step)
            {
                case Step.Suspect:
                    title.text = "Selim'e ne olduysa, arkasında kim var?";
                    hint.text = "Soldaki listeden şüpheliyi seç.";
                    foreach (NPCProfile s in AccusationController.Instance.Suspects)
                    {
                        NPCProfile chosen = s;
                        AddCard(s.displayName, chosen == suspect, () => { suspect = chosen; Show(Step.Motive); });
                    }
                    break;

                case Step.Motive:
                    title.text = $"{suspect.displayName} bunu neden yapsın? Motif kanıtını seç.";
                    hint.text = "Dosyalardan, suçun sebebini gösteren kanıtı seç.";
                    AddEvidenceCards(motive, e => { motive = e; Show(Step.Opportunity); });
                    break;

                case Step.Opportunity:
                    title.text = $"{suspect.displayName} bunu ne zaman yapabildi? Fırsat kanıtını seç.";
                    hint.text = "Dosyalardan, suçun ne zaman işlenebildiğini gösteren kanıtı seç.";
                    AddEvidenceCards(opportunity, e => { opportunity = e; Show(Step.Confirm); });
                    break;

                case Step.Confirm:
                    title.text = "Herkesin önünde suçlamak üzeresin. Emin misin?";
                    hint.text = "Bu kararın geri dönüşü yok.";
                    AddCard($"Suçla: {suspect.displayName}", true, () =>
                        AccusationController.Instance.Submit(suspect, motive, opportunity));
                    break;
            }
            UpdateSummary();
            listScroll.verticalNormalizedPosition = 1f;
        }

        private void AddEvidenceCards(EvidenceData current, System.Action<EvidenceData> onPick)
        {
            IReadOnlyList<EvidenceData> collected = EvidenceManager.Instance.Collected;
            if (collected.Count == 0)
            {
                hint.text = "Henüz hiç kanıtın yok.";
                return;
            }
            foreach (EvidenceData e in collected)
            {
                EvidenceData chosen = e;
                AddCard(e.displayName, chosen == current, () => onPick(chosen));
            }
        }

        private void ShowCorrect()
        {
            if (ConfrontationController.Instance != null) { Clear(); root.SetActive(false); return; }

            step = Step.Result;
            Clear();
            title.text = $"{suspect.displayName} bir an sustu. Salondaki herkes ona döndü.";
            hint.text = "Doğru suçlama.";
            backLabel.text = "KAPAT";
        }

        private void UpdateSummary()
        {
            string Val(Object o, string n) => o != null ? n : "—";
            suspectValue.text = Val(suspect, suspect?.displayName);
            motiveValue.text = Val(motive, motive?.displayName);
            opportunityValue.text = Val(opportunity, opportunity?.displayName);
            suspectValue.color = suspect != null ? cream : textSecond;
            motiveValue.color = motive != null ? cream : textSecond;
            opportunityValue.color = opportunity != null ? cream : textSecond;
        }

        private void Clear()
        {
            foreach (GameObject go in spawned) Destroy(go);
            spawned.Clear();
        }

        // ---------- Kanıt kartı ----------

        private void AddCard(string text, bool selected, System.Action onClick)
        {
            int number = spawned.Count + 1;

            var card = new GameObject($"Card_{number}", typeof(RectTransform));
            card.transform.SetParent(listContent, false);
            var le = card.AddComponent<LayoutElement>();
            le.preferredHeight = 58;
            le.minHeight = 58;

            // Seçili kart için ince altın çerçeve + hafif ışık
            if (selected)
            {
                Image glow = NewImage("Glow", card.transform, new Color(gold.r, gold.g, gold.b, 0.18f));
                Inset(glow.rectTransform, -6);
                Image frame = NewImage("Frame", card.transform, gold);
                Inset(frame.rectTransform, -2);
            }

            Image bg = NewImage("Bg", card.transform, cardBg);
            bg.raycastTarget = true;
            Stretch(bg.rectTransform);

            // Dosya etiketi gibi sol şerit
            Image tab = NewImage("Tab", card.transform, new Color(gold.r, gold.g, gold.b, selected ? 0.9f : 0.45f));
            var tr = tab.rectTransform;
            tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1);
            tr.pivot = new Vector2(0, 0.5f);
            tr.sizeDelta = new Vector2(4, 0);
            tr.anchoredPosition = Vector2.zero;

            // Alt kenarda ince çizgi (kartlar birbirinden ayrılsın)
            Image edge = NewImage("Edge", card.transform, new Color(0, 0, 0, 0.45f));
            var er = edge.rectTransform;
            er.anchorMin = new Vector2(0, 0); er.anchorMax = new Vector2(1, 0);
            er.pivot = new Vector2(0.5f, 0);
            er.sizeDelta = new Vector2(0, 2);

            TMP_Text num = NewText("Number", card.transform, 20, FontStyles.Normal, gold, bodyFont);
            num.text = number.ToString("00");
            num.alignment = TextAlignmentOptions.MidlineLeft;
            var nr = num.rectTransform;
            nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(0, 1);
            nr.pivot = new Vector2(0, 0.5f);
            nr.sizeDelta = new Vector2(48, 0);
            nr.anchoredPosition = new Vector2(20, 0);

            TMP_Text label = NewText("Label", card.transform, 26, FontStyles.Normal, cream, bodyFont);
            label.text = text;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(72, 0); lr.offsetMax = new Vector2(-16, 0);

            var btn = card.AddComponent<Button>();
            btn.targetGraphic = bg;
            var c = btn.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1.25f, 1.2f, 1.12f, 1f);   // hafif aydınlanma
            c.selectedColor = new Color(1.15f, 1.1f, 1.05f, 1f);
            c.pressedColor = new Color(0.85f, 0.82f, 0.78f, 1f);
            c.colorMultiplier = 1.3f;
            c.fadeDuration = 0.12f;
            btn.colors = c;
            btn.onClick.AddListener(() => onClick());

            spawned.Add(card);
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("AccusationCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            // Arka plandaki oyun dünyası hafifçe görünsün
            Stretch(NewImage("Dim", root.transform, new Color(0, 0, 0, 0.45f)).rectTransform);

            // Ana panel: ekranın kenarlarından içeride
            Image outer = NewImage("PanelBorder", root.transform, new Color(gold.r, gold.g, gold.b, 0.75f));
            var pr = outer.rectTransform;
            pr.anchorMin = new Vector2(0.06f, 0.07f);
            pr.anchorMax = new Vector2(0.94f, 0.93f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            outer.raycastTarget = true;

            Image panelBg = NewImage("PanelBg", outer.transform, new Color(bgMain.r, bgMain.g, bgMain.b, 0.97f));
            Inset(panelBg.rectTransform, 2);

            // Çok hafif deri dokusu
            Image leather = NewImage("Leather", panelBg.transform, new Color(1f, 0.92f, 0.8f, 0.05f));
            leather.sprite = NoiseSprite();
            leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);

            // Kenarlarda koyulaşma
            Image vig = NewImage("Vignette", panelBg.transform, new Color(0, 0, 0, 0.55f));
            vig.sprite = VignetteSprite();
            Stretch(vig.rectTransform);

            // İç ince çerçeve
            Frame(panelBg.transform, 14, new Color(gold.r, gold.g, gold.b, 0.35f), 1);
            Corners(panelBg.transform, 14);
            Diamond(panelBg.transform, new Vector2(0.5f, 1f), new Vector2(0, -14));
            Diamond(panelBg.transform, new Vector2(0.5f, 0f), new Vector2(0, 14));

            // Sol: kanıt listesi
            var left = new GameObject("ListArea", typeof(RectTransform));
            left.transform.SetParent(panelBg.transform, false);
            var lr = (RectTransform)left.transform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(0.36f, 1);
            lr.offsetMin = new Vector2(48, 48); lr.offsetMax = new Vector2(-16, -48);

            Image listBg = NewImage("ListBg", left.transform, new Color(bgSecond.r, bgSecond.g, bgSecond.b, 0.7f));
            Stretch(listBg.rectTransform);

            var viewport = new GameObject("Viewport", typeof(RectTransform));
            viewport.transform.SetParent(left.transform, false);
            var vr = (RectTransform)viewport.transform;
            Inset(vr, 10);
            viewport.AddComponent<RectMask2D>();

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(viewport.transform, false);
            listContent = (RectTransform)content.transform;
            listContent.anchorMin = new Vector2(0, 1); listContent.anchorMax = new Vector2(1, 1);
            listContent.pivot = new Vector2(0.5f, 1);
            listContent.offsetMin = listContent.offsetMax = Vector2.zero;
            var vl = content.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 8;
            vl.padding = new RectOffset(6, 6, 6, 6);
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            listScroll = left.AddComponent<ScrollRect>();
            listScroll.content = listContent;
            listScroll.viewport = vr;
            listScroll.horizontal = false;
            listScroll.movementType = ScrollRect.MovementType.Clamped;
            listScroll.scrollSensitivity = 30;

            // Sağ: başlık + bilgi alanları
            var right = new GameObject("InfoArea", typeof(RectTransform));
            right.transform.SetParent(panelBg.transform, false);
            var rr = (RectTransform)right.transform;
            rr.anchorMin = new Vector2(0.36f, 0); rr.anchorMax = new Vector2(1, 1);
            rr.offsetMin = new Vector2(40, 48); rr.offsetMax = new Vector2(-64, -56);

            title = NewText("Title", right.transform, 44, FontStyles.Normal, cream, headingFont);
            title.alignment = TextAlignmentOptions.Top;
            title.characterSpacing = 2;
            var tr = title.rectTransform;
            tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1);
            tr.pivot = new Vector2(0.5f, 1);
            tr.sizeDelta = new Vector2(0, 130);
            tr.anchoredPosition = Vector2.zero;

            // Altın ayırıcı çizgi + ortada küçük elmas
            Image divider = NewImage("Divider", right.transform, new Color(gold.r, gold.g, gold.b, 0.6f));
            var dr = divider.rectTransform;
            dr.anchorMin = new Vector2(0.1f, 1); dr.anchorMax = new Vector2(0.9f, 1);
            dr.pivot = new Vector2(0.5f, 0.5f);
            dr.sizeDelta = new Vector2(0, 1);
            dr.anchoredPosition = new Vector2(0, -150);
            Diamond(right.transform, new Vector2(0.5f, 1f), new Vector2(0, -150));

            // Şüpheli / Motif / Fırsat alanları
            float y = -200;
            suspectValue = Field(right.transform, "ŞÜPHELİ", ref y);
            motiveValue = Field(right.transform, "MOTİF", ref y);
            opportunityValue = Field(right.transform, "FIRSAT", ref y);

            hint = NewText("Hint", right.transform, 24, FontStyles.Italic, textSecond, bodyFont);
            hint.alignment = TextAlignmentOptions.TopLeft;
            var hr = hint.rectTransform;
            hr.anchorMin = new Vector2(0, 1); hr.anchorMax = new Vector2(1, 1);
            hr.pivot = new Vector2(0.5f, 1);
            hr.sizeDelta = new Vector2(-120, 80);
            hr.anchoredPosition = new Vector2(0, y - 16);

            // Geri butonu: koyu kahverengi, ince altın çerçeve
            var bGo = new GameObject("BackButton", typeof(RectTransform));
            bGo.transform.SetParent(right.transform, false);
            var br = (RectTransform)bGo.transform;
            br.anchorMin = br.anchorMax = new Vector2(1, 0);
            br.pivot = new Vector2(1, 0);
            br.sizeDelta = new Vector2(240, 64);
            br.anchoredPosition = Vector2.zero;
            Image bBorder = bGo.AddComponent<Image>();
            bBorder.color = gold;
            Image bFill = NewImage("Fill", bGo.transform, bgSecond);
            Inset(bFill.rectTransform, 1.5f);
            back = bGo.AddComponent<Button>();
            back.targetGraphic = bFill;
            var bc = back.colors;
            bc.normalColor = Color.white;
            bc.highlightedColor = new Color(1.5f, 1.35f, 1.05f, 1f);   // hafif altın parıltı
            bc.selectedColor = Color.white;
            bc.pressedColor = new Color(0.85f, 0.82f, 0.78f, 1f);
            bc.colorMultiplier = 1.6f;
            bc.fadeDuration = 0.12f;
            back.colors = bc;
            backLabel = NewText("Label", bGo.transform, 24, FontStyles.Normal, cream, headingFont);
            backLabel.characterSpacing = 8;
            Stretch(backLabel.rectTransform);

            root.SetActive(false);
        }

        // Etiket (altın, küçük) + değer (krem) içeren küçük çerçeveli alan
        private TMP_Text Field(Transform parent, string label, ref float y)
        {
            var go = new GameObject($"Field_{label}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
            r.pivot = new Vector2(0.5f, 1);
            r.sizeDelta = new Vector2(-120, 64);
            r.anchoredPosition = new Vector2(0, y);

            Image box = NewImage("Box", go.transform, new Color(bgSecond.r, bgSecond.g, bgSecond.b, 0.8f));
            Stretch(box.rectTransform);
            Frame(go.transform, 0, new Color(gold.r, gold.g, gold.b, 0.3f), 1);

            TMP_Text l = NewText("Label", go.transform, 18, FontStyles.Normal, gold, headingFont);
            l.text = label;
            l.characterSpacing = 10;
            l.alignment = TextAlignmentOptions.MidlineLeft;
            var lr = l.rectTransform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(0, 1);
            lr.pivot = new Vector2(0, 0.5f);
            lr.sizeDelta = new Vector2(180, 0);
            lr.anchoredPosition = new Vector2(24, 0);

            TMP_Text v = NewText("Value", go.transform, 26, FontStyles.Normal, cream, bodyFont);
            v.alignment = TextAlignmentOptions.MidlineLeft;
            v.overflowMode = TextOverflowModes.Ellipsis;
            v.textWrappingMode = TextWrappingModes.NoWrap;
            var vr = v.rectTransform;
            vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one;
            vr.offsetMin = new Vector2(210, 0); vr.offsetMax = new Vector2(-20, 0);

            y -= 80;
            return v;
        }

        // İnce dikdörtgen çerçeve (4 çizgi)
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

        // Köşelerde ince L süsler ve küçük noktalar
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

        private void Diamond(Transform parent, Vector2 anchor, Vector2 pos)
        {
            Bar(parent, anchor, pos, new Vector2(9, 9), gold, 45f);
            Bar(parent, anchor, pos, new Vector2(4, 4), bgMain, 45f);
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

        // Deri/kâğıt hissi için yumuşak gürültü dokusu
        private static Sprite NoiseSprite()
        {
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
