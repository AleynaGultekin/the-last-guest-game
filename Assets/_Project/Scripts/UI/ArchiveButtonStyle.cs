using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastGuest.UI
{
    // Sahnedeki düz beyaz butonları arşiv tarzına çevirir (koyu kahve zemin, pirinç çerçeve, elmaslar).
    // Butonun yeri, boyutu ve tıklama bağlantıları olduğu gibi kalır.
    public static class ArchiveButtonStyle
    {
        private static readonly Color bgCard = new Color32(0x30, 0x22, 0x1B, 0xF2);
        private static readonly Color bgHover = new Color32(0x3A, 0x2A, 0x20, 0xFA);
        private static readonly Color gold = new Color32(0xB3, 0x94, 0x5D, 0xFF);
        private static readonly Color goldHi = new Color32(0xF6, 0xE2, 0xAA, 0xFF);
        private static readonly Color cream = new Color32(0xE4, 0xD5, 0xB8, 0xFF);

        public static void Apply(Button b, bool primary = false)
        {
            if (b == null || b.GetComponent<ArchiveStyled>() != null) return;
            b.gameObject.AddComponent<ArchiveStyled>();

            // Çerçeve: butonun kendi Image'ı
            var border = b.GetComponent<Image>();
            if (border == null) border = b.gameObject.AddComponent<Image>();
            border.sprite = null;
            border.type = Image.Type.Simple;
            border.color = new Color(gold.r, gold.g, gold.b, primary ? 1f : 0.8f);
            b.targetGraphic = border;
            b.transition = Selectable.Transition.None;

            // İç zemin (yazının arkasında)
            Image inner = NewImage("ArchiveBg", b.transform, bgCard);
            Inset(inner.rectTransform, primary ? 2f : 1f);
            inner.transform.SetSiblingIndex(0);

            // İnce iç çizgi
            Image line = NewImage("ArchiveInner", b.transform, new Color(gold.r, gold.g, gold.b, 0.25f));
            Inset(line.rectTransform, 5);
            line.transform.SetSiblingIndex(1);
            Image lineIn = NewImage("Fill", line.transform, bgCard);
            Inset(lineIn.rectTransform, 1);

            // Yanlarda elmaslar
            Diamond(b.transform, new Vector2(0, 0.5f), gold);
            Diamond(b.transform, new Vector2(1, 0.5f), gold);

            // Yazı
            TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
            Text legacy = label == null ? b.GetComponentInChildren<Text>(true) : null;
            if (label != null)
            {
                label.text = label.text.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
                label.color = cream;
                label.characterSpacing = 12;
                label.fontStyle = FontStyles.Normal;
                label.transform.SetAsLastSibling();
            }
            else if (legacy != null)
            {
                legacy.text = legacy.text.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
                legacy.color = cream;
                legacy.transform.SetAsLastSibling();
            }

            // Üstüne gelince aydınlansın
            var trig = b.gameObject.GetComponent<EventTrigger>() ?? b.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                inner.color = bgHover; lineIn.color = bgHover;
                if (label != null) label.color = goldHi; else if (legacy != null) legacy.color = goldHi;
            });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                inner.color = bgCard; lineIn.color = bgCard;
                if (label != null) label.color = cream; else if (legacy != null) legacy.color = cream;
            });
            trig.triggers.Add(enter);
            trig.triggers.Add(exit);
        }

        private class ArchiveStyled : MonoBehaviour { }

        private static void Diamond(Transform parent, Vector2 anchor, Color c)
        {
            Image d = NewImage("ArchiveDiamond", parent, c);
            var r = d.rectTransform;
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = new Vector2(9, 9);
            r.anchoredPosition = Vector2.zero;
            r.localRotation = Quaternion.Euler(0, 0, 45);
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

        private static void Inset(RectTransform rt, float px)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(px, px);
            rt.offsetMax = new Vector2(-px, -px);
        }
    }
}
