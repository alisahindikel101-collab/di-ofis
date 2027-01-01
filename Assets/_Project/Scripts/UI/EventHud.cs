using DiOfis.Core;
using TMPro;
using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>
    /// Rastgele olayların ekrandaki görünüşü: saatin altında birkaç saniye duran haber ve elektrik kesilince çöken karanlık.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(OfficeEvents))]
    public class EventHud : MonoBehaviour
    {
        [Tooltip("Haberin ekranda kalma süresi (saniye).")]
        [Min(1f)]
        [SerializeField] private float newsTime = 4f;

        [Header("Referanslar")]
        [Tooltip("Saatin altındaki haber kutusu.")]
        [SerializeField] private Popup news;
        [SerializeField] private TMP_Text newsText;
        [Tooltip("Elektrik kesilince ofisin üstüne gelen karanlık. Göstergeleri karartmaz.")]
        [SerializeField] private Popup darkness;

        private OfficeEvents events;
        private float newsLeft;

        private void Awake()
        {
            events = GetComponent<OfficeEvents>();
            events.Changed += Refresh;
        }

        private void OnDestroy()
        {
            events.Changed -= Refresh;
        }

        private void Update()
        {
            if (newsLeft <= 0f) return;

            newsLeft -= Time.deltaTime;
            if (newsLeft <= 0f) news.Close();
        }

        private void Refresh()
        {
            if (events.IsPowerOut) darkness.Open();
            else darkness.Close();

            if (string.IsNullOrEmpty(events.News))
            {
                newsLeft = 0f;
                news.Close();
                return;
            }

            newsText.text = events.News;
            newsLeft = newsTime;
            news.Open();
        }
    }
}
