using System;
using UnityEngine;
using UnityEngine.UI;
using TheLastGuest.Core;
using TheLastGuest.LLM;

namespace TheLastGuest.UI
{
    // Ayarlar paneli: ses, fare hassasiyeti, çevrimdışı mod. Ana menüde ve pause menüsünde aynı panel kullanılır.
    public class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Slider volumeSlider;        // 0..1
        [SerializeField] private Slider sensitivitySlider;   // 0.2..3
        [SerializeField] private Toggle offlineToggle;
        [SerializeField] private Button backButton;

        public bool IsOpen => panel.activeSelf;
        public event Action OnClosed;

        private void Awake()
        {
            panel.SetActive(false);
            volumeSlider.minValue = 0f; volumeSlider.maxValue = 1f;
            sensitivitySlider.minValue = 0.2f; sensitivitySlider.maxValue = 3f;

            volumeSlider.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
            sensitivitySlider.onValueChanged.AddListener(v => GameSettings.MouseSensitivity = v);
            offlineToggle.onValueChanged.AddListener(v => LLMSettings.OfflineMode = v);
            backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            offlineToggle.SetIsOnWithoutNotify(LLMSettings.OfflineMode);
            panel.SetActive(true);
        }

        public void Close()
        {
            if (!panel.activeSelf) return;
            panel.SetActive(false);
            OnClosed?.Invoke();
        }
    }
}
