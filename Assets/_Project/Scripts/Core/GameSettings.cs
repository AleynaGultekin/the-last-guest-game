using UnityEngine;

namespace TheLastGuest.Core
{
    // Oyuncu ayarları (GDD 6.6–6.7): ses seviyesi ve fare hassasiyeti. PlayerPrefs'te saklanır.
    // Çevrimdışı LLM modu LLMSettings'te.
    public static class GameSettings
    {
        private const string VolumeKey = "masterVolume";
        private const string SensitivityKey = "mouseSensitivity";

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(VolumeKey, 0.8f);
            set
            {
                PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
                PlayerPrefs.Save();
                AudioListener.volume = MasterVolume;
            }
        }

        // Çarpan: 1 = PlayerLook'taki varsayılan hassasiyet
        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, 1f);
            set
            {
                PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, 0.2f, 3f));
                PlayerPrefs.Save();
            }
        }

        // Oyun açılınca kayıtlı ses seviyesini uygula
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyOnStart() => AudioListener.volume = MasterVolume;
    }
}
