using DiOfis.Stations;
using DiOfis.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.Core
{
    /// <summary>
    /// Geliştirirken değerleri ve günü hızlıca denemek için tuşlar. Yayınlanan oyunda kendiliğinden kapanır.
    /// 1: listedeki ilk görev yapılmış gibi     2: makineden kahve içilmiş gibi
    /// 3: saygınlık +%5     4: saygınlık -%2     5: mutluluk -%20
    /// 6: saygınlık barını doldurur, gün bitince terfi gelir     7: toplantı çağrısı gelir (rütbeye bakmaz)
    /// 8: rastgele olayları sırayla başlatır: acil görev, elektrik kesintisi, bozuk kahve makinesi
    /// T (basılı tut): saat hızlanır     G: günü hemen bitirir
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GameState), typeof(DayClock))]
    public class TestKeys : MonoBehaviour
    {
        [Tooltip("T basılıyken saat kaç kat hızlı aksın.")]
        [Min(1f)]
        [SerializeField] private float clockSpeed = 10f;

        private GameState state;
        private DayClock clock;
        private DayCycle cycle;
        private TaskBoard tasks;
        private OfficeEvents events;
        private OfficeEvent lastEvent;
        private CoffeeMachine coffee;

        private void Awake()
        {
            state = GetComponent<GameState>();
            clock = GetComponent<DayClock>();
            cycle = GetComponent<DayCycle>();

            // Editörde ve geliştirme sürümünde açık, yayın sürümünde kapalı.
            enabled = Debug.isDebugBuild;
        }

        private void Start()
        {
            tasks = FindAnyObjectByType<TaskBoard>();
            events = FindAnyObjectByType<OfficeEvents>();
            coffee = FindAnyObjectByType<CoffeeMachine>();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || cycle == null || !cycle.IsWorking) return;

            if (keyboard.digit1Key.wasPressedThisFrame) CompleteTask();
            if (keyboard.digit2Key.wasPressedThisFrame) DrinkCoffee();
            if (keyboard.digit3Key.wasPressedThisFrame) state.ChangeReputation(5);
            if (keyboard.digit4Key.wasPressedThisFrame) state.ChangeReputation(-2);
            if (keyboard.digit5Key.wasPressedThisFrame) state.ApplyEffect(0, -20);
            if (keyboard.digit6Key.wasPressedThisFrame) state.ChangeReputation(100);
            if (keyboard.digit7Key.wasPressedThisFrame && tasks != null) tasks.CallMeeting();
            if (keyboard.digit8Key.wasPressedThisFrame && events != null) StartNextEvent();
            if (keyboard.gKey.wasPressedThisFrame) clock.Advance(float.MaxValue);
            if (keyboard.tKey.isPressed) clock.Advance(Time.deltaTime * (clockSpeed - 1f));
        }

        private void CompleteTask()
        {
            // Görevler henüz sahnede yoksa +10 TL, -%4 değerinde bir görev yapılmış sayılır.
            if (tasks != null) tasks.CompleteFirst();
            else cycle.CompleteTask(10, -4);
        }

        private void DrinkCoffee()
        {
            // İstasyonlar henüz sahnede yoksa günün ilk kahvesi içilmiş sayılır.
            if (coffee != null) coffee.Interact();
            else state.ApplyEffect(-10, 15);
        }

        private void StartNextEvent()
        {
            lastEvent = lastEvent == OfficeEvent.BrokenCoffee ? OfficeEvent.UrgentTask : lastEvent + 1;
            events.StartSoon(lastEvent);
        }
    }
}
