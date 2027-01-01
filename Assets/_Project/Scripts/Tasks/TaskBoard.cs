using System;
using System.Collections.Generic;
using System.Linq;
using DiOfis.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Görev listesi: aynı anda 2 görev verir, biten görevi sayar ve yerine havuzdan rastgele yenisini getirir.
    /// Her rütbenin kendi havuzu vardır; havuzlar ve ofisteki yerler bu objenin altındadır.
    /// Görevlerin süre sınırı yoktur; yarım kalanlar gün değişince silinir. Yalnızca iki iş zamanında yapılmazsa kaçar: patronun
    /// acil istediği görev ve çalışana arada bir habersiz gelen toplantı. Toplantı iki görevin yanında, kendi sırasında durur.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SnapToOrigin))]
    public class TaskBoard : MonoBehaviour
    {
        /// <summary>Listede aynı anda görünen görev sayısı.</summary>
        public const int SlotCount = 2;

        /// <summary>Toplantının sırası: iki görevin sıralarından sonra gelir.</summary>
        public const int MeetingSlot = SlotCount;

        [Tooltip("Görev bitince yenisinin gelmesi için geçen süre (saniye). Biten satır bu sırada onaylanıp silinir.")]
        [Min(2.6f)]
        [SerializeField] private float nextTaskDelay = 2.6f;
        [Tooltip("Yetişmeyen acil görevin yerine yenisinin gelmesi için geçen süre (saniye). Çarpı ve kaybedilen saygınlık bu sırada okunur.")]
        [Min(4f)]
        [SerializeField] private float missedTaskDelay = 4f;

        [Header("Görev havuzları")]
        [Tooltip("Stajyerin görevleri bu objenin altındadır.")]
        [SerializeField] private Transform internTasks;
        [Tooltip("Çalışanın görevleri bu objenin altındadır.")]
        [SerializeField] private Transform employeeTasks;

        [Header("Öncelikli iş")]
        [Tooltip("Çalışana arada bir habersiz gelen toplantı. Ne sıklıkla ve hangi saatlerde geleceği o objenin ayarlarındadır.")]
        [SerializeField] private MeetingTask meeting;

        private readonly OfficeTask[] slots = new OfficeTask[SlotCount + 1];
        private readonly OfficeTask[] previous = new OfficeTask[SlotCount + 1];
        private readonly float[] waits = new float[SlotCount + 1];
        private DayCycle cycle;
        private DayClock clock;
        private OfficeEvents events;
        private int meetingMinute = MeetingTask.Never;

        /// <summary>Listenin verilen sırasına yeni görev geldi.</summary>
        public event Action<int, OfficeTask> TaskStarted;

        /// <summary>Listenin verilen sırasındaki görev tamamlandı.</summary>
        public event Action<int, OfficeTask> TaskCompleted;

        /// <summary>Verilen sıradaki işin süresi doldu, iş yetişmedi.</summary>
        public event Action<int, OfficeTask> TaskMissed;

        /// <summary>Ofisteki masalar, çöp kutusu, odalar.</summary>
        public OfficePlace[] Places { get; private set; }

        /// <summary>Şu an yapılabilecek görevler.</summary>
        public IEnumerable<OfficeTask> Active => slots.Where(task => task != null);

        /// <summary>Kahve makineleri bugün bozuk mu?</summary>
        public bool IsCoffeeBroken => events != null && events.IsCoffeeBroken;

        /// <summary>Listede süresi işleyen bir iş var mı? Böyle iki iş üst üste gelmez.</summary>
        private bool HasTimedTask => Active.Any(task => task.IsTimed);

        private void Awake()
        {
            if (FindObjectsByType<TaskBoard>().Length > 1)
            {
                Debug.LogWarning("Sahnede birden fazla Görevler paketi var. Fazla olan kapatıldı, Hierarchy'den silebilirsin.", this);
                gameObject.SetActive(false);
                return;
            }

            Places = GetComponentsInChildren<OfficePlace>();
            events = GetComponentInChildren<OfficeEvents>();
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle == null)
            {
                Debug.LogError("Görevler çalışmıyor: GameManager objesine Day Cycle bileşeni eklenmeli.", this);
                return;
            }
            clock = cycle.GetComponent<DayClock>();
            cycle.DayStarted += StartDay;
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.DayStarted -= StartDay;
        }

        private void Update()
        {
            // Gün sonu ekranı açıkken görevler durur.
            if (cycle == null || !cycle.IsWorking) return;

            if (clock.MinuteOfDay >= meetingMinute) CallMeeting();

            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (slots[slot] != null) Follow(slot);
                else if (slot != MeetingSlot) WaitForNext(slot);
            }
        }

        /// <summary>Listenin verilen sırasındaki görev; yenisi henüz gelmediyse veya toplantı yoksa null.</summary>
        public OfficeTask GetTask(int slot) => slots[slot];

        /// <summary>Toplantıyı çağırır. Saati gelince çalışır; deneme tuşu da bunu kullanır.</summary>
        public void CallMeeting()
        {
            // Patronun acil istediği bir görev varsa toplantı onun bitmesini bekler.
            if (HasTimedTask) return;

            meetingMinute = MeetingTask.Never;
            if (meeting.CanBegin(this)) Begin(MeetingSlot, meeting);
        }

        /// <summary>
        /// Patron üstteki görevi acil ister: görevin süresi işlemeye başlar. Şu an olmuyorsa false döner;
        /// ya toplantı vardır ya da biten görevin yenisi henüz gelmemiştir.
        /// </summary>
        public bool MakeUrgent(int doneReputation, int missedReputation)
        {
            if (slots[0] == null || HasTimedTask) return false;

            slots[0].MakeUrgent(doneReputation, missedReputation);
            return true;
        }

        /// <summary>Listedeki ilk görevi yapılmış sayar. Yalnızca deneme tuşu kullanır.</summary>
        public void CompleteFirst()
        {
            int slot = Mathf.Max(0, Array.FindIndex(slots, 0, SlotCount, task => task != null));

            // İki görev de az önce bittiyse yenisi beklenmeden gelir; böylece tuşa hızlı basılınca da her basış sayılır.
            if (slots[slot] == null) StartTask(slot);
            if (slots[slot] != null) Complete(slot);
        }

        private void StartDay()
        {
            if (events != null) events.StartDay();

            // Dünden kalan işler silinir, gün 2 yeni görevle başlar.
            for (int slot = 0; slot < slots.Length; slot++)
            {
                if (slots[slot] != null) slots[slot].End(false);
                slots[slot] = null;
                previous[slot] = null;
            }

            for (int slot = 0; slot < SlotCount; slot++)
            {
                StartTask(slot);
            }

            // Toplantı yalnızca çalışana gelir; hangi gün ve saatte geleceği önceden belli olmaz.
            meetingMinute = cycle.Rank == Rank.Intern ? MeetingTask.Never : meeting.PickMinute();
        }

        /// <summary>Listedeki işe bakar: yapıldı mı, süresi varsa doldu mu?</summary>
        private void Follow(int slot)
        {
            OfficeTask task = slots[slot];
            if (task.CheckDone())
            {
                Complete(slot);
                return;
            }

            task.CountDown(Time.deltaTime);
            if (task.IsMissed) Miss(slot);
        }

        private void WaitForNext(int slot)
        {
            waits[slot] -= Time.deltaTime;
            if (waits[slot] <= 0f) StartTask(slot);
        }

        private void StartTask(int slot)
        {
            // Rütbe yalnızca sabahları değiştiği için gün ortasında görevler karışmaz.
            Transform pool = cycle.Rank == Rank.Intern ? internTasks : employeeTasks;
            List<OfficeTask> options = pool.GetComponentsInChildren<OfficeTask>()
                .Where(task => !slots.Contains(task) && task.CanBegin(this)).ToList();

            // Başka seçenek varken az önce biten görev hemen geri gelmez.
            if (options.Count > 1) options.Remove(previous[slot]);
            if (options.Count == 0) return;

            Begin(slot, options[Random.Range(0, options.Count)]);
        }

        private void Begin(int slot, OfficeTask task)
        {
            task.StopTimer();
            task.Begin(this);
            slots[slot] = task;
            TaskStarted?.Invoke(slot, task);
        }

        private void Complete(int slot)
        {
            OfficeTask task = TakeOut(slot, true, nextTaskDelay);
            cycle.CompleteTask(task.Money, task.Happiness, task.Reputation);
            TaskCompleted?.Invoke(slot, task);
        }

        private void Miss(int slot)
        {
            OfficeTask task = TakeOut(slot, false, missedTaskDelay);
            cycle.MissTask(task.Reputation);
            TaskMissed?.Invoke(slot, task);
        }

        /// <summary>İşi listeden çıkarır; yerine verilen süre sonra yenisi gelir.</summary>
        private OfficeTask TakeOut(int slot, bool completed, float delay)
        {
            OfficeTask task = slots[slot];
            slots[slot] = null;
            previous[slot] = task;
            waits[slot] = delay;
            task.End(completed);
            return task;
        }
    }
}
