using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.Evidence;

namespace TheLastGuest.UI
{
    // Kanıt Günlüğü (Tab). Zincirler ayrı başlıklar altında, tamamlanan zincir işaretli (GDD 5.1, 6.7).
    // Açıkken oyun durur (GameState.Paused). Görünüm kodla kurulur (arşiv tarzı: ceviz/deri panel, pirinç çerçeve).
    // Solda kanıt kartları, sağda seçili kanıtın resmi, başlığı, yeri ve açıklaması.
    public class JournalUI : MonoBehaviour
    {
        [Header("Eski arayüz (gizlenir)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text listLabel;
        [SerializeField] private TMP_Text detailLabel;

        [SerializeField] private ChainDefinition[] chains;
        [SerializeField] private string unknownText = "???";

        [Header("Görünüm")]
        [SerializeField] private TMP_FontAsset headingFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        private static readonly Color bgMain = new Color32(0x21, 0x17, 0x13, 0xFF);
        private static readonly Color bgCard = new Color32(0x30, 0x22, 0x1B, 0xFF);
        private static readonly Color bgHover = new Color32(0x3A, 0x2A, 0x20, 0xFF);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);
        private static readonly Color muted = new Color32(0xA9, 0x9A, 0x83, 0xFF);

        private bool isOpen;
        private GameObject root;
        private RectTransform listContent;
        private ScrollRect listScroll;
        private TMP_Text countText, dTitle, dLocation, dBody, dEmpty;
        private Image dPicture;
        private GameObject dPictureBox, dDetailGroup;
        private RectTransform dBodyContent, dBodyArea;

        private readonly List<(EvidenceData data, Image bg, GameObject frame)> rows = new List<(EvidenceData, Image, GameObject)>();
        private EvidenceData selected;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
            Build();
            root.SetActive(false);
            EvidenceManager.Instance.OnEvidenceCollected += _ => { if (isOpen) Refresh(); };
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.tabKey.wasPressedThisFrame)
            {
                if (isOpen) Close();
                else if (GameManager.Instance.State == GameState.Playing) Open();
            }
            else if (isOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
            else if (isOpen && rows.Count > 0)
            {
                // Klavyeyle de gezilebilsin: W/S veya ok tuşları
                int dir = 0;
                if (Keyboard.current.downArrowKey.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) dir = 1;
                if (Keyboard.current.upArrowKey.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) dir = -1;
                if (dir != 0)
                {
                    int i = rows.FindIndex(r => r.data == selected);
                    i = Mathf.Clamp(i + dir, 0, rows.Count - 1);
                    Select(rows[i].data);
                }
            }
        }

        private void Open()
        {
            isOpen = true;
            root.SetActive(true);
            GameManager.Instance.SetState(GameState.Paused);
            selected = null;
            Refresh();
            listScroll.verticalNormalizedPosition = 1f;
        }

        private void Close()
        {
            isOpen = false;
            root.SetActive(false);
            if (GameManager.Instance.State == GameState.Paused)
                GameManager.Instance.SetState(GameState.Playing);
        }

        // ---------- İçerik ----------

        private void Refresh()
        {
            IReadOnlyList<EvidenceData> collected = EvidenceManager.Instance.Collected;
            foreach (Transform c in listContent) Destroy(c.gameObject);
            rows.Clear();

            HashSet<string> inAChain = new HashSet<string>();
            int doneChains = 0, number = 1;

            foreach (ChainDefinition chain in chains)
            {
                bool done = StoryFlags.Instance.Has(chain.completedFlag);
                if (done) doneChains++;
                int found = 0;
                foreach (string id in chain.evidenceIds) if (Find(collected, id) != null) found++;

                SectionHeader(chain.displayName, done ? "TAMAMLANDI" : $"{found}/{chain.evidenceIds.Length}", done);
                foreach (string id in chain.evidenceIds)
                {
                    inAChain.Add(id);
                    EvidenceData e = Find(collected, id);
                    Row(e, number++);
                }
            }

            // Zincire ait olmayan kanıtlar (destek, Kemal'in sırrı, gizli oda...)
            List<EvidenceData> others = new List<EvidenceData>();
            foreach (EvidenceData e in collected) if (!inAChain.Contains(e.evidenceId)) others.Add(e);
            SectionHeader("Diğer kanıtlar", others.Count.ToString(), false);
            if (others.Count == 0) EmptyNote("Henüz yok");
            foreach (EvidenceData e in others) Row(e, number++);

            countText.text = $"{collected.Count} KANIT  ·  {doneChains}/{chains.Length} ZİNCİR";

            // Varsayılan seçim: en son bulunan kanıt
            if (selected == null || !Contains(collected, selected))
                selected = collected.Count > 0 ? collected[collected.Count - 1] : null;
            Select(selected);
        }

        private void Select(EvidenceData e)
        {
            selected = e;
            foreach (var r in rows)
            {
                bool on = r.data == e;
                r.bg.color = on ? bgHover : bgCard;
                r.frame.SetActive(on);
            }

            dEmpty.gameObject.SetActive(e == null);
            dDetailGroup.SetActive(e != null);
            if (e == null) return;

            bool hasImage = e.image != null;
            dPictureBox.SetActive(hasImage);
            dPicture.sprite = e.image;
            dTitle.text = e.displayName;
            dLocation.text = string.IsNullOrEmpty(e.location) ? "" : e.location.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            dBody.text = e.description;

            // Resim yoksa yazı alanı yukarı çıksın
            var br = dBodyArea;
            br.offsetMax = new Vector2(br.offsetMax.x, hasImage ? -480f : -150f);
            dBodyContent.anchoredPosition = Vector2.zero;
        }

        private void SectionHeader(string title, string badge, bool done)
        {
            var go = new GameObject("Section", typeof(RectTransform));
            go.transform.SetParent(listContent, false);
            go.AddComponent<LayoutElement>().minHeight = 58;

            TMP_Text t = NewText("Title", go.transform, 19, FontStyles.Normal, gold, headingFont);
            t.text = title.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
            t.characterSpacing = 6;
            t.alignment = TextAlignmentOptions.BottomLeft;
            var tr = t.rectTransform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
            tr.offsetMin = new Vector2(4, 12); tr.offsetMax = new Vector2(-130, 0);

            // Durum rozeti
            Image pill = NewImage("Badge", go.transform, done ? new Color(gold.r, gold.g, gold.b, 0.9f) : new Color(gold.r, gold.g, gold.b, 0.35f));
            var pr = pill.rectTransform;
            pr.anchorMin = pr.anchorMax = new Vector2(1, 0);
            pr.pivot = new Vector2(1, 0);
            pr.sizeDelta = new Vector2(done ? 120 : 56, 24);
            pr.anchoredPosition = new Vector2(-4, 14);
            Image pillIn = NewImage("In", pill.transform, done ? gold : bgMain);
            Inset(pillIn.rectTransform, 1);
            TMP_Text pt = NewText("T", pill.transform, 13, FontStyles.Normal, done ? bgMain : gold, headingFont);
            pt.text = badge; pt.characterSpacing = 4;
            Stretch(pt.rectTransform);

            // Alt çizgi
            Image line = NewImage("Line", go.transform, new Color(gold.r, gold.g, gold.b, 0.35f));
            var lr = line.rectTransform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 0);
            lr.sizeDelta = new Vector2(0, 1); lr.anchoredPosition = new Vector2(0, 6);
        }

        private void Row(EvidenceData e, int number)
        {
            var go = new GameObject("Card", typeof(RectTransform));
            go.transform.SetParent(listContent, false);
            go.AddComponent<LayoutElement>().minHeight = 52;
            Image bg = go.AddComponent<Image>();
            bg.color = bgCard;
            bg.raycastTarget = e != null;

            // Sol pirinç sekme
            Image tab = NewImage("Tab", go.transform, e != null ? gold : new Color(muted.r, muted.g, muted.b, 0.25f));
            var tbr = tab.rectTransform;
            tbr.anchorMin = new Vector2(0, 0); tbr.anchorMax = new Vector2(0, 1);
            tbr.pivot = new Vector2(0, 0.5f);
            tbr.sizeDelta = new Vector2(3, -12); tbr.anchoredPosition = Vector2.zero;

            TMP_Text num = NewText("No", go.transform, 15, FontStyles.Normal, e != null ? gold : new Color(muted.r, muted.g, muted.b, 0.4f), headingFont);
            num.text = number.ToString("00");
            num.alignment = TextAlignmentOptions.Left;
            var nr = num.rectTransform;
            nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(0, 1);
            nr.pivot = new Vector2(0, 0.5f);
            nr.sizeDelta = new Vector2(40, 0); nr.anchoredPosition = new Vector2(18, 0);

            TMP_Text label = NewText("Name", go.transform, 21, e != null ? FontStyles.Normal : FontStyles.Italic,
                                     e != null ? cream : new Color(muted.r, muted.g, muted.b, 0.45f), bodyFont);
            label.text = e != null ? e.displayName : unknownText;
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var lr = label.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(64, 0); lr.offsetMax = new Vector2(-14, 0);

            // Seçili kart çerçevesi
            var frame = new GameObject("Selected", typeof(RectTransform));
            frame.transform.SetParent(go.transform, false);
            Stretch((RectTransform)frame.transform);
            Frame(frame.transform, 0, new Color(gold.r, gold.g, gold.b, 0.8f), 1);
            frame.SetActive(false);

            if (e == null) return;
            Button b = go.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => Select(e));
            rows.Add((e, bg, frame));
        }

        private void EmptyNote(string text)
        {
            TMP_Text t = NewText("Empty", listContent, 19, FontStyles.Italic, new Color(muted.r, muted.g, muted.b, 0.6f), bodyFont);
            t.text = text;
            t.alignment = TextAlignmentOptions.Left;
            t.gameObject.AddComponent<LayoutElement>().minHeight = 40;
        }

        // ---------- Arayüzü kur ----------

        private void Build()
        {
            root = new GameObject("JournalCanvas", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            Image dim = NewImage("Dim", root.transform, new Color(0.04f, 0.025f, 0.02f, 0.82f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            // Ana panel
            Image border = NewImage("Border", root.transform, new Color(gold.r, gold.g, gold.b, 0.8f));
            var pr = border.rectTransform;
            pr.anchorMin = new Vector2(0.07f, 0.07f); pr.anchorMax = new Vector2(0.93f, 0.93f);
            pr.offsetMin = pr.offsetMax = Vector2.zero;
            Image bg = NewImage("Bg", border.transform, bgMain);
            Inset(bg.rectTransform, 2);
            Image leather = NewImage("Leather", bg.transform, new Color(0.55f, 0.38f, 0.26f, 0.10f));
            leather.sprite = NoiseSprite(); leather.type = Image.Type.Tiled;
            Stretch(leather.rectTransform);
            Frame(bg.transform, 12, new Color(gold.r, gold.g, gold.b, 0.3f), 1);
            Corners(bg.transform, 12);
            Transform p = bg.transform;

            // Başlık
            TMP_Text kicker = NewText("Kicker", p, 15, FontStyles.Normal, gold, headingFont);
            kicker.text = "THE LAST GUEST  ·  DOSYA";
            kicker.characterSpacing = 14;
            Place(kicker.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -42), 24);

            TMP_Text title = NewText("Title", p, 46, FontStyles.Normal, cream, headingFont);
            title.text = "KANIT GÜNLÜĞÜ";
            title.characterSpacing = 8;
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -68), 60);

            Bar(p, new Vector2(0.5f, 1), new Vector2(-150, -140), new Vector2(240, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(150, -140), new Vector2(240, 1), new Color(gold.r, gold.g, gold.b, 0.6f));
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(9, 9), gold, 45f);
            Bar(p, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(4, 4), bgMain, 45f);

            countText = NewText("Count", p, 14, FontStyles.Normal, muted, headingFont);
            countText.characterSpacing = 8;
            Place(countText.rectTransform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -158), 22);

            // Sol: kart listesi
            var listArea = new GameObject("List", typeof(RectTransform));
            listArea.transform.SetParent(p, false);
            var la = (RectTransform)listArea.transform;
            la.anchorMin = new Vector2(0.04f, 0); la.anchorMax = new Vector2(0.40f, 1);
            la.offsetMin = new Vector2(0, 80); la.offsetMax = new Vector2(0, -196);
            listScroll = MakeScroll(listArea.transform, out listContent, 8);

            // Orta ayraç
            Image sep = NewImage("Sep", p, new Color(gold.r, gold.g, gold.b, 0.3f));
            var sr = sep.rectTransform;
            sr.anchorMin = new Vector2(0.43f, 0); sr.anchorMax = new Vector2(0.43f, 1);
            sr.sizeDelta = new Vector2(1, 0);
            sr.offsetMin = new Vector2(0, 90); sr.offsetMax = new Vector2(1, -206);

            // Sağ: detay
            var detail = new GameObject("Detail", typeof(RectTransform));
            detail.transform.SetParent(p, false);
            var da = (RectTransform)detail.transform;
            da.anchorMin = new Vector2(0.46f, 0); da.anchorMax = new Vector2(0.96f, 1);
            da.offsetMin = new Vector2(0, 80); da.offsetMax = new Vector2(0, -196);

            dEmpty = NewText("Empty", detail.transform, 24, FontStyles.Italic, muted, bodyFont);
            dEmpty.text = "Henüz kanıt toplamadın.";
            Stretch(dEmpty.rectTransform);

            dDetailGroup = new GameObject("Group", typeof(RectTransform));
            dDetailGroup.transform.SetParent(detail.transform, false);
            Stretch((RectTransform)dDetailGroup.transform);
            Transform g = dDetailGroup.transform;

            // Resim çerçevesi
            Image picBorder = NewImage("PictureFrame", g, new Color(gold.r, gold.g, gold.b, 0.55f));
            dPictureBox = picBorder.gameObject;
            var pbr = picBorder.rectTransform;
            pbr.anchorMin = new Vector2(0, 1); pbr.anchorMax = new Vector2(1, 1);
            pbr.pivot = new Vector2(0.5f, 1);
            pbr.sizeDelta = new Vector2(0, 320); pbr.anchoredPosition = Vector2.zero;
            Image picBg = NewImage("PictureBg", picBorder.transform, new Color(0.08f, 0.055f, 0.045f, 1f));
            Inset(picBg.rectTransform, 1);
            dPicture = NewImage("Picture", picBg.transform, Color.white);
            dPicture.preserveAspect = true;
            Inset(dPicture.rectTransform, 10);

            // Başlık + yer (resmin altında; resim yoksa en üstte)
            dTitle = NewText("Title", g, 34, FontStyles.Normal, cream, headingFont);
            dTitle.alignment = TextAlignmentOptions.BottomLeft;
            dLocation = NewText("Location", g, 14, FontStyles.Normal, gold, headingFont);
            dLocation.characterSpacing = 8;
            dLocation.alignment = TextAlignmentOptions.TopLeft;

            // Açıklama (kaydırılabilir)
            var bodyArea = new GameObject("Body", typeof(RectTransform));
            bodyArea.transform.SetParent(g, false);
            var ba = (RectTransform)bodyArea.transform;
            dBodyArea = ba;
            ba.anchorMin = Vector2.zero; ba.anchorMax = Vector2.one;
            ba.offsetMin = Vector2.zero; ba.offsetMax = new Vector2(0, -480);
            MakeScroll(bodyArea.transform, out dBodyContent, 0);
            dBody = NewText("Text", dBodyContent, 24, FontStyles.Normal, cream, bodyFont);
            dBody.alignment = TextAlignmentOptions.TopLeft;
            dBody.lineSpacing = 8;

            // Başlık ve yer, açıklama alanının hemen üstüne bağlı kalsın
            var follow = bodyArea.AddComponent<HeaderFollower>();
            follow.Init(ba, dTitle.rectTransform, dLocation.rectTransform, gold);

            // Alt ipucu
            TMP_Text hint = NewText("Hint", p, 15, FontStyles.Normal, muted, headingFont);
            hint.text = "W / S  ·  SEÇ          TAB / ESC  ·  KAPAT";
            hint.characterSpacing = 8;
            var hint_r = hint.rectTransform;
            hint_r.anchorMin = new Vector2(0, 0); hint_r.anchorMax = new Vector2(1, 0);
            hint_r.pivot = new Vector2(0.5f, 0);
            hint_r.sizeDelta = new Vector2(0, 24); hint_r.anchoredPosition = new Vector2(0, 38);

            Image vign = NewImage("Vignette", root.transform, new Color(0, 0, 0, 0.55f));
            vign.sprite = VignetteSprite();
            Stretch(vign.rectTransform);
            vign.transform.SetSiblingIndex(1);
        }

        // Başlığı ve yeri açıklama alanının üstüne yerleştirir (resim açık/kapalıyken de doğru dursun)
        private class HeaderFollower : MonoBehaviour
        {
            private RectTransform body, title, location;
            private RectTransform line;

            public void Init(RectTransform b, RectTransform t, RectTransform l, Color gold)
            {
                body = b; title = t; location = l;
                var go = new GameObject("TitleLine", typeof(RectTransform));
                go.transform.SetParent(b.parent, false);
                var img = go.AddComponent<Image>();
                img.color = new Color(gold.r, gold.g, gold.b, 0.45f);
                img.raycastTarget = false;
                line = (RectTransform)go.transform;
                foreach (var r in new[] { title, location, line })
                {
                    r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1);
                    r.pivot = new Vector2(0.5f, 0);
                }
                LateUpdate();
            }

            private void LateUpdate()
            {
                float top = body.offsetMax.y;   // negatif: üstten boşluk
                location.sizeDelta = new Vector2(0, 22); location.anchoredPosition = new Vector2(0, top + 18);
                line.sizeDelta = new Vector2(0, 1); line.anchoredPosition = new Vector2(0, top + 46);
                title.sizeDelta = new Vector2(0, 48); title.anchoredPosition = new Vector2(0, top + 52);
            }
        }

        private ScrollRect MakeScroll(Transform parent, out RectTransform content, float spacing)
        {
            var go = new GameObject("Scroll", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Stretch((RectTransform)go.transform);
            var sr = go.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;

            var vp = new GameObject("Viewport", typeof(RectTransform));
            vp.transform.SetParent(go.transform, false);
            Stretch((RectTransform)vp.transform);
            vp.AddComponent<RectMask2D>();
            var vpImg = vp.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0);

            var c = new GameObject("Content", typeof(RectTransform));
            c.transform.SetParent(vp.transform, false);
            content = (RectTransform)c.transform;
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var vl = c.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.childControlWidth = true; vl.childControlHeight = true;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(0, 12, 0, 0);
            c.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = (RectTransform)vp.transform;
            sr.content = content;
            return sr;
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

        private static void Place(RectTransform r, Vector2 min, Vector2 max, Vector2 pos, float height)
        {
            r.anchorMin = min; r.anchorMax = max;
            r.pivot = new Vector2(0.5f, 1);
            r.sizeDelta = new Vector2(0, height);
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

        private static EvidenceData Find(IReadOnlyList<EvidenceData> list, string id)
        {
            foreach (EvidenceData e in list) if (e.evidenceId == id) return e;
            return null;
        }

        private static bool Contains(IReadOnlyList<EvidenceData> list, EvidenceData d)
        {
            foreach (EvidenceData e in list) if (e == d) return true;
            return false;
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
