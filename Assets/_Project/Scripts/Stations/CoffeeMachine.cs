using DiOfis.Core;
using DiOfis.Interaction;
using UnityEngine;

namespace DiOfis.Stations
{
    /// <summary>
    /// Kahve molası: el boşken sol tıkla kahve içilir, para azalır ve mutluluk artar.
    /// Aynı gün içilen her kahve biraz daha pahalıdır ve biraz daha az mutluluk verir; her sabah baştaki değerlere dönülür.
    /// Mutfaktaki iki makinenin collider'ları bu objenin altındadır, böylece ikisi aynı sayacı kullanır. Makineler bozulduğu gün
    /// üstlerinde birer kâğıt durur ve kahve içilemez.
    /// </summary>
    public class CoffeeMachine : Interactable
    {
        // Bardağın ağza gelip gitme süresi (saniye). Bu sürede ikinci kahve alınamaz.
        private const float DrinkTime = 1.5f;

        // İçerken bardağın kameraya göre yeri (metre) ve ağza eğilme açısı.
        private static readonly Vector3 LowPosition = new Vector3(0.1f, -0.45f, 0.42f);
        private static readonly Vector3 MouthPosition = new Vector3(0f, -0.2f, 0.3f);
        private const float DrinkAngle = -55f;

        [Header("Günün ilk kahvesi")]
        [Tooltip("Fiyatı (TL).")]
        [Min(0)]
        [SerializeField] private int firstPrice = 10;
        [Tooltip("Kazandırdığı mutluluk (yüzde).")]
        [Min(0)]
        [SerializeField] private int firstHappiness = 15;

        [Header("Aynı gün içilen sonraki kahveler")]
        [Tooltip("Fiyat her kahvede bu sayıyla çarpılır: 1.2 = %20 daha pahalı.")]
        [Min(1f)]
        [SerializeField] private float priceGrowth = 1.2f;
        [Tooltip("Mutluluk her kahvede bu sayıyla çarpılır: 0.8 = %20 daha az.")]
        [Range(0f, 1f)]
        [SerializeField] private float happinessDecay = 0.8f;

        [Header("Görünüm")]
        [Tooltip("İçerken ekrana gelen bardak. Sahnede kapalı bekler.")]
        [SerializeField] private Transform cup;
        [Tooltip("Makineler bozulunca üstlerinde görünen kâğıtlar. Sahnede kapalı beklerler.")]
        [SerializeField] private GameObject[] brokenSigns = new GameObject[0];

        private GameState state;
        private DayCycle cycle;
        private OfficeEvents events;
        private float drinkingLeft;

        /// <summary>Bugün içilen kahve sayısı.</summary>
        public int CupsToday { get; private set; }

        /// <summary>Sıradaki kahvenin fiyatı (TL).</summary>
        public int Price => Mathf.RoundToInt(firstPrice * Mathf.Pow(priceGrowth, CupsToday));

        public override int MoneyChange => -Price;
        public override int HappinessChange => Mathf.RoundToInt(firstHappiness * Mathf.Pow(happinessDecay, CupsToday));

        public override bool CanInteract => base.CanInteract && !IsDrinking && BlockedReason == null;

        /// <summary>Boşuna para gitmesin: mutluluk tamken veya kahve oyuncuyu parasız bırakacaksa satılmaz.</summary>
        public override string BlockedReason
        {
            get
            {
                if (state == null || IsDrinking) return null;
                if (IsBroken) return "Bugün bozuk";
                if (state.Happiness >= 100) return "Mutluluğun tam";
                return state.Money > Price ? null : $"Paran yetmiyor ({Price} TL)";
            }
        }

        private bool IsDrinking => drinkingLeft > 0f;

        private bool IsBroken => events != null && events.IsCoffeeBroken;

        private void Awake()
        {
            if (FindObjectsByType<CoffeeMachine>().Length > 1)
            {
                Debug.LogWarning("Sahnede birden fazla Istasyonlar paketi var. Fazla olan kapatıldı, Hierarchy'den silebilirsin.", this);
                GetComponentInParent<SnapToOrigin>().gameObject.SetActive(false);
                return;
            }

            state = FindAnyObjectByType<GameState>();
            cycle = FindAnyObjectByType<DayCycle>();
            if (state == null || cycle == null)
            {
                Debug.LogError("Kahve makinesi çalışmıyor: sahnede Game State ve Day Cycle eklenmiş bir GameManager objesi olmalı.", this);
                enabled = false;
                return;
            }
            cycle.DayStarted += StartDay;
        }

        private void Start()
        {
            events = FindAnyObjectByType<OfficeEvents>();
            if (events != null) events.Changed += ShowSigns;
            ShowSigns();
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.DayStarted -= StartDay;
            if (events != null) events.Changed -= ShowSigns;
        }

        private void Update()
        {
            if (!IsDrinking) return;

            drinkingLeft -= Time.deltaTime;
            if (IsDrinking) MoveCup();
            else PutCupAway();
        }

        public override void Interact()
        {
            if (!CanInteract) return;

            state.ApplyEffect(MoneyChange, HappinessChange);
            CupsToday++;

            drinkingLeft = DrinkTime;
            cup.SetParent(Camera.main.transform, false);
            MoveCup();
            cup.gameObject.SetActive(true);
        }

        private void StartDay()
        {
            CupsToday = 0;
            drinkingLeft = 0f;
            PutCupAway();
        }

        private void ShowSigns()
        {
            foreach (GameObject sign in brokenSigns)
            {
                sign.SetActive(IsBroken);
            }
        }

        /// <summary>Bardak aşağıdan ağza gelir, eğilir ve yeniden iner.</summary>
        private void MoveCup()
        {
            // Hareketin iki ucunda 0, ortasında 0,5 olur.
            float fromEnd = Mathf.Min(drinkingLeft, DrinkTime - drinkingLeft) / DrinkTime;
            float lift = Mathf.SmoothStep(0f, 1f, fromEnd / 0.25f);
            float tilt = Mathf.SmoothStep(0f, 1f, (fromEnd - 0.15f) / 0.25f);
            cup.localPosition = Vector3.Lerp(LowPosition, MouthPosition, lift);
            cup.localRotation = Quaternion.Euler(DrinkAngle * tilt, 0f, 0f);
        }

        private void PutCupAway()
        {
            cup.gameObject.SetActive(false);
            cup.SetParent(transform, false);
        }
    }
}
