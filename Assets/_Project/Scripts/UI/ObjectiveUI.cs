using System.Collections;
using TMPro;
using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.UI
{
    // Sol üstte o anki görev. Bölüm değişince güncellenir ve kısa süre ekranın ortasında da görünür.
    public class ObjectiveUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text cornerLabel;
        [SerializeField] private CanvasGroup bannerGroup;
        [SerializeField] private TMP_Text bannerLabel;
        [SerializeField] private float bannerSeconds = 3f;

        [Tooltip("Sırayla Bölüm 1..5 görevleri")]
        [SerializeField, TextArea(1, 2)] private string[] objectives =
        {
            "Malikaneye gir. Kemal'in neden çağrıldığını öğren.",
            "Kemal'i ve Selim'i bul.",
            "Selim'in nerede olduğunu öğren. Konuklarla konuş.",
            "Çalışma odasını ve kütüphaneyi araştır. İki kanıt zincirini tamamla.",
            "Suçluyu belirle. Salondaki sarkaçlı saatin önüne git.",
        };

        /// <summary>Bölüm yazısı gösterilirken ya da sırada beklerken true (iç ses bunu bekler).</summary>
        public static bool BannerBusy { get; private set; }

        private void OnDestroy() { BannerBusy = false; }

        private void Start()
        {
            bannerGroup.alpha = 0f;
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
                StartCoroutine(Banner($"Bölüm {chapter}\n<size=70%>{objectives[i]}</size>"));
            }
        }

        private IEnumerator Banner(string text)
        {
            bannerGroup.alpha = 0f;
            // Davetiye / kanıt paneli açıkken bekle, kapanınca göster
            yield return null;
            while (IntroLetterUI.IsBlocking || EvidenceViewerUI.IsBlocking) yield return null;
            bannerLabel.text = text;
            for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { bannerGroup.alpha = t / 0.4f; yield return null; }
            bannerGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(bannerSeconds);
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { bannerGroup.alpha = 1f - t / 0.6f; yield return null; }
            bannerGroup.alpha = 0f;
            BannerBusy = false;
        }
    }
}
