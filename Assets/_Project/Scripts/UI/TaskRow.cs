using DiOfis.Core;
using DiOfis.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Görev listesinin bir satırı: görevin yazısı, para ve mutluluk etkisi.
    /// Liste açıkken hep, kapalıyken yalnızca görevde bir şey değişince kısa süre görünür.
    /// Görev bitince satır gelir, halkası onaya döner ve yavaşça silinir; ardından yeni görev gelir.
    /// Süresi olan işin (toplantı ve patronun acil istediği görev) satırı kırmızıdır, halkası kalan süreyi sayar. İş bitene kadar
    /// hiç gizlenmez: liste kapalıyken de, oyuncu bilgisayar başındayken de görünür. İş yetişmezse onay yerine çarpı çıkar.
    /// </summary>
    public class TaskRow : SlidingPanel
    {
        // Onay atılan satırın silinmeden önce beklediği süre; çarpı atılan satır okunsun diye daha uzun bekler (saniye).
        private const float DoneTime = 1.1f;
        private const float MissedTime = 2.5f;

        // Satırın yavaşça silinme süresi (saniye).
        private const float FadeTime = 1f;

        // Onay atılırken simgenin büyüyüp küçülme süresi (saniye) ve miktarı.
        private const float PopTime = 0.25f;
        private const float PopSize = 0.35f;

        // Liste kapalıyken "(1/3)" gibi bir ilerlemenin görünme süresi (saniye).
        private const float ProgressTime = 2.5f;

        // Kutu yazısı kadar uzar, bu iki genişliğin arasında kalır (ekran birimi).
        // En darında para ve mutluluk sığar; en genişine sığmayan yazı biraz küçülür.
        private const float MinWidth = 340f;
        private const float MaxWidth = 650f;

        [Tooltip("Listedeki kaçıncı görev: 0 üstteki, 1 alttaki, 2 onların üstüne gelen toplantı.")]
        [SerializeField] private int slot;

        [Header("Referanslar")]
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [Tooltip("Para ve mutluluk. İş yetişmezse gizlenir.")]
        [SerializeField] private GameObject gains;
        [SerializeField] private TMP_Text money;
        [SerializeField] private TMP_Text happiness;

        [Header("Görev bitince")]
        [SerializeField] private Sprite doneIcon;
        [SerializeField] private Color doneColor = new Color(0.42f, 0.9f, 0.46f);

        [Header("Süresi olan iş")]
        [Tooltip("Satırın rengi.")]
        [SerializeField] private Color timedColor = new Color(0.47f, 0.09f, 0.08f, 0.88f);
        [Tooltip("Görevin simgesi yerine görünen halka ve saniye.")]
        [SerializeField] private GameObject timer;
        [Tooltip("Süre geçtikçe boşalan halka.")]
        [SerializeField] private Image timeRing;
        [SerializeField] private TMP_Text timeText;
        [Tooltip("Oyuncunun acele etmesi gerekirken halkanın rengi.")]
        [SerializeField] private Color hurryColor = new Color(1f, 0.79f, 0.24f);
        [Tooltip("Oyuncu toplantıda otururken halkanın rengi.")]
        [SerializeField] private Color meetingColor = new Color(0.42f, 0.9f, 0.46f);

        [Header("İş yetişmeyince")]
        [SerializeField] private Sprite missedIcon;
        [SerializeField] private Color missedColor = new Color(1f, 1f, 1f, 0.92f);
        [Tooltip("Kaybedilen saygınlık. Yalnızca iş yetişmeyince görünür.")]
        [SerializeField] private TMP_Text loss;

        private TaskBoard board;
        private TaskList list;
        private DayCycle cycle;
        private Image background;
        private Color normalColor;
        private Sprite openIcon;
        private Color openColor;
        private string shownTitle;
        private int shownSeconds;
        private float showLeft;
        private bool isTimed;
        private bool isMissed;
        private bool done;
        private float tickTime;

        /// <summary>Liste kapalıyken satır şu an görünüyor mu? Yeni görevini bekleyen satır da görünüyor sayılır.</summary>
        public bool IsShowing => isTimed || showLeft > 0f || Task == null;

        // Onaylanan satır daha kaymaya başlamadan da yerini tutar.
        public override bool IsOnScreen => done || base.IsOnScreen;

        /// <summary>Satırın görevi; biten görevin yerine yenisi gelene kadar null.</summary>
        private OfficeTask Task => board.GetTask(slot);

        /// <summary>Satır şu an görünebilir mi? Gün sonu ekranı veya menü açıkken gizlenir.</summary>
        private bool CanShow => isTimed ? cycle.IsWorking : list.CanShow;

        /// <summary>Biten görevin satırı silinmeden önce ne kadar bekler (saniye)?</summary>
        private float WaitTime => isMissed ? MissedTime : DoneTime;

        protected override void Awake()
        {
            base.Awake();
            board = GetComponentInParent<TaskBoard>();
            list = GetComponentInParent<TaskList>();
            background = GetComponent<Image>();
            normalColor = background.color;
            openIcon = icon.sprite;
            openColor = icon.color;

            board.TaskStarted += OnTaskStarted;
            board.TaskCompleted += OnTaskEnded;
            board.TaskMissed += OnTaskEnded;

            // Day Cycle yoksa hatayı görev listesi bildirir.
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle != null) cycle.DayStarted += Clear;
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.DayStarted -= Clear;
            if (board == null) return;

            board.TaskStarted -= OnTaskStarted;
            board.TaskCompleted -= OnTaskEnded;
            board.TaskMissed -= OnTaskEnded;
        }

        private void Update()
        {
            OfficeTask task = Task;
            if (task != null)
            {
                // Patron görevi acil isteyince satır kızarır.
                if (task.IsTimed != isTimed) ShowTask(task);
                if (isTimed) ShowTime(task);

                // Temizlik görevinde "(1/3)" gibi ilerleme yazısı değişince satır kısa süre görünür.
                if (task.Title != shownTitle)
                {
                    ShowTitle(task.Title);
                    showLeft = Mathf.Max(showLeft, ProgressTime);
                }
            }

            // Satır gizliyken süresi de bekler.
            bool visible = false;
            if (CanShow)
            {
                showLeft -= Time.deltaTime;
                visible = done || (task != null && (isTimed || list.IsOpen || showLeft > 0f));
            }

            // Biten görevin satırı yerine gelince onay atılır, biraz bekler ve yavaşça silinir.
            if (done && Slide >= 1f)
            {
                if (tickTime == 0f) Tick();
                tickTime += Time.deltaTime;
            }

            Move(visible, slot, Mathf.Clamp01((WaitTime + FadeTime - tickTime) / FadeTime));
            icon.rectTransform.localScale = Vector3.one * (1f + PopSize * Mathf.Sin(Mathf.PI * Mathf.Clamp01(tickTime / PopTime)));

            // Toplantının ardından yeni bir iş gelmez: silinen satır yerini boşaltır, öteki satırlar yukarı çıkar.
            if (slot == TaskBoard.MeetingSlot && tickTime >= WaitTime + FadeTime) Clear();
        }

        /// <summary>Liste kapalıyken görünen satırı beklemeden gizler.</summary>
        public void Hide() => showLeft = 0f;

        private void OnTaskStarted(int changedSlot, OfficeTask task)
        {
            if (changedSlot != slot) return;

            Clear();
            showLeft = list.NewTaskTime;
            ShowTask(task);
        }

        private void OnTaskEnded(int changedSlot, OfficeTask task)
        {
            if (changedSlot != slot) return;

            done = true;
            ShowTask(task);
        }

        /// <summary>Satırı boşaltır: ekranın dışına alır, onayı kaldırır.</summary>
        private void Clear()
        {
            done = false;
            tickTime = 0f;
            Slide = 0f;
            SetIcon(openIcon, openColor);
        }

        /// <summary>Görevi satıra yazar. Görev gelince, acil olunca, bitince ve yetişmeyince çağrılır.</summary>
        private void ShowTask(OfficeTask task)
        {
            isTimed = task.IsTimed;
            isMissed = task.IsMissed;
            background.color = isTimed ? timedColor : normalColor;
            title.fontStyle = isTimed ? FontStyles.Bold : FontStyles.Normal;

            // Süre işlerken simgenin yerinde geri sayan halka durur.
            bool isCounting = isTimed && Task != null;
            timer.SetActive(isCounting);
            icon.enabled = !isCounting;

            // Yanlış gönderilen mailin parası yarıya düşer; satırda gerçekten kazanılan yazar.
            gains.SetActive(!isMissed);
            money.text = ChangeText.Money(task.Money);
            happiness.text = ChangeText.Percent(task.Happiness);
            loss.gameObject.SetActive(isMissed);
            loss.text = $"Saygınlık {ChangeText.Percent(task.Reputation)}";
            ShowTitle(task.Title);
        }

        private void ShowTitle(string text)
        {
            shownTitle = text;
            title.text = text;

            // Yazının kutusu satırdan iki yandaki boşluklar kadar dardır; satır genişleyince o da genişler.
            RectTransform row = (RectTransform)transform;
            float margins = -title.rectTransform.sizeDelta.x;
            row.sizeDelta = new Vector2(Mathf.Clamp(Mathf.Ceil(title.preferredWidth) + 1f + margins, MinWidth, MaxWidth), row.sizeDelta.y);
        }

        private void ShowTime(OfficeTask task)
        {
            timeRing.fillAmount = task.TimeShare;
            timeRing.color = task is MeetingTask { IsRunning: true } ? meetingColor : hurryColor;

            int seconds = Mathf.CeilToInt(task.TimeLeft);
            if (seconds == shownSeconds) return;

            shownSeconds = seconds;
            timeText.text = seconds.ToString();
        }

        /// <summary>Halka onaya döner ve görevin üstü çizilir; iş yetişmediyse yalnızca çarpı çıkar.</summary>
        private void Tick()
        {
            if (isMissed)
            {
                SetIcon(missedIcon, missedColor);
                return;
            }
            SetIcon(doneIcon, doneColor);
            title.text = $"<s>{shownTitle}</s>";
        }

        private void SetIcon(Sprite sprite, Color color)
        {
            icon.sprite = sprite;
            icon.color = color;
        }
    }
}
