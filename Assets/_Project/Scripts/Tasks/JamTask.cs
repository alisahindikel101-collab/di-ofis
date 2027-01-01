using System.Linq;
using DiOfis.Stations;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Yazıcı görevi: boş duran yazıcılardan birinde kâğıt sıkışır, oyuncu sol tıkla düzeltir.
    /// </summary>
    public class JamTask : OfficeTask
    {
        private Printer printer;

        public override bool CanBegin(TaskBoard board) => IdlePrinters().Length > 0;

        public override void Begin(TaskBoard board)
        {
            Printer[] printers = IdlePrinters();
            printer = printers[Random.Range(0, printers.Length)];
            printer.Jam();
            SetTitle();
        }

        public override bool CheckDone() => !printer.IsJammed;

        public override void End(bool completed) => printer.ClearJam();

        private static Printer[] IdlePrinters() => FindObjectsByType<Printer>().Where(station => station.IsIdle).ToArray();
    }
}
