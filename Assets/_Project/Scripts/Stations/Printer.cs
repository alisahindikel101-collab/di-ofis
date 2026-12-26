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
    /// </summary>
    public class Printer : Interactable
    {
        // Kâğıdın bölmeden dışarı kayma süresi (saniye).
        private const float SlideTime = 0.9f;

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

        private TaskBoard board;
        private CopyTask job;
        private float elapsed;
        private Vector3 paperEnd;

        /// <summary>Yazıcı yalnızca dosyayla kullanılır; el boşken yapılacak iş yoktur.</summary>
        public override bool CanInteract => false;

        public override string BlockedReason
        {
            get
            {
                if (job != null) return "Fotokopi çekiliyor...";
                return CopyTasks.Any(task => task.NeedsFile) ? "Önce dosyayı getir" : null;
            }
        }

        private IEnumerable<CopyTask> CopyTasks => board != null ? board.Active.OfType<CopyTask>() : Enumerable.Empty<CopyTask>();

        private void Awake()
        {
            paperEnd = paper.localPosition;
            paper.gameObject.SetActive(false);
        }

        private void Start()
        {
            board = FindAnyObjectByType<TaskBoard>();
        }

        private void Update()
        {
            if (job == null) return;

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

            job.TakeCopy(paper.position, paper.rotation);
            Stop();
        }

        public override bool CanReceive(Carryable item) => job == null && CopyTasks.Any(task => task.CanCopy(item));

        public override void Receive(Carryable item)
        {
            job = CopyTasks.First(task => task.CanCopy(item));
            job.GiveFile(item);
            item.Consume(0f, feed.position);
            elapsed = 0f;
        }

        private void Stop()
        {
            job = null;
            paper.localPosition = paperEnd;
            paper.gameObject.SetActive(false);
        }
    }
}
