using DiOfis.Interaction;
using DiOfis.Stations;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Fotokopi görevi: dosya masadan alınıp yazıcıya verilir, çıkan kopya hedefe götürülür.
    /// </summary>
    public class CopyTask : CarryTask
    {
        private enum Step
        {
            BringFile,      // Dosya yazıcıya götürülecek
            Print,          // Yazıcı çalışıyor
            BringCopy       // Kopya hedefe götürülecek
        }

        [Header("Fotokopi")]
        [Tooltip("Yazıcıdan çıkan eşya.")]
        [SerializeField] private Carryable copyPrefab;
        [Tooltip("Kopya çıkınca listede görünen yazı. {0} yazan yere hedef gelir.")]
        [SerializeField] private string copyTitle = "Fotokopiyi {0} götür";

        private Step step;

        /// <summary>Görev yazıcıya dosya getirilmesini mi bekliyor?</summary>
        public bool NeedsFile => step == Step.BringFile;

        /// <summary>Dosya yazıcıda mı?</summary>
        public bool IsPrinting => step == Step.Print;

        protected override Carryable CurrentPrefab => step == Step.BringFile ? base.CurrentPrefab : copyPrefab;

        public override bool CanBegin(TaskBoard board)
        {
            // Sahnede yazıcı yoksa bu görev hiç gelmez.
            return FindAnyObjectByType<Printer>() != null && base.CanBegin(board);
        }

        public override void Begin(TaskBoard board)
        {
            step = Step.BringFile;
            base.Begin(board);
        }

        // Dosyanın kendisi hedefe bırakılınca görev bitmez, kopyası beklenir.
        public override bool CheckDone() => step == Step.BringCopy && base.CheckDone();

        public override void End(bool completed)
        {
            base.End(completed);
            step = Step.BringFile;
        }

        /// <summary>Eldeki eşya bu görev için yazıcıya verilebilir mi? İki dosya varsa ikisi de olur.</summary>
        public bool CanCopy(Carryable carried) => NeedsFile && IsTaskItem(carried);

        /// <summary>Dosya yazıcıya verildi.</summary>
        public void GiveFile(Carryable file)
        {
            HandOver(file);
            step = Step.Print;
        }

        /// <summary>Kopya yazıcıdan çıktı: artık o taşınacak.</summary>
        public void TakeCopy(Vector3 position, Quaternion rotation)
        {
            step = Step.BringCopy;
            Item = Instantiate(copyPrefab, position, rotation);
            ChangeTitle(copyTitle, TargetName);
        }
    }
}
