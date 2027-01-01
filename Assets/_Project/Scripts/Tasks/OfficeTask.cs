using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Havuzdaki bir görev. Görevler > Havuz altındaki her obje bir görevdir; objesi kapatılan görev hiç gelmez.
    /// Görevin nasıl yapıldığını bu sınıftan türeyenler belirler: Carry Task taşıma, Copy Task fotokopi, Clean Task temizlik,
    /// Shelve Task dosya yerleştirme, Jam Task yazıcı düzeltme, Write Task mail ve rapor, Meeting Task toplantı.
    /// Görevlerin süre sınırı yoktur; yalnızca toplantıda ve patron görevi acil isteyince süre işler.
    /// </summary>
    public abstract class OfficeTask : MonoBehaviour
    {
        [Header("Görev")]
        [Tooltip("Listede görünen yazı. İçindeki işaretlerin yerine yer adları gelir: {1} eşyanın alınacağı yer (\"Masa 2’deki\"), {0} hedef (\"Masa 4’e\"), {2} yine hedef (\"Masa 4’ün\"). Örneğin \"{1} dosyayı al, {0} götür\".")]
        [SerializeField] private string title = "Görev";
        [Tooltip("Görev bitince kazanılan para (TL).")]
        [SerializeField] private int money = 10;
        [Tooltip("Görev bitince mutluluktaki değişim (yüzde). Görevler mutluluğu düşürdüğü için eksi yazılır.")]
        [SerializeField] private int happiness = -4;
        [Tooltip("İş acilse verilen süre (saniye). Patron görevi hemen isteyince veya toplantı çağrılınca işlemeye başlar.")]
        [Min(5f)]
        [SerializeField] private float urgentTime = 25f;

        private float timeLimit;
        private int reputationIfDone;
        private int reputationIfMissed;

        /// <summary>Kazanılan para (TL). İşin nasıl yapıldığına göre azalabilir: yanlış giden mailde yarıya düşer.</summary>
        public virtual int Money => money;

        public int Happiness => happiness;

        /// <summary>Görev bitince veya yetişmeyince saygınlıktaki değişim (yüzde). Süresi olmayan görev saygınlığı değiştirmez.</summary>
        public virtual int Reputation => !IsTimed ? 0 : IsMissed ? reputationIfMissed : reputationIfDone;

        /// <summary>Görevin süresi işliyor mu? Görev bittikten sonra da, yeniden verilene kadar doğru kalır.</summary>
        public bool IsTimed { get; private set; }

        /// <summary>Kalan süre (saniye).</summary>
        public float TimeLeft { get; private set; }

        /// <summary>Kalan sürenin bütün süreye oranı: başta 1, bitince 0.</summary>
        public float TimeShare => TimeLeft / timeLimit;

        /// <summary>Görevin süresi doldu mu?</summary>
        public virtual bool IsMissed => IsTimed && TimeLeft <= 0f;

        /// <summary>Görevin listede şu an görünen yazısı.</summary>
        public string Title { get; private set; }

        protected float UrgentTime => urgentTime;

        /// <summary>Görev şu an verilebilir mi? Örneğin eşyanın belireceği boş bir yer var mı?</summary>
        public abstract bool CanBegin(TaskBoard board);

        /// <summary>Görevi başlatır: hedefi seçer, eşyaları sahneye koyar.</summary>
        public abstract void Begin(TaskBoard board);

        /// <summary>Görev yapıldı mı? Görev listedeyken her karede sorulur.</summary>
        public abstract bool CheckDone();

        /// <summary>Görevin eşyalarını kaldırır: ya görev bitmiştir ya da süresi dolmuş veya gün değişmiştir.</summary>
        public abstract void End(bool completed);

        /// <summary>Patron görevi acil istedi: süresi işlemeye başlar, sonucu saygınlığı da değiştirir.</summary>
        public void MakeUrgent(int doneReputation, int missedReputation)
        {
            reputationIfDone = doneReputation;
            reputationIfMissed = missedReputation;
            StartTimer(urgentTime);
        }

        /// <summary>Görevin süresini durdurur. Aynı görev daha önce acil istenmiş olabilir; yeniden verilince süresiz başlar.</summary>
        public void StopTimer() => IsTimed = false;

        /// <summary>Geçen zamanı kalan süreden düşer. Görev listedeyken her karede çağrılır.</summary>
        public void CountDown(float seconds) => TimeLeft = Mathf.Max(0f, TimeLeft - seconds);

        protected void StartTimer(float seconds)
        {
            IsTimed = true;
            timeLimit = seconds;
            TimeLeft = seconds;
        }

        /// <summary>Görev yazısını içinde geçen yerlerle birlikte oluşturur.</summary>
        protected void SetTitle(OfficePlace target = null, OfficePlace source = null, string ending = "")
        {
            Title = Write(title, target, source) + ending;
        }

        /// <summary>Görev ilerleyince listedeki yazıyı değiştirir: kopya çıkınca "Fotokopiyi Masa 3’e götür" gibi.</summary>
        protected void ChangeTitle(string text, OfficePlace target)
        {
            Title = Write(text, target, null);
        }

        private static string Write(string text, OfficePlace target, OfficePlace source)
        {
            // İçinde yer adı geçmeyen yazı, örneğin toplantıda söylenen bir cümle, olduğu gibi kalır.
            bool hasPlace = target != null || source != null;
            string written = !hasPlace ? text : string.Format(text,
                target != null ? target.To : "",
                source != null ? source.In : "",
                target != null ? target.Of : "");

            // "{0} kahve götür" gibi yer adıyla başlayan yazı da büyük harfle başlar.
            return written.Length > 0 ? char.ToUpperInvariant(written[0]) + written.Substring(1) : written;
        }
    }
}
