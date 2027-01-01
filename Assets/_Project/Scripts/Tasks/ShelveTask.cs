using DiOfis.Interaction;
using DiOfis.Stations;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Yerleştirme görevi: toplantı masasındaki dosyalar teker teker kitaplığa konur.
    /// </summary>
    public class ShelveTask : GatherTask
    {
        // Sahnede kitaplık yoksa bu görev hiç gelmez.
        public override bool CanBegin(TaskBoard board) => FindAnyObjectByType<Bookcase>() != null && base.CanBegin(board);

        /// <summary>Eldeki eşya, rafa konacak dosyalardan biri mi?</summary>
        public bool CanShelve(Carryable carried) => IsLeft(carried.gameObject);

        /// <summary>Dosya rafa kondu.</summary>
        public void Shelve(Carryable file) => Finish(file.gameObject);
    }
}
