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

        [Header("Odaya göre ses (isteğe bağlı)")]
        [Tooltip("Oyuncu bu alanlardayken ses kısılır (örn. Study, Library)")]
        [SerializeField] private Collider[] quietZones;
        [SerializeField, Range(0f, 1f)] private float quietMultiplier = 0.35f;
        [Tooltip("Oyuncu bu alanlardayken ses tamamen kapanır (örn. Mahzen)")]
        [SerializeField] private Collider[] silentZones;
        [Tooltip("Ses seviyesi değişirken geçiş hızı (saniye)")]
        [SerializeField] private float zoneFadeSeconds = 1f;

        private AudioSource source;
        private Transform player;
        private bool reachedFull;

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

            float target = volume * ZoneMultiplier();
            float fade = source.volume < target && !reachedFull ? fadeInSeconds : zoneFadeSeconds;
            source.volume = Mathf.MoveTowards(source.volume, target, volume / Mathf.Max(0.01f, fade) * Time.unscaledDeltaTime);
            if (source.volume >= target - 0.001f) reachedFull = true;
        }

        private float ZoneMultiplier()
        {
            if (player == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p == null) return 1f;
                player = p.transform;
            }
            Vector3 pos = player.position + Vector3.up * 0.9f;
            if (InAny(silentZones, pos)) return 0f;
            if (InAny(quietZones, pos)) return quietMultiplier;
            return 1f;
        }

        private static bool InAny(Collider[] zones, Vector3 pos)
        {
            if (zones == null) return false;
            foreach (Collider c in zones)
                if (c != null && c.bounds.Contains(pos)) return true;
            return false;
        }
    }
}
