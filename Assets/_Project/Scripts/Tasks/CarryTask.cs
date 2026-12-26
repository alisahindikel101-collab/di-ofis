using System.Collections.Generic;
using System.Linq;
using DiOfis.Interaction;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Taşıma görevi: bir yerde beliren eşya alınıp hedefe bırakılır.
    /// "Dosyayı çöpe at", "Dosyayı al, X'e götür", "X'e kahve götür" ve "WC'ye peçete götür" böyle çalışır.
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
        private OfficePlace[] targets = new OfficePlace[0];

        /// <summary>Görevin sahnedeki eşyası; dosyası yazıcıda olan görevde null.</summary>
        protected Carryable Item { get; set; }

        /// <summary>Şu an taşınması gereken eşyanın türü.</summary>
        protected virtual Carryable CurrentPrefab => itemPrefab;

        /// <summary>Hedefin görev yazısındaki hâli: "Masa 3’e", "çöp kutusuna"...</summary>
        protected string TargetName { get; private set; }

        /// <summary>Listede şu an duran taşıma görevleri.</summary>
        private IEnumerable<CarryTask> CarryTasks => board.Active.OfType<CarryTask>();

        public override bool CanBegin(TaskBoard taskBoard)
        {
            board = taskBoard;
            return PossibleTargets().Any(target => PossibleSources(target).Any());
        }

        public override void Begin(TaskBoard taskBoard)
        {
            board = taskBoard;
            OfficePlace target = Pick(PossibleTargets().Where(place => PossibleSources(place).Any()));
            TargetName = target.To;
            targets = board.Places.Where(place => place.To == TargetName).ToArray();
            SetTitle(TargetName);

            Pose spot = Pick(PossibleSources(target).SelectMany(place => place.FreeSpots()));
            Item = Instantiate(itemPrefab, spot.position, spot.rotation);
        }

        public override bool CheckDone()
        {
            // Aynı eşyadan iki tane varsa hangisinin getirildiği fark etmez: iki dosyadan biri çöpe
            // atılınca "Dosyayı çöpe at" biter, diğer dosya öbür göreve kalır.
            foreach (CarryTask other in CarryTasks)
            {
                if (other.CurrentPrefab != CurrentPrefab || !IsDelivered(other.Item)) continue;

                (Item, other.Item) = (other.Item, Item);
                return true;
            }
            return false;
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

        /// <summary>Verilen eşya, bu görevin taşıdığı türden bir görev eşyası mı?</summary>
        protected bool IsTaskItem(Carryable carried) => FindOwner(carried) != null;

        /// <summary>
        /// Eşya elden çıktı (yazıcıya girdi), görevin artık eşyası yok. Verilen eşya başka görevinse
        /// o görev bununkini alır.
        /// </summary>
        protected void HandOver(Carryable carried)
        {
            FindOwner(carried).Item = Item;
            Item = null;
        }

        private CarryTask FindOwner(Carryable carried)
        {
            return CarryTasks.FirstOrDefault(task => task.CurrentPrefab == CurrentPrefab && task.Item == carried);
        }

        private bool IsDelivered(Carryable carried)
        {
            if (carried == null || !carried.WasReleased) return false;

            // Çöp kutusuna girmesi yeter; masada veya odada eşyanın durması beklenir.
            Vector3 center = carried.Center;
            return targets.Any(place => (place.Kind == PlaceKind.TrashBin || carried.HasSettled) && place.Contains(center));
        }

        /// <summary>Hedef olabilecek yerler. İçinde zaten bir görev eşyası duran yer seçilmez.</summary>
        private IEnumerable<OfficePlace> PossibleTargets()
        {
            return board.Places.Where(place => bringTo.Contains(place.Kind) && !IsTaken(place)
                && !CarryTasks.Any(task => task.Item != null && place.Contains(task.Item.Center)));
        }

        /// <summary>Eşyanın belirebileceği yerler.</summary>
        private IEnumerable<OfficePlace> PossibleSources(OfficePlace target)
        {
            return board.Places.Where(place => place.Kind == takeFrom && place != target && !IsTaken(place)
                && place.FreeSpots().Count > 0);
        }

        /// <summary>Yer başka bir görevin hedefi mi? İki görev aynı yeri göstermez, orada yeni eşya da belirmez.</summary>
        private bool IsTaken(OfficePlace place) => CarryTasks.Any(task => task.targets.Contains(place));

        private static T Pick<T>(IEnumerable<T> options)
        {
            T[] all = options.ToArray();
            return all[Random.Range(0, all.Length)];
        }
    }
}
