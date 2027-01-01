using DiOfis.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.Player
{
    /// <summary>
    /// Oyuncunun ofisle etkileşimi.
    /// F: bakılan eşyayı al, eldekini bırak. Sol tık: el boşken bakılan nesneyi kullan, elde eşya varken fırlat.
    /// Eldeki eşyayı alabilen bir nesneye bakılıyorsa iki tuş da eşyayı ona verir: dosyayla yazıcıya bakmak gibi.
    /// Player objesine, First Person Controller'ın yanına eklenir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FirstPersonController))]
    public class PlayerInteractor : MonoBehaviour
    {
        // Eşya yalnızca düze yakın yüzeylere koyulur (1 = tam düz).
        private const float FlatSurface = 0.9f;

        // Fırlatırken nişan alınan noktanın en az ve en çok uzaklığı (metre).
        private const float MinAimDistance = 3f;
        private const float MaxAimDistance = 30f;

        // Çöp kutusuna atılan eşyanın en az uçuş süresi (saniye); yakından atınca da yay çizsin.
        private const float MinLobTime = 0.4f;

        // Duvar kontrolü küresi oyuncunun yarıçapından (0,3) küçük kalmalı.
        private const float MaxClearanceRadius = 0.28f;

        [Header("Referanslar")]
        [Tooltip("Oyuncunun gözü. Boş bırakılırsa Main Camera kullanılır.")]
        [SerializeField] private Transform view;

        [Header("Erişim")]
        [Tooltip("En fazla kaç metre ötedeki nesneye uzanılabilir.")]
        [SerializeField] private float reach = 2.2f;
        [Tooltip("Küçük eşyaları seçmeyi kolaylaştıran pay (metre).")]
        [SerializeField] private float aimAssist = 0.12f;

        [Header("Taşıma ve fırlatma")]
        [Tooltip("Eldeki eşyanın kameraya göre yeri: sağa, yukarı, ileri (metre).")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0.32f, -0.28f, 0.75f);
        [Tooltip("Hareket ederken eldeki eşyanın sallanması: 0 = sabit, 1 = hafif, 2 = belirgin.")]
        [Range(0f, 2f)]
        [SerializeField] private float swayAmount = 1f;
        [Tooltip("Fırlatma hızı (metre/saniye).")]
        [SerializeField] private float throwSpeed = 7f;
        [Tooltip("Fırlatılan eşyanın havada dönme hızı.")]
        [SerializeField] private float throwSpin = 5f;

        private readonly Collider[] nearby = new Collider[16];
        private readonly HandSway sway = new HandSway();
        private FirstPersonController movement;
        private CharacterController body;
        private Transform hand;

        /// <summary>Eldeki eşya; el boşsa null.</summary>
        public Carryable Held { get; private set; }

        /// <summary>F ile alınabilecek, şu an bakılan eşya; yoksa null.</summary>
        public Carryable FocusedItem { get; private set; }

        /// <summary>
        /// Şu an bakılan nesne; yoksa null. Elde eşya varken yalnızca o eşyayı alabilen veya eşyayla kullanılabilen nesne seçilir.
        /// Kullanılamayan nesne, nedeni ekranda yazsın diye seçilir.
        /// </summary>
        public Interactable FocusedStation { get; private set; }

        /// <summary>Bakılan eşya alınabilir veya bakılan nesne kullanılabilir mi?</summary>
        public bool CanUseFocus => FocusedItem != null
            || (FocusedStation != null && (Held != null || FocusedStation.CanInteract));

        /// <summary>Menü veya bilgisayar paneli açıkken ve otururken etkileşim kapalıdır.</summary>
        public bool CanAct => movement.InputEnabled && !movement.IsSeated;

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            body = GetComponent<CharacterController>();
            if (view == null && Camera.main != null)
            {
                view = Camera.main.transform;
            }

            hand = new GameObject("El").transform;
            hand.SetParent(view, false);
            hand.localPosition = holdOffset;
        }

        private void Update()
        {
            // Eşya başka bir yolla elden çıktıysa (ör. sabah yerine döndüyse) el boştur.
            if (Held != null && !Held.IsHeld) Held = null;

            UpdateFocus();
            if (!CanAct) return;

            bool takeOrDrop = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            if (!takeOrDrop && !click) return;

            if (Held == null)
            {
                if (takeOrDrop && FocusedItem != null) Take(FocusedItem);
                else if (click && FocusedStation != null && FocusedStation.CanInteract) FocusedStation.Interact();
            }
            else if (FocusedStation != null && FocusedStation.CanReceive(Held)) Give(FocusedStation);
            else if (FocusedStation != null) FocusedStation.Interact();
            else if (takeOrDrop) Drop();
            else Throw();
        }

        private void LateUpdate()
        {
            // Oyuncu ve kamera bu karedeki yerine geçtikten sonra el onları hafifçe geriden izler.
            Vector3 walking = transform.InverseTransformDirection(body.velocity);
            sway.Apply(hand, holdOffset, walking, swayAmount);
        }

        private void UpdateFocus()
        {
            FocusedItem = null;
            FocusedStation = null;
            if (!CanAct || !LookAt(reach, out RaycastHit hit)) return;

            Interactable station = hit.collider.GetComponentInParent<Interactable>();
            if (Held != null)
            {
                bool usable = station != null && (station.CanReceive(Held) || (station.WorksWithItem && station.CanInteract));
                if (usable) FocusedStation = station;
                return;
            }

            FocusedItem = hit.collider.GetComponentInParent<Carryable>();
            if (station != null && (station.CanInteract || station.BlockedReason != null))
            {
                FocusedStation = station;
            }

            if (FocusedItem == null && FocusedStation == null)
            {
                FocusedItem = FindItemNear(hit.point);
            }
        }

        private void Take(Carryable item)
        {
            Held = item;
            FocusedItem = null;
            FocusedStation = null;
            item.Take(hand);
        }

        private void Give(Interactable station)
        {
            Carryable item = Held;
            Held = null;
            station.Receive(item);
        }

        private void Drop()
        {
            Carryable item = Held;
            Held = null;
            float yaw = transform.eulerAngles.y;

            // Çöp kutusuna bakılıyorsa eşya kutunun ağzından içine bırakılır.
            if (LookAtContainer(reach, out DropContainer container))
            {
                item.Release(container.Opening, Quaternion.Euler(0f, yaw, 0f), Vector3.zero, Vector3.zero, body);
                return;
            }

            // Masa veya zemin gibi düz bir yere bakılıyorsa eşya tam oraya koyulur.
            bool placed = LookAt(reach, out RaycastHit hit)
                && hit.normal.y > FlatSurface
                && item.TryPlace(hit.point, yaw, body);

            // Değilse elden bırakılır ve düşer.
            if (!placed)
            {
                item.Release(ClearCenter(item), Quaternion.Euler(0f, yaw, 0f), Vector3.zero, Vector3.zero, body);
            }
        }

        private void Throw()
        {
            Carryable item = Held;
            Held = null;
            Vector3 spin = view.right * throwSpin;

            // Çöp kutusuna nişan alındıysa eşya yay çizerek tam ağzına düşer.
            if (LookAtContainer(MaxAimDistance, out DropContainer container))
            {
                Vector3 hand = ClearCenter(item);
                item.Release(hand, item.transform.rotation, LobVelocity(hand, container.Opening), spin, body);
                return;
            }

            // Eşya sağ elden çıkar ama nişangâhın gösterdiği noktaya doğru gider.
            float distance = LookAt(MaxAimDistance, out RaycastHit hit) ? Mathf.Max(hit.distance, MinAimDistance) : MaxAimDistance;
            Vector3 target = view.position + view.forward * distance;
            Vector3 start = ClearCenter(item);

            // Koşarken atılan eşya oyuncunun hızını da alır.
            Vector3 walking = body.velocity;
            walking.y = 0f;

            Vector3 velocity = (target - start).normalized * throwSpeed + walking;
            item.Release(start, item.transform.rotation, velocity, spin, body);
        }

        /// <summary>Eşyanın yerçekimiyle birlikte hedefe tam ulaşacağı atış hızı.</summary>
        private Vector3 LobVelocity(Vector3 start, Vector3 target)
        {
            Vector3 path = target - start;
            float time = Mathf.Max(path.magnitude / throwSpeed, MinLobTime);
            return path / time - Physics.gravity * (time * 0.5f);
        }

        private bool LookAt(float distance, out RaycastHit hit)
        {
            return Physics.Raycast(view.position, view.forward, out hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool LookAtContainer(float distance, out DropContainer container)
        {
            // Kabın nişan alanı trigger olduğu için bu bakışta trigger'lar da sayılır.
            container = null;
            return Physics.Raycast(view.position, view.forward, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                && hit.collider.TryGetComponent(out container);
        }

        /// <summary>Bakılan noktanın hemen yanındaki eşyayı bulur; ince eşyaya tam nişan almak gerekmez.</summary>
        private Carryable FindItemNear(Vector3 point)
        {
            Carryable nearest = null;
            float nearestDistance = float.MaxValue;
            int count = Physics.OverlapSphereNonAlloc(point, aimAssist, nearby,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Carryable item = nearby[i].GetComponentInParent<Carryable>();
                float distance = nearby[i].bounds.SqrDistance(point);
                if (item != null && distance < nearestDistance)
                {
                    nearest = item;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        /// <summary>
        /// Eşyanın elden çıkacağı nokta. Duvarın dibindeyken eldeki eşya duvarın içine girebilir;
        /// o zaman duvarın oyuncu tarafında kalan en yakın nokta seçilir.
        /// </summary>
        private Vector3 ClearCenter(Carryable item)
        {
            Vector3 offset = item.Center - view.position;
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            float radius = Mathf.Min(item.Radius, MaxClearanceRadius);
            if (Physics.SphereCast(view.position, radius, direction, out RaycastHit hit, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                distance = hit.distance;
            }
            return view.position + direction * distance;
        }
    }
}
