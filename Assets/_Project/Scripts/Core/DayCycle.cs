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
        Intern,     // Son gün bitti, oyuncu hâlâ stajyer
        Employee,   // Son gün bitti, oyuncu çalışan
        Manager     // Oyuncu müdür oldu: en iyi son
    }

    /// <summary>Gün sonu ekranında gösterilen bilgiler.</summary>
    public struct DaySummary
    {
        public int Day;
        public int Tasks;
        public int Target;
        public DayResult Result;
        public int MoneyChange;
        public int HappinessChange;
        public int ReputationChange;

        /// <summary>Saygınlık barı doldu, oyuncu terfi etti mi?</summary>
        public bool IsPromoted;

        /// <summary>Oyuncunun yarınki rütbesi; terfi ettiyse yenisi.</summary>
        public Rank Rank;

        /// <summary>Bu ekrandan sonra yeni gün yerine oyun sonu mu gelir?</summary>
        public bool EndsGame;
    }

    /// <summary>
    /// Oyunun akışı. Giriş ekranıyla açılır, 17:00'de günü bitirip saygınlığı hesaplar, bar dolduysa terfi verir
    /// ve sonraki günü başlatır. Para veya mutluluk bitince ya da oyuncu müdür olunca oyunu bitirir. Akşamları oyunu
    /// kaydeder, kayıtlı oyunu yükler. GameManager objesine eklenir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameState), typeof(DayClock))]
    public class DayCycle : MonoBehaviour
    {
        [Header("Günlük hedef")]
        [Tooltip("Stajyerken günün başarılı sayılması için yapılması gereken görev sayısı.")]
        [Min(1)]
        [SerializeField] private int internTarget = 5;
        [Tooltip("Çalışanken günün başarılı sayılması için yapılması gereken görev sayısı.")]
        [Min(1)]
        [SerializeField] private int employeeTarget = 4;

        [Header("Gün sonunda saygınlık (yüzde)")]
        [Tooltip("Hedef tuttu: bu değer x o rütbedeki kaçıncı başarılı gün. 5 ise kazanç 5, 10, 15 diye büyür.")]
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

        // Şu anki rütbedeki başarılı gün sayısı; kötü geçen gün onu sıfırlamaz.
        private int successfulDays;

        private int morningMoney;
        private int morningHappiness;
        private int morningReputation;

        /// <summary>Yeni gün başladı: "Oyuna Başla" deyince, her sabah ve oyun yeniden başlayınca.</summary>
        public event Action DayStarted;

        /// <summary>Gün bitti; özet ekranı açılmalı.</summary>
        public event Action<DaySummary> DayEnded;

        /// <summary>Oyun bitti; oyun sonu ekranı açılmalı.</summary>
        public event Action<Ending> GameEnded;

        /// <summary>Oyunun durumu değişti: oyuncu bilgisayara geçti, oyunu durdurdu veya bir ekran açıldı.</summary>
        public event Action ModeChanged;

        /// <summary>Oyunun o anki durumu: giriş ekranı, ofis, bilgisayar başı, durdurulmuş oyun veya bitiş ekranı.</summary>
        public GameMode Mode { get; private set; }

        /// <summary>Mesai sürüyor mu? Giriş, durdurma ve bitiş ekranları açıkken false olur.</summary>
        public bool IsWorking => Mode.ClockRuns;

        /// <summary>Oyuncunun şu anki rütbesi. Yalnızca sabahları değişir.</summary>
        public Rank Rank => state.Rank;

        /// <summary>Günün başarılı sayılması için gereken görev sayısı; rütbeye göre değişir.</summary>
        public int DailyTarget => Rank == Rank.Intern ? internTarget : employeeTarget;

        /// <summary>Bugün tamamlanan görev sayısı.</summary>
        public int TasksToday { get; private set; }

        /// <summary>Şimdi çıkılırsa kaybolacak bir oyun var mı? Yeni kaydedilen veya biten oyunda false olur.</summary>
        public bool HasUnsavedGame { get; private set; }

        /// <summary>Oyuncunun yarınki rütbesi: saygınlık barı dolduysa bir üst rütbe.</summary>
        private Rank NextRank => state.IsReputationFull ? Rank + 1 : Rank;

        /// <summary>Oyun bu akşam bitiyor mu? Ya son gündür ya da oyuncu müdür olmuştur.</summary>
        private bool IsLastEvening => clock.IsLastDay || NextRank == Rank.Manager;

        private void Awake()
        {
            state = GetComponent<GameState>();
            clock = GetComponent<DayClock>();
            player = FindAnyObjectByType<FirstPersonController>();
            Mode = GameMode.MainMenu;
            successfulDays = 0;
        }

        private void Start()
        {
            OpenMainMenu();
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
        public void CompleteTask(int money, int happiness, int reputation = 0)
        {
            state.ApplyEffect(money, happiness);
            state.ChangeReputation(reputation);
            TasksToday++;
        }

        /// <summary>Süreli bir iş kaçtı: saygınlığı değiştirir ama günlük hedefe sayılmaz.</summary>
        public void MissTask(int reputation) => state.ChangeReputation(reputation);

        /// <summary>Oyuncu bilgisayarın başına geçer: yerinde durur ama saat akmaya devam eder.</summary>
        public void SitAtComputer()
        {
            if (Mode == GameMode.Office) SetMode(GameMode.Computer);
        }

        /// <summary>Oyuncu bilgisayardan kalkıp ofise döner.</summary>
        public void LeaveComputer()
        {
            if (Mode == GameMode.Computer) SetMode(GameMode.Office);
        }

        /// <summary>Oyuncu ofisteyken oyunu dondurur.</summary>
        public void Pause()
        {
            if (Mode == GameMode.Office) SetMode(GameMode.Paused);
        }

        /// <summary>Durdurulmuş oyunu kaldığı yerden sürdürür.</summary>
        public void Resume()
        {
            if (Mode == GameMode.Paused) SetMode(GameMode.Office);
        }

        /// <summary>Giriş ekranına geçer. Süren oyunun yalnızca kaydedilmiş kısmı kalır.</summary>
        public void OpenMainMenu()
        {
            HasUnsavedGame = false;
            SetMode(GameMode.MainMenu);
        }

        /// <summary>Bu akşamı kaydeder.</summary>
        public void Save()
        {
            new SavedGame
            {
                Day = clock.Day,
                Money = state.Money,
                Happiness = state.Happiness,
                Rank = state.Rank,
                Reputation = state.Reputation,
                SuccessfulDays = successfulDays
            }.Write();
            HasUnsavedGame = false;
        }

        /// <summary>Kaydedilen akşama döner ve oradan devam eder: terfi varsa verilir, ertesi gün başlar.</summary>
        public void Load()
        {
            SavedGame save = SavedGame.Read();
            state.Restore(save);
            clock.Restore(save);
            successfulDays = save.SuccessfulDays;
            Continue();
        }

        /// <summary>Gün sonu ekranından sonra sıradaki günü başlatır; son günse veya oyuncu müdür olduysa oyunu bitirir.</summary>
        public void Continue()
        {
            if (IsLastEvening)
            {
                EndGame(NextRank switch
                {
                    Rank.Manager => Ending.Manager,
                    Rank.Employee => Ending.Employee,
                    _ => Ending.Intern
                });
                return;
            }

            // Terfi eden oyuncu sabah yeni rütbesiyle ve boş barla başlar.
            if (NextRank != Rank)
            {
                state.Promote();
                successfulDays = 0;
            }

            // Para ve mutluluk ertesi güne taşınır.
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
            HasUnsavedGame = true;
            SetMode(GameMode.Office);
            DayStarted?.Invoke();
        }

        private void EndDay()
        {
            SetMode(GameMode.EndScreen);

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
                Tasks = TasksToday,
                Target = DailyTarget,
                Result = result,
                MoneyChange = state.Money - morningMoney,
                HappinessChange = state.Happiness - morningHappiness,
                ReputationChange = state.Reputation - morningReputation,
                IsPromoted = NextRank != Rank,
                Rank = NextRank,
                EndsGame = IsLastEvening
            });
        }

        private DayResult GetResult()
        {
            if (TasksToday >= DailyTarget) return DayResult.Reached;

            int twice = TasksToday * 2;
            if (twice > DailyTarget) return DayResult.Close;
            return twice == DailyTarget ? DayResult.Half : DayResult.Far;
        }

        private void EndGame(Ending ending)
        {
            HasUnsavedGame = false;
            SetMode(GameMode.EndScreen);
            GameEnded?.Invoke(ending);
        }

        /// <summary>Durumu değiştirir; zaman, saat, oyuncu ve fare yeni duruma uyar.</summary>
        private void SetMode(GameMode mode)
        {
            Mode = mode;
            Time.timeScale = mode.IsFrozen ? 0f : 1f;
            clock.enabled = mode.ClockRuns;
            player.InputEnabled = mode.PlayerMoves;
            FirstPersonController.SetCursorLocked(mode.PlayerMoves);
            ModeChanged?.Invoke();
        }
    }
}
