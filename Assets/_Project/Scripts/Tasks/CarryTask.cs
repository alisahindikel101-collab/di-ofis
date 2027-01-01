using System.Collections.Generic;
using System.Linq;
using DiOfis.Interaction;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Taşıma görevi: bir yerde beliren eşya alınıp hedefe bırakılır.
    /// "Masa 2’deki dosyayı al, Masa 4’e götür", "Masa 3’e kahve götür" ve "WC’ye peçete götür" böyle çalışır.
    /// Stajyerin hatasında yazı eşyanın yerini söylemez: "Masa 4’ün dosyası yanlış masada, bulup yerine götür".
    /// Yalnızca görevin kendi eşyası sayılır; başka masanın dosyası bu görevi bitirmez.
    /// </summary>
    public class CarryTask : OfficeTask
    {
        // Masaya veya odaya teslim edilen eşya kaybolmadan önce bu kadar görünür (saniye).
        private const float ShowDelivered = 1.5f;

        [Header("Taşıma")]
        [SerializeField] private Carryable itemPrefab;
        [Tooltip("Eşyanın belirdiği yer.")]
        [SerializeField] private PlaceKind takeFrom;
        [Tooltip("Hedef, bu türdeki yerler arasından rastgele seçilir.")]
        [SerializeField] private PlaceKind[] bringTo = new PlaceKind[0];

        private TaskBoard board;
        private OfficePlace source;
        private OfficePlace[] targets = new OfficePlace[0];

        /// <summary>Eşyanın alınacağı yerin görev yazısındaki hâli: "Masa 2’deki".</summary>
        public string SourceName => source.In;

        /// <summary>Eşyanın götürüleceği yer.</summary>
        protected OfficePlace Target => targets[0];

        /// <summary>Görevin sahnedeki eşyası; dosyası yazıcıda olan görevde null.</summary>
        protected Carryable Item { get; set; }

        /// <summary>Listede şu an duran taşıma görevleri.</summary>
        private IEnumerable<CarryTask> CarryTasks => board.Active.OfType<CarryTask>();

        public override bool CanBegin(TaskBoard taskBoard)
        {
            board = taskBoard;

            // Kahve makinesi bozuksa o gün kahve görevi gelmez.
            if (takeFrom == PlaceKind.CoffeeMachine && board.IsCoffeeBroken) return false;
            return PossibleTargets().Any(target => PossibleSources(target).Any());
        }

        public override void Begin(TaskBoard taskBoard)
        {
            board = taskBoard;

            // Aynı adlı yerler (üç çöp kutusu gibi) tek hedef sayılır; yoksa o hedef diğerlerinden sık çıkardı.
            OfficePlace target = Pick(PossibleTargets().Where(place => PossibleSources(place).Any())
                .GroupBy(place => place.To).Select(same => same.First()));
            targets = board.Places.Where(place => place.To == target.To).ToArray();
            source = Pick(PossibleSources(target));
            SetTitle(Target, source);

            Pose spot = Pick(source.FreeSpots());
            Item = Instantiate(itemPrefab, spot.position, spot.rotation);
        }

        public override bool CheckDone()
        {
            if (Item == null || !Item.WasReleased) return false;

            // Çöp kutusuna girmesi yeter; masada veya odada eşyanın durması beklenir.
            Vector3 center = Item.Center;
            return targets.Any(place => (place.Kind == PlaceKind.TrashBin || Item.HasSettled) && place.Contains(center));
        }

        public override void End(bool completed)
        {
            if (Item == null) return;

            if (completed && !Item.IsHeld)
            {
                // Çöpe atılan eşya hemen kutunun içine düşer; masaya bırakılan bir süre orada durur.
                OfficePlace place = targets.FirstOrDefault(target => target.Contains(Item.Center));
                bool inTrash = place != null && place.Kind == PlaceKind.TrashBin;
                Item.Consume(inTrash ? 0f : ShowDelivered, inTrash ? place.transform.position : Item.transform.position);
            }
            else
            {
                Item.gameObject.SetActive(false);
                Destroy(Item.gameObject);
            }
            Item = null;
        }

        /// <summary>Hedef olabilecek yerler. İçinde zaten bir görev eşyası duran yer seçilmez.</summary>
        private IEnumerable<OfficePlace> PossibleTargets()
        {
            return board.Places.Where(place => bringTo.Contains(place.Kind) && !IsTaken(place)
                && !CarryTasks.Any(task => task.HasItemIn(place)));
        }

        /// <summary>
        /// Eşyanın belirebileceği yerler. Üstünde başka görevin dosyası duran masada ikinci dosya belirmez;
        /// yoksa "Masa 2’deki dosya" hangisi belli olmazdı.
        /// </summary>
        private IEnumerable<OfficePlace> PossibleSources(OfficePlace target)
        {
            return board.Places.Where(place => place.Kind == takeFrom && place != target && !IsTaken(place)
                && !CarryTasks.Any(task => task.itemPrefab == itemPrefab && task.HasItemIn(place))
                && place.FreeSpots().Count > 0);
        }

        /// <summary>Yer başka bir görevde geçiyor mu? İki görev aynı masayı göstermez.</summary>
        private bool IsTaken(OfficePlace place) => CarryTasks.Any(task => task.source == place || task.targets.Contains(place));

        /// <summary>Görevin eşyası bu yerin içinde mi?</summary>
        private bool HasItemIn(OfficePlace place) => Item != null && place.Contains(Item.Center);

        private static T Pick<T>(IEnumerable<T> options)
        {
            T[] all = options.ToArray();
            return all[Random.Range(0, all.Length)];
        }
    }
}
