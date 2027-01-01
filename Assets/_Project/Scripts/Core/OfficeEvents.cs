using System;
using System.Collections.Generic;
using System.Linq;
using DiOfis.Tasks;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DiOfis.Core
{
    /// <summary>Ofiste beklenmedik bir anda çıkan olaylar.</summary>
    public enum OfficeEvent
    {
        None,
        UrgentTask,     // Patron listedeki görevi hemen ister
        PowerCut,       // Elektrik kısa süre kesilir, bilgisayar kapanır
        BrokenCoffee    // Kahve makineleri bozulur, gün boyu kahve olmaz
    }

    /// <summary>
    /// Rastgele olaylar: ilk günden sonra arada bir, aynı gün en fazla bir kez çıkarlar. Bu bileşen hangisinin ne zaman çıkacağını
    /// seçer ve haber verir (Observer deseni); gerisini herkes kendi yapar: bilgisayar kapanır, kahve makinesi bozulur,
    /// Event Hud haberi gösterir. Objesi kapatılırsa hiç olay çıkmaz.
    /// </summary>
    [DisallowMultipleComponent]
    public class OfficeEvents : MonoBehaviour
    {
        private static readonly OfficeEvent[] Kinds = { OfficeEvent.UrgentTask, OfficeEvent.PowerCut, OfficeEvent.BrokenCoffee };

        [Header("Ne zaman çıkar")]
        [Tooltip("Bir günde olay çıkma ihtimali: 0.4 yaklaşık iki buçuk günde bir, 1 her gün, 0 hiç. İlk gün olay çıkmaz.")]
        [Range(0f, 1f)]
        [SerializeField] private float chance = 0.4f;
        [Tooltip("Acil görevin ve elektrik kesintisinin gelebileceği en erken saat: 10 ise 10:00. Kahve makinesi ise sabahtan bozuktur.")]
        [Range(9f, 16f)]
        [SerializeField] private float earliestHour = 10f;
        [Tooltip("Gelebilecekleri en geç saat: 14 ise 14:00. Daha geç istenen acil görev 17:00’ye kadar yetişmeyebilir.")]
        [Range(9f, 16f)]
        [SerializeField] private float latestHour = 14f;

        [Header("Patronun acil görevi")]
        [Tooltip("Acil görev zamanında yapılınca saygınlıktaki değişim (yüzde). Verilen süre her görevin kendi ayarındadır: Urgent Time.")]
        [SerializeField] private int urgentReputation = 3;
        [Tooltip("Acil görev yetişmeyince saygınlıktaki değişim (yüzde). Eksi yazılır.")]
        [SerializeField] private int missedReputation = -2;

        [Header("Elektrik kesintisi")]
        [Tooltip("Elektriğin kesik kaldığı süre (saniye).")]
        [Min(1f)]
        [SerializeField] private float powerCutTime = 15f;

        [Header("Saatin altında çıkan haberler")]
        [Tooltip("Boş bırakılan haber çıkmaz.")]
        [SerializeField] private string urgentNews = "Patron bunu hemen istiyor!";
        [SerializeField] private string powerCutNews = "Elektrikler kesildi!";
        [SerializeField] private string brokenCoffeeNews = "Kahve makinesi bozuldu!";

        private TaskBoard board;
        private DayCycle cycle;
        private DayClock clock;
        private Queue<OfficeEvent> bag = new Queue<OfficeEvent>();
        private OfficeEvent next;
        private int nextMinute;
        private float powerCutLeft;

        /// <summary>Bir olay başladı veya bitti. Şu an ne olduğunu Current söyler.</summary>
        public event Action Changed;

        /// <summary>Bugün çıkan olay. Elektrik geri gelince None olur, öteki olaylar günün sonuna kadar kalır.</summary>
        public OfficeEvent Current { get; private set; }

        public bool IsPowerOut => Current == OfficeEvent.PowerCut;
        public bool IsCoffeeBroken => Current == OfficeEvent.BrokenCoffee;

        /// <summary>Olayın haberi; olay yoksa boştur.</summary>
        public string News => Current switch
        {
            OfficeEvent.UrgentTask => urgentNews,
            OfficeEvent.PowerCut => powerCutNews,
            OfficeEvent.BrokenCoffee => brokenCoffeeNews,
            _ => ""
        };

        private void Awake()
        {
            // Day Cycle yoksa hatayı görev listesi bildirir.
            board = GetComponentInParent<TaskBoard>();
            cycle = FindAnyObjectByType<DayCycle>();
            clock = FindAnyObjectByType<DayClock>();
        }

        private void Update()
        {
            // Mesai dışında ve oyun durmuşken olaylar da bekler.
            if (cycle == null || !cycle.IsWorking) return;

            if (IsPowerOut)
            {
                powerCutLeft -= Time.deltaTime;
                if (powerCutLeft <= 0f) Change(OfficeEvent.None);
            }
            if (next != OfficeEvent.None && clock.MinuteOfDay >= nextMinute) Begin(next);
        }

        /// <summary>
        /// Yeni gün: dünün olayı biter, bugünkü seçilir. Görev listesi ilk görevleri seçmeden önce çağırır;
        /// böylece kahve makinesinin bozuk olduğu gün kahve görevi hiç gelmez.
        /// </summary>
        public void StartDay()
        {
            next = OfficeEvent.None;
            Change(OfficeEvent.None);
            if (clock.Day == 1 || Random.value >= chance) return;

            // Üçü de yaşanmadan aynı olay tekrar gelmez.
            if (bag.Count == 0) bag = new Queue<OfficeEvent>(Kinds.OrderBy(kind => Random.value));
            next = bag.Dequeue();
            nextMinute = Mathf.RoundToInt(Random.Range(earliestHour, latestHour) * 60f);
            if (next == OfficeEvent.BrokenCoffee) Begin(next);
        }

        /// <summary>Olayı ilk uygun anda başlatır. Yalnızca deneme tuşu kullanır.</summary>
        public void StartSoon(OfficeEvent officeEvent)
        {
            next = officeEvent;
            nextMinute = 0;
        }

        /// <summary>Olayı başlatır. Patronun isteği, o sırada acil olabilecek bir görev yoksa bekler.</summary>
        private void Begin(OfficeEvent officeEvent)
        {
            if (officeEvent == OfficeEvent.UrgentTask && !board.MakeUrgent(urgentReputation, missedReputation)) return;

            next = OfficeEvent.None;
            powerCutLeft = powerCutTime;
            Change(officeEvent);
        }

        private void Change(OfficeEvent officeEvent)
        {
            Current = officeEvent;
            Changed?.Invoke();
        }
    }
}
