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
    /// </summary>
    [DisallowMultipleComponent]
    public class TaskList : MonoBehaviour
    {
        [Tooltip("Listeyi açıp kapatan tuş.")]
        [SerializeField] private Key toggleKey = Key.Q;
        [Tooltip("Liste kapalıyken yeni gelen görevin ekranda kalma süresi (saniye).")]
        [Min(1f)]
        [SerializeField] private float newTaskTime = 5f;

        private FirstPersonController player;

        public Key ToggleKey => toggleKey;

        /// <summary>Görev satırları, yukarıdan aşağıya.</summary>
        public TaskRow[] Rows { get; private set; }

        /// <summary>Oyuncu listeyi açık tutuyor mu?</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Görevlerin hepsi gösteriliyor mu? Böyleyken tuş listeyi gizler, değilse açar.</summary>
        public bool ShowsAll => IsOpen || Array.TrueForAll(Rows, row => row.IsShowing);

        /// <summary>Ekranda en az bir görev satırı var mı?</summary>
        public bool HasRowOnScreen => Array.Exists(Rows, row => row.IsOnScreen);

        /// <summary>Liste görünebilir mi? Gün sonu ekranı veya menü açıkken gizlenir.</summary>
        public bool CanShow => player != null && player.InputEnabled;

        /// <summary>Liste kapalıyken yeni gelen görevin ekranda kalma süresi (saniye).</summary>
        public float NewTaskTime => newTaskTime;

        private void Awake()
        {
            Rows = GetComponentsInChildren<TaskRow>();
            player = FindAnyObjectByType<FirstPersonController>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (!CanShow || keyboard == null || !keyboard[toggleKey].wasPressedThisFrame) return;

            IsOpen = !ShowsAll;
            if (IsOpen) return;

            foreach (TaskRow row in Rows)
            {
                row.Hide();
            }
        }
    }
}
