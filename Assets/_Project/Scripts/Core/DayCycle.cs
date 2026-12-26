using System;
using DiOfis.Interaction;
using DiOfis.Player;
using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>Günlük hedefe göre günün sonucu.</summary>
    public enum DayResult
    {
        Far,        // Hedefin yarısından azı yapıldı
        Half,       // Tam yarısı yapıldı
        Close,      // Yarısından fazlası yapıldı
        Reached     // Hedef tutturuldu
    }

    /// <summary>Oyunun nasıl bittiği.</summary>
    public enum Ending
    {
        Fired,      // Para 0 TL: işten çıkarılma
        Burnout,    // Mutluluk %0: tükenmişlik
        Intern      // Son gün bitti, oyuncu hâlâ stajyer
    }

    /// <summary>Gün sonu ekranında gösterilen bilgiler.</summary>
    public struct DaySummary
    {
        public int Day;
        public bool IsLastDay;
        public int Tasks;
        public int Target;
        public DayResult Result;
        public int MoneyChange;
        public int HappinessChange;
        public int ReputationChange;
    }

    /// <summary>
    /// Günün akışı. 17:00'de günü bitirip saygınlığı hesaplar ve sonraki günü başlatır;
    /// para veya mutluluk bitince oyunu bitirir. GameManager objesine eklenir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameState), typeof(DayClock))]
    public class DayCycle : MonoBehaviour
    {
        [Header("Günlük hedef")]
        [Tooltip("Günün başarılı sayılması için yapılması gereken görev sayısı.")]
        [Min(1)]
        [SerializeField] private int dailyTarget = 5;

        [Header("Gün sonunda saygınlık (yüzde)")]
        [Tooltip("Hedef tuttu: bu değer x kaçıncı başarılı gün. 5 ise kazanç 5, 10, 15 diye büyür.")]
        [Min(0)]
        [SerializeField] private int gainPerSuccess = 5;
        [Tooltip("Hedef kaçtı ama yarısından fazlası yapıldı: saygınlık bu kadar artar.")]
        [Min(0)]
        [SerializeField] private int gainWhenClose = 2;
        [Tooltip("Hedefin yarısından azı yapıldı: saygınlık bu kadar azalır.")]
        [Min(0)]
        [SerializeField] private int lossWhenFar = 2;

        private GameState state;
        private DayClock clock;
        private FirstPersonController player;
        private int successfulDays;
        private int morningMoney;
        private int morningHappiness;
        private int morningReputation;

        /// <summary>Yeni gün başladı: oyun açılınca, her sabah ve oyun yeniden başlayınca.</summary>
        public event Action DayStarted;

        /// <summary>Gün bitti; özet ekranı açılmalı.</summary>
        public event Action<DaySummary> DayEnded;

        /// <summary>Oyun bitti; oyun sonu ekranı açılmalı.</summary>
        public event Action<Ending> GameEnded;

        /// <summary>Mesai sürüyor mu? Gün sonu veya oyun sonu ekranı açıkken false olur.</summary>
        public bool IsWorking { get; private set; }

        /// <summary>Günün başarılı sayılması için gereken görev sayısı.</summary>
        public int DailyTarget => dailyTarget;

        /// <summary>Bugün tamamlanan görev sayısı.</summary>
        public int TasksToday { get; private set; }

        private void Awake()
        {
            state = GetComponent<GameState>();
            clock = GetComponent<DayClock>();
            player = FindAnyObjectByType<FirstPersonController>();
            IsWorking = false;
            successfulDays = 0;
        }

        private void Start()
        {
            BeginDay();
        }

        private void LateUpdate()
        {
            if (!IsWorking) return;

            // Önce kaybetmeye bakılır: parası tam 17:00'de biten oyuncu ertesi güne geçemez.
            if (state.Money <= 0) EndGame(Ending.Fired);
            else if (state.Happiness <= 0) EndGame(Ending.Burnout);
            else if (clock.IsDayOver) EndDay();
        }

        /// <summary>Bir görev tamamlandı: etkisini uygular ve günlük hedefe sayar.</summary>
        public void CompleteTask(int money, int happiness)
        {
            state.ApplyEffect(money, happiness);
            TasksToday++;
        }

        /// <summary>Gün sonu ekranından sonra sıradaki günü başlatır; son günse oyunu bitirir.</summary>
        public void Continue()
        {
            if (clock.IsLastDay)
            {
                EndGame(Ending.Intern);
                return;
            }

            // Para, mutluluk ve saygınlık ertesi güne taşınır.
            clock.StartNextDay();
            TidyOffice();
            BeginDay();
        }

        /// <summary>Oyunu baştan başlatır: 1. gün, baştaki para ve mutluluk.</summary>
        public void Restart()
        {
            state.Restart();
            clock.Restart();
            successfulDays = 0;
            TidyOffice();
            BeginDay();
        }

        /// <summary>Oyuncu ve eşyalar sabahki yerlerine döner.</summary>
        private void TidyOffice()
        {
            player.ReturnToStart();
            foreach (Carryable item in FindObjectsByType<Carryable>())
            {
                // Teslim edilip kaybolmakta olan eşya geri gelmez.
                if (item.enabled) item.ReturnToStart();
            }
        }

        private void BeginDay()
        {
            TasksToday = 0;
            morningMoney = state.Money;
            morningHappiness = state.Happiness;
            morningReputation = state.Reputation;
            SetWorking(true);
            DayStarted?.Invoke();
        }

        private void EndDay()
        {
            SetWorking(false);

            DayResult result = GetResult();
            if (result == DayResult.Reached) successfulDays++;
            state.ChangeReputation(result switch
            {
                DayResult.Reached => gainPerSuccess * successfulDays,
                DayResult.Close => gainWhenClose,
                DayResult.Far => -lossWhenFar,
                _ => 0
            });

            DayEnded?.Invoke(new DaySummary
            {
                Day = clock.Day,
                IsLastDay = clock.IsLastDay,
                Tasks = TasksToday,
                Target = dailyTarget,
                Result = result,
                MoneyChange = state.Money - morningMoney,
                HappinessChange = state.Happiness - morningHappiness,
                ReputationChange = state.Reputation - morningReputation
            });
        }

        private DayResult GetResult()
        {
            if (TasksToday >= dailyTarget) return DayResult.Reached;

            int twice = TasksToday * 2;
            if (twice > dailyTarget) return DayResult.Close;
            return twice == dailyTarget ? DayResult.Half : DayResult.Far;
        }

        private void EndGame(Ending ending)
        {
            SetWorking(false);
            GameEnded?.Invoke(ending);
        }

        /// <summary>Mesaide saat akar ve oyuncu hareket eder. Ekran açıkken ikisi de durur, fare serbest kalır.</summary>
        private void SetWorking(bool working)
        {
            IsWorking = working;
            clock.enabled = working;
            player.InputEnabled = working;
            FirstPersonController.SetCursorLocked(working);
        }
    }
}
