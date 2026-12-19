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
        private PlayerInventory inventory;
        private float previousTimeScale;
        private bool previousAudioPause;
        private bool pausedHere;
        private bool gameplayBlocked;
        private bool sessionMenuOpen;
        public bool IsPaused => pausedHere || Time.timeScale == 0f;
        public bool IsOpening => inventory != null && inventory.IsOpening;
        public bool CanAct => !IsPaused && !IsBlocked && Time.frameCount > unblockFrame;

        internal void TogglePause()
        {
            if (WarehouseSessionMenu.IsInstalled)
            {
                return;
            }
            if (pausedHere)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                pausedHere = false;
                unblockFrame = Time.frameCount;
            }
            else if (CanAct)
            {
                previousTimeScale = Time.timeScale;
                previousAudioPause = AudioListener.pause;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                pausedHere = true;
            }
        }
        public bool IsBlocked => gameplayBlocked || sessionMenuOpen;
        public float MovementSpeed => movementSpeed;
        internal float MouseSensitivity => mouseSensitivity;
        internal float ViewPitch => pitch;
        private void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            characterController = GetComponent<CharacterController>();
            pitch = view == null ? 0f : Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        }
        private void Start()
        {
            SetBlocked(false);
        }
        public void SetBlocked(bool blocked)
        {
            gameplayBlocked = blocked;
            UpdateCursor();
        }
        internal void SetSessionMenuOpen(bool open)
        {
            sessionMenuOpen = open;
            UpdateCursor();
        }
        internal void SetMouseSensitivity(float sensitivity)
        {
            mouseSensitivity = sensitivity;
        }
        private void UpdateCursor()
        {
            if (!IsBlocked)
            {
                unblockFrame = Time.frameCount + 1;
            }
            Cursor.lockState = IsBlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = IsBlocked;
        }
        internal void VisitTestStation(Transform station)
        {
            RestorePose(station.position, station.rotation, 9f);
        }
        internal void RestorePose(Vector3 position, Quaternion rotation, float viewPitch)
        {
            bool controllerWasEnabled = characterController.enabled;
            characterController.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            verticalVelocity = 0f;
            pitch = Mathf.Clamp(viewPitch, -80f, 80f);
            if (view != null)
            {
                view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            characterController.enabled = controllerWasEnabled;
        }
        public void SetMovementSpeed(float speed)
        {
            movementSpeed = Mathf.Max(1f, speed);
        }
        private void Update()
        {
            if (IsPaused) return;
            Vector3 movement = Vector3.zero;
            if (CanAct && Keyboard.current != null)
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
            if (pausedHere)
            {
                Time.timeScale = previousTimeScale;
                AudioListener.pause = previousAudioPause;
                pausedHere = false;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isActiveAndEnabled && WarehouseSessionMenu.IsInstalled)
            {
                UpdateCursor();
            }
        }
    }
}
