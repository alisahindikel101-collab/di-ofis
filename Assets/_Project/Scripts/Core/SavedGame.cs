using System;
using UnityEngine;

namespace DiOfis.Core
{
    /// <summary>
    /// Kayıtlı oyun (Memento deseni): bir akşamın bütün değerleri tek pakette durur. Paketi yalnızca Day Cycle hazırlar
    /// ve geri yükler. Tek kayıt yeri vardır: yeni kayıt eskisinin yerine geçer, oyun kaybedilince silinmez.
    /// </summary>
    [Serializable]
    public class SavedGame
    {
        // Kaydın bilgisayarda durduğu ad; ayarlar da aynı yerde saklanır.
        private const string SaveKey = "KayitliOyun";

        public int Day;
        public int Money;
        public int Happiness;
        public Rank Rank;
        public int Reputation;
        public int SuccessfulDays;

        /// <summary>Kaydı bilgisayardan okur. Hiç kayıt yoksa null döner.</summary>
        public static SavedGame Read() => JsonUtility.FromJson<SavedGame>(PlayerPrefs.GetString(SaveKey));

        /// <summary>Kaydı bilgisayara yazar.</summary>
        public void Write()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }
    }
}
