using DiOfis.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiOfis.UI
{
    /// <summary>
    /// Ayarlar: ses ve fare hassasiyeti. Seçilen değerler bilgisayara kaydedilir, oyun yeniden açılınca geri gelir.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameSettings : MonoBehaviour
    {
        // Değerlerin bilgisayara kaydedildiği adlar.
        private const string VolumeKey = "Ses";
        private const string SensitivityKey = "FareHassasiyeti";

        // Ses 0-10, hassasiyet 1-10 arasındadır. Hassasiyet 5 iken Player objesindeki değer aynen kullanılır.
        private const int FullVolume = 10;
        private const int NormalSensitivity = 5;

        [Header("Referanslar")]
        [SerializeField] private Slider volume;
        [SerializeField] private TMP_Text volumeText;
        [SerializeField] private Slider sensitivity;
        [SerializeField] private TMP_Text sensitivityText;

        private FirstPersonController player;

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            volume.SetValueWithoutNotify(PlayerPrefs.GetInt(VolumeKey, FullVolume));
            sensitivity.SetValueWithoutNotify(PlayerPrefs.GetInt(SensitivityKey, NormalSensitivity));
            Apply();
        }

        /// <summary>Kaydırma çubukları her oynatıldığında bunu çağırır.</summary>
        public void Save()
        {
            PlayerPrefs.SetInt(VolumeKey, Mathf.RoundToInt(volume.value));
            PlayerPrefs.SetInt(SensitivityKey, Mathf.RoundToInt(sensitivity.value));
            Apply();
        }

        private void Apply()
        {
            AudioListener.volume = volume.value / FullVolume;
            volumeText.text = $"%{volume.value * 100f / FullVolume:0}";

            if (player != null) player.LookSpeed = sensitivity.value / NormalSensitivity;
            sensitivityText.text = $"{sensitivity.value:0}";
        }
    }
}
