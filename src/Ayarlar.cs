using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace KalipYedek
{
    /// <summary>C:\KalipYedek\ayarlar.txt — programın ayarları ve son durumu.</summary>
    internal sealed class Ayarlar
    {
        public const string Klasor = @"C:\KalipYedek";
        public static string Dosya { get { return Path.Combine(Klasor, "ayarlar.txt"); } }

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        const string ZamanBicimi = "yyyy-MM-dd HH:mm:ss";

        public string Kaynak = @"C:\userroot\storage";
        /// <summary>Kalıplarla birlikte yedeklenen Gerber ayar klasörleri (yedekte kendi adlarıyla, storage'ın yanına konur).</summary>
        public List<string> EkKlasorler = new List<string>(VarsayilanEkKlasorler);
        public static readonly string[] VarsayilanEkKlasorler = { @"C:\userroot\bprmtbl", @"C:\userroot\system", @"C:\userroot\csvtools", @"C:\userroot\batch" };
        public uint DiskSeri;
        public string DiskEtiket = "";
        /// <summary>Yedeklerin diskteki klasörü (disk köküne göre, ör. "Gerber Yedekleri"). Boşsa diskin kökü.</summary>
        public string HedefAltKlasor = "";
        public DateTime? SonYedek;
        public string SonYedekKlasor = "";
        public DateTime? Hatirlatma;
        public DayOfWeek HaftalikGun = DayOfWeek.Friday;
        public TimeSpan HaftalikSaat = new TimeSpan(11, 58, 0);
        public string GolgeKimlik = "";
        public bool Kurulu;
        public int SonDosyaSayisi;

        static readonly object kilit = new object();

        public static Ayarlar Yukle()
        {
            var a = new Ayarlar();
            try
            {
                if (!File.Exists(Dosya)) return a;
                foreach (string satir in File.ReadAllLines(Dosya, Encoding.UTF8))
                {
                    if (satir.StartsWith("#", StringComparison.Ordinal)) continue;
                    int i = satir.IndexOf('=');
                    if (i <= 0) continue;
                    string k = satir.Substring(0, i).Trim();
                    string v = satir.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "kaynak":
                            if (v.Length > 0) a.Kaynak = v;
                            break;
                        case "ek_klasorler":
                            a.EkKlasorler = new List<string>();
                            foreach (string p in v.Split(';'))
                                if (p.Trim().Length > 0) a.EkKlasorler.Add(p.Trim());
                            break;
                        case "disk_seri":
                            {
                                uint s;
                                if (uint.TryParse(v, NumberStyles.HexNumber, Inv, out s)) a.DiskSeri = s;
                                break;
                            }
                        case "disk_etiket":
                            a.DiskEtiket = v;
                            break;
                        case "hedef_klasor":
                            a.HedefAltKlasor = v.Trim('\\', ' ');
                            break;
                        case "son_yedek":
                            a.SonYedek = TarihOku(v);
                            break;
                        case "son_yedek_klasor":
                            a.SonYedekKlasor = v;
                            break;
                        case "hatirlatma":
                            a.Hatirlatma = TarihOku(v);
                            break;
                        case "haftalik_gun":
                            {
                                int g;
                                if (int.TryParse(v, NumberStyles.Integer, Inv, out g) && g >= 0 && g <= 6) a.HaftalikGun = (DayOfWeek)g;
                                break;
                            }
                        case "haftalik_saat":
                            {
                                TimeSpan ts;
                                if (TimeSpan.TryParseExact(v, @"hh\:mm", Inv, out ts)) a.HaftalikSaat = ts;
                                break;
                            }
                        case "golge":
                            a.GolgeKimlik = v;
                            break;
                        case "kurulu":
                            a.Kurulu = v == "1";
                            break;
                        case "son_dosya_sayisi":
                            {
                                int n;
                                if (int.TryParse(v, NumberStyles.Integer, Inv, out n)) a.SonDosyaSayisi = n;
                                break;
                            }
                    }
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Ayarlar okunamadı: " + ex.Message);
            }
            return a;
        }

        /// <summary>Yedek klasörlerinin açıldığı yer: diskin kökü ya da seçilen klasör (ör. E:\Gerber Yedekleri).</summary>
        public string YedekKoku(DiskBilgi d)
        {
            return HedefAltKlasor.Length == 0 ? d.Kok : Path.Combine(d.Kok, HedefAltKlasor);
        }

        static DateTime? TarihOku(string v)
        {
            DateTime t;
            if (DateTime.TryParseExact(v, ZamanBicimi, Inv, DateTimeStyles.None, out t)) return t;
            return null;
        }

        static string TarihYaz(DateTime? t)
        {
            return t.HasValue ? t.Value.ToString(ZamanBicimi, Inv) : "";
        }

        public void Kaydet()
        {
            lock (kilit)
            {
                try
                {
                    Directory.CreateDirectory(Klasor);
                    var sb = new StringBuilder();
                    sb.Append("# " + Program.Ad + " ayarları\r\n");
                    sb.Append("kaynak=").Append(Kaynak).Append("\r\n");
                    sb.Append("ek_klasorler=").Append(string.Join(";", EkKlasorler)).Append("\r\n");
                    sb.Append("disk_seri=").Append(DiskSeri.ToString("X8", Inv)).Append("\r\n");
                    sb.Append("disk_etiket=").Append(DiskEtiket).Append("\r\n");
                    sb.Append("hedef_klasor=").Append(HedefAltKlasor).Append("\r\n");
                    sb.Append("son_yedek=").Append(TarihYaz(SonYedek)).Append("\r\n");
                    sb.Append("son_yedek_klasor=").Append(SonYedekKlasor).Append("\r\n");
                    sb.Append("hatirlatma=").Append(TarihYaz(Hatirlatma)).Append("\r\n");
                    sb.Append("haftalik_gun=").Append(((int)HaftalikGun).ToString(Inv)).Append("\r\n");
                    sb.Append("haftalik_saat=").Append(HaftalikSaat.ToString(@"hh\:mm", Inv)).Append("\r\n");
                    sb.Append("golge=").Append(GolgeKimlik).Append("\r\n");
                    sb.Append("kurulu=").Append(Kurulu ? "1" : "0").Append("\r\n");
                    sb.Append("son_dosya_sayisi=").Append(SonDosyaSayisi.ToString(Inv)).Append("\r\n");
                    string gecici = Dosya + ".tmp";
                    File.WriteAllText(gecici, sb.ToString(), new UTF8Encoding(false));
                    if (File.Exists(Dosya))
                    {
                        try { File.Replace(gecici, Dosya, null); }
                        catch { File.Copy(gecici, Dosya, true); File.Delete(gecici); }
                    }
                    else File.Move(gecici, Dosya);
                }
                catch (Exception ex)
                {
                    Kayit.Yaz("Ayarlar kaydedilemedi: " + ex.Message);
                }
            }
        }
    }
}
