using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastGuest.Core
{
    // Oyunun "hafızası": hangi olaylar oldu, hangi sorular soruldu.
    // Game Over'da SİLİNMEZ (GDD 8.1): checkpoint'e dönünce sadece konum ve NPC'ler sıfırlanır.
    public class StoryFlags : MonoBehaviour
    {
        public static StoryFlags Instance { get; private set; }

        [Tooltip("Test için: Play'e basınca bu bayraklar hazır gelir (örn. readSelimLetter)")]
        [SerializeField] private List<string> startingFlags = new List<string> { StoryFlagIds.ReadSelimLetter };

        [Tooltip("Sadece izlemek için – Inspector'da o anki bayraklar")]
        [SerializeField] private List<string> debugView = new List<string>();

        private readonly HashSet<string> flags = new HashSet<string>();

        public event Action<string> OnFlagSet;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            foreach (string flag in startingFlags)
            {
                Set(flag);
            }
        }

        public bool Has(string flag)
        {
            return !string.IsNullOrEmpty(flag) && flags.Contains(flag);
        }

        public void Set(string flag)
        {
            if (string.IsNullOrEmpty(flag) || !flags.Add(flag)) return;   // Add false dönerse zaten vardı
            debugView.Add(flag);
            Debug.Log($"[StoryFlags] + {flag}");
            OnFlagSet?.Invoke(flag);
        }
    }
}
