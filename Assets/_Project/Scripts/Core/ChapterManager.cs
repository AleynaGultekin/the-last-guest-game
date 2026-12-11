using System;
using UnityEngine;

namespace TheLastGuest.Core
{
    // Hangi bölümdeyiz (1–5)? Bölümler ayrı sahne değil, bu sayı ile ayrılır (GDD 4).
    // Bölüm değişince o bölümün checkpoint'i etkinleşir.
    public class ChapterManager : MonoBehaviour
    {
        public static ChapterManager Instance { get; private set; }

        [SerializeField, Range(1, 5)] private int startChapter = 1;

        public int CurrentChapter { get; private set; }
        public event Action<int> OnChapterChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            CurrentChapter = startChapter;
        }

        private void Start()
        {
            CheckpointManager.Instance?.ActivateForChapter(CurrentChapter);
        }

        public void SetChapter(int chapter)
        {
            if (chapter <= CurrentChapter) return;   // Bölümler sadece ileri gider
            CurrentChapter = chapter;
            Debug.Log($"[Chapter] Bölüm {chapter} başladı");

            CheckpointManager.Instance?.ActivateForChapter(chapter);
            OnChapterChanged?.Invoke(chapter);
        }
    }
}
