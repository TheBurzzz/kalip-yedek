using System;

namespace KalipYedek
{
    /// <summary>Haftalık yedek zamanı hesapları (Pazartesi başlayan haftalar, vade Cuma 11:58).</summary>
    internal static class Zaman
    {
        public enum Durum
        {
            /// <summary>Bu hafta yedek alınmış.</summary>
            Gerekmez,
            /// <summary>Bu haftanın vadesi henüz gelmedi, geçen hafta da tamam.</summary>
            Bekle,
            /// <summary>Bugün vade günü ve saat geldi.</summary>
            Hatirlat,
            /// <summary>Vade geçti ama yedek alınmadı (kaçan yedek).</summary>
            Kacti
        }

        /// <summary>Haftanın başı: Pazartesi 00:00.</summary>
        public static DateTime HaftaBasi(DateTime t)
        {
            int fark = ((int)t.DayOfWeek + 6) % 7;
            return t.Date.AddDays(-fark);
        }

        /// <summary>t'nin haftasındaki vade anı (ör. Cuma 11:58).</summary>
        public static DateTime HaftaninVadesi(DateTime t, DayOfWeek gun, TimeSpan saat)
        {
            int gunNo = ((int)gun + 6) % 7;
            return HaftaBasi(t).AddDays(gunNo).Add(saat);
        }

        public static bool BuHaftaYapildi(DateTime simdi, DateTime? sonYedek)
        {
            return sonYedek.HasValue && sonYedek.Value >= HaftaBasi(simdi);
        }

        public static Durum Degerlendir(DateTime simdi, DateTime? sonYedek, DayOfWeek gun, TimeSpan saat)
        {
            DateTime hb = HaftaBasi(simdi);
            if (sonYedek.HasValue && sonYedek.Value >= hb) return Durum.Gerekmez;

            DateTime vade = HaftaninVadesi(simdi, gun, saat);
            if (simdi >= vade) return simdi.Date == vade.Date ? Durum.Hatirlat : Durum.Kacti;

            bool gecenHafta = sonYedek.HasValue && sonYedek.Value >= hb.AddDays(-7);
            return gecenHafta ? Durum.Bekle : Durum.Kacti;
        }

        /// <summary>Ekranda "Sonraki" olarak gösterilecek vade.</summary>
        public static DateTime SonrakiVade(DateTime simdi, DateTime? sonYedek, DayOfWeek gun, TimeSpan saat)
        {
            if (BuHaftaYapildi(simdi, sonYedek)) return HaftaninVadesi(simdi.AddDays(7), gun, saat);
            return HaftaninVadesi(simdi, gun, saat);
        }

        /// <summary>Bugünden sonraki ilk iş günü (Pzt–Cum).</summary>
        public static DateTime SonrakiIsGunu(DateTime simdi)
        {
            DateTime g = simdi.Date.AddDays(1);
            while (g.DayOfWeek == DayOfWeek.Saturday || g.DayOfWeek == DayOfWeek.Sunday) g = g.AddDays(1);
            return g;
        }
    }
}
