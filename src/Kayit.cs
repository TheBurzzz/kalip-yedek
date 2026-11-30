using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;

namespace KalipYedek
{
    /// <summary>C:\KalipYedek\kayit\yyyy-MM.txt dosyasına iş kaydı yazar.</summary>
    internal static class Kayit
    {
        static readonly object kilit = new object();

        public static string Klasor { get { return Path.Combine(Ayarlar.Klasor, "kayit"); } }

        public static string Dosya
        {
            get { return Path.Combine(Klasor, DateTime.Now.ToString("yyyy-MM", CultureInfo.InvariantCulture) + ".txt"); }
        }

        public static void Yaz(string mesaj)
        {
            try
            {
                lock (kilit)
                {
                    Directory.CreateDirectory(Klasor);
                    File.AppendAllText(Dosya, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + mesaj + "\r\n", new UTF8Encoding(false));
                }
            }
            catch { }
        }
    }

    /// <summary>Ekranda ve kayıtta kullanılan Türkçe biçimler.</summary>
    internal static class Bicim
    {
        public static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        public static string Sayi(long n) { return n.ToString("N0", Tr); }

        public static string Boyut(long b)
        {
            double gb = b / 1073741824.0;
            if (gb >= 10) return gb.ToString("0", Tr) + " GB";
            if (gb >= 1) return gb.ToString("0.0", Tr) + " GB";
            double mb = b / 1048576.0;
            if (mb >= 10) return mb.ToString("0", Tr) + " MB";
            if (mb >= 1) return mb.ToString("0.0", Tr) + " MB";
            return Math.Max(1, (int)Math.Ceiling(b / 1024.0)) + " KB";
        }

        public static string Sure(TimeSpan t)
        {
            if (t.TotalSeconds < 60) return Math.Max(1, (int)Math.Round(t.TotalSeconds)) + " sn";
            if (t.TotalMinutes < 60) return (int)t.TotalMinutes + " dk " + t.Seconds + " sn";
            return (int)t.TotalHours + " sa " + t.Minutes + " dk";
        }

        /// <summary>Tahmini süreler için yuvarlak gösterim: "~3 dk", "~1 sa 10 dk".</summary>
        public static string Yaklasik(double saniye)
        {
            if (saniye < 60) return "1 dakikadan az";
            int dk = (int)Math.Ceiling(saniye / 60.0);
            if (dk < 60) return "~" + dk + " dk";
            return "~" + (dk / 60) + " sa " + (dk % 60) + " dk";
        }

        public static string Hata(int kod)
        {
            string m;
            try { m = new Win32Exception(kod).Message; } catch { m = ""; }
            return "hata " + kod + (m.Length > 0 ? ": " + m : "");
        }

        public static string Tarih(DateTime t) { return t.ToString("dd.MM.yyyy", Tr); }

        public static string TarihSaat(DateTime t)
        {
            return t.TimeOfDay == TimeSpan.Zero ? Tarih(t) : t.ToString("dd.MM.yyyy HH:mm", Tr);
        }

        public static string Once(DateTime t, DateTime simdi)
        {
            double gun = (simdi.Date - t.Date).TotalDays;
            if (gun < 1) return "bugün";
            if (gun < 2) return "dün";
            if (gun < 7) return (int)gun + " gün önce";
            if (gun < 30) return (int)(gun / 7) + " hafta önce";
            if (gun < 365) return (int)(gun / 30) + " ay önce";
            return (int)(gun / 365) + " yıl önce";
        }

        public static string GunAdi(DateTime t) { return Tr.DateTimeFormat.GetDayName(t.DayOfWeek); }

        public static string GunAdi(DayOfWeek g) { return Tr.DateTimeFormat.GetDayName(g); }

        /// <summary>"Bugün · 11:58", "Yarın · 11:58", "4 Aralık Cuma · 11:58" (tarih saatle karışmasın diye ay adıyla)</summary>
        public static string GunVeSaat(DateTime t, DateTime simdi)
        {
            string gun;
            if (t.Date == simdi.Date) gun = "Bugün";
            else if (t.Date == simdi.Date.AddDays(1)) gun = "Yarın";
            else gun = t.Day + " " + Tr.DateTimeFormat.GetMonthName(t.Month) + " " + GunAdi(t);
            return gun + " · " + t.ToString("HH:mm", Tr);
        }
    }
}
