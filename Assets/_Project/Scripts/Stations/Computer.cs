using System.Linq;
using DiOfis.Core;
using DiOfis.Interaction;
using DiOfis.Player;
using UnityEngine;

namespace DiOfis.Stations
{
    /// <summary>
    /// Oyuncunun kendi masası ve bilgisayarı. El boşken sol tıkla bilgisayarın başına geçilir; ekranı Computer Screen gösterir.
    /// Masa, sandalye ve bilgisayarın collider'ları bu objenin altındadır, hangisine bakılsa olur.
    /// Terfi eden oyuncu ertesi sabah yeni masasında başlar. Elektrik kesilince bilgisayar kullanılamaz.
    /// </summary>
    public class Computer : Interactable
    {
        private static readonly int ColorProperty = Shader.PropertyToID("_BaseColor");

        // Kapalı monitörün rengi.
        private static readonly Color OffColor = new Color(0.012f, 0.014f, 0.018f);

        [Header("Sabah")]
        [Tooltip("Oyuncunun her sabah işe başladığı yer. Mavi ok baktığı yönü gösterir.")]
        [SerializeField] private Transform morningSpot;

        [Header("Masalar")]
        [Tooltip("Stajyerin masası, sandalyesi ve bilgisayarı.")]
        [SerializeField] private GameObject internDesk;
        [Tooltip("Terfi edince gelen masa, sandalye ve bilgisayar. Boş bırakılırsa masa hiç değişmez.")]
        [SerializeField] private GameObject employeeDesk;
        [Tooltip("Monitörlerdeki görüntünün malzemesi. Elektrik kesilince bu malzemeyi kullanan ekranlar kararır.")]
        [SerializeField] private Material screenMaterial;

        private DayCycle cycle;
        private OfficeEvents events;
        private Renderer[] screens;

        public override bool CanInteract => base.CanInteract && cycle != null && !IsPowerOut;

        public override string BlockedReason => IsPowerOut ? "Elektrik yok" : null;

        private bool IsPowerOut => events != null && events.IsPowerOut;

        private void Start()
        {
            // Day Cycle yoksa hatayı görev listesi bildirir.
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle != null) cycle.DayStarted += SetUpDesk;
            SetUpDesk();

            screens = GetComponentsInChildren<Renderer>(true).Where(part => part.sharedMaterial == screenMaterial).ToArray();
            events = FindAnyObjectByType<OfficeEvents>();
            if (events != null) events.Changed += ShowPower;

            FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
            if (player != null) player.StartFrom(morningSpot);
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.DayStarted -= SetUpDesk;
            if (events != null) events.Changed -= ShowPower;
        }

        public override void Interact()
        {
            if (CanInteract) cycle.SitAtComputer();
        }

        /// <summary>Oyuncunun rütbesine göre masalardan birini gösterir.</summary>
        private void SetUpDesk()
        {
            bool isIntern = cycle == null || cycle.Rank == Rank.Intern || employeeDesk == null;
            internDesk.SetActive(isIntern);
            if (employeeDesk != null) employeeDesk.SetActive(!isIntern);
        }

        /// <summary>Elektrik kesilince ekranlar kararır, bilgisayar başındaki oyuncu ofise döner. Yarım kalan yazı ve maç onu bekler.</summary>
        private void ShowPower()
        {
            MaterialPropertyBlock look = null;
            if (IsPowerOut)
            {
                look = new MaterialPropertyBlock();
                look.SetColor(ColorProperty, OffColor);
                cycle.LeaveComputer();
            }
            foreach (Renderer screen in screens)
            {
                screen.SetPropertyBlock(look);
            }
        }
    }
}
