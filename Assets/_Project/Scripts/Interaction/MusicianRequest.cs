using UnityEngine;

namespace TheLastGuest.Interaction
{
    // Müzisyenlerden şarkı isteme: her E'ye basışta sıradaki şarkı çalar,
    // listenin sonunda müzik durur. Müzisyenin üstüne eklenir;
    // Collider'ı olmalı ve Layer'ı Interactable olmalı.
    [RequireComponent(typeof(AudioSource))]
    public class MusicianRequest : MonoBehaviour, IInteractable
    {
        [System.Serializable]
        public class Song
        {
            public string title;    // Ekranda görünen ad, örn. "Vivaldi – Kış"
            public AudioClip clip;  // Ses dosyası
        }

        [SerializeField] private Song[] songs;
        [SerializeField] private bool playFirstOnStart = true;

        private AudioSource source;
        private int current = -1;   // -1 = şu an hiçbir şey çalmıyor

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;          // Şarkı bitince başa sarsın
            source.playOnAwake = false;  // Çalmayı biz başlatacağız
        }

        private void Start()
        {
            if (playFirstOnStart && songs.Length > 0) PlaySong(0);
        }

        // Ekranda görünen yazı: sıradaki şarkının adı ya da "durdur"
        public string GetPromptText()
        {
            int next = current + 1;
            if (next >= songs.Length) return "E – Müziği durdur";
            return "E – Şarkı iste: " + songs[next].title;
        }

        // E'ye basılınca: sıradaki şarkıya geç, liste bittiyse durdur
        public void Interact(GameObject interactor)
        {
            int next = current + 1;
            if (next >= songs.Length) Stop();
            else PlaySong(next);
        }

        private void PlaySong(int index)
        {
            current = index;
            source.clip = songs[index].clip;
            source.Play();
        }

        private void Stop()
        {
            current = -1;
            source.Stop();
        }
    }
}