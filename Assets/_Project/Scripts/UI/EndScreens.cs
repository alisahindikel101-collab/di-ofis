using System;
using System.Collections;
using DiOfis.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Gün sonunda ve oyun sonunda açılan not defteri ile gün geçişindeki siyah perde.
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
        [Tooltip("Son gün çalışan olarak bitince.")]
        [SerializeField] private EndingText employee;
        [Tooltip("Oyuncu müdür olunca.")]
        [SerializeField] private EndingText manager;

        [Header("Gün sonu yorumları")]
        [SerializeField] private string reachedComment = "Günlük hedefi tutturdun!";
        [SerializeField] private string closeComment = "Günlük hedefe az kaldı.";
        [SerializeField] private string halfComment = "Günlük hedefin yarısını yaptın.";
        [SerializeField] private string farComment = "Günlük hedefin gerisinde kaldın.";

        [Header("Terfi haberi")]
        [SerializeField] private string employeePromotion = "Terfi ettin! Artık Çalışansın.";
        [SerializeField] private string managerPromotion = "Terfi ettin! Artık Müdürsün.";

        [Header("Renkler")]
        [SerializeField] private Color neutralColor = new Color(0.14f, 0.15f, 0.18f);
        [SerializeField] private Color gainColor = new Color(0.09f, 0.55f, 0.28f);
        [SerializeField] private Color lossColor = new Color(0.84f, 0.18f, 0.17f);

        [Header("Referanslar: not defteri")]
        [SerializeField] private Popup notepad;
        [SerializeField] private GameObject dayPage;
        [SerializeField] private GameObject endPage;
        [Tooltip("Oyunun bittiği akşam görünmez: o akşamdan sonra oynanacak gün yoktur.")]
        [SerializeField] private GameObject saveButton;
        [Tooltip("Oyun kaydedilince defterin altında görünen yazı.")]
        [SerializeField] private GameObject savedNote;

        [Header("Referanslar: gün sonu")]
        [SerializeField] private TMP_Text dayTitle;
        [SerializeField] private TMP_Text dayComment;
        [Tooltip("Terfi edilen günün sonunda görünen sarı satır.")]
        [SerializeField] private GameObject promotionStrip;
        [SerializeField] private TMP_Text promotionText;
        [SerializeField] private TMP_Text tasksText;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text happinessText;
        [SerializeField] private TMP_Text reputationText;

        [Header("Referanslar: oyun sonu")]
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
            cycle.ModeChanged += OnModeChanged;

            // Oyun siyah ekrandan yumuşakça açılır.
            curtain.Open(true);
            curtain.Close();
        }

        private void OnDestroy()
        {
            if (cycle == null) return;

            cycle.DayEnded -= ShowDay;
            cycle.GameEnded -= ShowEnding;
            cycle.ModeChanged -= OnModeChanged;
        }

        /// <summary>Gün sonundaki "Devam Et" ve X: sıradaki güne, son akşamda oyunun sonucuna geçer.</summary>
        public void Continue() => ChangeBehindCurtain(cycle.Continue);

        /// <summary>"Kaydet" düğmesi: bu akşamı saklar.</summary>
        public void Save()
        {
            cycle.Save();
            savedNote.SetActive(true);
        }

        /// <summary>Ekran tamamen kararınca verilen işi yapar, sonra ekranı yeniden açar. Giriş ekranı da bunu kullanır.</summary>
        public void ChangeBehindCurtain(Action change) => StartCoroutine(DoBehindCurtain(change));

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
            promotionStrip.SetActive(day.IsPromoted);
            promotionText.text = day.Rank == Rank.Manager ? managerPromotion : employeePromotion;

            tasksText.text = $"{day.Tasks}/{day.Target}";
            tasksText.color = day.Result == DayResult.Reached ? gainColor : neutralColor;
            ShowChange(moneyText, day.MoneyChange, ChangeText.Money(day.MoneyChange));
            ShowChange(happinessText, day.HappinessChange, ChangeText.Percent(day.HappinessChange));
            ShowChange(reputationText, day.ReputationChange, ChangeText.Percent(day.ReputationChange));

            savedNote.SetActive(false);
            OpenNotepad(dayPage, !day.EndsGame);
        }

        private void ShowEnding(Ending ending)
        {
            EndingText text = ending switch
            {
                Ending.Fired => fired,
                Ending.Burnout => burnout,
                Ending.Employee => employee,
                Ending.Manager => manager,
                _ => intern
            };
            endTitle.text = text.title;
            endMessage.text = text.message;
            endIcon.sprite = text.icon;
            endIcon.color = text.iconColor;
            OpenNotepad(endPage, false);
        }

        private void OpenNotepad(GameObject page, bool canSave)
        {
            dayPage.SetActive(page == dayPage);
            endPage.SetActive(page == endPage);
            saveButton.SetActive(canSave);
            notepad.Open();
        }

        private void OnModeChanged()
        {
            // Yeni gün de giriş ekranı da siyah perdenin arkasında gelir; defter orada, bir anda kapanır.
            if (cycle.Mode != GameMode.EndScreen) notepad.Close(true);
        }

        /// <summary>Artış yeşil, azalış kırmızı yazılır.</summary>
        private void ShowChange(TMP_Text text, int change, string content)
        {
            text.text = content;
            text.color = change > 0 ? gainColor : change < 0 ? lossColor : neutralColor;
        }
    }
}
