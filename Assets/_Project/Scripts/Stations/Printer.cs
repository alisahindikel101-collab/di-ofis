using System.Collections.Generic;
using System.Linq;
using DiOfis.Interaction;
using DiOfis.Tasks;
using UnityEngine;

namespace DiOfis.Stations
{
    /// <summary>
    /// Yazıcı. Fotokopi görevi varken eldeki dosya F ile yazıcıya verilir: dosya kapağın altına girer,
    /// kopyası birkaç saniye sonra ön bölmeden çıkar.
    /// Kâğıdı sıkışan yazıcı fotokopi çekmez; el boşken sol tıkla düzeltilir.
    /// </summary>
    public class Printer : Interactable
    {
        // Kâğıdın bölmeden dışarı kayma süresi (saniye).
        private const float SlideTime = 0.9f;

        // Sıkışan kâğıdı çekip çıkarma süresi (saniye) ve kâğıdın bu sırada geldiği yol (metre).
        private const float FixTime = 1.6f;
        private const float PullDistance = 0.3f;

        [Header("Fotokopi")]
        [Tooltip("Dosya verildikten sonra kopyanın çıkması için geçen süre (saniye).")]
        [Min(1f)]
        [SerializeField] private float printTime = 2f;
        [Tooltip("Dosyanın girdiği yer: kapağın altı.")]
        [SerializeField] private Transform feed;
        [Tooltip("Çıkan kâğıdın görüntüsü. Kopyanın duracağı yere konur, sahnede kapalı bekler.")]
        [SerializeField] private Transform paper;
        [Tooltip("Kâğıdın çıkmaya başladığı yer, duracağı yere göre (metre).")]
        [SerializeField] private Vector3 paperStart = new Vector3(0f, 0f, 0.25f);

        [Header("Kâğıt sıkışması")]
        [Tooltip("Kâğıt sıkışınca görünenler: kırmızı ekran ve buruşuk kâğıt. Sahnede kapalı bekler.")]
        [SerializeField] private GameObject jam;
        [Tooltip("Düzeltilirken çekilip çıkarılan buruşuk kâğıt.")]
        [SerializeField] private Transform jammedPaper;

        private TaskBoard board;
        private CopyTask job;
        private Carryable copy;
        private float elapsed;
        private Vector3 paperEnd;
        private Vector3 jammedStart;
        private float fixLeft;

        /// <summary>Kâğıt sıkıştı mı?</summary>
        public bool IsJammed { get; private set; }

        /// <summary>Yazıcı boşta mı: sıkışmamış, fotokopi çekmiyor ve bölmesinde alınmayı bekleyen kopya yok.</summary>
        public bool IsIdle => job == null && !IsJammed && (copy == null || copy.IsHeld || copy.WasReleased);

        /// <summary>El boşken yalnızca sıkışan kâğıt çıkarılır; fotokopi için eldeki dosya verilir.</summary>
        public override bool CanInteract => base.CanInteract && IsJammed && fixLeft <= 0f;

        public override string ActionName => IsJammed ? "Düzelt" : base.ActionName;

        public override string BlockedReason
        {
            get
            {
                if (IsJammed) return "Kâğıt çıkarılıyor...";
                if (job != null) return "Fotokopi çekiliyor...";

                CopyTask waiting = CopyTasks.FirstOrDefault(task => task.NeedsFile);
                return waiting != null ? $"Önce {waiting.SourceName} dosyayı getir" : null;
            }
        }

        private IEnumerable<CopyTask> CopyTasks => board != null ? board.Active.OfType<CopyTask>() : Enumerable.Empty<CopyTask>();

        private void Awake()
        {
            paperEnd = paper.localPosition;
            paper.gameObject.SetActive(false);
            jammedStart = jammedPaper.localPosition;
            jam.SetActive(false);
        }

        private void Start()
        {
            board = FindAnyObjectByType<TaskBoard>();
        }

        private void Update()
        {
            if (fixLeft > 0f) PullOutPaper();
            if (job != null) Print();
        }

        public override void Interact()
        {
            if (CanInteract) fixLeft = FixTime;
        }

        public override bool CanReceive(Carryable item) => job == null && !IsJammed && CopyTasks.Any(task => task.CanCopy(item));

        public override void Receive(Carryable item)
        {
            job = CopyTasks.First(task => task.CanCopy(item));
            job.GiveFile();
            item.Consume(0f, feed.position);
            elapsed = 0f;
        }

        /// <summary>Kâğıt sıkışır: ekran kızarır ve bölmede buruşuk kâğıt görünür.</summary>
        public void Jam()
        {
            IsJammed = true;
            fixLeft = 0f;
            jammedPaper.localPosition = jammedStart;
            jammedPaper.localScale = Vector3.one;
            jam.SetActive(true);
        }

        /// <summary>Yazıcı yeniden çalışır.</summary>
        public void ClearJam()
        {
            IsJammed = false;
            fixLeft = 0f;
            jam.SetActive(false);
        }

        private void PullOutPaper()
        {
            fixLeft -= Time.deltaTime;
            if (fixLeft <= 0f)
            {
                ClearJam();
                return;
            }

            // Kâğıt önce yerinde titrer, sonra birden kurtulup öne gelir ve küçülerek kaybolur.
            float progress = 1f - fixLeft / FixTime;
            float shake = Mathf.Sin(progress * 70f) * 0.012f * (1f - progress);
            jammedPaper.localPosition = jammedStart + new Vector3(shake, 0f, -PullDistance * Mathf.Pow(progress, 4f));
            jammedPaper.localScale = Vector3.one * Mathf.Clamp01((1f - progress) * 6f);
        }

        private void Print()
        {
            // Gün değiştiyse görev silinmiştir, yarım kalan fotokopi de çıkmaz.
            if (!job.IsPrinting)
            {
                Stop();
                return;
            }

            elapsed += Time.deltaTime;
            float slide = Mathf.SmoothStep(0f, 1f, (elapsed - printTime + SlideTime) / SlideTime);
            paper.gameObject.SetActive(slide > 0f);
            paper.localPosition = Vector3.Lerp(paperEnd + paperStart, paperEnd, slide);
            if (elapsed < printTime) return;

            copy = job.TakeCopy(paper.position, paper.rotation);
            Stop();
        }

        private void Stop()
        {
            job = null;
            paper.localPosition = paperEnd;
            paper.gameObject.SetActive(false);
        }
    }
}
