using UnityEngine;
using TheLastGuest.Core;

namespace TheLastGuest.Environment
{
    // Audio Source'un yanına eklenir. Ses ancak belirtilen bölüme gelince yavaşça açılır.
    // Örn. kalabalık uğultusu Bölüm 2'den itibaren (Bölüm 1'de oyuncu bahçede).
    [RequireComponent(typeof(AudioSource))]
    public class ChapterAudio : MonoBehaviour
    {
        [SerializeField, Range(1, 5)] private int startChapter = 2;
        [SerializeField, Range(0f, 1f)] private float volume = 0.4f;
        [SerializeField] private float fadeInSeconds = 3f;

        private AudioSource source;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.Stop();
            source.volume = 0f;
        }

        private void Update()
        {
            int chapter = ChapterManager.Instance != null ? ChapterManager.Instance.CurrentChapter : 1;
            if (chapter < startChapter) return;

            if (!source.isPlaying) source.Play();
            if (source.volume < volume)
                source.volume = Mathf.MoveTowards(source.volume, volume, volume / Mathf.Max(0.01f, fadeInSeconds) * Time.unscaledDeltaTime);
        }
    }
}
