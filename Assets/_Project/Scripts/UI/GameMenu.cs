using System;
using DiOfis.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DiOfis.UI
{
    /// <summary>
    /// Giriş ekranı ve ESC ile açılan durdurma ekranı. İkisi de aynı pencereyi kullanır: yalnızca başlık, ilk düğme
    /// ve pencerenin arkası değişir. Ayarlar, Credits, kayıt sorusu ve "Emin misin?" bu pencerenin sayfalarıdır;
    /// gün sonunda ve oyun sonunda not defterinin yerine açılırlar.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Popup))]
    public class GameMenu : MonoBehaviour
    {
        [Header("Başlıklar")]
        [SerializeField] private string menuTitle = "Dı Ofis";
        [SerializeField] private string pauseTitle = "Oyun Durdu";

        [Header("Kayıt yazıları ({0}: kaydedilen gün)")]
        [TextArea(2, 3)]
        [SerializeField] private string saveQuestion = "Kaydın: {0}. günün sonu.\nKaldığın yerden mi, baştan mı?";
        [Tooltip("Emin misin sayfası, daha önce kaydedilmiş bir oyun varken.")]
        [TextArea(2, 3)]
        [SerializeField] private string leaveWithSave = "Son kayıttan sonra yaptıkların silinir.\nKaydın: {0}. günün sonu.";
        [Tooltip("Emin misin sayfası, hiç kayıt yokken.")]
        [TextArea(2, 3)]
        [SerializeField] private string leaveWithoutSave = "Giriş ekranına dönersen bu oyun silinir.\nYeni oyun 1. günden başlar.";

        [Header("Referanslar")]
        [Tooltip("Geçişlerdeki siyah perde bu bileşendedir.")]
        [SerializeField] private EndScreens screens;
        [Tooltip("Gün sonunda ve oyun sonunda bir sayfa açılınca gizlenir, sayfa kapanınca geri gelir.")]
        [SerializeField] private Popup notepad;
        [Tooltip("Yalnızca giriş ekranında görünen manzara. Oyun durdurulunca arkada ofis görünür.")]
        [SerializeField] private GameObject landscape;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject startButton;
        [SerializeField] private GameObject resumeButton;

        [Header("Sayfalar")]
        [Tooltip("Bütün sayfalar bu objenin altındadır; aynı anda yalnızca biri açıktır.")]
        [SerializeField] private Transform pages;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private GameObject savePage;
        [SerializeField] private TMP_Text saveText;
        [SerializeField] private GameObject leavePage;
        [SerializeField] private TMP_Text leaveText;

        private Popup window;
        private DayCycle cycle;

        private void Awake()
        {
            window = GetComponent<Popup>();
            cycle = FindAnyObjectByType<DayCycle>();

            // Day Cycle yoksa hatayı gün sonu ekranı bildirir.
            enabled = cycle != null;
            if (cycle != null) cycle.ModeChanged += OnModeChanged;
        }

        private void OnDestroy()
        {
            if (cycle != null) cycle.ModeChanged -= OnModeChanged;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

            // ESC bir adım geri götürür. Oyunda yalnızca burada dinlenir; yoksa bilgisayardan kalkarken oyun da dururdu.
            if (cycle.Mode == GameMode.Office) cycle.Pause();
            else if (cycle.Mode == GameMode.Computer) cycle.LeaveComputer();
            else GoBack();
        }

        /// <summary>"Oyuna Başla" ve "Tekrar Başla" düğmeleri: kayıt varsa önce nereden başlanacağını sorar.</summary>
        public void StartGame()
        {
            SavedGame save = SavedGame.Read();
            if (save == null)
            {
                StartNewGame();
                return;
            }

            saveText.text = string.Format(saveQuestion, save.Day);
            OpenPage(savePage);
        }

        /// <summary>Kayıt sorusundaki "Baştan Başla": 1. gün başlar. Kayıt, yeniden kaydedilene kadar durur.</summary>
        public void StartNewGame() => Play(cycle.Restart);

        /// <summary>Kayıt sorusundaki "Devam Et": kaydedilen akşamdan sonraki gün başlar.</summary>
        public void LoadGame() => Play(cycle.Load);

        /// <summary>Durdurma ekranındaki "Devam Et": oyun kaldığı yerden sürer.</summary>
        public void ResumeGame() => cycle.Resume();

        /// <summary>"Çıkış" düğmesi: giriş ekranında oyunu kapatır, ötekilerde giriş ekranına döner. Kaydedilmemiş oyun varsa önce sorar.</summary>
        public void Exit()
        {
            if (cycle.Mode == GameMode.MainMenu) Quit();
            else if (cycle.HasUnsavedGame) AskToLeave();
            else LeaveGame();
        }

        /// <summary>"Evet, Çık" düğmesi: süren oyun silinir, giriş ekranı açılır.</summary>
        public void LeaveGame() => screens.ChangeBehindCurtain(cycle.OpenMainMenu);

        /// <summary>Penceredeki X: bir adım geri götürür, giriş ekranında oyunu kapatır.</summary>
        public void CloseWindow()
        {
            if (cycle.Mode == GameMode.MainMenu && mainPage.activeSelf) Quit();
            else GoBack();
        }

        /// <summary>"Geri" ve "Vazgeç" düğmeleri: açık sayfadan ana sayfaya, oradan oyuna; gün sonunda ve oyun sonunda deftere döner.</summary>
        public void GoBack()
        {
            if (cycle.Mode == GameMode.EndScreen)
            {
                window.Close();
                notepad.Open();
            }
            else if (!mainPage.activeSelf) OpenPage(mainPage);
            else cycle.Resume();
        }

        /// <summary>Verilen sayfayı açar, ötekileri kapatır. Hangi sayfanın açılacağı düğmenin On Click alanındadır.</summary>
        public void OpenPage(GameObject page)
        {
            foreach (Transform other in pages)
            {
                other.gameObject.SetActive(other.gameObject == page);
            }

            // Gün sonunda ve oyun sonunda pencere kapalıdır; sayfa defterin yerine açılır.
            landscape.SetActive(cycle.Mode == GameMode.MainMenu);
            if (cycle.Mode == GameMode.EndScreen) notepad.Close();
            window.Open();
        }

        private void AskToLeave()
        {
            SavedGame save = SavedGame.Read();
            leaveText.text = save == null ? leaveWithoutSave : string.Format(leaveWithSave, save.Day);
            OpenPage(leavePage);
        }

        /// <summary>Ekran kararınca pencereyi kapatır ve oyunu verilen yerden başlatır.</summary>
        private void Play(Action start)
        {
            screens.ChangeBehindCurtain(() =>
            {
                window.Close(true);
                start();
            });
        }

        private void OnModeChanged()
        {
            bool inMainMenu = cycle.Mode == GameMode.MainMenu;
            if (!inMainMenu && cycle.Mode != GameMode.Paused)
            {
                window.Close();
                return;
            }

            title.text = inMainMenu ? menuTitle : pauseTitle;
            startButton.SetActive(inMainMenu);
            resumeButton.SetActive(!inMainMenu);
            OpenPage(mainPage);

            // Durdurma ekranı yumuşakça, giriş ekranı siyah perdenin arkasında bir anda açılır.
            if (inMainMenu) window.Open(true);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            // Unity'nin içinde oyun kapanmaz, Play durur.
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
