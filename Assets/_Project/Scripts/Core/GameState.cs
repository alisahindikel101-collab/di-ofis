using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>Rütbeler, terfi sırasıyla.</summary>
    public enum Rank
    {
        Intern,     // Stajyer
        Employee,   // Çalışan
        Manager     // Müdür: artık görev yapmaz, oyun kazanılır
    }

    /// <summary>
    /// Oyuncunun değerleri: para, mutluluk, rütbe ve o rütbedeki saygınlık.
    /// Görevler, molalar ve olaylar bu değerleri yalnızca buradaki metotlarla değiştirir.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameState : MonoBehaviour
    {
        [Header("Başlangıç")]
        [Tooltip("Oyuna başlarken cepteki para (TL).")]
        [Min(1)]
        [SerializeField] private int startMoney = 50;
        [Tooltip("Oyuna başlarken mutluluk (yüzde).")]
        [Range(1, 100)]
        [SerializeField] private int startHappiness = 100;

        /// <summary>Para (TL). 0'a düşerse oyun kaybedilir; üst sınırı yoktur.</summary>
        public int Money { get; private set; }

        /// <summary>Mutluluk (0-100). 0'a düşerse oyun kaybedilir.</summary>
        public int Happiness { get; private set; }

        /// <summary>Şu anki rütbe. Gün içinde değişmez; terfiyi gün sonunda Day Cycle verir.</summary>
        public Rank Rank { get; private set; }

        /// <summary>Şu anki rütbenin saygınlık barı (0-100).</summary>
        public int Reputation { get; private set; }

        /// <summary>Saygınlık barı doldu mu? Dolduysa gün sonunda terfi gelir.</summary>
        public bool IsReputationFull => Reputation >= 100;

        private void Awake()
        {
            Restart();
        }

        /// <summary>Bütün değerleri oyunun başındaki hâline döndürür.</summary>
        public void Restart()
        {
            Money = startMoney;
            Happiness = startHappiness;
            Rank = Rank.Intern;
            Reputation = 0;
        }

        /// <summary>Bütün değerleri kaydedildikleri akşama döndürür.</summary>
        public void Restore(SavedGame save)
        {
            Money = save.Money;
            Happiness = save.Happiness;
            Rank = save.Rank;
            Reputation = save.Reputation;
        }

        /// <summary>Bir görevin veya molanın etkisini uygular. Örneğin ilk kahve: ApplyEffect(-10, 15).</summary>
        public void ApplyEffect(int money, int happiness)
        {
            Money = Mathf.Max(0, Money + money);
            Happiness = Mathf.Clamp(Happiness + happiness, 0, 100);
        }

        /// <summary>
        /// Saygınlığı artırır veya azaltır; bar 0'ın altına inmez, 100'ün üstüne çıkmaz.
        /// Dolan bar geri gitmez: terfi artık kesindir, gün kötü bitse de gelir.
        /// </summary>
        public void ChangeReputation(int amount)
        {
            if (!IsReputationFull) Reputation = Mathf.Clamp(Reputation + amount, 0, 100);
        }

        /// <summary>Oyuncuyu bir üst rütbeye geçirir; yeni rütbenin barı %0'dan başlar.</summary>
        public void Promote()
        {
            Rank++;
            Reputation = 0;
        }
    }
}
