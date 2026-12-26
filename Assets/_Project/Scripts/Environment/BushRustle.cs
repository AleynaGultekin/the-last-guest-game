using System.Collections;
using UnityEngine;

namespace TheLastGuest.Environment
{
    // Çalı hışırtısı: oyuncu alanın içine girince/çıkınca ve içinde yürürken hışırtı sesi çalar.
    // Saklanma kutusunun (HidingSpot) olduğu objeye eklenir; aynı Box Collider'ın sınırlarını kullanır.
    [RequireComponent(typeof(Collider))]
    public class BushRustle : MonoBehaviour
    {
        [SerializeField] private AudioClip[] rustleClips;     // bir veya birkaç hışırtı sesi
        [SerializeField, Range(0f, 1f)] private float volume = 0.7f;
        [Tooltip("İçeride yürürken kaç saniyede bir hışırdasın")]
        [SerializeField] private float walkInterval = 0.6f;
        [SerializeField] private float playerCenterHeight = 0.9f;
        [Tooltip("Uzun ses dosyasından her seferinde en fazla bu kadar saniye çalınır (sonu yumuşakça kısılır)")]
        [SerializeField] private float maxSeconds = 0.8f;
        [Tooltip("Uzun dosyanın rastgele bir yerinden başla (her hışırtı farklı duyulsun)")]
        [SerializeField] private bool randomStart = true;

        private Collider area;
        private Transform player;
        private AudioSource source;
        private bool inside;
        private Vector3 lastPos;
        private float timer;

        private void Awake()
        {
            area = GetComponent<Collider>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;      // 3B ses: yakındayken duyulur
            source.minDistance = 2f;
            source.maxDistance = 15f;
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) { player = p.transform; lastPos = player.position; }
        }

        private void Update()
        {
            if (player == null || rustleClips == null || rustleClips.Length == 0) return;

            bool now = area.bounds.Contains(player.position + Vector3.up * playerCenterHeight);
            if (now != inside)
            {
                inside = now;
                Play();          // girerken ve çıkarken
                timer = 0f;
            }
            else if (inside)
            {
                // İçeride hareket ediyorsa ara ara hışırda
                float moved = (player.position - lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                timer += Time.deltaTime;
                if (moved > 0.5f && timer >= walkInterval) { Play(); timer = 0f; }
            }
            lastPos = player.position;
        }

        private void Play()
        {
            AudioClip clip = rustleClips[Random.Range(0, rustleClips.Length)];
            if (clip == null) return;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.clip = clip;
            source.volume = volume;
            float maxStart = Mathf.Max(0f, clip.length - maxSeconds);
            source.time = randomStart ? Random.Range(0f, maxStart) : 0f;
            source.Play();
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(FadeOutAfter(maxSeconds));
        }

        private Coroutine fadeRoutine;

        // Belirlenen süre dolunca sesi 0.15 sn'de kısıp durdurur
        private IEnumerator FadeOutAfter(float seconds)
        {
            const float fade = 0.15f;
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - fade));
            float start = source.volume;
            for (float t = 0; t < fade; t += Time.deltaTime)
            {
                source.volume = Mathf.Lerp(start, 0f, t / fade);
                yield return null;
            }
            source.Stop();
            source.volume = volume;
            fadeRoutine = null;
        }
    }
}
