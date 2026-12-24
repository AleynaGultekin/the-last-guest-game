using UnityEngine;

namespace TheLastGuest.Environment
{
    // Sahnede boş bir objeye (örn. GameManager) eklenir. Arka plan müziğini döngüde çalar.
    [RequireComponent(typeof(AudioSource))]
    public class BackgroundMusic : MonoBehaviour
    {
        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float volume = 0.25f;
        [SerializeField] private float fadeInSeconds = 3f;

        private AudioSource source;

        private void Start()
        {
            source = GetComponent<AudioSource>();
            if (music == null) return;
            source.clip = music;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.Play();
        }

        private void Update()
        {
            if (source == null || !source.isPlaying || source.volume >= volume) return;
            source.volume = Mathf.MoveTowards(source.volume, volume, volume / Mathf.Max(0.01f, fadeInSeconds) * Time.unscaledDeltaTime);
        }
    }
}
