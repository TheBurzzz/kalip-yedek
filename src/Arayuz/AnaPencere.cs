using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Küçük ana pencere: son yedek, yedek diski, sonraki hatırlatma ve tek düğme.</summary>
    internal sealed class AnaPencere : Form
    {
        readonly Ayarlar ayar;
        readonly Kart bilgiKart, ilerlemeKart, sonucKart;
        readonly Label sonYedekDeger, diskDeger, sonrakiDeger;
        readonly Label ayarlarBag;
        readonly Label ilerlemeBaslik, ilerlemeSatir1, ilerlemeSatir2, ilerlemeSatir3;
        readonly IlerlemeCubugu cubuk;
        readonly DurumSimgesi sonucSimge;
        readonly Label sonucBaslik, sonucMetin;
        readonly YuvarlakDugme tekDugme, solDugme, sagDugme;
        readonly System.Windows.Forms.Timer ilerlemeSaati, diskSaati;

        enum Hal { Bilgi, DiskBekleniyor, Yedekleniyor, Sonuc }
        Hal hal = Hal.Bilgi;
        Motor motor;
        Mutex yedekKilidi;
        bool kapatIstendi;
        YedekSonucu sonSonuc;

        public bool YedekSuruyor { get { return motor != null; } }

        public AnaPencere(Ayarlar a)
        {
            ayar = a;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Kalıp Yedek";
            Icon = Tema.Simge;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Arka;
            Font = Tema.Yazi(9.75f);
            ClientSize = new Size(440, 318);

            var logo = new LogoKutusu { Bounds = new Rectangle(20, 18, 44, 44) };
            var baslik = new Label { AutoSize = true, Text = "Kalıp Yedek", Font = Tema.Kalin(15f), ForeColor = Tema.YaziRengi, BackColor = Tema.Arka, Location = new Point(74, 15) };
            var alt = new Label { AutoSize = true, Text = "Gerber kalıplarının haftalık yedeği", Font = Tema.Yazi(9f), ForeColor = Tema.Soluk, BackColor = Tema.Arka, Location = new Point(76, 45) };

            // --- bilgi kartı
            bilgiKart = new Kart { Bounds = new Rectangle(20, 80, 400, 134) };
            sonYedekDeger = Satir(bilgiKart, 0, "Son yedek");
            diskDeger = Satir(bilgiKart, 1, "Yedek diski");
            sonrakiDeger = Satir(bilgiKart, 2, "Sonraki");
            ayarlarBag = new Label
            {
                AutoSize = false, Bounds = new Rectangle(330, 20, 90, 24), TextAlign = ContentAlignment.MiddleRight,
                Text = "Ayarlar", Font = Tema.Yari(9.75f), ForeColor = Tema.Vurgu, BackColor = Tema.Arka, Cursor = Cursors.Hand
            };
            ayarlarBag.MouseEnter += delegate { ayarlarBag.ForeColor = Tema.VurguKoyu; ayarlarBag.Font = new Font(ayarlarBag.Font, FontStyle.Underline); };
            ayarlarBag.MouseLeave += delegate { ayarlarBag.ForeColor = Tema.Vurgu; ayarlarBag.Font = Tema.Yari(9.75f); };
            ayarlarBag.Click += delegate { AyarlariAc(0); };

            // --- ilerleme kartı
            ilerlemeKart = new Kart { Bounds = new Rectangle(20, 80, 400, 134), Visible = false };
            ilerlemeBaslik = new Label { AutoSize = true, Font = Tema.Kalin(11f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(18, 14) };
            cubuk = new IlerlemeCubugu { Bounds = new Rectangle(18, 46, 364, 10) };
            ilerlemeSatir1 = new Label { AutoSize = true, Font = Tema.Yazi(9.5f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(18, 66) };
            ilerlemeSatir2 = new Label { AutoSize = true, Font = Tema.Yazi(9.5f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(18, 87) };
            ilerlemeSatir3 = new Label { AutoSize = true, Font = Tema.Yazi(9f), ForeColor = Tema.Soluk, BackColor = Color.White, Location = new Point(18, 108) };
            ilerlemeKart.Controls.AddRange(new Control[] { ilerlemeBaslik, cubuk, ilerlemeSatir1, ilerlemeSatir2, ilerlemeSatir3 });

            // --- sonuç kartı
            sonucKart = new Kart { Bounds = new Rectangle(20, 80, 400, 134), Visible = false };
            sonucSimge = new DurumSimgesi { Bounds = new Rectangle(18, 16, 22, 22) };
            sonucBaslik = new Label { AutoSize = true, Font = Tema.Kalin(12f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(48, 14) };
            sonucMetin = new Label { AutoSize = false, Bounds = new Rectangle(18, 46, 368, 84), Font = Tema.Yazi(9.5f), ForeColor = Tema.YaziRengi, BackColor = Color.White };
            sonucKart.Controls.AddRange(new Control[] { sonucSimge, sonucBaslik, sonucMetin });

            // --- düğmeler
            tekDugme = new YuvarlakDugme { Bounds = new Rectangle(20, 230, 400, 46), Text = "Şimdi yedekle" };
            solDugme = new YuvarlakDugme { Bounds = new Rectangle(20, 230, 194, 46), Birincil = false, Visible = false };
            sagDugme = new YuvarlakDugme { Bounds = new Rectangle(226, 230, 194, 46), Visible = false };
            tekDugme.Click += delegate { TekDugmeTiklandi(); };
            solDugme.Click += delegate { SolDugmeTiklandi(); };
            sagDugme.Click += delegate { SagDugmeTiklandi(); };

            var imza = new Label
            {
                AutoSize = false, Bounds = new Rectangle(220, 292, 200, 18), TextAlign = ContentAlignment.MiddleRight,
                Text = "Created by Şamil Yeşil", Font = Tema.Yazi(8f), ForeColor = Tema.Silik, BackColor = Tema.Arka
            };

            Controls.AddRange(new Control[] { logo, baslik, alt, ayarlarBag, bilgiKart, ilerlemeKart, sonucKart, tekDugme, solDugme, sagDugme, imza });
            ResumeLayout(false);
            PerformLayout();

            ilerlemeSaati = new System.Windows.Forms.Timer { Interval = 250 };
            ilerlemeSaati.Tick += delegate { IlerlemeGuncelle(); };
            diskSaati = new System.Windows.Forms.Timer { Interval = 2000 };
            diskSaati.Tick += delegate { DiskSaatiTik(); };
            diskSaati.Start();
            Yenile();
        }

        Label Satir(Kart k, int i, string ad)
        {
            int y = 18 + i * 36;
            var l = new Label { AutoSize = true, Text = ad, Font = Tema.Yazi(9.5f), ForeColor = Tema.Soluk, BackColor = Color.White, Location = new Point(18, y + 1) };
            var d = new Label { AutoSize = true, Text = "", Font = Tema.Yari(10f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(122, y) };
            k.Controls.Add(l);
            k.Controls.Add(d);
            return d;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            OneGetir();
        }

        public void OneGetir()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Show();
            TopMost = true;
            Activate();
            TopMost = false;
        }

        // ------------------------------------------------------------------ durum
        public void Yenile()
        {
            DateTime simdi = DateTime.Now;
            Zaman.Durum durum = Zaman.Degerlendir(simdi, ayar.SonYedek, ayar.HaftalikGun, ayar.HaftalikSaat);
            if (ayar.SonYedek.HasValue)
            {
                sonYedekDeger.Text = Bicim.TarihSaat(ayar.SonYedek.Value) + "  (" + Bicim.Once(ayar.SonYedek.Value, simdi) + ")";
                sonYedekDeger.ForeColor = durum == Zaman.Durum.Gerekmez ? Tema.Basari : (durum == Zaman.Durum.Bekle ? Tema.YaziRengi : Tema.Uyari);
            }
            else
            {
                sonYedekDeger.Text = "Henüz yok";
                sonYedekDeger.ForeColor = Tema.Uyari;
            }
            DiskYazisi(DiskiBul());

            if (ayar.Hatirlatma.HasValue && ayar.Hatirlatma.Value > simdi)
            {
                sonrakiDeger.Text = Bicim.GunVeSaat(ayar.Hatirlatma.Value, simdi);
                sonrakiDeger.ForeColor = Tema.YaziRengi;
            }
            else if (durum == Zaman.Durum.Gerekmez || durum == Zaman.Durum.Bekle)
            {
                sonrakiDeger.Text = Bicim.GunVeSaat(Zaman.SonrakiVade(simdi, ayar.SonYedek, ayar.HaftalikGun, ayar.HaftalikSaat), simdi);
                sonrakiDeger.ForeColor = Tema.YaziRengi;
            }
            else
            {
                sonrakiDeger.Text = "Bu haftanın yedeği bekliyor";
                sonrakiDeger.ForeColor = Tema.Uyari;
            }
        }

        DiskBilgi DiskiBul()
        {
            DiskBilgi d = Diskler.SeriIleBul(ayar.DiskSeri);
            if (d == null && ayar.DiskSeri == 0)
            {
                d = Diskler.YedekDiskiAra();
                if (d != null)
                {
                    ayar.DiskSeri = d.Seri;
                    ayar.DiskEtiket = d.Etiket;
                    ayar.Kaydet();
                    Kayit.Yaz("Yedek diski bulundu: " + d.Ozet());
                }
            }
            return d;
        }

        void DiskYazisi(DiskBilgi d)
        {
            if (d != null)
            {
                string yer = ayar.HedefAltKlasor.Length > 0 ? ayar.YedekKoku(d) : d.Harf + " takılı";
                diskDeger.Text = yer + " · " + Bicim.Boyut(d.Bos) + " boş";
                diskDeger.ForeColor = Tema.YaziRengi;
            }
            else
            {
                diskDeger.Text = ayar.DiskSeri == 0 ? "Seçilmedi (Ayarlar)" : "Takılı değil";
                diskDeger.ForeColor = Tema.Uyari;
            }
        }

        void AyarlariAc(int sayfa)
        {
            if (motor != null || hal == Hal.DiskBekleniyor) return;
            using (var s = new SihirbazPencere(ayar, SihirbazPencere.Mod.Ayarlar, sayfa))
            {
                s.ShowDialog(this);
                if (!s.Onaylandi) return;
            }
            ayar.Kaydet();
            if (!Zamanlayici.KontrolGoreviKur(Kurulum.HedefExe, ayar.HaftalikGun, ayar.HaftalikSaat))
                MessageBox.Show(this, "Hatırlatma saati Windows'a kaydedilemedi. Ayrıntı: " + Kayit.Dosya, "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Yenile();
        }

        void DiskSaatiTik()
        {
            if (hal == Hal.Bilgi) DiskYazisi(DiskiBul());
            else if (hal == Hal.DiskBekleniyor)
            {
                DiskBilgi d = DiskiBul();
                if (d != null) Baslat(d);
            }
        }

        // ------------------------------------------------------------------ hâller
        void HalAyarla(Hal h)
        {
            hal = h;
            bilgiKart.Visible = h == Hal.Bilgi;
            ilerlemeKart.Visible = h == Hal.DiskBekleniyor || h == Hal.Yedekleniyor;
            sonucKart.Visible = h == Hal.Sonuc;
            bool iki = h == Hal.Sonuc;
            tekDugme.Visible = !iki;
            solDugme.Visible = iki;
            sagDugme.Visible = iki;
            switch (h)
            {
                case Hal.Bilgi:
                    tekDugme.Text = "Şimdi yedekle";
                    tekDugme.Birincil = true;
                    tekDugme.Enabled = true;
                    Yenile();
                    break;
                case Hal.DiskBekleniyor:
                    tekDugme.Text = "Vazgeç";
                    tekDugme.Birincil = false;
                    tekDugme.Enabled = true;
                    break;
                case Hal.Yedekleniyor:
                    tekDugme.Text = "Durdur";
                    tekDugme.Birincil = false;
                    tekDugme.Enabled = true;
                    break;
            }
        }

        void TekDugmeTiklandi()
        {
            switch (hal)
            {
                case Hal.Bilgi:
                    YedekBaslat();
                    break;
                case Hal.DiskBekleniyor:
                    HalAyarla(Hal.Bilgi);
                    break;
                case Hal.Yedekleniyor:
                    if (motor != null && MessageBox.Show(this, "Yedek durdurulsun mu? Yarım kalan klasör silinecek.", "Kalıp Yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        motor.Iptal();
                        tekDugme.Enabled = false;
                        tekDugme.Text = "Durduruluyor…";
                    }
                    break;
            }
        }

        void SolDugmeTiklandi()
        {
            if (sonSonuc == null) return;
            if (sonSonuc.Kaydedildi)
            {
                try { Process.Start("explorer.exe", "\"" + sonSonuc.KlasorYolu + "\""); } catch { }
            }
            else
            {
                try { if (File.Exists(Kayit.Dosya)) Process.Start("notepad.exe", "\"" + Kayit.Dosya + "\""); } catch { }
            }
        }

        void SagDugmeTiklandi()
        {
            if (sonSonuc != null && !sonSonuc.Kaydedildi && !sonSonuc.Iptal) { YedekBaslat(); return; }
            HalAyarla(Hal.Bilgi);
        }

        // ------------------------------------------------------------------ yedek
        public void YedekBaslat()
        {
            if (motor != null) return;
            DiskBilgi d = DiskiBul();
            if (d == null && ayar.DiskSeri == 0)
            {
                // yeni bilgisayarda yedek yeri henüz seçilmemiş: önce seçtir
                MessageBox.Show(this, "Yedeklerin alınacağı yer henüz seçilmedi. Şimdi seçelim.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                AyarlariAc(1);
                d = DiskiBul();
                if (d == null) return;
            }
            if (d == null)
            {
                HalAyarla(Hal.DiskBekleniyor);
                ilerlemeBaslik.Text = "Yedek diskini tak";
                cubuk.Visible = false;
                ilerlemeSatir1.Text = "Disk takılınca yedek kendiliğinden başlayacak.";
                ilerlemeSatir2.Text = ayar.DiskEtiket.Length > 0 ? "Beklenen disk: " + ayar.DiskEtiket : "";
                ilerlemeSatir3.Text = "";
                OneGetir();
                return;
            }
            Baslat(d);
        }

        void Baslat(DiskBilgi d)
        {
            if (motor != null) return;
            motor = new Motor(ayar);
            try { yedekKilidi = new Mutex(true, Program.YedekSuruyorAdi); } catch { yedekKilidi = null; }
            HalAyarla(Hal.Yedekleniyor);
            cubuk.Visible = true;
            cubuk.Deger = 0;
            IlerlemeGuncelle();
            ilerlemeSaati.Start();
            Motor m = motor;
            var is_ = new Thread(delegate ()
            {
                YedekSonucu s;
                try { s = m.Calistir(d); }
                catch (Exception ex) { s = new YedekSonucu { Hata = ex.Message }; Kayit.Yaz("Yedek hatası: " + ex); }
                SonucuKaydet(s);
                try { BeginInvoke(new Action(delegate { Bitti(s); })); } catch { }
            });
            is_.IsBackground = true;
            is_.Name = "Yedek";
            is_.Start();
        }

        void SonucuKaydet(YedekSonucu s)
        {
            if (!s.Kaydedildi) return;
            ayar.SonYedek = s.Zaman;
            ayar.SonYedekKlasor = s.KlasorAdi;
            ayar.SonDosyaSayisi = s.DosyaSayisi;
            ayar.Hatirlatma = null;
            ayar.Kaydet();
            Zamanlayici.HatirlatmaSil();
        }

        void Bitti(YedekSonucu s)
        {
            ilerlemeSaati.Stop();
            motor = null;
            if (yedekKilidi != null)
            {
                try { yedekKilidi.ReleaseMutex(); } catch { }
                yedekKilidi.Dispose();
                yedekKilidi = null;
            }
            sonSonuc = s;
            if (kapatIstendi) { Close(); return; }
            SonucGoster(s);
            OneGetir();
        }

        void SonucGoster(YedekSonucu s)
        {
            HalAyarla(Hal.Sonuc);
            string metin;
            if (s.Kaydedildi)
            {
                sonucSimge.Durum = s.Basarili ? DurumSimgesi.Tur.Tamam : DurumSimgesi.Tur.Uyari;
                sonucBaslik.Text = (s.Basarili ? "Yedek tamam" : "Yedek alındı, uyarı var") + " · " + s.KlasorAdi;
                sonucBaslik.ForeColor = s.Basarili ? Tema.Basari : Tema.Uyari;
                metin = "Kopyalanan " + Bicim.Sayi(s.Kopyalanan) + (s.Baglanan > 0 ? " · önceki yedekten " + Bicim.Sayi(s.Baglanan) : "") + "\n";
                if (s.Basarisiz > 0) metin += Bicim.Sayi(s.Basarisiz) + " dosya kopyalanamadı, sonraki yedekte tekrar denenecek.\n";
                else if (!s.KontrolTamam) metin += "Kontrolde " + Bicim.Sayi(s.KontrolHata) + " dosyada sorun çıktı (kayıt dosyasında).\n";
                else metin += "Kontrol edildi, eksik yok.\n";
                metin += "Süre " + Bicim.Sure(s.Sure) + (s.GolgeKullanildi ? "" : " · anlık fotoğraf alınamadı") + "\n";
                metin += "Diski çıkarabilirsin.";
                solDugme.Text = "Klasörü aç";
                sagDugme.Text = "Tamam";
            }
            else if (s.Iptal)
            {
                sonucSimge.Durum = DurumSimgesi.Tur.Uyari;
                sonucBaslik.Text = "Yedek durduruldu";
                sonucBaslik.ForeColor = Tema.Uyari;
                metin = "Yarım kalan klasör silindi. Eski yedeklerine dokunulmadı.";
                solDugme.Text = "Kayıt dosyası";
                sagDugme.Text = "Tamam";
            }
            else
            {
                sonucSimge.Durum = DurumSimgesi.Tur.Hata;
                sonucBaslik.Text = "Yedek alınamadı";
                sonucBaslik.ForeColor = Tema.Hata;
                metin = s.Hata + "\nEski yedeklerine dokunulmadı.";
                solDugme.Text = "Kayıt dosyası";
                sagDugme.Text = "Tekrar dene";
            }
            sonucMetin.Text = metin;
        }

        void IlerlemeGuncelle()
        {
            Motor m = motor;
            if (m == null) return;
            Ilerleme i = m.I;
            string asama = i.Asama;
            ilerlemeBaslik.Text = asama + "…";
            TimeSpan gecen = DateTime.Now - i.Baslangic;
            string kalan = "";
            float oran;
            if (asama == Asama.Yedekleniyor)
            {
                double toplam = i.KopyaToplam * 4.0 + i.BagToplam;
                double yapilan = i.KopyaYapilan * 4.0 + i.BagYapilan;
                double kesir = toplam > 0 ? yapilan / toplam : 1;
                oran = 0.10f + 0.78f * (float)kesir;
                ilerlemeSatir1.Text = "Yeni ve değişen dosyalar:  " + Bicim.Sayi(i.KopyaYapilan) + " / " + Bicim.Sayi(i.KopyaToplam);
                ilerlemeSatir2.Text = "Önceki yedekten bağlanan:  " + Bicim.Sayi(i.BagYapilan) + " / " + Bicim.Sayi(i.BagToplam);
                double isSn = (DateTime.Now - i.IsBaslangic).TotalSeconds;
                if (kesir > 0.03 && isSn > 5) kalan = " · kalan " + Bicim.Yaklasik(isSn / kesir * (1 - kesir) + 20);
            }
            else if (asama == Asama.Taraniyor)
            {
                int beklenen = Math.Max(ayar.SonDosyaSayisi, 1000);
                oran = 0.02f + 0.04f * Math.Min(1f, i.Taranan / (float)beklenen);
                ilerlemeSatir1.Text = "Taranan dosya:  " + Bicim.Sayi(i.Taranan);
                ilerlemeSatir2.Text = i.Golge ? "Anlık fotoğraf alındı, kalıp çizmeye devam edebilirsin." : "";
            }
            else if (asama == Asama.TemelOkunuyor)
            {
                int beklenen = Math.Max(i.DosyaToplam, 1000);
                oran = 0.06f + 0.04f * Math.Min(1f, i.TemelTaranan / (float)beklenen);
                ilerlemeSatir1.Text = i.TemelTaranan > 0 ? "Önceki yedekteki dosyalar:  " + Bicim.Sayi(i.TemelTaranan) : "Önceki yedeğin listesi okunuyor";
                ilerlemeSatir2.Text = "";
            }
            else if (asama == Asama.Kontrol)
            {
                int beklenen = Math.Max(i.DosyaToplam, 1);
                oran = 0.88f + 0.11f * Math.Min(1f, i.KontrolYapilan / (float)beklenen);
                ilerlemeSatir1.Text = "Kontrol edilen:  " + Bicim.Sayi(i.KontrolYapilan) + " / " + Bicim.Sayi(i.DosyaToplam);
                ilerlemeSatir2.Text = "";
            }
            else if (asama == Asama.Bitiriliyor)
            {
                oran = 0.99f;
                ilerlemeSatir1.Text = "Yedek klasörüne ad veriliyor";
                ilerlemeSatir2.Text = "";
            }
            else
            {
                oran = asama == Asama.Klasorler ? 0.10f : 0.01f;
                ilerlemeSatir1.Text = "";
                ilerlemeSatir2.Text = "";
            }
            cubuk.Deger = oran;
            ilerlemeSatir3.Text = "Geçen süre " + Bicim.Sure(gecen) + kalan;
        }

#if ONIZLEME
        public void Onizle(string mod)
        {
            diskSaati.Stop();
            switch (mod)
            {
                case "ilerleme":
                    HalAyarla(Hal.Yedekleniyor);
                    ilerlemeBaslik.Text = Asama.Yedekleniyor + "…";
                    cubuk.Deger = 0.46f;
                    ilerlemeSatir1.Text = "Yeni ve değişen dosyalar:  312 / 640";
                    ilerlemeSatir2.Text = "Önceki yedekten bağlanan:  45.000 / 103.536";
                    ilerlemeSatir3.Text = "Geçen süre 2 dk 31 sn · kalan ~3 dk";
                    break;
                case "disk":
                    HalAyarla(Hal.DiskBekleniyor);
                    ilerlemeBaslik.Text = "Yedek diskini tak";
                    cubuk.Visible = false;
                    ilerlemeSatir1.Text = "Disk takılınca yedek kendiliğinden başlayacak.";
                    ilerlemeSatir2.Text = "Beklenen disk: Yedek";
                    ilerlemeSatir3.Text = "";
                    break;
                case "sonuc":
                    SonucGoster(new YedekSonucu { KlasorAdi = "27.11.2026", KlasorYolu = @"E:\27.11.2026", Basarili = true, KontrolTamam = true, GolgeKullanildi = true, Kopyalanan = 640, Baglanan = 103536, DosyaSayisi = 104176, Sure = new TimeSpan(0, 4, 12) });
                    break;
                case "uyari":
                    SonucGoster(new YedekSonucu { KlasorAdi = "27.11.2026", KlasorYolu = @"E:\27.11.2026", Basarili = false, KontrolTamam = true, GolgeKullanildi = false, Kopyalanan = 637, Baglanan = 103536, Basarisiz = 3, DosyaSayisi = 104176, Sure = new TimeSpan(0, 5, 2) });
                    break;
                case "hata":
                    SonucGoster(new YedekSonucu { Hata = "Yedek diski çıkarıldı ya da bağlantısı koptu. Yedek tamamlanamadı." });
                    break;
            }
        }
#endif

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (motor != null && !kapatIstendi)
            {
                DialogResult c = MessageBox.Show(this, "Yedek henüz bitmedi.\n\nDurdurup kapatayım mı?", "Kalıp Yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                e.Cancel = true;
                if (c == DialogResult.Yes)
                {
                    kapatIstendi = true;
                    motor.Iptal();
                    tekDugme.Enabled = false;
                    tekDugme.Text = "Durduruluyor…";
                }
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ilerlemeSaati.Stop();
            diskSaati.Stop();
            base.OnFormClosed(e);
        }
    }
}
