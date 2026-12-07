using UnityEngine;

namespace TheLastGuest.Interaction
{
    // Bakılıp E'ye basılabilen her şey bunu uygular (kanıt, kapı, NPC)
    public interface IInteractable
    {
        string GetPromptText();              // örn. "E – İncele"
        void Interact(GameObject interactor);
    }
}