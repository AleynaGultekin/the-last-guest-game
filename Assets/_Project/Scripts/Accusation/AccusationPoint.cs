using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Interaction;

namespace TheLastGuest.Accusation
{
    // Salondaki sarkaçlı saate eklenir. E'ye basınca Bölüm 5 başlar (CP5 checkpoint'i etkin olur) ve suçlama ekranı açılır.
    public class AccusationPoint : MonoBehaviour, IInteractable
    {
        [SerializeField] private string promptText = "E – Suçluyu belirle";
        [SerializeField, Range(1, 5)] private int chapterOnUse = 5;
        [Tooltip("Bu bölümden önce saat kilitli")]
        [SerializeField, Range(1, 5)] private int requiredChapter = 5;
        [SerializeField] private string notReadyPrompt = "Henüz hazır değilim… Önce iki kanıt zincirini tamamlamalıyım.";

        private bool Ready => ChapterManager.Instance == null || ChapterManager.Instance.CurrentChapter >= requiredChapter;

        public string GetPromptText() => Ready ? promptText : notReadyPrompt;

        public void Interact(GameObject interactor)
        {
            if (!Ready) return;
            if (ChapterManager.Instance != null) ChapterManager.Instance.SetChapter(chapterOnUse);
            AccusationController.Instance.Begin();
        }
    }
}
