using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.Player
{
    /// <summary>
    /// Birinci şahıs oyuncu kontrolü: WASD ile yürüme, Shift ile koşma, fareyle bakma, sandalyeye oturma.
    /// Player objesine eklenir; Main Camera, Player'ın alt objesi olmalıdır.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        // Oturma ve kalkma süresi (saniye).
        private const float SitTime = 0.45f;

        [Header("Referanslar")]
        [Tooltip("Oyuncunun gözü: Player'ın altındaki Main Camera.")]
        [SerializeField] private Transform cameraRoot;

        [Header("Hareket")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6f;
        [SerializeField] private float gravity = -20f;

        [Header("Bakış")]
        [Tooltip("Fare hassasiyeti (piksel başına derece). Ayarlar ekranındaki 5 bu değerdir.")]
        [SerializeField] private float mouseSensitivity = 0.1f;
        [SerializeField] private float maxLookAngle = 85f;

        /// <summary>
        /// Kapalıyken oyuncu yürüyemez ve etrafa bakamaz.
        /// Giriş, durdurma ve bitiş ekranlarında, bir de bilgisayar başında kapatılır.
        /// </summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>Ayarlar ekranından seçilen bakış hızı: 1 normal, 2 iki kat hızlı.</summary>
        public float LookSpeed { get; set; } = 1f;

        /// <summary>Oyuncu oturuyor mu? Otururken etrafa bakabilir ama yürüyemez ve eşyalara uzanamaz.</summary>
        public bool IsSeated => seat != null || seated > 0f;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;
        private Vector3 startPosition;
        private Quaternion startRotation;

        // Oturma: 0 ayakta, 1 sandalyede. Gövde kalkana kadar olduğu yerde bekler, yalnızca göz sandalyeye gider.
        private Transform seat;
        private float seated;
        private Vector3 seatedEyes;
        private Vector3 standingEyes;
        private Quaternion standingRotation;
        private float standingPitch;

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

        private void Update()
        {
            // Otururken bakış kendiliğinden sandalyenin yönüne döner; oturunca fare yeniden çalışır.
            bool isSittingDown = seat != null && seated < 1f;
            if (InputEnabled && !isSittingDown)
            {
                Look();
            }
            Move();
            if (IsSeated)
            {
                MoveEyes(isSittingDown);
            }
        }

        private void Look()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || cameraRoot == null) return;

            Vector2 delta = mouse.delta.ReadValue() * (mouseSensitivity * LookSpeed);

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
            if (InputEnabled && !IsSeated && keyboard != null)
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

        /// <summary>Oyuncuyu oturtur: gözü yumuşakça verilen yere gider ve onun baktığı yöne döner.</summary>
        public void Sit(Transform eyes)
        {
            seat = eyes;
            seatedEyes = eyes.position;
            standingEyes = cameraRoot.localPosition;
            standingRotation = transform.rotation;
            standingPitch = pitch;
        }

        /// <summary>Oturan oyuncuyu kaldırır; oyuncu oturmadan önce durduğu yere döner.</summary>
        public void StandUp() => seat = null;

        private void MoveEyes(bool turnToSeat)
        {
            seated = Mathf.MoveTowards(seated, seat != null ? 1f : 0f, Time.deltaTime / SitTime);
            float share = Mathf.SmoothStep(0f, 1f, seated);
            if (turnToSeat)
            {
                transform.rotation = Quaternion.Slerp(standingRotation, Quaternion.Euler(0f, seat.eulerAngles.y, 0f), share);
                pitch = Mathf.Lerp(standingPitch, 0f, share);
                cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            cameraRoot.position = Vector3.Lerp(transform.TransformPoint(standingEyes), seatedEyes, share);
        }

        /// <summary>Oyuncunun her sabah başlayacağı yeri belirler ve onu hemen oraya götürür.</summary>
        public void StartFrom(Transform spot)
        {
            startPosition = spot.position;
            startRotation = Quaternion.Euler(0f, spot.eulerAngles.y, 0f);
            ReturnToStart();
        }

        /// <summary>Oyuncuyu başladığı yere ve yöne döndürür. Her sabah çağrılır.</summary>
        public void ReturnToStart()
        {
            // CharacterController açıkken oyuncu başka bir yere ışınlanamaz.
            controller.enabled = false;
            transform.SetPositionAndRotation(startPosition, startRotation);
            controller.enabled = true;

            // Gün oyuncu otururken bittiyse sabah ayakta başlar.
            if (IsSeated)
            {
                cameraRoot.localPosition = standingEyes;
            }
            seat = null;
            seated = 0f;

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
