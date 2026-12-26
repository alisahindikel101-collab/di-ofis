using DiOfis.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.UI
{
    /// <summary>
    /// Oyunun başında işe yarayan bilgi yazılarının (ör. "Q ile gizle") ortak anahtarı.
    /// X hepsini birden gizler, yeniden basılınca geri getirir.
    /// </summary>
    [DisallowMultipleComponent]
    public class Hints : MonoBehaviour
    {
        [Tooltip("Bilgi yazılarını gizleyen ve geri getiren tuş.")]
        [SerializeField] private Key toggleKey = Key.X;

        private FirstPersonController player;

        public Key ToggleKey => toggleKey;

        /// <summary>Bilgi yazıları görünebilir mi?</summary>
        public bool AreVisible { get; private set; }

        private void Awake()
        {
            AreVisible = true;
            player = FindAnyObjectByType<FirstPersonController>();
        }

        private void Update()
        {
            // Gün sonu ekranı veya menü açıkken tuş çalışmaz.
            Keyboard keyboard = Keyboard.current;
            if (player == null || !player.InputEnabled || keyboard == null) return;

            if (keyboard[toggleKey].wasPressedThisFrame) AreVisible = !AreVisible;
        }
    }
}
