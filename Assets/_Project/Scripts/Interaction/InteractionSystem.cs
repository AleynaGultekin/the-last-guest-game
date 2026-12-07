using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using TheLastGuest.Core;

namespace TheLastGuest.Interaction
{
    // Kameranın baktığı yere ışın atar; IInteractable bulursa yazıyı gösterir, E'ye basılınca çalıştırır
    public class InteractionSystem : MonoBehaviour
    {
        [SerializeField] private InputActionReference interactAction;
        [SerializeField] private Transform rayOrigin;          // CameraRoot
        [SerializeField] private float maxDistance = 2.5f;
        [SerializeField] private LayerMask interactMask;        // Interactable + NPC + Environment
        [SerializeField] private TMP_Text promptLabel;          // ekrandaki "E – ..." yazısı

        private IInteractable current;

        private void OnEnable() => interactAction.action.Enable();

        private void Update()
        {
            bool canInteract = GameManager.Instance == null || GameManager.Instance.State == GameState.Playing;
            current = canInteract ? FindTarget() : null;

            if (promptLabel != null)
            {
                promptLabel.text = current != null ? current.GetPromptText() : "";
            }

            if (current != null && interactAction.action.WasPressedThisFrame())
            {
                current.Interact(gameObject);
            }
        }

        private IInteractable FindTarget()
        {
            Ray ray = new Ray(rayOrigin.position, rayOrigin.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactMask, QueryTriggerInteraction.Ignore))
            {
                // Duvara çarptıysa null döner, böylece duvarın arkasındakiyle etkileşilmez
                return hit.collider.GetComponentInParent<IInteractable>();
            }
            return null;
        }
    }
}