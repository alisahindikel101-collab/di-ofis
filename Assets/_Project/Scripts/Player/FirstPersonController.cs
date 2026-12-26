using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.Player
{
    /// <summary>
    /// Birinci şahıs oyuncu kontrolü: WASD ile yürüme, Shift ile koşma, fareyle bakma.
    /// Player objesine eklenir; Main Camera, Player'ın alt objesi olmalıdır.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Referanslar")]
        [Tooltip("Oyuncunun gözü: Player'ın altındaki Main Camera.")]
        [SerializeField] private Transform cameraRoot;

        [Header("Hareket")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float gravity = -20f;

        [Header("Bakış")]
        [Tooltip("Fare hassasiyeti (piksel başına derece).")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [SerializeField] private float maxLookAngle = 85f;

        /// <summary>
        /// Kapalıyken oyuncu yürüyemez ve etrafa bakamaz.
        /// Gün sonu ekranı, bilgisayar paneli veya duraklatma menüsü açıkken kapatılır.
        /// </summary>
        public bool InputEnabled { get; set; } = true;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;
        private Vector3 startPosition;
        private Quaternion startRotation;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraRoot == null && Camera.main != null)
            {
                cameraRoot = Camera.main.transform;
            }
            startPosition = transform.position;
            startRotation = transform.rotation;
        }

        private void Start()
        {
            SetCursorLocked(true);
        }

        private void Update()
        {
            if (InputEnabled)
            {
                Look();
            }
            Move();
        }

        private void Look()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cameraRoot == null) return;

            Vector2 delta = mouse.delta.ReadValue() * mouseSensitivity;

            // Sağa-sola bakış tüm gövdeyi, yukarı-aşağı bakış yalnızca kamerayı döndürür.
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -maxLookAngle, maxLookAngle);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move()
        {
            Vector2 input = Vector2.zero;
            bool running = false;

            Keyboard keyboard = Keyboard.current;
            if (InputEnabled && keyboard != null)
            {
                if (keyboard.wKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed) input.y -= 1f;
                if (keyboard.dKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed) input.x -= 1f;
                running = keyboard.leftShiftKey.isPressed;
            }

            input = Vector2.ClampMagnitude(input, 1f);
            float speed = running ? runSpeed : walkSpeed;
            Vector3 velocity = (transform.right * input.x + transform.forward * input.y) * speed;

            // Yerçekimi: yerdeyken oyuncuyu zemine bastırır, havadayken aşağı çeker.
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += gravity * Time.deltaTime;
            velocity.y = verticalVelocity;

            controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>Oyuncuyu sahnede başladığı yere ve yöne döndürür. Her sabah çağrılır.</summary>
        public void ReturnToStart()
        {
            // CharacterController açıkken oyuncu başka bir yere ışınlanamaz.
            controller.enabled = false;
            transform.SetPositionAndRotation(startPosition, startRotation);
            controller.enabled = true;

            verticalVelocity = 0f;
            pitch = 0f;
            cameraRoot.localRotation = Quaternion.identity;
        }

        /// <summary>Fare imlecini oyunda kilitler (gizler) veya menüler için serbest bırakır.</summary>
        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
