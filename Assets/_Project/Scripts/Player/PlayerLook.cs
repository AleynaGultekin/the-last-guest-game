using UnityEngine;
using UnityEngine.InputSystem;
using TheLastGuest.Core;

namespace TheLastGuest.Player
{
    public class PlayerLook : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionReference lookAction;

        [Header("Referanslar")]
        [SerializeField] private Transform cameraRoot;

        [Header("Ayarlar")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        private float pitch;
        private bool lookEnabled = true;

        private void OnEnable()
        {
            lookAction.action.Enable();
            SetCursorLocked(true);
        }

        private void Update()
        {
            if (!lookEnabled)
            {
                return;
            }

            Vector2 lookDelta = lookAction.action.ReadValue<Vector2>() * mouseSensitivity * GameSettings.MouseSensitivity;

            transform.Rotate(Vector3.up * lookDelta.x);                     // gövde sağa-sola
            pitch = Mathf.Clamp(pitch - lookDelta.y, minPitch, maxPitch);  // kafa yukarı-aşağı
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public void SetLookEnabled(bool isEnabled)
        {
            lookEnabled = isEnabled;
            SetCursorLocked(isEnabled);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}