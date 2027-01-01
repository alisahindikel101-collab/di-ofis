using DiOfis.Core;
using TMPro;
using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>
    /// Bilgisayar ekranı: oyuncu bilgisayarın başına geçince açılır, "Ofise Dön" düğmesi veya ESC ile kapanır.
    /// ESC'yi Game Menu dinler. Bu sırada saat akmaya devam eder; gün biterse ekran kendiliğinden kapanır.
    /// Uygulamalar bu ekranın içindedir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Popup))]
    public class ComputerScreen : MonoBehaviour
    {
        // Masaüstündeki notun ekranda kalma süresi (saniye).
        private const float NoteTime = 3f;

        [Header("Referanslar")]
        [Tooltip("Kilitli bir uygulamaya tıklanınca çıkan not.")]
        [SerializeField] private Popup note;
        [SerializeField] private TMP_Text noteText;

        private Popup screen;
        private DayCycle cycle;
        private float noteLeft;

        private void Awake()
        {
            screen = GetComponent<Popup>();
            cycle = FindAnyObjectByType<DayCycle>();

            // Day Cycle yoksa hatayı görev listesi bildirir.
            enabled = cycle != null;
            if (cycle != null) cycle.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.ModeChanged -= OnModeChanged;
        }

        private void Update()
        {
            if (noteLeft <= 0f) return;

            noteLeft -= Time.deltaTime;
            if (noteLeft <= 0f) note.Close();
        }

        /// <summary>"Ofise Dön" düğmesi bunu çağırır.</summary>
        public void Leave() => cycle.LeaveComputer();

        /// <summary>Masaüstünde kısa bir not gösterir. Stajyere kapalı olan uygulamalar bunu çağırır.</summary>
        public void ShowNote(string message)
        {
            noteText.text = message;
            noteLeft = NoteTime;
            note.Open();
        }

        private void OnModeChanged()
        {
            if (cycle.Mode == GameMode.Computer)
            {
                screen.Open();
                return;
            }

            screen.Close();
            noteLeft = 0f;
            note.Close();
        }
    }
}
