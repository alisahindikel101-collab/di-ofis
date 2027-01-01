using System;
using DiOfis.Core;
using TMPro;
using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>
    /// Görevlerin altındaki günlük hedef sayacı (ör. "3/5"). Listeyle birlikte açılıp kapanır;
    /// liste kapalıyken görev bitince, biten satırın altında kısa süre görünür.
    /// </summary>
    public class GoalCounter : SlidingPanel
    {
        // Liste kapalıyken görev bitince sayacın görünme süresi (saniye).
        private const float ShowTime = 2f;

        // Sayacın bir satır yukarı veya aşağı kayma hızı (saniyede ekran birimi).
        private const float MoveSpeed = 500f;

        // Sayaç iki görev satırından sonra gelir.
        private const int Order = 2;

        [SerializeField] private TMP_Text text;
        [SerializeField] private Color normalColor = Color.white;
        [Tooltip("Günlük hedef tutunca yazının rengi.")]
        [SerializeField] private Color reachedColor = new Color(0.42f, 0.9f, 0.46f);

        private TaskList list;
        private DayCycle cycle;
        private Vector2 underRows;
        private int shownTasks;
        private int shownTarget;
        private float showLeft;

        protected override void Awake()
        {
            base.Awake();
            list = GetComponentInParent<TaskList>();
            underRows = Position;
        }

        private void Start()
        {
            cycle = FindAnyObjectByType<DayCycle>();

            // Day Cycle yoksa hatayı görev listesi bildirir.
            enabled = cycle != null;
        }

        private void Update()
        {
            if (cycle.TasksToday != shownTasks || cycle.DailyTarget != shownTarget) ShowNumber();

            // Gün sonu ekranı veya menü açıkken sayaç gizlenir, süresi de bekler.
            bool visible = false;
            if (list.CanShow)
            {
                showLeft -= Time.deltaTime;
                visible = list.ShowsAll || showLeft > 0f;
            }

            // Sayaç ekrandaki son satırın hemen altında durur, altına yeni satır gelince ona yer açar.
            int last = list.ShowsAll ? list.Rows.Length - 1 : Array.FindLastIndex(list.Rows, row => row.IsOnScreen);
            Vector2 place = last < list.Rows.Length - 1 ? list.Rows[last + 1].Position : underRows;
            if (Slide == 0f) Position = place;
            else if (visible) Position = Vector2.MoveTowards(Position, place, MoveSpeed * Time.deltaTime);

            Move(visible, Order);
        }

        private void ShowNumber()
        {
            // Sabah sayaç sessizce sıfırlanır.
            showLeft = cycle.TasksToday > shownTasks ? ShowTime : 0f;
            shownTasks = cycle.TasksToday;
            shownTarget = cycle.DailyTarget;
            text.text = $"{shownTasks}/{shownTarget}";
            text.color = shownTasks >= shownTarget ? reachedColor : normalColor;
        }
    }
}
