using UnityEngine;
using UnityEngine.InputSystem;

namespace PopAndProfit
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private Transform view;
        [SerializeField] private float movementSpeed = 4f;
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float gravity = -20f;
        private CharacterController characterController;
        private float verticalVelocity;
        private float pitch;
        private int unblockFrame;
        public bool CanAct => !IsBlocked && Time.frameCount > unblockFrame;
        public bool IsBlocked
        {
            get; private set;
        }
        public float MovementSpeed => movementSpeed;
        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
        }
        private void Start()
        {
            SetBlocked(false);
        }
        public void SetBlocked(bool blocked)
        {
            IsBlocked = blocked;
            if (!blocked)
            {
                unblockFrame = Time.frameCount + 1;
            }
            Cursor.lockState = blocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = blocked;
        }
        internal void VisitTestStation(Transform station)
        {
            characterController.enabled = false;
            transform.SetPositionAndRotation(station.position, station.rotation);
            verticalVelocity = 0f;
            pitch = 9f;
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            characterController.enabled = true;
        }
        public void SetMovementSpeed(float speed)
        {
            movementSpeed = Mathf.Max(1f, speed);
        }
        private void Update()
        {
            Vector3 movement = Vector3.zero;
            if (!IsBlocked && Keyboard.current != null)
            {
                Vector2 input = new Vector2((Keyboard.current.dKey.isPressed ? 1 : 0) - (Keyboard.current.aKey.isPressed ? 1 : 0),
                    (Keyboard.current.wKey.isPressed ? 1 : 0) - (Keyboard.current.sKey.isPressed ? 1 : 0));
                movement = (transform.right * input.x + transform.forward * input.y).normalized * movementSpeed;
                if (Mouse.current != null)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue() * mouseSensitivity;
                    transform.Rotate(Vector3.up, delta.x);
                    pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                    view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                }
            }
            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += gravity * Time.deltaTime;
            movement.y = verticalVelocity;
            characterController.Move(movement * Time.deltaTime);
        }
        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
