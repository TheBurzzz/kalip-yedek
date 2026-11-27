using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KalipYedek
{
    internal sealed class DiskBilgi
    {
        public string Kok;            // "E:\"
        public uint Seri;
        public string Etiket = "";
        public string DosyaSistemi = "";
        public long Bos;
        public long Toplam;
        public string Harf { get { return Kok.TrimEnd('\\'); } }
        public bool Ntfs { get { return string.Equals(DosyaSistemi, "NTFS", StringComparison.OrdinalIgnoreCase); } }

        public string Ozet()
        {
            string e = Etiket.Length > 0 ? " " + Etiket : "";
            return Harf + e + " · " + DosyaSistemi + " · " + Bicim.Boyut(Bos) + " boş";
        }
    }

    internal sealed class YedekKlasoru
    {
        public string Ad;
        public string Yol;
        public DateTime Tarih;
        public int Sira;
        /// <summary>Kalıp Yedek'in yazdığı liste dosyası var mı (programın kendi yedeği).</summary>
        public bool Listeli;
    }

    /// <summary>Yedek diskini seri numarasından bulur (harfi değişse de), diskteki yedek klasörlerini listeler.</summary>
    internal static class Diskler
    {
        public static DiskBilgi Bilgi(string kok)
        {
            try
            {
                var etiket = new StringBuilder(261);
                var fs = new StringBuilder(261);
                uint seri, azami, bayrak;
                if (!Yerel.GetVolumeInformationW(kok, etiket, etiket.Capacity, out seri, out azami, out bayrak, fs, fs.Capacity)) return null;
                var d = new DiskBilgi { Kok = kok, Seri = seri, Etiket = etiket.ToString(), DosyaSistemi = fs.ToString() };
                ulong kul, top, bos;
                if (Yerel.GetDiskFreeSpaceExW(kok, out kul, out top, out bos))
                {
                    d.Bos = (long)kul;
                    d.Toplam = (long)top;
                }
                return d;
            }
            catch
            {
                return null;
            }
        }

#if ONIZLEME
        public static List<DiskBilgi> Sahte;
#endif

        /// <summary>Takılı diskler (istenmedikçe sistem diski hariç).</summary>
        public static List<DiskBilgi> Hepsi(bool sistemDahil = false)
        {
#if ONIZLEME
            if (Sahte != null) return new List<DiskBilgi>(Sahte);
#endif
            var l = new List<DiskBilgi>();
            string sistem = "";
            if (!sistemDahil) { try { sistem = Path.GetPathRoot(Environment.SystemDirectory); } catch { } }
            uint eskiMod = 0;
            bool modDegisti = false;
            try { eskiMod = Yerel.SetErrorMode(0x0001); modDegisti = true; }  // boş kart okuyucularda Windows hata penceresi açmasın
            catch { }
            try
            {
                foreach (DriveInfo di in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (di.DriveType != DriveType.Fixed && di.DriveType != DriveType.Removable) continue;
                        if (string.Equals(di.Name, sistem, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!di.IsReady) continue;
                        DiskBilgi b = Bilgi(di.Name);
                        if (b != null) l.Add(b);
                    }
                    catch { }
                }
            }
            finally
            {
                if (modDegisti) try { Yerel.SetErrorMode(eskiMod); } catch { }
            }
            return l;
        }

        public static DiskBilgi SeriIleBul(uint seri)
        {
            if (seri == 0) return null;
            foreach (DiskBilgi d in Hepsi(true)) if (d.Seri == seri) return d;
            return null;
        }

        /// <summary>Kalıp klasörünü bulur: hangi diskte olursa olsun \userroot\storage.</summary>
        public static string KaynakBul()
        {
            foreach (DriveInfo di in DriveInfo.GetDrives())
            {
                try
                {
                    if (di.DriveType != DriveType.Fixed || !di.IsReady) continue;
                    string p = Path.Combine(di.Name, @"userroot\storage");
                    if (Directory.Exists(p)) return p;
                }
                catch { }
            }
            return "";
        }

        /// <summary>Kalıp klasörünün yanındaki Gerber ayar klasörleri (bprmtbl, system, csvtools, batch) — var olanlar.</summary>
        public static List<string> AyarKlasorleri(string kaynak)
        {
            var l = new List<string>();
            if (string.IsNullOrEmpty(kaynak)) return l;
            string ust;
            try { ust = Path.GetDirectoryName(Path.GetFullPath(kaynak).TrimEnd('\\')); }
            catch { return l; }
            if (string.IsNullOrEmpty(ust)) return l;
            foreach (string yol in Ayarlar.VarsayilanEkKlasorler)
            {
                string p = Path.Combine(ust, Path.GetFileName(yol));
                if (Directory.Exists(p)) l.Add(p);
            }
            return l;
        }

        /// <summary>Kökteki tarih adlı ve içinde "storage" olan yedek klasörleri, yeniden eskiye.</summary>
        public static List<YedekKlasoru> Yedekler(string kok)
        {
            var l = new List<YedekKlasoru>();
            try
            {
                foreach (string yol in Directory.GetDirectories(kok))
                {
                    string ad = Path.GetFileName(yol);
                    DateTime t;
                    int sira;
                    if (!YedekAdi.Coz(ad, out t, out sira)) continue;
                    if (!Directory.Exists(Path.Combine(yol, "storage"))) continue;
                    l.Add(new YedekKlasoru { Ad = ad, Yol = yol, Tarih = t, Sira = sira, Listeli = File.Exists(Path.Combine(yol, Liste.DosyaAdi)) });
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Yedek klasörleri okunamadı (" + kok + "): " + ex.Message);
            }
            l.Sort(delegate (YedekKlasoru a, YedekKlasoru b)
            {
                int c = b.Tarih.CompareTo(a.Tarih);
                if (c != 0) return c;
                c = b.Sira.CompareTo(a.Sira);
                if (c != 0) return c;
                return b.Listeli.CompareTo(a.Listeli);
            });
            return l;
        }

        /// <summary>İçinde tarih adlı yedek klasörleri olan diski arar (en yeni yedeği olanı seçer).</summary>
        public static DiskBilgi YedekDiskiAra()
        {
            DiskBilgi en = null;
            DateTime enT = DateTime.MinValue;
            foreach (DiskBilgi d in Hepsi())
            {
                List<YedekKlasoru> y = Yedekler(d.Kok);
                if (y.Count > 0 && y[0].Tarih > enT)
                {
                    en = d;
                    enT = y[0].Tarih;
                }
            }
            return en;
        }

        /// <summary>Bağlantıların alınacağı önceki yedek: önce programın son yedeği, yoksa diskteki en yeni tarihli yedek.</summary>
        public static YedekKlasoru TemelBul(string kok, string oncekiAd)
        {
            if (!string.IsNullOrEmpty(oncekiAd))
            {
                string yol = Path.Combine(kok, oncekiAd);
                if (Directory.Exists(Path.Combine(yol, "storage")))
                {
                    DateTime t;
                    int s;
                    YedekAdi.Coz(oncekiAd, out t, out s);
                    return new YedekKlasoru { Ad = oncekiAd, Yol = yol, Tarih = t, Sira = s, Listeli = File.Exists(Path.Combine(yol, Liste.DosyaAdi)) };
                }
            }
            List<YedekKlasoru> l = Yedekler(kok);
            return l.Count > 0 ? l[0] : null;
        }
    }
}
