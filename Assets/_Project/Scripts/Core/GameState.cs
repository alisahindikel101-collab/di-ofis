using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>
    /// Oyuncunun üç değeri: para, mutluluk ve saygınlık.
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

        /// <summary>Şu anki rütbenin saygınlık barı (0-100). Dolunca terfi gelir.</summary>
        public int Reputation { get; private set; }

        private void Awake()
        {
            Restart();
        }

        /// <summary>Üç değeri de oyunun başındaki hâline döndürür.</summary>
        public void Restart()
        {
            Money = startMoney;
            Happiness = startHappiness;
            Reputation = 0;
        }

        /// <summary>Bir görevin veya molanın etkisini uygular. Örneğin ilk kahve: ApplyEffect(-10, 15).</summary>
        public void ApplyEffect(int money, int happiness)
        {
            Money = Mathf.Max(0, Money + money);
            Happiness = Mathf.Clamp(Happiness + happiness, 0, 100);
        }

        /// <summary>Saygınlığı artırır veya azaltır; bar 0'ın altına inmez, 100'ün üstüne çıkmaz.</summary>
        public void ChangeReputation(int amount)
        {
            Reputation = Mathf.Clamp(Reputation + amount, 0, 100);
        }
    }
}
