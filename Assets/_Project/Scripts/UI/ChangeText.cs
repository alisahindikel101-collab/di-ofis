using UnityEngine;

namespace DiOfis.UI
{
    /// <summary>Para ve yüzde değişimlerini işaretiyle yazar: "+10 TL", "-%4".</summary>
    public static class ChangeText
    {
        public static string Money(int change) => $"{Sign(change)}{Mathf.Abs(change)} TL";

        public static string Percent(int change) => $"{Sign(change)}%{Mathf.Abs(change)}";

        private static string Sign(int change) => change > 0 ? "+" : change < 0 ? "-" : "";
    }
}
