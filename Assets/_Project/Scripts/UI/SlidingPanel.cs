using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>
    /// Ekranın solundan kayarak gelen ve aynı yoldan giden arayüz parçası (görev satırı, sayaç).
    /// Ne zaman görüneceğine alt sınıflar karar verir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class SlidingPanel : MonoBehaviour
    {
        // En üstteki parçanın kayma süresi; altındakiler sırayla biraz geriden gelir (saniye).
        private const float SlideTime = 0.35f;
        private const float SlideLag = 0.1f;

        // Gizli parça yerinin bu kadar solunda, ekranın dışında bekler (ekran birimi).
        private const float SlideDistance = 700f;

        private CanvasGroup group;
        private RectTransform rect;

        /// <summary>Parçanın ekrandaki yeri.</summary>
        public Vector2 Position { get; protected set; }

        /// <summary>Parçanın yeri dolu mu? Boşsa altındakiler oraya çıkabilir.</summary>
        public virtual bool IsOnScreen => Slide > 0f;

        /// <summary>0: ekranın dışında, 1: yerinde.</summary>
        protected float Slide { get; set; }

        protected virtual void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            rect = (RectTransform)transform;
            Position = rect.anchoredPosition;
        }

        /// <summary>Parçayı bir kare ilerletir. Sıra, parçanın yukarıdan kaçıncı olduğudur (0 en üstte).</summary>
        protected void Move(bool visible, int order, float opacity = 1f)
        {
            Slide = Mathf.MoveTowards(Slide, visible ? 1f : 0f, Time.deltaTime / (SlideTime + order * SlideLag));
            float arrival = 1f - Mathf.Pow(1f - Slide, 3f);
            group.alpha = arrival * opacity;
            rect.anchoredPosition = Position + Vector2.left * (SlideDistance * (1f - arrival));
        }
    }
}
