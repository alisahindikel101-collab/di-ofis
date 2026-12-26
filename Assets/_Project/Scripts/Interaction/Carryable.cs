using UnityEngine;

namespace DiOfis.Interaction
{
    /// <summary>
    /// F ile alınıp taşınabilen eşya: dosya, kahve, peçete...
    /// Objede en az bir Collider olmalı ve obje Static olmamalıdır; Rigidbody kendiliğinden eklenir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public class Carryable : MonoBehaviour
    {
        // Bu yüksekliğin altına düşen eşya binanın dışına çıkmış demektir; başladığı yere döner.
        private const float FallLimit = -3f;

        // Eşya yüzeyin bu kadar üstünden bırakılır (metre). Orada klavye gibi bir engel varsa sıradaki yükseklik denenir.
        private static readonly float[] PlaceHeights = { 0.01f, 0.06f, 0.15f, 0.3f };

        // Eşyanın ele süzülme hızı.
        private const float PickUpSharpness = 18f;

        // Eşya bu hızın altında (metre/saniye) bu kadar süre kalırsa durmuş sayılır.
        private const float StillSpeed = 0.1f;
        private const float RestTime = 0.2f;

        // Oyuncunun ölçüleri: göz yüksekliği, uzanabildiği mesafe ve gövde yarıçapı (metre).
        private const float EyeHeight = 1.4f;
        private const float Reach = 2f;
        private const float BodyRadius = 0.3f;

        private static readonly Collider[] Overlaps = new Collider[8];

        [Tooltip("Eşyaya bakınca ekranda görünen ad.")]
        [SerializeField] private string displayName = "Eşya";

        [Tooltip("Elde tutulurken duruş açısı. Örneğin dosyanın yüzünü oyuncuya çevirmek için X = -45.")]
        [SerializeField] private Vector3 heldRotation;

        private Rigidbody body;
        private Collider[] colliders;
        private Bounds localBounds;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float stillTime;

        public string DisplayName => displayName;
        public bool IsHeld { get; private set; }

        /// <summary>Oyuncu eşyayı alıp elinden çıkardı mı? Eşya hâlâ havada olabilir.</summary>
        public bool WasReleased { get; private set; }

        /// <summary>Oyuncunun bıraktığı veya attığı eşya bir yerde durdu mu?</summary>
        public bool HasSettled => WasReleased && stillTime >= RestTime;

        /// <summary>Eşyanın orta noktası (dünya koordinatında).</summary>
        public Vector3 Center => transform.TransformPoint(localBounds.center);

        /// <summary>Eşyayı saran kürenin yarıçapı (metre).</summary>
        public float Radius => HalfSize.magnitude;

        private Vector3 HalfSize => Vector3.Scale(localBounds.extents, transform.lossyScale);

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
            localBounds = CalculateLocalBounds();
            startPosition = transform.position;
            startRotation = transform.rotation;
            SetPhysicsActive(true);

            if (gameObject.isStatic)
            {
                Debug.LogWarning($"{name} taşınabilir bir eşya ama Static işaretli. Inspector'da Static kutusunu kaldır.", this);
            }
        }

        private void LateUpdate()
        {
            if (!IsHeld) return;

            // Eşya birden ele ışınlanmak yerine hızlıca süzülür.
            Quaternion rotation = Quaternion.Euler(heldRotation);
            Vector3 position = -(rotation * Vector3.Scale(localBounds.center, transform.localScale));
            float step = 1f - Mathf.Exp(-PickUpSharpness * Time.deltaTime);
            transform.SetLocalPositionAndRotation(
                Vector3.Lerp(transform.localPosition, position, step),
                Quaternion.Slerp(transform.localRotation, rotation, step));
        }

        private void FixedUpdate()
        {
            if (IsHeld) return;

            if (body.position.y < FallLimit)
            {
                ReturnToStart();
                return;
            }

            bool wasMoving = stillTime < RestTime;
            stillTime = body.linearVelocity.magnitude < StillSpeed ? stillTime + Time.fixedDeltaTime : 0f;

            // Masanın arkasına veya duvarın üstüne düşen eşya kaybolmasın diye başladığı yere döner.
            if (wasMoving && HasSettled && !CanBeReached())
            {
                ReturnToStart();
            }
        }

        /// <summary>Eşyayı sahnede başladığı yere koyar; eldeyse elden de çıkar.</summary>
        public void ReturnToStart()
        {
            IsHeld = false;
            WasReleased = false;
            stillTime = 0f;
            transform.SetParent(null, true);
            MoveTo(startPosition, startRotation);
            SetPhysicsActive(true);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        /// <summary>Eşyayı ele alır. Elde olduğu sürece fiziği ve çarpışması kapalıdır.</summary>
        public void Take(Transform hand)
        {
            IsHeld = true;
            WasReleased = false;
            SetPhysicsActive(false);
            transform.SetParent(hand, true);
        }

        /// <summary>Eşya yerine ulaştı: artık alınamaz, biraz bekler ve verilen noktaya doğru küçülerek kaybolur.</summary>
        public void Consume(float delay, Vector3 goal)
        {
            // Yazıcıya verilen dosya hâlâ oyuncunun elindedir.
            IsHeld = false;
            transform.SetParent(null, true);

            enabled = false;
            SetPhysicsActive(false);
            ShrinkAway.Play(gameObject, delay, goal);
        }

        /// <summary>
        /// Eşyayı bir yüzeyin üstüne düzgünce koyar. Orada yer yoksa dokunmaz ve false döner.
        /// </summary>
        public bool TryPlace(Vector3 surfacePoint, float yaw, Collider carrier)
        {
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            Vector3 halfSize = HalfSize;
            Vector3 checkSize = Vector3.Max(halfSize - Vector3.one * 0.005f, Vector3.one * 0.001f);
            foreach (float height in PlaceHeights)
            {
                Vector3 center = surfacePoint + Vector3.up * (halfSize.y + height);
                if (!Physics.CheckBox(center, checkSize, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Release(center, rotation, Vector3.zero, Vector3.zero, carrier);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Eşyayı elden çıkarır. Hız sıfırsa olduğu yerden düşer, değilse o hızla fırlar.
        /// Taşıyan kişiyle çarpışmaz; böylece yerdeki eşya oyuncuya takılmaz.
        /// </summary>
        public void Release(Vector3 center, Quaternion rotation, Vector3 velocity, Vector3 spin, Collider carrier)
        {
            IsHeld = false;
            WasReleased = true;
            stillTime = 0f;
            transform.SetParent(null, true);
            MoveTo(center - rotation * Vector3.Scale(localBounds.center, transform.localScale), rotation);
            SetPhysicsActive(true);
            foreach (Collider part in colliders)
            {
                Physics.IgnoreCollision(part, carrier, true);
            }

            body.linearVelocity = velocity;
            body.angularVelocity = spin;
            body.WakeUp();
        }

        private void MoveTo(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            body.position = position;
            body.rotation = rotation;
        }

        private void SetPhysicsActive(bool active)
        {
            // Fiziği zaten kapalı olan (elde duran) eşyanın hızı yoktur.
            if (!active && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            }

            body.isKinematic = !active;
            foreach (Collider part in colliders)
            {
                part.enabled = active;
            }

            if (active)
            {
                // Hızlı fırlatılan ince eşya duvardan geçmesin.
                body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            }
            body.interpolation = active ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
        }

        /// <summary>Oyuncu bir yerde ayakta durup eşyayı görebilir ve ona uzanabilir mi?</summary>
        private bool CanBeReached()
        {
            // Eşyanın çevresinde her yönde, 30 cm'den 1,8 metreye kadar ayakta duracak yer aranır.
            Vector3 center = Center;
            for (float distance = 0.3f; distance < 1.9f; distance += 0.3f)
            {
                for (float angle = 0f; angle < 360f; angle += 11.25f)
                {
                    Vector3 side = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
                    Vector3 feet = new Vector3(center.x + side.x, 0f, center.z + side.z);
                    if (CanStandAt(feet) && CanSee(feet + Vector3.up * EyeHeight, center)) return true;
                }
            }
            return false;
        }

        private static bool CanStandAt(Vector3 feet)
        {
            // Binanın dışında zemin yoktur.
            if (!Physics.Raycast(feet + Vector3.up * BodyRadius, Vector3.down, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;

            int count = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (BodyRadius + 0.1f), feet + Vector3.up * EyeHeight,
                BodyRadius, Overlaps, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Oyuncunun kendisi ve yerdeki eşyalar orada durmaya engel değildir.
                if (!(Overlaps[i] is CharacterController) && Overlaps[i].attachedRigidbody == null) return false;
            }
            return true;
        }

        private bool CanSee(Vector3 eye, Vector3 center)
        {
            if (Vector3.Distance(eye, center) > Reach) return false;

            bool blocked = Physics.Linecast(eye, center, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return !blocked || hit.rigidbody == body || hit.collider is CharacterController;
        }

        /// <summary>Eşyanın bütün parçalarını saran kutu (eşyanın kendi koordinatında).</summary>
        private Bounds CalculateLocalBounds()
        {
            Bounds bounds = new Bounds();
            bool found = false;
            foreach (MeshFilter filter in GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;

                Bounds mesh = filter.sharedMesh.bounds;
                Matrix4x4 toItem = transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 side = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                    Vector3 corner = toItem.MultiplyPoint3x4(mesh.center + Vector3.Scale(mesh.extents, side));
                    if (found)
                    {
                        bounds.Encapsulate(corner);
                    }
                    else
                    {
                        bounds = new Bounds(corner, Vector3.zero);
                        found = true;
                    }
                }
            }
            return found ? bounds : new Bounds(Vector3.zero, Vector3.one * 0.2f);
        }
    }
}
