using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Havuzdaki bir görev. Görevler > Havuz altındaki her obje bir görevdir; objesi kapatılan görev hiç gelmez.
    /// Görevin nasıl yapıldığını bu sınıftan türeyenler belirler: Carry Task taşıma, Copy Task fotokopi, Clean Task temizlik.
    /// </summary>
    public abstract class OfficeTask : MonoBehaviour
    {
        [Header("Görev")]
        [Tooltip("Listede görünen yazı. {0} yazan yere hedef gelir; örneğin \"Dosyayı al, {0} götür\".")]
        [SerializeField] private string title = "Görev";
        [Tooltip("Görev bitince kazanılan para (TL).")]
        [SerializeField] private int money = 10;
        [Tooltip("Görev bitince mutluluktaki değişim (yüzde). Görevler mutluluğu düşürdüğü için eksi yazılır.")]
        [SerializeField] private int happiness = -4;

        public int Money => money;
        public int Happiness => happiness;

        /// <summary>Görevin listede şu an görünen yazısı.</summary>
        public string Title { get; private set; }

        /// <summary>Görev şu an verilebilir mi? Örneğin eşyanın belireceği boş bir yer var mı?</summary>
        public abstract bool CanBegin(TaskBoard board);

        /// <summary>Görevi başlatır: hedefi seçer, eşyaları sahneye koyar.</summary>
        public abstract void Begin(TaskBoard board);

        /// <summary>Görev yapıldı mı? Görev listedeyken her karede sorulur.</summary>
        public abstract bool CheckDone();

        /// <summary>Görevin eşyalarını kaldırır: ya görev bitmiştir ya da gün değişmiştir.</summary>
        public abstract void End(bool completed);

        /// <summary>Görev yazısını hedefiyle birlikte oluşturur.</summary>
        protected void SetTitle(string target, string ending = "")
        {
            Title = Write(title, target) + ending;
        }

        /// <summary>Görev ilerleyince listedeki yazıyı değiştirir: kopya çıkınca "Fotokopiyi Masa 3’e götür" gibi.</summary>
        protected void ChangeTitle(string text, string target)
        {
            Title = Write(text, target);
        }

        private static string Write(string text, string target)
        {
            // "{0} kahve götür" gibi hedefle başlayan yazı da büyük harfle başlar.
            string written = string.Format(text, target);
            return written.Length > 0 ? char.ToUpperInvariant(written[0]) + written.Substring(1) : written;
        }
    }
}
