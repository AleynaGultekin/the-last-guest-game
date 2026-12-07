using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastGuest.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference sprintAction;
        [SerializeField] private InputActionReference jumpAction;

        [Header("Hız (m/sn)")]
        [SerializeField] private float walkSpeed = 3f;
        [SerializeField] private float sprintSpeed = 5.5f;
        [SerializeField] private float acceleration = 12f;
        [SerializeField] private float deceleration = 16f;

        [Header("Zıplama ve yerçekimi")]
        [SerializeField] private float jumpHeight = 1.0f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float groundedStickVelocity = -2f;

        private CharacterController controller;
        private Vector3 horizontalVelocity;
        private float verticalVelocity;
        private bool movementEnabled = true;

        public float CurrentSpeed => horizontalVelocity.magnitude;
        public bool IsGrounded => controller.isGrounded;
        public bool IsSprinting { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
            moveAction.action.Enable();
            sprintAction.action.Enable();
            jumpAction.action.Enable();
        }

        private void Update()
        {
            UpdateHorizontalVelocity();
            UpdateVerticalVelocity();

            Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;
            CollisionFlags flags = controller.Move(velocity * Time.deltaTime);

            // Kafa tavana çarptıysa yukarı hızı sıfırla
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            {
                verticalVelocity = 0f;
            }
        }

        private void UpdateHorizontalVelocity()
        {
            Vector2 input = movementEnabled ? moveAction.action.ReadValue<Vector2>() : Vector2.zero;

            // Sadece ileri giderken koşulabilir
            IsSprinting = movementEnabled && sprintAction.action.IsPressed() && input.y > 0.1f;
            float targetSpeed = IsSprinting ? sprintSpeed : walkSpeed;

            Vector3 wishDirection = transform.right * input.x + transform.forward * input.y;
            if (wishDirection.sqrMagnitude > 1f)
            {
                wishDirection.Normalize();
            }

            Vector3 targetVelocity = wishDirection * targetSpeed;
            float rate = input.sqrMagnitude > 0.01f ? acceleration : deceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);
        }

        private void UpdateVerticalVelocity()
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = groundedStickVelocity;
            }

            if (movementEnabled && controller.isGrounded && jumpAction.action.WasPressedThisFrame())
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;
        }

        // Diyalog veya menü açılınca çağrılacak
        public void SetMovementEnabled(bool isEnabled)
        {
            movementEnabled = isEnabled;
            if (!isEnabled)
            {
                horizontalVelocity = Vector3.zero;
            }
        }
    }
}