using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>
    /// Mesai saati ve gün sayacı. Bir iş günü 09:00'da başlar, 17:00'de biter ve gerçekte 2 dakika sürer.
    /// </summary>
    [DisallowMultipleComponent]
    public class DayClock : MonoBehaviour
    {
        private const int StartMinute = 9 * 60;
        private const int EndMinute = 17 * 60;

        // Saat onar dakika atlayarak görünür; her dakika yazılsaydı yazı saniyede dört kez değişirdi.
        private const int MinuteStep = 10;

        [Tooltip("Bir iş gününün gerçek süresi (saniye).")]
        [Min(10f)]
        [SerializeField] private float secondsPerDay = 120f;
        [Tooltip("Oyunun toplam gün sayısı.")]
        [Min(1)]
        [SerializeField] private int totalDays = 15;

        private float elapsed;

        /// <summary>Kaçıncı gün olduğu; ilk gün 1'dir.</summary>
        public int Day { get; private set; }

        public int TotalDays => totalDays;
        public bool IsLastDay => Day >= totalDays;

        /// <summary>Saat 17:00 oldu mu?</summary>
        public bool IsDayOver => elapsed >= secondsPerDay;

        /// <summary>Ekranda gösterilecek saat, gece yarısından beri geçen dakika olarak (09:00 = 540).</summary>
        public int MinuteOfDay
        {
            get
            {
                float worked = elapsed / secondsPerDay * (EndMinute - StartMinute);
                return StartMinute + Mathf.FloorToInt(worked / MinuteStep) * MinuteStep;
            }
        }

        private void Awake()
        {
            Restart();
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        /// <summary>Takvimi oyunun başına alır: 1. gün, saat 09:00.</summary>
        public void Restart()
        {
            Day = 1;
            elapsed = 0f;
        }

        /// <summary>Takvimi kaydedilen akşama alır: o gün, saat 17:00.</summary>
        public void Restore(SavedGame save)
        {
            Day = save.Day;
            elapsed = secondsPerDay;
        }

        /// <summary>Sonraki günü 09:00'dan başlatır.</summary>
        public void StartNextDay()
        {
            Day++;
            elapsed = 0f;
        }

        /// <summary>Saati verilen gerçek süre kadar ilerletir; 17:00'de durur.</summary>
        public void Advance(float seconds)
        {
            elapsed = Mathf.Min(elapsed + seconds, secondsPerDay);
        }
    }
}
