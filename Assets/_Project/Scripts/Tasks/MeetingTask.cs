using System.Collections.Generic;
using System.Linq;
using DiOfis.Stations;
using UnityEngine;

namespace DiOfis.Tasks
{
    /// <summary>
    /// Toplantı: çalışana arada bir, günün belli olmayan bir saatinde gelen öncelikli iş. Süresi gelir gelmez işlemeye başlar.
    /// Oyuncu süre dolmadan toplantı odasındaki sandalyeye oturur ve toplantı bitene kadar bekler; bu sırada
    /// listede toplantıda söylenenler yazar. Zamanında oturmazsa toplantı kaçar.
    /// </summary>
    public class MeetingTask : OfficeTask
    {
        /// <summary>Bugün toplantı yok.</summary>
        public const int Never = int.MaxValue;

        [Header("Ne zaman gelir")]
        [Tooltip("Toplantının bir gün içinde gelme ihtimali: 0.5 yaklaşık iki günde bir, 1 her gün, 0 hiç.")]
        [Range(0f, 1f)]
        [SerializeField] private float chance = 0.5f;
        [Tooltip("Toplantının gelebileceği en erken saat: 10 ise 10:00.")]
        [Range(9f, 16f)]
        [SerializeField] private float earliestHour = 10f;
        [Tooltip("Toplantının gelebileceği en geç saat: 14.5 ise 14:30. Daha geç gelen toplantı 17:00’ye kadar bitmeyebilir.")]
        [Range(9f, 16f)]
        [SerializeField] private float latestHour = 14.5f;

        [Header("Ne kadar sürer")]
        [Tooltip("Toplantının süresi (saniye); oyuncu bu sırada sandalyede bekler. Sandalyeye oturmak için verilen süre Urgent Time’dır.")]
        [Min(1f)]
        [SerializeField] private float meetingTime = 8f;

        [Header("Saygınlık (yüzde)")]
        [Tooltip("Toplantıya katılınca saygınlıktaki değişim.")]
        [SerializeField] private int attendedReputation = 3;
        [Tooltip("Toplantı kaçınca saygınlıktaki değişim. Eksi yazılır.")]
        [SerializeField] private int missedReputation = -2;

        [Header("Yazılar")]
        [Tooltip("Toplantı kaçınca listede görünen yazı.")]
        [SerializeField] private string missedTitle = "Toplantıyı kaçırdın";
        [Tooltip("Bir toplantıda kaç cümle söylensin.")]
        [Range(1, 5)]
        [SerializeField] private int linesPerMeeting = 3;
        [Tooltip("Toplantıda söylenenler. Hepsi bitmeden aynısı tekrar gelmez. Tırnakları oyun koyar, sen yazma.")]
        [SerializeField] private string[] lines = new string[0];

        private Queue<string> nextLines = new Queue<string>();
        private int linesSaid;

        /// <summary>Oyuncu oturdu, toplantı başladı mı? Başladıysa kalan süre toplantının bitmesinedir.</summary>
        public bool IsRunning { get; private set; }

        public override bool IsMissed => !IsRunning && base.IsMissed;

        public override int Reputation => IsMissed ? missedReputation : attendedReputation;

        /// <summary>Bugünkü toplantının saatini seçer: gece yarısından beri geçen dakika. Bugün toplantı yoksa Never döner.</summary>
        public int PickMinute()
        {
            return Random.value < chance ? Mathf.RoundToInt(Random.Range(earliestHour, latestHour) * 60f) : Never;
        }

        // Sahnede oturacak sandalye yoksa toplantı hiç gelmez.
        public override bool CanBegin(TaskBoard board) => FindAnyObjectByType<MeetingChair>() != null;

        public override void Begin(TaskBoard board)
        {
            IsRunning = false;
            StartTimer(UrgentTime);
            SetTitle();
        }

        /// <summary>Oyuncu sandalyeye oturdu: toplantı başlar.</summary>
        public void Join()
        {
            IsRunning = true;
            linesSaid = 0;
            StartTimer(meetingTime);
        }

        public override bool CheckDone()
        {
            if (!IsRunning) return false;

            SayNextLine();
            return TimeLeft <= 0f;
        }

        public override void End(bool completed)
        {
            if (completed) SetTitle();
            else ChangeTitle(missedTitle, null);
        }

        /// <summary>Sırası geldiyse sıradaki cümleyi listeye yazar. Cümleler toplantıya eşit aralıklarla dağılır.</summary>
        private void SayNextLine()
        {
            bool isTime = linesSaid < linesPerMeeting && (1f - TimeShare) * linesPerMeeting >= linesSaid;
            if (!isTime || lines.Length == 0) return;

            if (nextLines.Count == 0) nextLines = new Queue<string>(lines.OrderBy(line => Random.value));
            ChangeTitle($"“{nextLines.Dequeue()}”", null);
            linesSaid++;
        }
    }
}
