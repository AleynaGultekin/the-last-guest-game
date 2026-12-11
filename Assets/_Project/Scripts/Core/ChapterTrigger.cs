using UnityEngine;

namespace TheLastGuest.Core
{
    // Trigger alanına girince bölümü ilerletir ve/veya bayrak yazar.
    // Örn. Bölüm 2'de tartışmadan kaçıp salona dönünce → Bölüm 3.
    // Ayrıca "kapı önündeki konuşmayı dinledi" gibi bayraklar için de kullanılır.
    [RequireComponent(typeof(Collider))]
    public class ChapterTrigger : MonoBehaviour
    {
        [SerializeField] private StoryCondition condition = new StoryCondition();
        [Tooltip("0 = bölüm değiştirme")]
        [SerializeField, Range(0, 5)] private int setChapter;
        [SerializeField] private string[] setFlags;
        [SerializeField] private bool onlyOnce = true;

        private bool done;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (done || !other.CompareTag("Player") || !condition.IsMet()) return;

            foreach (string flag in setFlags) StoryFlags.Instance.Set(flag);
            if (setChapter > 0) ChapterManager.Instance.SetChapter(setChapter);
            if (onlyOnce) done = true;
        }
    }
}
