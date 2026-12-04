#if ONIZLEME
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Yalnız geliştirme: pencereleri sahte verilerle gösterir (gerçek programa girmez).</summary>
    internal static class Onizleme
    {
        public static void Goster(string mod)
        {
            var simdi = DateTime.Now;
            Diskler.Sahte = new List<DiskBilgi> { new DiskBilgi { Kok = @"E:\", Seri = 0x1234ABCD, Etiket = "Yedek", DosyaSistemi = "NTFS", Bos = 864L * 1024 * 1024 * 1024, Toplam = 931L * 1024 * 1024 * 1024 } };
            var a = new Ayarlar { DiskSeri = 0x1234ABCD, DiskEtiket = "Yedek", SonYedek = new DateTime(2026, 4, 23), SonYedekKlasor = "23.04.2026", SonDosyaSayisi = 104176 };
            Form f;
            switch (mod)
            {
                case "soru-hatirlat": a.SonYedek = simdi.AddDays(-7); f = new SoruPencere(a, SoruPencere.Tur.Hatirlat); break;
                case "soru-kacti": f = new SoruPencere(a, SoruPencere.Tur.Kacti); break;
                case "soru-kacti-disksiz": Diskler.Sahte = new List<DiskBilgi>(); f = new SoruPencere(a, SoruPencere.Tur.Kacti); break;
                case "soru-disksiz":
                case "soru-takildi":
                case "takildi":
                    {
                        // disk önce yok; "takildi" modlarında 2 sn sonra takılmış gibi olur
                        List<DiskBilgi> disk = Diskler.Sahte;
                        Diskler.Sahte = new List<DiskBilgi>();
                        a.SonYedek = simdi.AddDays(-7);
                        if (mod == "takildi") { var ap = new AnaPencere(a); ap.Onizle(mod); f = ap; }
                        else f = new SoruPencere(a, SoruPencere.Tur.Hatirlat);
                        if (mod != "soru-disksiz")
                        {
                            var t = new Timer { Interval = 2000 };
                            t.Tick += delegate { t.Stop(); Diskler.Sahte = disk; };
                            t.Start();
                        }
                        break;
                    }
                case "kurulum": f = new KurulumPencere("x", a); ((KurulumPencere)f).OnizlemeDoldur(); break;
                case "sihirbaz1":
                case "sihirbaz2":
                case "sihirbaz3":
                    a.EkKlasorler = new List<string> { @"C:\userroot\bprmtbl", @"C:\userroot\system", @"C:\userroot\csvtools", @"C:\userroot\batch" };
                    a.Kaynak = @"C:\userroot\storage";
                    f = new SihirbazPencere(a, SihirbazPencere.Mod.Kurulum, mod[8] - '1');
                    break;
                case "ana2":
                    a.SonYedek = new DateTime(2026, 11, 25, 17, 52, 0);
                    a.SonYedekKlasor = "25.11.2026";
                    f = new AnaPencere(a);
                    break;
                default:
                    var p = new AnaPencere(a);
                    p.Onizle(mod);
                    f = p;
                    break;
            }
            Application.Run(f);
        }
    }
}
#endif
