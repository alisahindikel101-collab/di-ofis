using UnityEngine;

namespace DiOfis.Player
{
    /// <summary>
    /// Taşınan eşyanın hafif sallanması. Oyuncu yana gidince veya dönünce el biraz geride kalır,
    /// durunca küçük bir salınımla yerine oturur. Oyuncu kıpırdamazken el tam yerindedir.
    /// </summary>
    public class HandSway
    {
        // El, yerine bir yayla bağlı gibidir: sertlik ne kadar çabuk döneceğini,
        // sönüm salınımın ne kadar çabuk biteceğini belirler.
        private const float Stiffness = 130f;
        private const float Damping = 9f;
        private const float MaxTimeStep = 1f / 120f;

        // Elin geride kalma payı (metre): saniyede 1 metre yürüyüş ve saniyede 1 derece dönüş başına.
        private const float MoveLag = 0.009f;
        private const float TurnLag = 0.00012f;
        private const float MaxLag = 0.045f;

        // Yürürken her adımda elin küçük iniş çıkışı (metre).
        private const float StepLength = 1.6f;
        private const float StepBounce = 0.006f;
        private const float FullBounceSpeed = 3f;

        // Geride kalan eşya hafifçe yana da yatar (metre başına derece).
        private const float TiltPerMeter = 150f;

        private Vector3 offset;
        private Vector3 speed;
        private Vector3 lastViewAngles;
        private float walkedDistance;

        /// <summary>Eli bu karedeki yerine koyar. Her karede bir kez, oyuncu hareket ettikten sonra çağrılır.</summary>
        /// <param name="hand">Kameranın altındaki el objesi.</param>
        /// <param name="restPosition">Elin hareketsizken durduğu yer.</param>
        /// <param name="walking">Oyuncunun kendi yönüne göre hızı: x sağa, z ileri.</param>
        /// <param name="amount">0 = sabit durur, 1 = hafif, 2 = belirgin.</param>
        public void Apply(Transform hand, Vector3 restPosition, Vector3 walking, float amount)
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.1f);
            if (deltaTime <= 0f) return;

            Vector3 target = GetLag(hand.parent.eulerAngles, walking, deltaTime) + GetStepBounce(walking, deltaTime);

            // Düşük kare hızında da aynı sallanma için yay küçük zaman adımlarıyla hesaplanır.
            for (float left = deltaTime; left > 0f; left -= MaxTimeStep)
            {
                float step = Mathf.Min(left, MaxTimeStep);
                speed += ((target - offset) * Stiffness - speed * Damping) * step;
                offset += speed * step;
            }

            hand.localPosition = restPosition + offset * amount;
            hand.localRotation = Quaternion.Euler(0f, 0f, -offset.x * TiltPerMeter * amount);
        }

        private Vector3 GetLag(Vector3 viewAngles, Vector3 walking, float deltaTime)
        {
            float turnRight = Mathf.DeltaAngle(lastViewAngles.y, viewAngles.y) / deltaTime;
            float turnDown = Mathf.DeltaAngle(lastViewAngles.x, viewAngles.x) / deltaTime;
            lastViewAngles = viewAngles;

            // İleri-geri pay yarım tutulur; yoksa eşya yürürken büyüyüp küçülür.
            Vector3 lag = new Vector3(
                -walking.x * MoveLag - turnRight * TurnLag,
                turnDown * TurnLag,
                -walking.z * MoveLag * 0.5f);
            return Vector3.ClampMagnitude(lag, MaxLag);
        }

        private Vector3 GetStepBounce(Vector3 walking, float deltaTime)
        {
            float pace = new Vector2(walking.x, walking.z).magnitude;

            // Her yürüyüş ilk adımdan başlar.
            walkedDistance = pace > 0.1f ? walkedDistance + pace * deltaTime : 0f;

            float phase = walkedDistance / StepLength * Mathf.PI;
            float height = StepBounce * Mathf.Clamp01(pace / FullBounceSpeed);
            return new Vector3(Mathf.Sin(phase) * height, Mathf.Sin(phase * 2f) * height, 0f);
        }
    }
}
