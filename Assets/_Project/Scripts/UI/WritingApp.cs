using System.Collections.Generic;
using System.Linq;
using DiOfis.Core;
using DiOfis.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Bilgisayardaki yazı penceresi: Posta simgesi mail, Dosyalar simgesi rapor penceresini açar.
    /// Karışık kelimeler altta durur; tıklanan kelime cümleye kayar, yeniden tıklanınca yerine döner.
    /// Yazılanları Write Task tutar, bu pencere onları gösterir ve tıklamaları ona iletir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Popup))]
    public class WritingApp : MonoBehaviour
    {
        /// <summary>Ekrandaki bir kelime: yeri değişmeyen gri iz ve cümleye kayan kart.</summary>
        private class Word
        {
            public RectTransform Place;
            public RectTransform Card;
            public TMP_Text Text;

            /// <summary>Kartın gideceği yer, ize göre. Sıfırsa kart kendi yerindedir.</summary>
            public Vector2 Target;
        }

        // Gönderilen metnin sonucunun pencerede kalma süresi (saniye).
        private const float ResultTime = 2.5f;

        // Kartın yerine kayma hızı.
        private const float SlideSpeed = 18f;

        // Kartta yazının iki yanındaki boşluğun toplamı ve kartların arası (ekran birimi).
        private const float WordPadding = 53f;
        private const float WordGap = 18f;

        private static readonly Color InkColor = new Color32(35, 39, 46, 255);
        private static readonly Color GainColor = new Color32(24, 140, 72, 255);
        private static readonly Color LossColor = new Color32(214, 46, 44, 255);
        private static readonly Color PersonColor = new Color32(240, 241, 243, 255);
        private static readonly Color ChosenColor = new Color32(63, 134, 241, 255);
        private static readonly Color FadedButton = new Color(1f, 1f, 1f, 0.35f);

        [Tooltip("Bu pencerede ne yazılıyor?")]
        [SerializeField] private WritingKind kind;
        [Tooltip("Stajyer simgeye tıklayınca masaüstünde çıkan not.")]
        [SerializeField] private string internNote = "Terfi edince açılır.";

        [Header("Referanslar: üstteki şerit")]
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text happinessText;

        [Header("Referanslar: sayfa")]
        [Tooltip("Yazılacak bir şey varken görünen her şey bunun altındadır.")]
        [SerializeField] private GameObject page;
        [Tooltip("Yazılacak bir şey yokken görünen yazı.")]
        [SerializeField] private GameObject emptyPage;
        [Tooltip("Cümlelerin yazıldığı çizgiler, yukarıdan aşağıya. Cümleler çizgileri paylaşır: mailin tek cümlesi iki çizgiyi de kullanır.")]
        [SerializeField] private TMP_Text[] lines;
        [Tooltip("Kelimelerin kalıbı. Karışık kelimeler onun durduğu yerden başlar.")]
        [SerializeField] private RectTransform wordTemplate;
        [Tooltip("Kişi düğmelerinin kalıbı. Raporda kişi seçilmediği için boştur.")]
        [SerializeField] private Button personTemplate;
        [Tooltip("Nasıl yazılacağını anlatan bilgi yazısı; öbürleri gibi X ile gizlenir.")]
        [SerializeField] private GameObject hint;

        [Header("Referanslar: gönderme")]
        [SerializeField] private Button sendButton;
        [SerializeField] private Sprite sendPicture;
        [Tooltip("Sırada başka cümle varken düğmenin resmi.")]
        [SerializeField] private Sprite nextPicture;
        [SerializeField] private GameObject result;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultText;

        private readonly List<Word> words = new List<Word>();
        private readonly List<Button> people = new List<Button>();
        private Popup window;
        private ComputerScreen screen;
        private DayCycle cycle;
        private TaskBoard board;
        private Hints hints;
        private WriteTask task;
        private float fontSize;
        private float gap;
        private float resultLeft;

        /// <summary>Bir cümleye kaç çizgi düşüyor?</summary>
        private int LinesPerSentence => Mathf.Max(1, lines.Length / task.SentenceCount);

        private void Awake()
        {
            window = GetComponent<Popup>();
            screen = GetComponentInParent<ComputerScreen>();
            cycle = FindAnyObjectByType<DayCycle>();
            board = FindAnyObjectByType<TaskBoard>();
            hints = FindAnyObjectByType<Hints>();
            fontSize = wordTemplate.GetComponentInChildren<TMP_Text>(true).fontSize;

            // Day Cycle yoksa bilgisayar hiç açılmaz; hatayı görev listesi bildirir.
            if (cycle == null) return;

            cycle.DayStarted += StartDay;
            cycle.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (cycle == null) return;

            cycle.DayStarted -= StartDay;
            cycle.ModeChanged -= OnModeChanged;
        }

        private void Update()
        {
            if (cycle == null || cycle.Mode != GameMode.Computer) return;

            // Sonuç bir süre ekranda kalır; ardından yeni bir metin varsa o, yoksa boş sayfa gelir.
            bool hadResult = resultLeft > 0f;
            resultLeft -= Time.deltaTime;
            if (resultLeft <= 0f && (hadResult || FindTask() != task)) ShowTask(FindTask());

            float slide = 1f - Mathf.Exp(-SlideSpeed * Time.deltaTime);
            foreach (Word word in words)
            {
                word.Card.anchoredPosition = Vector2.Lerp(word.Card.anchoredPosition, word.Target, slide);
            }
        }

        /// <summary>Masaüstündeki simge bunu çağırır. Stajyere pencere açılmaz, yalnızca not çıkar.</summary>
        public void Open()
        {
            if (cycle.Rank == Rank.Intern)
            {
                screen.ShowNote(internNote);
                return;
            }

            // Açık kalan başka bir pencere varsa onun önüne gelir.
            transform.SetAsLastSibling();
            window.Open();
        }

        /// <summary>Penceredeki X düğmesi bunu çağırır. Yarım kalan metin silinmez.</summary>
        public void Close() => window.Close();

        /// <summary>Yeşil düğme bunu çağırır: cümleyi bitirir, son cümleyse metni gönderir.</summary>
        public void Send()
        {
            if (resultLeft > 0f || task == null || !task.CanFinish) return;

            task.FinishSentence();
            if (task.IsSent)
            {
                resultLeft = ResultTime;
                Refresh();
            }
            else
            {
                ShowSentence();
            }
        }

        private void ClickWord(int index)
        {
            task.ToggleWord(index);
            Refresh();
        }

        private void ClickPerson(int index)
        {
            if (resultLeft > 0f) return;

            task.ChooseReceiver(index);
            Refresh();
        }

        /// <summary>Her sabah masaüstü temiz açılır.</summary>
        private void StartDay() => window.Close(true);

        private void OnModeChanged()
        {
            // Oyuncu ofisteyken görevler değişmiş olabilir; bilgisayara her dönüşünde pencere baştan kurulur.
            if (cycle.Mode == GameMode.Computer) ShowTask(FindTask());
        }

        private WriteTask FindTask()
        {
            return board == null ? null : board.Active.OfType<WriteTask>().FirstOrDefault(active => active.Kind == kind);
        }

        /// <summary>Verilen görevi gösterir; görev yoksa sayfa boş kalır.</summary>
        private void ShowTask(WriteTask next)
        {
            task = next;
            resultLeft = 0f;
            page.SetActive(task != null);
            emptyPage.SetActive(task == null);
            hint.SetActive(task != null && (hints == null || hints.AreVisible));
            if (task == null) return;

            while (people.Count < task.Receivers.Length) AddPerson(task.Receivers[people.Count]);
            ShowSentence();
        }

        /// <summary>Sıradaki cümlenin karışık kelimelerini dizer; oyuncunun daha önce seçtikleri cümlede durur.</summary>
        private void ShowSentence()
        {
            // Yazının genişliği yalnızca açık objede ölçülür.
            wordTemplate.parent.gameObject.SetActive(true);
            while (words.Count < task.Words.Length) AddWord();

            float total = 0f, widest = 0f;
            for (int i = 0; i < words.Count; i++)
            {
                bool isUsed = i < task.Words.Length;
                words[i].Place.gameObject.SetActive(isUsed);
                if (!isUsed) continue;

                words[i].Text.text = task.Words[i];
                words[i].Text.fontSize = fontSize;
                float width = words[i].Text.preferredWidth + WordPadding;
                words[i].Place.sizeDelta = new Vector2(width, wordTemplate.sizeDelta.y);
                total += width + WordGap;
                widest = Mathf.Max(widest, width + WordGap);
            }

            // Uzun cümlede kelimeler küçülür; hangi sırayla dizilirse dizilsinler cümlenin çizgilerine sığarlar.
            float room = LinesPerSentence * lines[0].rectTransform.rect.width;
            float scale = Mathf.Min(1f, room / (total + (LinesPerSentence - 1) * widest));
            gap = WordGap * scale;
            foreach (Word word in words)
            {
                word.Text.fontSize = fontSize * scale;
                word.Place.sizeDelta = new Vector2(word.Place.sizeDelta.x * scale, word.Place.sizeDelta.y);
            }

            float rowStep = wordTemplate.sizeDelta.y + WordGap;
            foreach ((Word word, Vector2 position) in Flow(Enumerable.Range(0, task.Words.Length), wordTemplate.anchoredPosition, rowStep))
            {
                word.Place.anchoredPosition = position;
            }

            Refresh();
            foreach (Word word in words)
            {
                word.Card.anchoredPosition = word.Target;
            }
        }

        /// <summary>Görevin şu anki hâlini pencereye yazar.</summary>
        private void Refresh()
        {
            // Mailin kime gideceği burada yazmaz; oyuncu görev listesinden aklında tutar.
            titleText.text = kind == WritingKind.Mail ? "Yeni mail" : task.Title;
            moneyText.text = ChangeText.Money(task.Money);
            happinessText.text = ChangeText.Percent(task.Happiness);

            ShowWritten();
            ShowPeople();
            ShowResult();

            foreach (Word word in words)
            {
                word.Target = Vector2.zero;
            }
            float lineStep = lines[0].rectTransform.anchoredPosition.y - lines[1].rectTransform.anchoredPosition.y;
            foreach ((Word word, Vector2 position) in Flow(task.Picked, LineOf(task.Written.Count).rectTransform.anchoredPosition, lineStep))
            {
                word.Target = position - word.Place.anchoredPosition;
            }
        }

        /// <summary>Biten cümleler düz yazı olur. Metin gidince yanlış cümle kırmızı görünür.</summary>
        private void ShowWritten()
        {
            foreach (TMP_Text line in lines)
            {
                line.text = "";
            }
            for (int i = 0; i < task.Written.Count; i++)
            {
                TMP_Text line = LineOf(i);
                line.text = task.Written[i].Text;
                line.color = task.IsSent && !task.Written[i].IsRight ? LossColor : InkColor;
            }
        }

        /// <summary>Seçilen kişi mavi olur. Mail yanlış kişiye gittiyse kırmızı görünür.</summary>
        private void ShowPeople()
        {
            for (int i = 0; i < people.Count; i++)
            {
                bool isChosen = i == task.Receiver;
                bool isMistake = task.IsSent && !task.IsReceiverRight;
                people[i].image.color = !isChosen ? PersonColor : isMistake ? LossColor : ChosenColor;

                TMP_Text label = people[i].GetComponentInChildren<TMP_Text>();
                label.color = isChosen ? Color.white : InkColor;
                label.fontStyle = isChosen ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        /// <summary>Metin gidince kelimelerin ve düğmenin yerine sonuç gelir.</summary>
        private void ShowResult()
        {
            wordTemplate.parent.gameObject.SetActive(!task.IsSent);
            sendButton.gameObject.SetActive(!task.IsSent);
            result.SetActive(task.IsSent);

            bool isLast = task.Written.Count >= task.SentenceCount - 1;
            sendButton.interactable = task.CanFinish;
            sendButton.image.sprite = isLast ? sendPicture : nextPicture;
            sendButton.image.color = task.CanFinish ? Color.white : FadedButton;
            if (!task.IsSent) return;

            // Hem metin hem kişi yanlışsa metin söylenir; yanlış kişi zaten kırmızı görünür.
            resultTitle.text = !task.IsWrong ? "Gönderildi!" : task.IsTextRight ? "Yanlış kişiye gitti!" : "Yanlış yazıldı!";
            resultTitle.color = task.IsWrong ? LossColor : GainColor;
            resultText.text = task.IsWrong
                ? $"Para yarıya düştü: {ChangeText.Money(task.Money)}. Saygınlık {ChangeText.Percent(task.Reputation)}."
                : $"{ChangeText.Money(task.Money)} kazandın.";
        }

        private TMP_Text LineOf(int sentence) => lines[Mathf.Min(sentence * LinesPerSentence, lines.Length - 1)];

        /// <summary>Kelimelerin yerleri: soldan sağa dizilir, sığmayan alt satıra iner.</summary>
        private IEnumerable<(Word Word, Vector2 Position)> Flow(IEnumerable<int> order, Vector2 start, float rowStep)
        {
            float right = start.x + lines[0].rectTransform.rect.width;
            Vector2 next = start;
            foreach (int index in order)
            {
                float width = words[index].Place.sizeDelta.x;
                if (next.x > start.x && next.x + width > right) next = new Vector2(start.x, next.y - rowStep);

                yield return (words[index], next);
                next.x += width + gap;
            }
        }

        private void AddWord()
        {
            int index = words.Count;
            RectTransform place = Instantiate(wordTemplate, wordTemplate.parent);
            Button card = place.GetComponentInChildren<Button>(true);
            card.onClick.AddListener(() => ClickWord(index));
            words.Add(new Word
            {
                Place = place,
                Card = (RectTransform)card.transform,
                Text = card.GetComponentInChildren<TMP_Text>(true)
            });
        }

        private void AddPerson(string personName)
        {
            int index = people.Count;
            Button person = Instantiate(personTemplate, personTemplate.transform.parent);
            person.GetComponentInChildren<TMP_Text>(true).text = personName;
            person.onClick.AddListener(() => ClickPerson(index));
            person.gameObject.SetActive(true);
            people.Add(person);
        }
    }
}
