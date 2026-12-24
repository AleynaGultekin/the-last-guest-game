using UnityEngine;

namespace TheLastGuest.Player
{
    // Player objesine eklenir. Yürürken / koşarken sırayla adım sesi çalar.
    [RequireComponent(typeof(AudioSource))]
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] private PlayerMovement movement;
        [Tooltip("Birkaç farklı adım sesi koy; rastgele seçilir")]
        [SerializeField] private AudioClip[] stepSounds;
        [SerializeField] private float walkInterval = 0.5f;
        [SerializeField] private float sprintInterval = 0.32f;
        [SerializeField] private float minSpeed = 0.5f;
        [SerializeField, Range(0f, 1f)] private float volume = 0.5f;

        private AudioSource source;
        private float timer;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            if (movement == null) movement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            if (movement == null || stepSounds == null || stepSounds.Length == 0) return;
            if (!movement.IsGrounded || movement.CurrentSpeed < minSpeed || Time.timeScale == 0f)
            {
                timer = 0f;
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = movement.IsSprinting ? sprintInterval : walkInterval;

            AudioClip clip = stepSounds[Random.Range(0, stepSounds.Length)];
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clip, movement.IsSprinting ? volume * 1.3f : volume);
        }
    }
}
