using UnityEngine;

namespace DiOfis.Interaction
{
    /// <summary>
    /// Objeyi küçülterek sahneden kaldırır: teslim edilen dosya, toplanan kâğıt...
    /// Elle eklenmez; Play metoduyla başlatılır.
    /// </summary>
    public class ShrinkAway : MonoBehaviour
    {
        private const float ShrinkTime = 0.25f;

        private float wait;
        private float progress;
        private Vector3 startScale;
        private Vector3 startPosition;
        private Vector3 goal;

        /// <summary>Objeyi verilen süre kadar bekletir, sonra verilen noktaya doğru küçülterek yok eder.</summary>
        public static void Play(GameObject target, float delay, Vector3 goal)
        {
            ShrinkAway effect = target.AddComponent<ShrinkAway>();
            effect.wait = delay;
            effect.startScale = target.transform.localScale;
            effect.startPosition = target.transform.position;
            effect.goal = goal;
        }

        private void Update()
        {
            wait -= Time.deltaTime;
            if (wait > 0f) return;

            progress += Time.deltaTime / ShrinkTime;
            transform.localScale = startScale * Mathf.Clamp01(1f - progress);
            transform.position = Vector3.Lerp(startPosition, goal, progress);
            if (progress >= 1f) Destroy(gameObject);
        }
    }
}
