using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Birkaç parçalı görev: eşyalar bir yere rastgele dağıtılır, hepsinin işi bitince görev tamamlanır.
    /// Listede kaçının bittiği yazar. Eşyayla ne yapılacağını türeyen sınıf belirler: Clean Task toplatır, Shelve Task rafa koydurur.
    /// </summary>
    public abstract class GatherTask : OfficeTask
    {
        [Header("Eşyalar")]
        [SerializeField] private GameObject itemPrefab;
        [Tooltip("Eşyaların belirdiği yer.")]
        [SerializeField] private PlaceKind takeFrom = PlaceKind.MeetingRoom;
        [Tooltip("Eşya sayısı.")]
        [Min(1)]
        [SerializeField] private int count = 3;

        private readonly List<GameObject> left = new List<GameObject>();

        /// <summary>İşi biten eşya sayısı.</summary>
        public int DoneCount => count - left.Count;

        public override bool CanBegin(TaskBoard board) => FreeSpots(board).Count >= count;

        public override void Begin(TaskBoard board)
        {
            List<Pose> spots = FreeSpots(board);
            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(0, spots.Count);
                GameObject item = Instantiate(itemPrefab, spots[index].position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                spots.RemoveAt(index);
                left.Add(item);
                OnPlaced(item);
            }
            ShowProgress();
        }

        public override bool CheckDone() => left.Count == 0;

        public override void End(bool completed)
        {
            foreach (GameObject item in left)
            {
                item.SetActive(false);
                Destroy(item);
            }
            left.Clear();
        }

        /// <summary>Eşya sahneye kondu; türeyen sınıf gerekirse onu dinlemeye başlar.</summary>
        protected virtual void OnPlaced(GameObject item)
        {
        }

        /// <summary>Bu eşya görevin mi ve işi henüz bitmedi mi?</summary>
        protected bool IsLeft(GameObject item) => left.Contains(item);

        /// <summary>Eşyanın işi bitti: çöp toplandı veya dosya rafa kondu.</summary>
        protected void Finish(GameObject item)
        {
            left.Remove(item);
            ShowProgress();
        }

        private void ShowProgress() => SetTitle(ending: $" ({DoneCount}/{count})");

        private List<Pose> FreeSpots(TaskBoard board)
        {
            return board.Places.Where(place => place.Kind == takeFrom).SelectMany(place => place.FreeSpots()).ToList();
        }
    }
}
