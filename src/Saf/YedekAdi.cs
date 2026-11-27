using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KalipYedek
{
    /// <summary>Yedek klasörü adları: "27.11.2026", eski elle alınmış yedeklerin "10,08,2021", "2-12-2021", "26052021" gibi adları da okunur.</summary>
    internal static class YedekAdi
    {
        public const string GeciciEk = " - yedekleniyor";

        static readonly Regex Ayracli = new Regex(@"^(\d{1,2})[.,\-](\d{1,2})[.,\-](\d{4})(?: \((\d{1,3})\))?$", RegexOptions.CultureInvariant);
        static readonly Regex Bitisik = new Regex(@"^(\d{2})(\d{2})(\d{4})(?: \((\d{1,3})\))?$", RegexOptions.CultureInvariant);

        public static bool Coz(string ad, out DateTime tarih, out int sira)
        {
            tarih = DateTime.MinValue;
            sira = 1;
            if (string.IsNullOrEmpty(ad)) return false;
            Match m = Ayracli.Match(ad);
            if (!m.Success) m = Bitisik.Match(ad);
            if (!m.Success) return false;
            int g = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int a = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            int y = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
            if (y < 2000 || y > 2100 || a < 1 || a > 12 || g < 1 || g > DateTime.DaysInMonth(y, a)) return false;
            tarih = new DateTime(y, a, g);
            if (m.Groups[4].Success) sira = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
            return true;
        }

        public static string Ad(DateTime t)
        {
            return t.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }
    }
}
