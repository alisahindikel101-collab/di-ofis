using System.Linq;
using DiOfis.Interaction;
using DiOfis.Player;
using DiOfis.Tasks;
using UnityEngine;

namespace DiOfis.Stations
{
    /// <summary>
    /// Toplantı odasındaki sandalye. Toplantı çağrısı gelince sol tıkla oturulur, toplantı bitince oyuncu kendiliğinden kalkar.
    /// Görünüşü altındaki Model objesidir: başka bir sandalye için yalnızca o değiştirilir.
    /// </summary>
    public class MeetingChair : Interactable
    {
        [Header("Oturma")]
        [Tooltip("Oturan oyuncunun gözünün durduğu yer. Mavi ok baktığı yönü gösterir.")]
        [SerializeField] private Transform eyes;

        private TaskBoard board;
        private FirstPersonController player;

        /// <summary>Sandalye yalnızca toplantı çağrısı varken kullanılır.</summary>
        public override bool CanInteract => base.CanInteract && Meeting != null && !Meeting.IsRunning;

        public override bool WorksWithItem => true;

        /// <summary>Listedeki toplantı; yoksa null.</summary>
        private MeetingTask Meeting => board != null ? board.Active.OfType<MeetingTask>().FirstOrDefault() : null;

        private void Awake()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            board = FindAnyObjectByType<TaskBoard>();
            if (board != null) board.TaskCompleted += OnTaskCompleted;
        }

        private void OnDestroy()
        {
            if (board != null) board.TaskCompleted -= OnTaskCompleted;
        }

        public override void Interact()
        {
            Meeting.Join();
            player.Sit(eyes);
        }

        private void OnTaskCompleted(int slot, OfficeTask task)
        {
            if (task is MeetingTask) player.StandUp();
        }
    }
}
