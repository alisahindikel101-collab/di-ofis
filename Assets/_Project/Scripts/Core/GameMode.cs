namespace DiOfis.Core
{
    /// <summary>
    /// Oyunun durumları (State deseni). Her durum üç soruyu cevaplar: saat akıyor mu, oyuncu ofiste hareket edebiliyor mu,
    /// zaman donmuş mu? Durumlar arasında yalnızca Day Cycle geçiş yapar; yeni bir durum buraya tek satırla eklenir.
    /// </summary>
    public sealed class GameMode
    {
        /// <summary>Giriş ekranı: oyun henüz başlamadı.</summary>
        public static readonly GameMode MainMenu = new GameMode(clockRuns: false, playerMoves: false);

        /// <summary>Ofis: saat akar, oyuncu yürür.</summary>
        public static readonly GameMode Office = new GameMode(clockRuns: true, playerMoves: true);

        /// <summary>Bilgisayar başı: saat akar ama oyuncu yerinde durur ve fareyi kullanır.</summary>
        public static readonly GameMode Computer = new GameMode(clockRuns: true, playerMoves: false);

        /// <summary>ESC ile durdurulmuş oyun: zaman donar, havadaki eşya bile yerinde kalır.</summary>
        public static readonly GameMode Paused = new GameMode(clockRuns: false, playerMoves: false, isFrozen: true);

        /// <summary>Gün sonu veya oyun sonu ekranı: mesai biter, oyuncu yerinde durur.</summary>
        public static readonly GameMode EndScreen = new GameMode(clockRuns: false, playerMoves: false);

        /// <summary>Mesai saati akıyor mu?</summary>
        public bool ClockRuns { get; }

        /// <summary>Oyuncu yürüyüp etrafa bakabiliyor mu? Bakamıyorsa fare imleci görünür.</summary>
        public bool PlayerMoves { get; }

        /// <summary>Oyundaki zaman tamamen durdu mu? Fizik, makineler ve animasyonlar da durur.</summary>
        public bool IsFrozen { get; }

        private GameMode(bool clockRuns, bool playerMoves, bool isFrozen = false)
        {
            ClockRuns = clockRuns;
            PlayerMoves = playerMoves;
            IsFrozen = isFrozen;
        }
    }
}
