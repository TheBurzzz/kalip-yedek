using System;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Hangi pencerenin ne zaman açılacağına karar verir. Hiç pencere kalmayınca program kapanır.</summary>
    internal sealed class Baglam : ApplicationContext
    {
        readonly Ayarlar ayar = Ayarlar.Yukle();
        readonly Control cagri = new Control();
        AnaPencere ana;
        SoruPencere soru;

        bool PencereVar
        {
            get { return (ana != null && !ana.IsDisposed) || (soru != null && !soru.IsDisposed); }
        }

        /// <summary>Komutu işler; açık pencere varsa true döner (mesaj döngüsü başlatılmalı).</summary>
        public bool Baslat(string komut)
        {
            IntPtr h = cagri.Handle;  // BeginInvoke için
            if (ayar.GolgeKimlik.Length > 0)
            {
                Kayit.Yaz("Önceden kalmış anlık fotoğraf siliniyor: " + ayar.GolgeKimlik);
                Golge.Sil(ayar.GolgeKimlik);
                ayar.GolgeKimlik = "";
                ayar.Kaydet();
            }
            Ipc.Dinle(delegate (string k)
            {
                try { cagri.BeginInvoke(new Action(delegate { Isle(k); })); } catch { }
            });
            Isle(komut);
            return PencereVar;
        }

        void Isle(string komut)
        {
            try
            {
                switch (komut)
                {
                    case "kontrol":
                        Kontrol(false);
                        break;
                    case "hatirlat":
                        Kontrol(true);
                        break;
                    case "yedekle":
                        AnaGoster();
                        ana.YedekBaslat();
                        break;
                    case "guncellendi":
                        Guncelleme.SonraTemizle();
                        AnaGoster();
                        ana.GuncellendiGoster();
                        break;
                    default:
                        AnaGoster();
                        break;
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Komut işlenemedi (" + komut + "): " + ex);
            }
            if (Application.MessageLoop && !PencereVar) ExitThread();
        }

        void Kontrol(bool hatirlatmaGorevinden)
        {
            if (ana != null && !ana.IsDisposed && ana.YedekSuruyor) return;
            DateTime simdi = DateTime.Now;
            Zaman.Durum d = Zaman.Degerlendir(simdi, ayar.SonYedek, ayar.HaftalikGun, ayar.HaftalikSaat);
            DateTime? h = ayar.Hatirlatma;
            Kayit.Yaz((hatirlatmaGorevinden ? "Hatırlatma" : "Kontrol") + ": " + d + (h.HasValue ? " (seçilen saat " + h.Value.ToString("dd.MM HH:mm") + ")" : ""));

            if (d == Zaman.Durum.Gerekmez || d == Zaman.Durum.Bekle)
            {
                if (d == Zaman.Durum.Gerekmez && h.HasValue)
                {
                    ayar.Hatirlatma = null;
                    ayar.Kaydet();
                    Zamanlayici.HatirlatmaSil();
                }
                return;
            }

            if (hatirlatmaGorevinden)
            {
                ayar.Hatirlatma = null;
                ayar.Kaydet();
                bool eskiGunden = h.HasValue && h.Value.Date < simdi.Date;
                SoruGoster(eskiGunden ? SoruPencere.Tur.Kacti : SoruPencere.Tur.Hatirlat);
                return;
            }

            // Bugün için saat seçilmişse onun görevi gelecek; tekrar sorma.
            if (h.HasValue && h.Value.Date == simdi.Date && h.Value > simdi.AddMinutes(-3)) return;
            SoruGoster(d == Zaman.Durum.Hatirlat ? SoruPencere.Tur.Hatirlat : SoruPencere.Tur.Kacti);
        }

        void SoruGoster(SoruPencere.Tur tur)
        {
            if (soru != null && !soru.IsDisposed)
            {
                soru.OneGetir();
                return;
            }
            soru = new SoruPencere(ayar, tur);
            soru.Secildi += Secildi;
            soru.FormClosed += delegate
            {
                soru = null;
                if (Application.MessageLoop && !PencereVar) ExitThread();
            };
            soru.Show();
        }

        void Secildi(SoruPencere.Secim s)
        {
            if (s.Simdi)
            {
                Kayit.Yaz("Seçim: şimdi yedekle");
                AnaGoster();
                ana.YedekBaslat();
                return;
            }
            if (s.Zaman.HasValue)
            {
                ayar.Hatirlatma = s.Zaman;
                ayar.Kaydet();
                bool ok = Zamanlayici.HatirlatmaKur(Kurulum.HedefExe, s.Zaman.Value);
                Kayit.Yaz("Seçim: " + s.Zaman.Value.ToString("dd.MM.yyyy HH:mm") + " hatırlat" + (ok ? "" : " (görev kurulamadı!)"));
                if (ana != null && !ana.IsDisposed) ana.Yenile();
            }
        }

        void AnaGoster()
        {
            if (ana == null || ana.IsDisposed)
            {
                ana = new AnaPencere(ayar);
                ana.FormClosed += delegate
                {
                    ana = null;
                    if (Application.MessageLoop && !PencereVar) ExitThread();
                };
                ana.Show();
            }
            else
            {
                ana.Yenile();
                ana.OneGetir();
            }
        }
    }
}
