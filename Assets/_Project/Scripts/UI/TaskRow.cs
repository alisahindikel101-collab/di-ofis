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
    /// </summary>
    public class TaskRow : SlidingPanel
    {
        // Onay atıldıktan sonra satırın bekleme ve yavaşça silinme süreleri (saniye).
        private const float DoneTime = 1.1f;
        private const float FadeTime = 1f;

        // Onay atılırken simgenin büyüyüp küçülme süresi (saniye) ve miktarı.
        private const float PopTime = 0.25f;
        private const float PopSize = 0.35f;

        // Liste kapalıyken "(1/3)" gibi bir ilerlemenin görünme süresi (saniye).
        private const float ProgressTime = 2.5f;

        [Tooltip("Listedeki kaçıncı görev: 0 üstteki, 1 alttaki.")]
        [SerializeField] private int slot;

        [Header("Referanslar")]
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text money;
        [SerializeField] private TMP_Text happiness;

        [Header("Görev bitince")]
        [SerializeField] private Sprite doneIcon;
        [SerializeField] private Color doneColor = new Color(0.42f, 0.9f, 0.46f);

        private TaskBoard board;
        private TaskList list;
        private Sprite openIcon;
        private Color openColor;
        private string shownTitle;
        private float showLeft;
        private bool done;
        private float tickTime;

        /// <summary>Liste kapalıyken satır şu an görünüyor mu? Yeni görevini bekleyen satır da görünüyor sayılır.</summary>
        public bool IsShowing => showLeft > 0f || board.GetTask(slot) == null;

        /// <summary>Satırın yeri dolu mu? Boşsa altındaki sayaç oraya çıkar.</summary>
        public bool IsOnScreen => done || Slide > 0f;

        protected override void Awake()
        {
            base.Awake();
            board = GetComponentInParent<TaskBoard>();
            list = GetComponentInParent<TaskList>();
            openIcon = icon.sprite;
            openColor = icon.color;

            board.TaskStarted += OnTaskStarted;
            board.TaskCompleted += OnTaskCompleted;
        }

        private void OnDestroy()
        {
            if (board == null) return;

            board.TaskStarted -= OnTaskStarted;
            board.TaskCompleted -= OnTaskCompleted;
        }

        private void Update()
        {
            // Temizlik görevinde "(1/3)" gibi ilerleme yazısı değişince satır kısa süre görünür.
            OfficeTask task = board.GetTask(slot);
            if (task != null && task.Title != shownTitle)
            {
                ShowTitle(task.Title);
                showLeft = Mathf.Max(showLeft, ProgressTime);
            }

            // Gün sonu ekranı veya menü açıkken satır gizlenir, süresi de bekler.
            bool visible = false;
            if (list.CanShow)
            {
                showLeft -= Time.deltaTime;
                visible = done || (task != null && (list.IsOpen || showLeft > 0f));
            }

            // Biten görevin satırı yerine gelince onay atılır, biraz bekler ve yavaşça silinir.
            if (done && Slide >= 1f)
            {
                if (tickTime == 0f) Tick();
                tickTime += Time.deltaTime;
            }

            Move(visible, slot, Mathf.Clamp01((DoneTime + FadeTime - tickTime) / FadeTime));
            icon.rectTransform.localScale = Vector3.one * (1f + PopSize * Mathf.Sin(Mathf.PI * Mathf.Clamp01(tickTime / PopTime)));
        }

        /// <summary>Liste kapalıyken görünen satırı beklemeden gizler.</summary>
        public void Hide() => showLeft = 0f;

        private void OnTaskStarted(int changedSlot, OfficeTask task)
        {
            if (changedSlot != slot) return;

            done = false;
            tickTime = 0f;
            Slide = 0f;
            showLeft = list.NewTaskTime;
            icon.sprite = openIcon;
            icon.color = openColor;
            money.text = ChangeText.Money(task.Money);
            happiness.text = ChangeText.Percent(task.Happiness);
            ShowTitle(task.Title);
        }

        private void OnTaskCompleted(int changedSlot, OfficeTask task)
        {
            if (changedSlot != slot) return;

            done = true;
            ShowTitle(task.Title);
        }

        /// <summary>Halka onaya döner, görevin üstü çizilir.</summary>
        private void Tick()
        {
            icon.sprite = doneIcon;
            icon.color = doneColor;
            title.text = $"<s>{shownTitle}</s>";
        }

        private void ShowTitle(string text)
        {
            shownTitle = text;
            title.text = text;
        }
    }
}
