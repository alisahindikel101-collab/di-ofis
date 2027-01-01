using System;
using DiOfis.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.UI
{
    /// <summary>
    /// Görev listesi: iki görev satırı, altlarında günlük hedef sayacı ve bilgi yazısı.
    /// Ekran kalabalık olmasın diye kapalı durur, Q ile açılıp kapanır.
    /// Kapalıyken yalnızca yeni gelen, ilerleyen veya biten görevin satırı kısa süre görünür.
    /// Toplantı çağrılınca kırmızı satırı en üste gelir, ötekiler bir sıra aşağı kayar.
    /// </summary>
    [DisallowMultipleComponent]
    public class TaskList : MonoBehaviour
    {
        // Toplantı satırı gelince ötekilerin kayma hızı (saniyede ekran birimi).
        private const float MoveSpeed = 400f;

        [Header("Referanslar")]
        [Tooltip("İki görev satırı, sayaç ve bilgi yazısı bu objenin altındadır; toplantı satırına yer açmak için hep birlikte kayarlar.")]
        [SerializeField] private RectTransform tasks;
        [SerializeField] private TaskRow meetingRow;

        [Header("Ayarlar")]
        [Tooltip("Listeyi açıp kapatan tuş.")]
        [SerializeField] private Key toggleKey = Key.Q;
        [Tooltip("Liste kapalıyken yeni gelen görevin ekranda kalma süresi (saniye).")]
        [Min(1f)]
        [SerializeField] private float newTaskTime = 5f;

        private FirstPersonController player;
        private SlidingPanel[] panels;

        public Key ToggleKey => toggleKey;

        /// <summary>İki görevin satırları, yukarıdan aşağıya. Toplantı satırı bunlara dahil değildir.</summary>
        public TaskRow[] Rows { get; private set; }

        /// <summary>Oyuncu listeyi açık tutuyor mu?</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Görevlerin hepsi gösteriliyor mu? Böyleyken tuş listeyi gizler, değilse açar.</summary>
        public bool ShowsAll => IsOpen || Array.TrueForAll(Rows, row => row.IsShowing);

        /// <summary>Ekranda en az bir görev satırı veya sayaç var mı? Toplantı satırı sayılmaz.</summary>
        public bool HasPanelOnScreen => Array.Exists(panels, panel => panel.IsOnScreen);

        /// <summary>Liste görünebilir mi? Gün sonu ekranı veya menü açıkken gizlenir.</summary>
        public bool CanShow => player != null && player.InputEnabled;

        /// <summary>Liste kapalıyken yeni gelen görevin ekranda kalma süresi (saniye).</summary>
        public float NewTaskTime => newTaskTime;

        private void Awake()
        {
            Rows = tasks.GetComponentsInChildren<TaskRow>();
            panels = tasks.GetComponentsInChildren<SlidingPanel>();
            player = FindAnyObjectByType<FirstPersonController>();
        }

        private void Update()
        {
            MakeRoomForMeeting();

            Keyboard keyboard = Keyboard.current;
            if (!CanShow || keyboard == null || !keyboard[toggleKey].wasPressedThisFrame) return;

            IsOpen = !ShowsAll;
            if (IsOpen) return;

            foreach (TaskRow row in Rows)
            {
                row.Hide();
            }
        }

        private void MakeRoomForMeeting()
        {
            // İki satırın arası, bir satırın kapladığı yerdir.
            Vector2 place = meetingRow.IsOnScreen ? Rows[1].Position - Rows[0].Position : Vector2.zero;
            tasks.anchoredPosition = Vector2.MoveTowards(tasks.anchoredPosition, place, MoveSpeed * Time.deltaTime);
        }
    }
}
