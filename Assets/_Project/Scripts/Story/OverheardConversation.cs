using System;
using System.Collections;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.UI;

namespace TheLastGuest.Story
{
    [Serializable]
    public class SpokenLine
    {
        public string speaker;
        [TextArea(1, 3)] public string text;
        public float seconds = 3f;
    }

    // Alana girince satırları altyazı olarak oynatır; hepsi bitince bayrak yazar.
    // Örnek: kapı önündeki konuklar "Doktor Erdem bu yıl gelemedi" → heardInviteeName.
    // İç ses için de kullanılır (konuşan "İç ses", tek satır, playOnStart).
    // mustStayInZone açıksa oyuncu konuşma bitmeden alandan çıkarsa bayrak yazılmaz, tekrar girince baştan başlar.
    public class OverheardConversation : MonoBehaviour
    {
        [SerializeField] private StoryCondition condition = new StoryCondition();
        [SerializeField] private SpokenLine[] lines;
        [SerializeField] private string[] setFlagsWhenDone;
        [SerializeField] private bool mustStayInZone = true;
        [SerializeField] private bool playOnStart;
        [SerializeField] private AudioSource voice;   // İsteğe bağlı: mırıltı / konuşma sesi (3D)

        private bool done;
        private bool playerInside;
        private Coroutine running;

        private void Start()
        {
            if (playOnStart) Begin();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInside = true;
            Begin();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInside = false;
            if (mustStayInZone && running != null)
            {
                StopCoroutine(running);
                running = null;
                SubtitleUI.Instance?.ClearAll();
                if (voice != null) voice.Stop();
            }
        }

        private void Begin()
        {
            if (done || running != null || !condition.IsMet()) return;
            running = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            if (voice != null) voice.Play();
            foreach (SpokenLine line in lines)
            {
                SubtitleUI.Instance?.Show(line.speaker, line.text, line.seconds);
                yield return new WaitForSecondsRealtime(line.seconds + 0.5f);
            }
            if (voice != null) voice.Stop();
            foreach (string flag in setFlagsWhenDone) StoryFlags.Instance.Set(flag);
            done = true;
            running = null;
        }
    }
}
