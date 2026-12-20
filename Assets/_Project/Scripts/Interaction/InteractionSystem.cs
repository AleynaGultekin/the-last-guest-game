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
        [SerializeField] private float maxDistance = 3f;
        [SerializeField] private float aimRadius = 0.25f;       // tam nişan gerekmesin diye ışın kalınlığı
        [SerializeField] private float occlusionTolerance = 0.6f; // önündeki mobilya bu kadar yakınsa yine alınabilir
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

            // 1) Tam bakılan yer etkileşimliyse onu al
            float block = maxDistance;
            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, interactMask, QueryTriggerInteraction.Ignore))
            {
                IInteractable direct = hit.collider.GetComponentInParent<IInteractable>();
                if (direct != null) return direct;
                block = hit.distance;   // önümüzdeki engel (duvar, raf, koltuk)
            }

            // 2) Kalın ışınla etrafa bak: en yakın etkileşimliyi seç, ama duvarın çok gerisindekini alma
            IInteractable best = null;
            float bestDist = float.MaxValue;
            RaycastHit[] hits = Physics.SphereCastAll(ray, aimRadius, maxDistance, interactMask, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit h in hits)
            {
                IInteractable it = h.collider.GetComponentInParent<IInteractable>();
                if (it == null) continue;
                float d = h.distance > 0f ? h.distance : Vector3.Distance(ray.origin, h.collider.bounds.center);
                if (d > block + occlusionTolerance) continue;
                if (d < bestDist) { bestDist = d; best = it; }
            }
            return best;
        }
    }
}