using UnityEngine;
using UnityEngine.Events;

namespace DiOfis.Interaction
{
    /// <summary>
    /// Kullanılabilen ofis nesnesi: kahve makinesi, yazıcı, bilgisayar...
    /// Collider bu objede veya alt objelerinde olmalıdır.
    /// Her istasyon bu sınıftan türer: el boşken yapılan işi Interact'e, elde eşyayla yapılanı Receive'e yazar.
    /// </summary>
    [DisallowMultipleComponent]
    public class Interactable : MonoBehaviour
    {
        [Tooltip("Nesneye bakınca ekranda görünen ad.")]
        [SerializeField] private string displayName = "Nesne";

        [Tooltip("Yapılacak işin adı: Kullan, Aç, Ye...")]
        [SerializeField] private string actionName = "Kullan";

        [Tooltip("Sol tıklanınca çalışacak olaylar.")]
        [SerializeField] private UnityEvent onInteract = new UnityEvent();

        public string DisplayName => displayName;

        /// <summary>Yapılacak işin ekrandaki adı. Duruma göre değişebilir: kâğıdı sıkışan yazıcıda "Düzelt" yazar.</summary>
        public virtual string ActionName => actionName;

        /// <summary>Kullanınca paradaki değişim (TL); 0 ise ekranda yazmaz.</summary>
        public virtual int MoneyChange => 0;

        /// <summary>Kullanınca mutluluktaki değişim (yüzde); 0 ise ekranda yazmaz.</summary>
        public virtual int HappinessChange => 0;

        /// <summary>El boşken şu an kullanılabilir mi? Örneğin bozuk kahve makinesi kullanılamaz.</summary>
        public virtual bool CanInteract => isActiveAndEnabled;

        /// <summary>Kullanılamıyorsa ekranda yazacak neden, örneğin "Paran yetmiyor". Boşsa hiçbir şey yazmaz.</summary>
        public virtual string BlockedReason => null;

        /// <summary>Elde eşya varken de kullanılabilir mi? Örneğin elinde dosyayla sandalyeye oturan oyuncunun dosyası elinde kalır.</summary>
        public virtual bool WorksWithItem => false;

        /// <summary>Oyuncu nesneye bakıp sol tıkladığında çağrılır.</summary>
        public virtual void Interact()
        {
            // İstasyonların kendi işi yazılana kadar tıklamanın çalıştığını Console'dan görmek için.
            Debug.Log($"{displayName}: {actionName}", this);
            onInteract.Invoke();
        }

        /// <summary>Oyuncunun elindeki eşya bu nesneye verilebilir mi? Örneğin dosya yazıcıya verilir.</summary>
        public virtual bool CanReceive(Carryable item) => false;

        /// <summary>Oyuncu elindeki eşyayı bu nesneye verdi.</summary>
        public virtual void Receive(Carryable item)
        {
        }
    }
}
