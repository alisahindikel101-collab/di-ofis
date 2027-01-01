using System;
using System.Collections.Generic;
using System.Linq;
using DiOfis.Stations;
using UnityEngine;
using Random = UnityEngine.Random;

namespace DiOfis.Tasks
{
    /// <summary>Bilgisayarda yazılan metnin türü. Her türün kendi penceresi vardır.</summary>
    public enum WritingKind
    {
        Mail,       // Bir kişiye gönderilir
        Report      // Kişi seçilmez, birkaç cümledir
    }

    /// <summary>
    /// Yazı görevi: bilgisayarda karışık duran kelimeler sıraya dizilip cümle kurulur. Mailde bir de kişi seçilir.
    /// Kelimeler veya kişi yanlışsa metin yine gider ama para yarıya düşer, saygınlık azalır.
    /// Oyuncunun yazdıkları burada durur, Writing App gösterir; bu yüzden pencere kapanınca yarım kalan metin silinmez.
    /// </summary>
    public class WriteTask : OfficeTask
    {
        // Seçilmemiş kişi.
        private const int NoOne = -1;

        [Header("Yazı")]
        [SerializeField] private WritingKind kind;
        [Tooltip("Her kutu bir metindir, her görevde biri gelir. Cümleyi doğru yaz, kelimelerini oyun karıştırır. Raporda her satır ayrı bir cümledir, en çok 3 satır yaz.\n\nAyrılmaması gereken kelimeleri _ ile bağla: \"başka_bir toplantı\". Başka bir sıra da doğruysa araya | koyup onu da yaz.")]
        [TextArea(1, 4)]
        [SerializeField] private string[] texts = new string[0];
        [Tooltip("Mail patrona gidecekse listede görünen yazı. Raporda kullanılmaz.")]
        [SerializeField] private string bossTitle = "Patrona mail gönder";
        [Tooltip("Yanlış yazılan veya yanlış kişiye giden metnin saygınlığa etkisi (yüzde).")]
        [SerializeField] private int mistakeReputation = -1;

        private readonly List<int> picked = new List<int>();
        private readonly List<(string Text, bool IsRight)> written = new List<(string Text, bool IsRight)>();
        private Queue<string> nextTexts = new Queue<string>();
        private string[] sentences = new string[0];
        private string[] rightOrders;
        private int rightReceiver;

        public WritingKind Kind => kind;

        /// <summary>Yazılan cümlenin kelimeleri, karışık sırayla.</summary>
        public string[] Words { get; private set; }

        /// <summary>Cümleye konan kelimelerin Words içindeki yerleri, kondukları sırayla.</summary>
        public IReadOnlyList<int> Picked => picked;

        /// <summary>Biten cümleler, oyuncunun yazdığı hâliyle.</summary>
        public IReadOnlyList<(string Text, bool IsRight)> Written => written;

        public int SentenceCount => sentences.Length;

        /// <summary>Mailin gönderilebileceği kişiler: ofisteki masalar ve en sonda patron. Raporda boştur.</summary>
        public string[] Receivers { get; private set; }

        /// <summary>Oyuncunun seçtiği kişinin Receivers içindeki yeri; henüz seçmediyse -1.</summary>
        public int Receiver { get; private set; }

        /// <summary>Görevdeki kişi mi seçildi? Raporda kişi olmadığı için hep doğrudur.</summary>
        public bool IsReceiverRight => Receiver == rightReceiver;

        /// <summary>Biten cümlelerin hepsi doğru mu yazıldı?</summary>
        public bool IsTextRight => written.All(sentence => sentence.IsRight);

        /// <summary>Cümle bitirilebilir mi? Bütün kelimeler dizilmiş, mailse kişi de seçilmiş olmalı.</summary>
        public bool CanFinish => !IsSent && picked.Count == Words.Length && (Receivers.Length == 0 || Receiver != NoOne);

        /// <summary>Son cümle de bitti, metin gönderildi mi?</summary>
        public bool IsSent => written.Count == sentences.Length;

        /// <summary>Metin yanlış mı gitti? Gönderilene kadar belli olmaz.</summary>
        public bool IsWrong => IsSent && !(IsTextRight && IsReceiverRight);

        public override int Money => IsWrong ? base.Money / 2 : base.Money;

        // Patronun acil istediği metin yanlış giderse zamanında yetişmenin ödülü de gelmez.
        public override int Reputation => IsWrong ? mistakeReputation : base.Reputation;

        public override bool CanBegin(TaskBoard board)
        {
            // Sahnede bilgisayar yoksa veya hiç metin yazılmadıysa bu görev gelmez.
            return texts.Any(HasText) && FindAnyObjectByType<Computer>() != null;
        }

        public override void Begin(TaskBoard board)
        {
            // Metinler karışık sırayla gelir; hepsi bitmeden aynısı tekrar gelmez.
            if (nextTexts.Count == 0) nextTexts = new Queue<string>(texts.Where(HasText).OrderBy(text => Random.value));
            sentences = nextTexts.Dequeue().Split('\n').Where(HasText).ToArray();
            written.Clear();

            Receivers = new string[0];
            Receiver = NoOne;
            rightReceiver = NoOne;
            if (kind == WritingKind.Mail) ChooseRightReceiver(board);
            else ShowProgress();

            StartSentence();
        }

        public override bool CheckDone() => IsSent;

        public override void End(bool completed)
        {
            // Kaldırılacak eşya yoktur. Yazılanlar, pencere sonucu gösterebilsin diye sıradaki göreve kadar durur.
        }

        /// <summary>Kelimeyi cümlenin sonuna koyar; zaten cümledeyse geri alır.</summary>
        public void ToggleWord(int word)
        {
            if (!picked.Remove(word)) picked.Add(word);
        }

        /// <summary>Maili kime göndereceğini seçer; gönderene kadar değiştirilebilir.</summary>
        public void ChooseReceiver(int receiver)
        {
            if (!IsSent) Receiver = receiver;
        }

        /// <summary>Dizilen cümleyi bitirir. Sırada cümle varsa ona geçer, yoksa metin gönderilir.</summary>
        public void FinishSentence()
        {
            if (!CanFinish) return;

            string sentence = string.Join(" ", picked.Select(word => Words[word]));
            written.Add((sentence, rightOrders.Contains(sentence)));
            if (kind == WritingKind.Report) ShowProgress();
            if (!IsSent) StartSentence();
        }

        /// <summary>Mailin gideceği kişiyi seçer. Kişi yalnızca görev yazısında geçer, pencere söylemez.</summary>
        private void ChooseRightReceiver(TaskBoard board)
        {
            OfficePlace[] desks = board.Places.Where(place => place.Kind == PlaceKind.Desk).OrderBy(place => place.Number).ToArray();
            Receivers = desks.Select(desk => $"Masa {desk.Number}").Append("Patron").ToArray();
            rightReceiver = Random.Range(0, Receivers.Length);

            if (rightReceiver < desks.Length) SetTitle(desks[rightReceiver]);
            else ChangeTitle(bossTitle, null);
        }

        /// <summary>Sıradaki cümlenin kelimelerini karıştırır.</summary>
        private void StartSentence()
        {
            // "|" doğru sıraları ayırır, ilki asıl cümledir. "_" birlikte kalan kelimeleri bağlar.
            string[][] orders = sentences[written.Count].Split('|')
                .Select(order => order.Split((char[])null, StringSplitOptions.RemoveEmptyEntries)
                    .Select(word => word.Replace('_', ' ')).ToArray())
                .ToArray();
            rightOrders = orders.Select(order => string.Join(" ", order)).ToArray();
            picked.Clear();

            // Kelimeler şans eseri doğru sıraya gelirse yeniden karıştırılır.
            Words = orders[0];
            for (int i = 0; i < 10 && rightOrders.Contains(string.Join(" ", Words)); i++)
            {
                Words = Words.OrderBy(word => Random.value).ToArray();
            }
        }

        private void ShowProgress() => SetTitle(ending: $" ({written.Count}/{sentences.Length})");

        private static bool HasText(string text) => !string.IsNullOrWhiteSpace(text);
    }
}
