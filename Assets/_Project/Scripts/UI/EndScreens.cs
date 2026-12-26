using System;
using System.Collections;
using DiOfis.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Gün sonu ekranı, oyun sonu ekranı ve gün geçişindeki siyah perde.
    /// Kendi Canvas'ı vardır ve göstergelerin üstünde görünür. Ne zaman açılacağına Day Cycle karar verir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public class EndScreens : MonoBehaviour
    {
        [Serializable]
        private class EndingText
        {
            public string title;
            [TextArea(2, 4)]
            public string message;
            public Sprite icon;
            public Color iconColor = Color.white;
        }

        [Header("Oyun sonu metinleri")]
        [Tooltip("Para 0 TL olunca.")]
        [SerializeField] private EndingText fired;
        [Tooltip("Mutluluk %0 olunca.")]
        [SerializeField] private EndingText burnout;
        [Tooltip("Son gün stajyer olarak bitince.")]
        [SerializeField] private EndingText intern;

        [Header("Gün sonu yorumları")]
        [SerializeField] private string reachedComment = "Günlük hedefi tutturdun!";
        [SerializeField] private string closeComment = "Günlük hedefe az kaldı.";
        [SerializeField] private string halfComment = "Günlük hedefin yarısını yaptın.";
        [SerializeField] private string farComment = "Günlük hedefin gerisinde kaldın.";
        [SerializeField] private string nextDayButton = "Sonraki Gün";
        [SerializeField] private string lastDayButton = "Sonucu Gör";

        [Header("Renkler")]
        [SerializeField] private Color neutralColor = Color.white;
        [SerializeField] private Color gainColor = new Color(0.42f, 0.9f, 0.46f);
        [SerializeField] private Color lossColor = new Color(1f, 0.35f, 0.31f);

        [Header("Referanslar: gün sonu")]
        [SerializeField] private Popup dayPanel;
        [SerializeField] private TMP_Text dayTitle;
        [SerializeField] private TMP_Text dayComment;
        [SerializeField] private TMP_Text tasksText;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text happinessText;
        [SerializeField] private TMP_Text reputationText;
        [SerializeField] private TMP_Text nextButtonText;

        [Header("Referanslar: oyun sonu")]
        [SerializeField] private Popup endPanel;
        [SerializeField] private Image endIcon;
        [SerializeField] private TMP_Text endTitle;
        [SerializeField] private TMP_Text endMessage;

        [Header("Referanslar: geçiş")]
        [SerializeField] private Popup curtain;

        private DayCycle cycle;

        private void Start()
        {
            // Yanlışlıkla HUD'un altına bırakılsa da kendi başına, her şeyin üstünde durur.
            transform.SetParent(null, false);

            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle == null)
            {
                Debug.LogError("Gün sonu ekranı çalışmıyor: GameManager objesine Day Cycle bileşeni eklenmeli.", this);
                return;
            }
            cycle.DayEnded += ShowDay;
            cycle.GameEnded += ShowEnding;

            // Oyun siyah ekrandan yumuşakça açılır.
            curtain.Open(true);
            curtain.Close();
        }

        private void OnDestroy()
        {
            if (cycle == null) return;

            cycle.DayEnded -= ShowDay;
            cycle.GameEnded -= ShowEnding;
        }

        /// <summary>"Sonraki Gün" düğmesi bunu çağırır.</summary>
        public void Continue()
        {
            dayPanel.Close();
            StartCoroutine(DoBehindCurtain(cycle.Continue));
        }

        /// <summary>"Tekrar Başla" düğmesi bunu çağırır.</summary>
        public void Restart()
        {
            endPanel.Close();
            StartCoroutine(DoBehindCurtain(cycle.Restart));
        }

        /// <summary>Ekran tamamen kararınca verilen işi yapar, sonra ekranı yeniden açar.</summary>
        private IEnumerator DoBehindCurtain(Action change)
        {
            curtain.Open();
            while (!curtain.IsOpen) yield return null;

            change();
            curtain.Close();
        }

        private void ShowDay(DaySummary day)
        {
            dayTitle.text = $"{day.Day}. Gün Bitti";
            dayComment.text = day.Result switch
            {
                DayResult.Reached => reachedComment,
                DayResult.Close => closeComment,
                DayResult.Half => halfComment,
                _ => farComment
            };

            tasksText.text = $"{day.Tasks}/{day.Target}";
            tasksText.color = day.Result == DayResult.Reached ? gainColor : neutralColor;
            ShowChange(moneyText, day.MoneyChange, ChangeText.Money(day.MoneyChange));
            ShowChange(happinessText, day.HappinessChange, ChangeText.Percent(day.HappinessChange));
            ShowChange(reputationText, day.ReputationChange, ChangeText.Percent(day.ReputationChange));

            nextButtonText.text = day.IsLastDay ? lastDayButton : nextDayButton;
            dayPanel.Open();
        }

        private void ShowEnding(Ending ending)
        {
            EndingText text = ending switch
            {
                Ending.Fired => fired,
                Ending.Burnout => burnout,
                _ => intern
            };
            endTitle.text = text.title;
            endMessage.text = text.message;
            endIcon.sprite = text.icon;
            endIcon.color = text.iconColor;
            endPanel.Open();
        }

        /// <summary>Artış yeşil, azalış kırmızı yazılır.</summary>
        private void ShowChange(TMP_Text text, int change, string content)
        {
            text.text = content;
            text.color = change > 0 ? gainColor : change < 0 ? lossColor : neutralColor;
        }
    }
}
