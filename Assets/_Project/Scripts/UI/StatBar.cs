using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Yüzde barı (mutluluk, saygınlık). Değer değişince aradaki fark kısa süre renkli görünür:
    /// artış yeşil, azalış kırmızı. Ardından bar yeni değerine kayar.
    /// </summary>
    public class StatBar : MonoBehaviour
    {
        // Renkli farkın yerinde beklediği süre (saniye) ve sonra kapanma hızı (saniyede bar oranı).
        private const float HoldTime = 0.4f;
        private const float SlideSpeed = 0.35f;

        [Header("Referanslar")]
        [Tooltip("Barın asıl dolgusu.")]
        [SerializeField] private Image fill;
        [Tooltip("Dolgunun arkasında, değişen kısmı renkli gösteren parça.")]
        [SerializeField] private Image change;

        [Header("Renkler")]
        [SerializeField] private Color normalColor = Color.white;
        [Tooltip("Değer bu oranın altındayken bar uyarı renginde görünür. 0 = uyarı yok.")]
        [Range(0f, 1f)]
        [SerializeField] private float warnBelow;
        [SerializeField] private Color warnColor = new Color(1f, 0.35f, 0.31f);
        [SerializeField] private Color gainColor = new Color(0.42f, 0.9f, 0.46f);
        [SerializeField] private Color lossColor = new Color(1f, 0.35f, 0.31f);

        private float value = -1f;
        private float oldValue;
        private float holdLeft;

        /// <summary>Barın şu anki rengi; yanındaki simge de aynı renge boyanır.</summary>
        public Color CurrentColor => fill.color;

        /// <summary>Barın değerini (0-1) gösterir. Her karede çağrılır.</summary>
        public void Show(float newValue)
        {
            if (value < 0f)
            {
                // Oyun başında ve Snap çağrıldıktan sonra bar animasyonsuz açılır.
                value = oldValue = newValue;
            }
            else if (!Mathf.Approximately(newValue, value))
            {
                value = newValue;
                holdLeft = HoldTime;
            }

            if (holdLeft > 0f)
            {
                holdLeft -= Time.deltaTime;
            }
            else
            {
                oldValue = Mathf.MoveTowards(oldValue, value, SlideSpeed * Time.deltaTime);
            }

            bool changing = !Mathf.Approximately(value, oldValue);
            SetWidth(fill, Mathf.Min(value, oldValue));
            SetWidth(change, changing ? Mathf.Max(value, oldValue) : 0f);
            fill.color = value < warnBelow ? warnColor : normalColor;
            change.color = value > oldValue ? gainColor : lossColor;
        }

        /// <summary>Sıradaki değer animasyonsuz gösterilir.</summary>
        public void Snap()
        {
            value = -1f;
            holdLeft = 0f;
        }

        private static void SetWidth(Image part, float width)
        {
            part.enabled = width > 0f;
            part.rectTransform.anchorMax = new Vector2(width, 1f);
        }
    }
}
