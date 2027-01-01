using DiOfis.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Ekrandaki göstergeler: gün ve saat (üst orta), saygınlık (sağ üst), para ve mutluluk (sağ alt).
    /// Değerleri Game State ve Day Clock'tan okur, kendisi hiçbir değeri değiştirmez.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public class StatsHud : MonoBehaviour
    {
        // Para değişince yazının renkli ve büyük kaldığı süre (saniye).
        private const float FlashTime = 0.8f;

        [Header("Gün ve saat")]
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text timeText;

        [Header("Para")]
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private Color moneyColor = Color.white;
        [SerializeField] private Color gainColor = new Color(0.42f, 0.9f, 0.46f);
        [SerializeField] private Color lossColor = new Color(1f, 0.35f, 0.31f);

        [Header("Mutluluk ve saygınlık")]
        [SerializeField] private StatBar happinessBar;
        [SerializeField] private StatBar reputationBar;
        [Tooltip("Mutluluk barının yanındaki yüz.")]
        [SerializeField] private Image face;
        [SerializeField] private Sprite happyFace;
        [SerializeField] private Sprite neutralFace;
        [SerializeField] private Sprite sadFace;

        [Header("Mutluluk barının yüze uyan renkleri")]
        [SerializeField] private Color happyColor = new Color(0.318f, 0.839f, 0.475f);
        [SerializeField] private Color neutralColor = new Color(0.988f, 0.78f, 0.275f);
        [SerializeField] private Color sadColor = new Color(0.969f, 0.42f, 0.388f);

        private GameState state;
        private DayClock clock;
        private DayCycle cycle;
        private int shownDay = -1;
        private int shownMinute = -1;
        private int money;
        private float countingMoney;
        private int writtenMoney = -1;
        private float flash;
        private Color flashColor;

        private void Awake()
        {
            // Göstergeler köşelere bu alana göre yerleşir: sahnede kaymış dursa bile HUD'un tamamını kaplasın.
            RectTransform area = (RectTransform)transform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.sizeDelta = Vector2.zero;
            area.anchoredPosition3D = Vector3.zero;
            area.localRotation = Quaternion.identity;
            area.localScale = Vector3.one;
        }

        private void Start()
        {
            state = FindAnyObjectByType<GameState>();
            clock = FindAnyObjectByType<DayClock>();
            if (state == null || clock == null)
            {
                Debug.LogError("Göstergeler çalışmıyor: sahnede Game State ve Day Clock eklenmiş bir GameManager objesi olmalı.", this);
                enabled = false;
                return;
            }

            SkipAnimations();
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle != null) cycle.DayStarted += SkipAnimations;
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.DayStarted -= SkipAnimations;
        }

        /// <summary>Güne başlarken değerler hazır görünür; oyun yeniden başlayınca para 0'dan 50'ye saymaz.</summary>
        private void SkipAnimations()
        {
            money = state.Money;
            countingMoney = money;
            flash = 0f;
            happinessBar.Snap();
            reputationBar.Snap();
        }

        private void LateUpdate()
        {
            ShowDay();
            ShowClock();
            ShowMoney();
            ShowBars();
        }

        private void ShowDay()
        {
            if (clock.Day == shownDay) return;

            shownDay = clock.Day;
            dayText.text = $"Gün {shownDay}/{clock.TotalDays}";
        }

        private void ShowClock()
        {
            if (clock.MinuteOfDay == shownMinute) return;

            shownMinute = clock.MinuteOfDay;
            timeText.text = $"{shownMinute / 60:00}:{shownMinute % 60:00}";
        }

        private void ShowMoney()
        {
            if (state.Money != money)
            {
                flashColor = state.Money > money ? gainColor : lossColor;
                flash = 1f;
                money = state.Money;
            }

            // Yazı eski miktardan yenisine sayar; bu sırada büyür ve renklenir.
            float speed = Mathf.Max(15f, Mathf.Abs(money - countingMoney) * 5f);
            countingMoney = Mathf.MoveTowards(countingMoney, money, speed * Time.deltaTime);
            flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / FlashTime);

            int rounded = Mathf.RoundToInt(countingMoney);
            if (rounded != writtenMoney)
            {
                writtenMoney = rounded;
                moneyText.text = $"{rounded} TL";
            }
            moneyText.color = Color.Lerp(moneyColor, flashColor, flash);
            moneyText.rectTransform.localScale = Vector3.one * (1f + 0.15f * flash);
        }

        private void ShowBars()
        {
            happinessBar.Show(state.Happiness / 100f);
            reputationBar.Show(state.Reputation / 100f);

            if (state.Happiness > 60) ShowMood(happyFace, happyColor);
            else if (state.Happiness > 25) ShowMood(neutralFace, neutralColor);
            else ShowMood(sadFace, sadColor);
        }

        /// <summary>Yüz ve yanındaki bar her zaman aynı renktedir.</summary>
        private void ShowMood(Sprite sprite, Color color)
        {
            face.sprite = sprite;
            happinessBar.SetColor(color);
        }
    }
}
