using System.Linq;
using DiOfis.Core;
using DiOfis.Interaction;
using DiOfis.Tasks;
using UnityEngine;

namespace DiOfis.Stations
{
    /// <summary>
    /// Toplantı odasındaki kitaplık. Yerleştirme görevi varken eldeki dosya F ile rafa konur.
    /// Konan dosyalar gün boyunca rafta kalır; sıradaki yerleştirme görevi gelince veya ertesi sabah raf yeniden boşalır.
    /// </summary>
    public class Bookcase : Interactable
    {
        [Header("Raf")]
        [Tooltip("Rafa konan dosyaların görüntüleri; her teslimde sıradaki açılır. Sahnede kapalı beklerler.")]
        [SerializeField] private GameObject[] files = new GameObject[0];

        private TaskBoard board;
        private DayCycle cycle;

        /// <summary>Kitaplık yalnızca dosyayla kullanılır; el boşken yapılacak iş yoktur.</summary>
        public override bool CanInteract => false;

        public override string BlockedReason => Job != null ? "Önce toplantı masasından bir dosya al" : null;

        /// <summary>Listedeki yerleştirme görevi; yoksa null.</summary>
        private ShelveTask Job => board != null ? board.Active.OfType<ShelveTask>().FirstOrDefault() : null;

        private void Awake()
        {
            board = FindAnyObjectByType<TaskBoard>();
            if (board != null) board.TaskStarted += OnTaskStarted;
            cycle = FindAnyObjectByType<DayCycle>();
            if (cycle != null) cycle.DayStarted += Clear;
            Clear();
        }

        private void OnDestroy()
        {
            if (board != null) board.TaskStarted -= OnTaskStarted;
            if (cycle != null) cycle.DayStarted -= Clear;
        }

        public override bool CanReceive(Carryable item)
        {
            ShelveTask job = Job;
            return job != null && job.CanShelve(item);
        }

        public override void Receive(Carryable item)
        {
            ShelveTask job = Job;
            GameObject file = files[job.DoneCount % files.Length];
            file.SetActive(true);
            item.Consume(0f, file.transform.position);
            job.Shelve(item);
        }

        private void OnTaskStarted(int slot, OfficeTask task)
        {
            if (task is ShelveTask) Clear();
        }

        private void Clear()
        {
            foreach (GameObject file in files)
            {
                file.SetActive(false);
            }
        }
    }
}
