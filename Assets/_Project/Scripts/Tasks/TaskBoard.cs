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
    /// Havuz ve ofisteki yerler bu objenin altındadır. Süre sınırı yoktur; yarım kalan görevler gün değişince silinir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SnapToOrigin))]
    public class TaskBoard : MonoBehaviour
    {
        /// <summary>Listede aynı anda görünen görev sayısı.</summary>
        public const int SlotCount = 2;

        [Tooltip("Görev bitince yenisinin gelmesi için geçen süre (saniye). Biten satır bu sırada onaylanıp silinir.")]
        [Min(2.6f)]
        [SerializeField] private float nextTaskDelay = 2.6f;

        private readonly OfficeTask[] slots = new OfficeTask[SlotCount];
        private readonly OfficeTask[] previous = new OfficeTask[SlotCount];
        private readonly float[] waits = new float[SlotCount];
        private OfficeTask[] pool;
        private DayCycle cycle;

        /// <summary>Listenin verilen sırasına yeni görev geldi.</summary>
        public event Action<int, OfficeTask> TaskStarted;

        /// <summary>Listenin verilen sırasındaki görev tamamlandı.</summary>
        public event Action<int, OfficeTask> TaskCompleted;

        /// <summary>Ofisteki masalar, çöp kutusu, odalar.</summary>
        public OfficePlace[] Places { get; private set; }

        /// <summary>Şu an yapılabilecek görevler.</summary>
        public IEnumerable<OfficeTask> Active => slots.Where(task => task != null);

        private void Awake()
        {
            if (FindObjectsByType<TaskBoard>().Length > 1)
            {
                Debug.LogWarning("Sahnede birden fazla Görevler paketi var. Fazla olan kapatıldı, Hierarchy'den silebilirsin.", this);
                gameObject.SetActive(false);
                return;
            }

            pool = GetComponentsInChildren<OfficeTask>();
            Places = GetComponentsInChildren<OfficePlace>();
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle == null)
            {
                Debug.LogError("Görevler çalışmıyor: GameManager objesine Day Cycle bileşeni eklenmeli.", this);
                return;
            }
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

            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (slots[slot] != null)
                {
                    if (slots[slot].CheckDone()) Complete(slot);
                    continue;
                }

                waits[slot] -= Time.deltaTime;
                if (waits[slot] <= 0f) StartTask(slot);
            }
        }

        /// <summary>Listenin verilen sırasındaki görev; yenisi henüz gelmediyse null.</summary>
        public OfficeTask GetTask(int slot) => slots[slot];

        /// <summary>Listedeki ilk görevi yapılmış sayar. Yalnızca deneme tuşu kullanır.</summary>
        public void CompleteFirst()
        {
            int slot = Mathf.Max(0, Array.FindIndex(slots, task => task != null));

            // İki görev de az önce bittiyse yenisi beklenmeden gelir; böylece tuşa hızlı basılınca da her basış sayılır.
            if (slots[slot] == null) StartTask(slot);
            if (slots[slot] != null) Complete(slot);
        }

        private void StartDay()
        {
            // Dünden kalan görevler silinir, gün 2 yeni görevle başlar.
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (slots[slot] != null) slots[slot].End(false);
                slots[slot] = null;
                previous[slot] = null;
            }
            for (int slot = 0; slot < SlotCount; slot++)
            {
                StartTask(slot);
            }
        }

        private void StartTask(int slot)
        {
            List<OfficeTask> options = pool.Where(task => !slots.Contains(task) && task.CanBegin(this)).ToList();

            // Başka seçenek varken az önce biten görev hemen geri gelmez.
            if (options.Count > 1) options.Remove(previous[slot]);
            if (options.Count == 0) return;

            OfficeTask next = options[Random.Range(0, options.Count)];
            next.Begin(this);
            slots[slot] = next;
            TaskStarted?.Invoke(slot, next);
        }

        private void Complete(int slot)
        {
            OfficeTask task = slots[slot];
            slots[slot] = null;
            previous[slot] = task;
            waits[slot] = nextTaskDelay;

            task.End(true);
            cycle.CompleteTask(task.Money, task.Happiness);
            TaskCompleted?.Invoke(slot, task);
        }
    }
}
