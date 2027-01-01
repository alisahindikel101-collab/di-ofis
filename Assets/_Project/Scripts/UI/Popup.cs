using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>
    /// Yumuşakça açılıp kapanan ekran. Düğmeleri ancak tamamen açılınca çalışır; böylece ekran
    /// belirirken yapılan bir tıklama yanlışlıkla düğmeye basmaz.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class Popup : MonoBehaviour
    {
        // Sahne yüklenirken oluşan uzun bir karede ekran birden açılıp kapanmasın.
        private const float MaxStep = 1f / 30f;

        [Tooltip("Açılma ve kapanma süresi (saniye).")]
        [Min(0.01f)]
        [SerializeField] private float fadeTime = 0.3f;

        private CanvasGroup group;
        private bool open;

        /// <summary>Ekran tamamen göründü mü?</summary>
        public bool IsOpen => group.alpha >= 1f;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            Close(true);
        }

        private void Update()
        {
            float target = open ? 1f : 0f;
            if (group.alpha == target) return;

            // Gerçek zamanı kullanır: oyun durdurulmuşken de açılıp kapanabilir.
            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep) / fadeTime;
            group.alpha = Mathf.MoveTowards(group.alpha, target, step);
            UpdateClicks();
        }

        public void Open(bool instantly = false) => SetOpen(true, instantly);

        public void Close(bool instantly = false) => SetOpen(false, instantly);

        private void SetOpen(bool value, bool instantly)
        {
            open = value;
            if (instantly) group.alpha = open ? 1f : 0f;
            UpdateClicks();
        }

        private void UpdateClicks()
        {
            // Görünen ekran arkasındaki düğmeleri kapatır.
            group.blocksRaycasts = open || group.alpha > 0f;
            group.interactable = open && IsOpen;
        }
    }
}
