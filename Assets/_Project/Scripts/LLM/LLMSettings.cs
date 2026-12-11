using UnityEngine;

namespace TheLastGuest.LLM
{
    // "Çevrimdışı mod" ayarı (GDD 6.7). Açıkken LLM hiç çağrılmaz, oyun sabit cevaplarla oynanır.
    // Ayarlar menüsündeki Toggle bu özelliği değiştirir; değer PlayerPrefs ile saklanır.
    public static class LLMSettings
    {
        private const string Key = "llmOfflineMode";

        public static bool OfflineMode
        {
            get => PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
