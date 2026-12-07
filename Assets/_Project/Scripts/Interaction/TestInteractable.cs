using UnityEngine;

namespace TheLastGuest.Interaction
{
    // Sadece test için: E'ye basınca Console'a yazar ve rengini değiştirir
    public class TestInteractable : MonoBehaviour, IInteractable
    {
        public string GetPromptText() => "E – İncele";

        public void Interact(GameObject interactor)
        {
            Debug.Log($"{name} ile etkileşildi!");
            GetComponent<Renderer>().material.color = Random.ColorHSV();
        }
    }
}