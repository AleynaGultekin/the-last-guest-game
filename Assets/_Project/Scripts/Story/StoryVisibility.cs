using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.Story
{
    // Koşul sağlanınca hedef objeleri açar, sağlanmıyorsa kapatır.
    // Örnek: Murat, Leyla ve Baran ilk konuşma duyulana kadar ortalıkta görünmesin
    // (Show Condition > Required Flags: heardStudyArgument).
    // Bu bileşeni hedeflerin DIŞINDA, her zaman açık bir objeye koy (kapalı obje script çalıştıramaz).
    public class StoryVisibility : MonoBehaviour
    {
        [SerializeField] private StoryCondition showCondition = new StoryCondition();
        [SerializeField] private GameObject[] targets = new GameObject[0];
        [Tooltip("Koşul ters çevrilsin mi (koşul sağlanınca GİZLE)")]
        [SerializeField] private bool invert;
        [SerializeField] private float checkInterval = 0.25f;

        private bool? lastShown;
        private float timer;

        private void Start() => Refresh(true);

        private void Update()
        {
            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = checkInterval;
            Refresh(false);
        }

        private void Refresh(bool force)
        {
            bool show = showCondition.IsMet() != invert;
            if (!force && lastShown == show) return;
            lastShown = show;
            foreach (GameObject t in targets)
                if (t != null && t.activeSelf != show) t.SetActive(show);
        }
    }
}
