using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>Görevlerde geçen yerlerin türü.</summary>
    public enum PlaceKind
    {
        Desk,           // Numaralı masa
        TrashBin,       // Çöp kutusu
        MeetingRoom,    // Toplantı odası
        Restroom,       // WC
        Kitchen,        // Mutfak
        CoffeeMachine,  // Kahve makinelerinin yanı
        MeetingTable    // Toplantı odasındaki masanın üstü
    }

    /// <summary>
    /// Görevlerin kullandığı bir yer. Eşyanın teslim edildiği alanı Box Collider belirler;
    /// Is Trigger işaretli olmalıdır ki oyuncu içinden geçebilsin.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public class OfficePlace : MonoBehaviour
    {
        // Sayının sonuna gelen ekler, 0'dan 9'a son rakama göre: 1'e, 2'ye, 6'ya... 1'deki, 3'teki, 6'daki... 1'in, 3'ün, 6'nın...
        private static readonly string[] ToEndings = { "a", "e", "ye", "e", "e", "e", "ya", "ye", "e", "a" };
        private static readonly string[] InEndings = { "daki", "deki", "deki", "teki", "teki", "teki", "daki", "deki", "deki", "daki" };
        private static readonly string[] OfEndings = { "ın", "in", "nin", "ün", "ün", "in", "nın", "nin", "in", "un" };

        // Eşyanın belireceği yerin boş sayılması için gereken alanın yarısı (metre).
        private static readonly Vector3 SpotSize = new Vector3(0.11f, 0.02f, 0.11f);

        [SerializeField] private PlaceKind kind;
        [Tooltip("Masanın numarası; masa değilse kullanılmaz.")]
        [Min(1)]
        [SerializeField] private int number = 1;
        [Tooltip("Görev eşyalarının belirebileceği noktalar.")]
        [SerializeField] private Transform[] spots = new Transform[0];

        private BoxCollider area;

        public PlaceKind Kind => kind;

        /// <summary>Masanın numarası; masa değilse anlamı yoktur.</summary>
        public int Number => number;

        /// <summary>Görev yazısındaki hâli, hedefse: "Masa 3’e", "çöp kutusuna", "WC’ye"...</summary>
        public string To => kind switch
        {
            PlaceKind.Desk => $"Masa {number}’{ToEndings[number % 10]}",
            PlaceKind.TrashBin => "çöp kutusuna",
            PlaceKind.MeetingRoom => "toplantı odasına",
            PlaceKind.Restroom => "WC’ye",
            PlaceKind.CoffeeMachine => "kahve makinesine",
            PlaceKind.MeetingTable => "toplantı masasına",
            _ => "mutfağa"
        };

        /// <summary>Görev yazısındaki hâli, eşya oradan alınacaksa: "Masa 3’teki", "mutfaktaki"...</summary>
        public string In => kind switch
        {
            PlaceKind.Desk => $"Masa {number}’{InEndings[number % 10]}",
            PlaceKind.TrashBin => "çöp kutusundaki",
            PlaceKind.MeetingRoom => "toplantı odasındaki",
            PlaceKind.Restroom => "WC’deki",
            PlaceKind.CoffeeMachine => "kahve makinesindeki",
            PlaceKind.MeetingTable => "toplantı masasındaki",
            _ => "mutfaktaki"
        };

        /// <summary>Görev yazısındaki hâli, eşya oraya aitse: "Masa 3’ün", "mutfağın"...</summary>
        public string Of => kind switch
        {
            PlaceKind.Desk => $"Masa {number}’{OfEndings[number % 10]}",
            PlaceKind.TrashBin => "çöp kutusunun",
            PlaceKind.MeetingRoom => "toplantı odasının",
            PlaceKind.Restroom => "WC’nin",
            PlaceKind.CoffeeMachine => "kahve makinesinin",
            PlaceKind.MeetingTable => "toplantı masasının",
            _ => "mutfağın"
        };

        private void Awake()
        {
            area = GetComponent<BoxCollider>();

            // Tabeladaki sayı her zaman masanın numarasını gösterir.
            foreach (TMP_Text sign in GetComponentsInChildren<TMP_Text>())
            {
                sign.text = number.ToString();
            }
        }

        /// <summary>Nokta bu yerin alanı içinde mi?</summary>
        public bool Contains(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point) - area.center;
            return Mathf.Abs(local.x) <= area.size.x * 0.5f
                && Mathf.Abs(local.y) <= area.size.y * 0.5f
                && Mathf.Abs(local.z) <= area.size.z * 0.5f;
        }

        /// <summary>Üstünde başka bir şey olmayan eşya noktaları.</summary>
        public List<Pose> FreeSpots()
        {
            List<Pose> free = new List<Pose>();
            foreach (Transform spot in spots)
            {
                // Eşya, noktanın altındaki yüzeye koyulur: masanın üstü, tezgâh veya zemin.
                if (!Physics.Raycast(spot.position, Vector3.down, out RaycastHit surface, 3f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;

                // Noktada zaten bir eşya duruyorsa üstüne koyulmaz.
                if (surface.rigidbody != null) continue;

                Vector3 center = surface.point + Vector3.up * (SpotSize.y + 0.01f);
                if (!Physics.CheckBox(center, SpotSize, spot.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    free.Add(new Pose(surface.point, spot.rotation));
                }
            }
            return free;
        }
    }
}
