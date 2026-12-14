using System.Collections;
using UnityEngine;
using TheLastGuest.Core;
using TheLastGuest.Evidence;
using TheLastGuest.NPC;

namespace TheLastGuest.Interaction
{
    // Menteşe (pivot) objesine eklenir. E ile açılır/kapanır.
    // requiredEvidenceId veya requiredFlag doluysa o şart sağlanana kadar kilitli kalır.
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private float openDuration = 0.6f;
        [Tooltip("Kapı açılıp kapanırken kaç metreden duyulur (0 = sessiz)")]
        [SerializeField] private float noiseRadius = 4f;

        [Header("Kilit (boş bırakılırsa kilitsiz)")]
        [SerializeField] private string requiredEvidenceId = "";
        [Tooltip("Doluysa bu hikâye bayrağı olana kadar kilitli (örn. hasStudyKey)")]
        [SerializeField] private string requiredFlag = "";
        [SerializeField] private string lockedMessage = "Kilitli";

        private bool isOpen;
        private bool isMoving;
        private Quaternion closedRotation;

        private bool IsLocked => IsLockedByEvidence || IsLockedByFlag;

        private bool IsLockedByEvidence =>
            !string.IsNullOrEmpty(requiredEvidenceId) &&
            (EvidenceManager.Instance == null || !EvidenceManager.Instance.HasEvidence(requiredEvidenceId));

        private bool IsLockedByFlag =>
            !string.IsNullOrEmpty(requiredFlag) &&
            (StoryFlags.Instance == null || !StoryFlags.Instance.Has(requiredFlag));

        private void Awake()
        {
            closedRotation = transform.localRotation;
        }

        public string GetPromptText()
        {
            if (IsLocked) return lockedMessage;
            return isOpen ? "E – Kapat" : "E – Aç";
        }

        public void Interact(GameObject interactor)
        {
            if (isMoving || IsLocked) return;
            NoiseSystem.Emit(transform.position, noiseRadius);   // Yakındaki NPC'ler kapı sesini duyar
            StartCoroutine(Rotate(!isOpen));
        }

        private IEnumerator Rotate(bool open)
        {
            isMoving = true;
            Quaternion from = transform.localRotation;
            Quaternion to = open ? closedRotation * Quaternion.Euler(0f, openAngle, 0f) : closedRotation;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / openDuration;
                transform.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            isOpen = open;
            isMoving = false;
        }
    }
}