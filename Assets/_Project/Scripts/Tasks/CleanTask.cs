using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Temizlik görevi: odaya saçılan çöplerin hepsi sol tıkla toplanır. Listede kaçının toplandığı yazar.
    /// </summary>
    public class CleanTask : OfficeTask
    {
        [Header("Temizlik")]
        [SerializeField] private Litter litterPrefab;
        [Tooltip("Çöplerin belirdiği yer.")]
        [SerializeField] private PlaceKind room = PlaceKind.MeetingRoom;
        [Tooltip("Toplanacak çöp sayısı.")]
        [Min(1)]
        [SerializeField] private int count = 3;

        private readonly List<Litter> left = new List<Litter>();

        public override bool CanBegin(TaskBoard board) => FreeSpots(board).Count >= count;

        public override void Begin(TaskBoard board)
        {
            List<Pose> spots = FreeSpots(board);
            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, spots.Count);
                Litter litter = Instantiate(litterPrefab, spots[index].position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                spots.RemoveAt(index);
                litter.Collected += OnCollected;
                left.Add(litter);
            }
            ShowProgress();
        }

        public override bool CheckDone() => left.Count == 0;

        public override void End(bool completed)
        {
            foreach (Litter litter in left)
            {
                litter.gameObject.SetActive(false);
                Destroy(litter.gameObject);
            }
            left.Clear();
        }

        private void OnCollected(Litter litter)
        {
            left.Remove(litter);
            ShowProgress();
        }

        private void ShowProgress() => SetTitle("", $" ({count - left.Count}/{count})");

        private List<Pose> FreeSpots(TaskBoard board)
        {
            return board.Places.Where(place => place.Kind == room).SelectMany(place => place.FreeSpots()).ToList();
        }
    }
}
