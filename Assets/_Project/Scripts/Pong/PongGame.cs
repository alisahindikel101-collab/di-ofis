using DiOfis.Core;
using DiOfis.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DiOfis.Pong
{
    /// <summary>
    /// Bilgisayardaki Pong uygulaması: bota karşı tek sayılık maç. Her maç para götürür; kazanınca mutluluk artar, kaybedince azalır.
    /// Bot aynı gün oynanan her maçta hızlanır, her sabah baştaki hızına döner. Maçın kuralları Pong Match'tedir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Popup))]
    public class PongGame : MonoBehaviour
    {
        // Yazılardaki kazanç ve kayıp renkleri.
        private const string GainColor = "#8FDE99";
        private const string LossColor = "#FF9A8F";

        // Para yetmeyince düğme bu renkle koyulaşır.
        private static readonly Color DarkButton = new Color(0.6f, 0.65f, 0.8f);

        // Oyun bir an takılırsa top yerinden sıçramasın diye bir karede geçebilecek en uzun süre (saniye).
        private const float MaxFrameTime = 0.05f;

        [Header("Maç")]
        [Tooltip("Bir maçın ücreti (TL).")]
        [Min(0)]
        [SerializeField] private int price = 5;
        [Tooltip("Kazanınca mutluluk bu kadar artar (yüzde).")]
        [Min(0)]
        [SerializeField] private int winHappiness = 10;
        [Tooltip("Kaybedince mutluluk bu kadar azalır (yüzde).")]
        [Min(0)]
        [SerializeField] private int lossHappiness = 4;
        [Tooltip("Maçın süresi (saniye). Bu sürede sayı olmazsa maç berabere biter.")]
        [Min(5f)]
        [SerializeField] private float matchTime = 60f;

        [Header("Hızlar")]
        [SerializeField] private PongSpeeds speeds = new PongSpeeds();

        [Header("Referanslar: tahta")]
        [SerializeField] private RectTransform board;
        [SerializeField] private RectTransform playerPaddle;
        [SerializeField] private RectTransform botPaddle;
        [SerializeField] private RectTransform ball;
        [SerializeField] private TMP_Text timeText;

        [Header("Referanslar: ortadaki pencere")]
        [SerializeField] private Popup panel;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text buttonText;

        private Popup window;
        private GameState state;
        private DayCycle cycle;
        private PongTable table;
        private PongMatch match;
        private bool isRunning;
        private int matchesToday;
        private int shownSeconds;

        /// <summary>Para tam bitmesin: oyuncunun cebinde maçtan sonra en az 1 TL kalmalı.</summary>
        private bool CanPay => state.Money > price;

        private void Awake()
        {
            window = GetComponent<Popup>();
            state = FindAnyObjectByType<GameState>();
            cycle = FindAnyObjectByType<DayCycle>();
            table = new PongTable
            {
                Size = board.rect.size,
                PaddleSize = playerPaddle.rect.size,
                PaddleX = Mathf.Abs(playerPaddle.anchoredPosition.x),
                BallSize = ball.rect.width
            };

            // Day Cycle yoksa bilgisayar hiç açılmaz; hatayı görev listesi bildirir.
            if (cycle == null) return;

            cycle.DayStarted += StartDay;
            cycle.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (cycle == null) return;

            cycle.DayStarted -= StartDay;
            cycle.ModeChanged -= OnModeChanged;
        }

        private void Update()
        {
            if (!isRunning) return;

            match.Advance(Mathf.Min(Time.deltaTime, MaxFrameTime), ReadKeys());
            Draw(match.Ball, match.PlayerY, match.BotY, match.TimeLeft);
            if (match.Result != PongResult.None) FinishMatch();
        }

        /// <summary>Masaüstündeki Pong simgesi bunu çağırır.</summary>
        public void Open()
        {
            // Açık kalan başka bir pencere varsa onun önüne gelir.
            transform.SetAsLastSibling();
            UpdateButton();
            window.Open();
        }

        /// <summary>Penceredeki X düğmesi bunu çağırır. Süren maç durur ve uygulama yeniden açılınca kaldığı yerden sürer.</summary>
        public void Close()
        {
            Pause();
            window.Close();
        }

        /// <summary>Ortadaki pencerenin düğmesi bunu çağırır: yeni maç başlatır veya duran maçı sürdürür.</summary>
        public void Play()
        {
            if (match == null)
            {
                if (!CanPay) return;

                state.ApplyEffect(-price, 0);
                match = new PongMatch(table, speeds, speeds.bot + speeds.botGrowth * matchesToday, matchTime);
                matchesToday++;
            }
            isRunning = true;
            panel.Close();
        }

        /// <summary>Durdur düğmesi bunu çağırır: maçı durdurur, ikinci basışta sürdürür.</summary>
        public void TogglePause()
        {
            if (isRunning) Pause();
            else if (match != null) Play();
        }

        private void Pause()
        {
            if (!isRunning) return;

            isRunning = false;
            ShowPanel("Duraklatıldı", "Maç durdu ama mesai devam ediyor.");
        }

        private void FinishMatch()
        {
            PongResult result = match.Result;
            match = null;
            isRunning = false;

            // Mutluluk %100'ü aşmaz; ekranda gerçekten değişen kadarı yazar.
            int before = state.Happiness;
            state.ApplyEffect(0, result == PongResult.Won ? winHappiness : result == PongResult.Lost ? -lossHappiness : 0);
            int change = state.Happiness - before;

            const string BotNote = "Bot sıradaki maçta biraz daha hızlı.";
            string gain = change > 0 ? $"<color={GainColor}>{ChangeText.Percent(change)} mutluluk</color>" : "Mutluluğun zaten tam.";
            if (result == PongResult.Won) ShowPanel("Kazandın!", $"{gain}\n{BotNote}");
            else if (result == PongResult.Lost) ShowPanel("Kaybettin", $"<color={LossColor}>{ChangeText.Percent(change)} mutluluk</color>\n{BotNote}");
            else ShowPanel("Berabere", $"Süre doldu, mutluluğun değişmedi.\n{BotNote}");
        }

        /// <summary>Her sabah masaüstü temiz açılır: yarım kalan maç silinir, bot yeniden yavaşlar.</summary>
        private void StartDay()
        {
            matchesToday = 0;
            match = null;
            isRunning = false;

            shownSeconds = -1;
            Draw(Vector2.zero, 0f, 0f, matchTime);
            ShowPanel("Pong", "Raketini W ve S ile oynat, ilk sayıyı alan kazanır.\n"
                + $"<color={GainColor}>Kazanırsan {ChangeText.Percent(winHappiness)}</color>, "
                + $"<color={LossColor}>kaybedersen {ChangeText.Percent(-lossHappiness)}</color> mutluluk.");
            window.Close(true);
        }

        private void OnModeChanged()
        {
            // Oyuncu ESC ile kalkarsa maç onu bekler. Masaya dönünce parası değişmiş olabilir.
            if (cycle.Mode == GameMode.Computer) UpdateButton();
            else Pause();
        }

        private static float ReadKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return 0f;

            return (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        }

        private void Draw(Vector2 ballPosition, float playerY, float botY, float time)
        {
            ball.anchoredPosition = ballPosition;
            playerPaddle.anchoredPosition = new Vector2(-table.PaddleX, playerY);
            botPaddle.anchoredPosition = new Vector2(table.PaddleX, botY);

            int seconds = Mathf.CeilToInt(time);
            if (seconds == shownSeconds) return;

            shownSeconds = seconds;
            timeText.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void ShowPanel(string titleContent, string messageContent)
        {
            title.text = titleContent;
            message.text = messageContent;
            UpdateButton();
            panel.Open();
        }

        private void UpdateButton()
        {
            bool isPaused = match != null;
            button.interactable = isPaused || CanPay;
            button.image.color = button.interactable ? Color.white : DarkButton;

            if (isPaused) buttonText.text = "Devam Et";
            else if (!CanPay) buttonText.text = $"Paran yetmiyor ({price} TL)";
            else buttonText.text = matchesToday == 0 ? $"Oyna ({price} TL)" : $"Tekrar Oyna ({price} TL)";
        }
    }
}
