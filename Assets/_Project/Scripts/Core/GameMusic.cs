using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>
    /// Oyunun müziği: giriş ekranında bir parça, oyun sürerken öteki çalar. Oyun durunca şarkı kesilmez, kısılır.
    /// Ayarlar ekranındaki "Ses" çubuğu bütün oyunun sesini, buradaki düzeyler yalnızca müziği değiştirir.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameMusic : MonoBehaviour
    {
        // Ses düzeyi saniyede en çok bu kadar değişir; müzik birden başlamaz, birden kesilmez.
        private const float FadeSpeed = 0.6f;

        [Header("Giriş ekranı")]
        [SerializeField] private AudioClip menuMusic;
        [Range(0f, 1f)]
        [SerializeField] private float menuVolume = 0.5f;

        [Header("Oyun sürerken")]
        [SerializeField] private AudioClip gameMusic;
        [Range(0f, 1f)]
        [SerializeField] private float gameVolume = 0.3f;
        [Tooltip("Oyun durunca (ESC, gün sonu, oyun sonu) şarkının ses düzeyi.")]
        [Range(0f, 1f)]
        [SerializeField] private float quietVolume = 0.12f;

        private DayCycle cycle;
        private AudioSource source;

        private void Awake()
        {
            cycle = FindAnyObjectByType<DayCycle>();

            // Day Cycle yoksa hatayı gün sonu ekranı bildirir.
            enabled = cycle != null;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = 0f;
        }

        private void Update()
        {
            AudioClip music = gameMusic;
            float volume = cycle.IsWorking ? gameVolume : quietVolume;
            if (cycle.Mode == GameMode.MainMenu)
            {
                music = menuMusic;
                volume = menuVolume;
            }

            // Müzik değişecekse önce çalan susar, sonra yenisi baştan başlar.
            if (source.clip != music)
            {
                if (source.volume > 0f) volume = 0f;
                else source.clip = music;
            }

            // Ses aygıtı değişince (ör. kulaklık takılınca) Unity müziği durdurur; yeniden başlatılır.
            if (!source.isPlaying) source.Play();

            // Gerçek zamanı kullanır: oyun durdurulmuşken de kısılıp açılır.
            source.volume = Mathf.MoveTowards(source.volume, volume, FadeSpeed * Time.unscaledDeltaTime);
        }
    }
}
