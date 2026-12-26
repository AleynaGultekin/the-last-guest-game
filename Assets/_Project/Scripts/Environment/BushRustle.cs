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
            source.PlayOneShot(clip, volume);
        }
    }
}
