using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace KalipYedek
{
    internal static class Kurulum
    {
        public static string HedefExe { get { return Path.Combine(Ayarlar.Klasor, "KalipYedek.exe"); } }

        public static string KisayolYolu
        {
            get { return Path.Combine(Masaustu, Program.Ad + ".lnk"); }
        }

        static string Masaustu { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }

        /// <summary>Programın eski adlarıyla kalmış kısayollar (ad değişince silinir).</summary>
        static readonly string[] EskiAdlar = { "Kalıp Yedek" };

        static IEnumerable<string> EskiKisayollar()
        {
            foreach (string ad in EskiAdlar)
            {
                string yol = Path.Combine(Masaustu, ad + ".lnk");
                if (!string.Equals(yol, KisayolYolu, StringComparison.OrdinalIgnoreCase)) yield return yol;
            }
        }

        /// <summary>Güncellemeden sonra: kısayol varsa (eski ya da yeni adla) yeni adla baştan oluşturur,
        /// eski adlı kısayolu siler ve Windows'a simgeleri yenilemesini söyler.</summary>
        public static void KisayolYenile(string exe)
        {
            bool vardi = File.Exists(KisayolYolu);
            foreach (string eski in EskiKisayollar())
            {
                if (!File.Exists(eski)) continue;
                vardi = true;
                try { File.Delete(eski); } catch (Exception ex) { Kayit.Yaz("Eski kısayol silinemedi: " + ex.Message); }
            }
            if (vardi)
            {
                try { KisayolOlustur(exe); }
                catch (Exception ex) { Kayit.Yaz("Kısayol oluşturulamadı: " + ex.Message); }
            }
            SimgeleriYenile(exe);
        }

        public static void EskiKisayollariSil()
        {
            foreach (string eski in EskiKisayollar())
                try { if (File.Exists(eski)) File.Delete(eski); } catch { }
        }

        /// <summary>Simge değişince masaüstü eski simgeyi göstermesin.</summary>
        public static void SimgeleriYenile(string exe)
        {
            try
            {
                Yerel.SHChangeNotify(Yerel.SHCNE_UPDATEITEM, Yerel.SHCNF_PATHW, exe, null);
                if (File.Exists(KisayolYolu)) Yerel.SHChangeNotify(Yerel.SHCNE_UPDATEITEM, Yerel.SHCNF_PATHW, KisayolYolu, null);
                Yerel.SHChangeNotify(Yerel.SHCNE_ASSOCCHANGED, 0, null, null);
            }
            catch { }
        }

        public static bool KuruluMu()
        {
            try { return File.Exists(HedefExe) && Ayarlar.Yukle().Kurulu; }
            catch { return false; }
        }

        /// <summary>Programı C:\KalipYedek'e koyar (açık eski sürüm varsa kapatır; yedek sürüyorsa durur).</summary>
        public static void ProgramiKoy(string kaynakExe)
        {
            Directory.CreateDirectory(Ayarlar.Klasor);
            if (string.Equals(Path.GetFullPath(kaynakExe), Path.GetFullPath(HedefExe), StringComparison.OrdinalIgnoreCase)) return;
            bool yedekSuruyor = false;
            try { using (Mutex.OpenExisting(Program.YedekSuruyorAdi)) yedekSuruyor = true; }
            catch { }
            if (yedekSuruyor) throw new Exception("Şu an yedek alınıyor. Yedek bitince kurulumu tekrar çalıştır.");
            int ben = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName("KalipYedek"))
            {
                try
                {
                    if (p.Id == ben) continue;
                    p.Kill();
                    p.WaitForExit(5000);
                }
                catch { }
                finally { p.Dispose(); }
            }
            Exception son = null;
            for (int i = 0; i < 5; i++)
            {
                try
                {
                    File.Copy(kaynakExe, HedefExe, true);
                    // internetten indirildiyse "indirilen dosya" işaretini kaldır (her açılışta uyarı çıkmasın)
                    Yerel.DeleteFileW(HedefExe + ":Zone.Identifier");
                    return;
                }
                catch (Exception ex) { son = ex; Thread.Sleep(600); }
            }
            throw new Exception("Program C:\\KalipYedek'e kopyalanamadı: " + (son != null ? son.Message : ""));
        }

        public static void KisayolOlustur(string exe)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            object kabuk = Activator.CreateInstance(t);
            try
            {
                object lnk = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, kabuk, new object[] { KisayolYolu });
                Type lt = lnk.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, lnk, new object[] { exe });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, lnk, new object[] { Path.GetDirectoryName(exe) });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, lnk, new object[] { exe + ",0" });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, lnk, new object[] { "Gerber kalıplarının haftalık yedeği" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, lnk, null);
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(lnk);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.FinalReleaseComObject(kabuk);
            }
        }

        public static void Kaldir()
        {
            Zamanlayici.HepsiniSil();
            try { if (File.Exists(KisayolYolu)) File.Delete(KisayolYolu); } catch { }
            foreach (string eski in EskiKisayollar())
                try { if (File.Exists(eski)) File.Delete(eski); } catch { }
            Ayarlar a = Ayarlar.Yukle();
            a.Kurulu = false;
            a.Kaydet();
            Kayit.Yaz(Program.Ad + " kaldırıldı (görevler ve kısayol silindi; yedeklere dokunulmadı).");
            MessageBox.Show(Program.Ad + " kaldırıldı. Yedeklerin olduğu gibi duruyor.", Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Kurulum dosyası iş bitince kendini siler (masaüstünde sadece programın kısayolu kalır).</summary>
        public static void KendiniSil(string exe)
        {
            try
            {
                var psi = new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 4 >nul & del /f /q \"" + exe + "\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);
            }
            catch { }
        }
    }

    /// <summary>Kurulum penceresi: programı yerine koyar, görevleri kurar, diski bulur, anlık fotoğrafı ve disk hızını dener.</summary>
    internal sealed class KurulumPencere : Form
    {
        readonly string kaynakExe;
        readonly AdimSatiri[] adimlar;
        readonly Label ozet;
        readonly YuvarlakDugme tamam;
        readonly Ayarlar ayar;
        bool basarili;

        static readonly string[] AdimAdlari =
        {
            "Program yerine koyuluyor",
            "Hatırlatmalar kuruluyor",
            "Masaüstü kısayolu",
            "Yedek diski",
            "Anlık fotoğraf denemesi",
            "Disk hızı ve tahmini süre"
        };

        /// <param name="a">Sihirbazda seçilen ayarlar; güncellemede null (diskteki ayarlar kullanılır).</param>
        public KurulumPencere(string exe, Ayarlar a = null)
        {
            kaynakExe = exe;
            ayar = a ?? Ayarlar.Yukle();
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = Program.Ad + " — Kurulum";
            Icon = Tema.Simge;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Tema.Arka;
            Font = Tema.Yazi(9.75f);
            ClientSize = new Size(480, 508);

            var logo = new LogoKutusu { Bounds = new Rectangle(24, 22, 44, 44) };
            var baslik = new Label { AutoSize = true, Text = Program.Ad + " kuruluyor", Font = Tema.Kalin(15f), ForeColor = Tema.YaziRengi, BackColor = Tema.Arka, Location = new Point(80, 19) };
            var alt = new Label { AutoSize = true, Text = "Bir iki dakika sürer, bu sırada çalışmaya devam edebilirsin.", Font = Tema.Yazi(9f), ForeColor = Tema.Soluk, BackColor = Tema.Arka, Location = new Point(82, 49) };
            var kart = new Kart { Bounds = new Rectangle(24, 86, 432, 340) };
            adimlar = new AdimSatiri[AdimAdlari.Length];
            for (int i = 0; i < AdimAdlari.Length; i++)
            {
                adimlar[i] = new AdimSatiri(AdimAdlari[i]) { Bounds = new Rectangle(16, 12 + i * 54, 406, 53) };
                kart.Controls.Add(adimlar[i]);
            }
            ozet = new Label { AutoSize = false, Bounds = new Rectangle(24, 438, 300, 50), TextAlign = ContentAlignment.MiddleLeft, Font = Tema.Yazi(9.5f), ForeColor = Tema.Soluk, BackColor = Tema.Arka, Text = "" };
            tamam = new YuvarlakDugme { Text = "Tamam", Bounds = new Rectangle(336, 442, 120, 44), Enabled = false };
            tamam.Click += delegate { Bitir(); };
            Controls.AddRange(new Control[] { logo, baslik, alt, kart, ozet, tamam });
            ResumeLayout(false);
            PerformLayout();
        }

        bool onizleme;

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            TopMost = true; Activate(); TopMost = false;
            if (onizleme) return;
            var t = new Thread(Calis) { IsBackground = true, Name = "Kurulum" };
            t.Start();
        }

#if ONIZLEME
        public void OnizlemeDoldur()
        {
            onizleme = true;
            adimlar[0].Durum(DurumSimgesi.Tur.Tamam, @"C:\KalipYedek");
            adimlar[1].Durum(DurumSimgesi.Tur.Tamam, "Cuma 11:58 ve kaçan yedek için açılışta.");
            adimlar[2].Durum(DurumSimgesi.Tur.Tamam, "Masaüstünde \"" + Program.Ad + "\"");
            adimlar[3].Durum(DurumSimgesi.Tur.Tamam, "E: Yedek · NTFS · 864 GB boş · son yedek 23.04.2026");
            adimlar[4].Durum(DurumSimgesi.Tur.Tamam, "Çalışıyor (3 sn). Yedek sürerken kalıp çizmeye devam edilebilir.");
            adimlar[5].Durum(DurumSimgesi.Tur.Calisiyor, "104.176 dosya (5,4 GB). İlk yedek ~12 dk, sonra her hafta ~5 dk sürer (tahmini).");
            ozet.Text = "Kurulum tamam. Tamam'a basınca program açılır.";
            tamam.Enabled = true;
        }
#endif

        void UI(Action a)
        {
            if (IsDisposed) return;
            try { BeginInvoke(a); } catch { }
        }

        void Adim(int i, DurumSimgesi.Tur t, string detay)
        {
            UI(delegate { adimlar[i].Durum(t, detay); });
        }

        void Calis()
        {
            Kayit.Yaz("=== Kurulum başladı (" + kaynakExe + "), sürüm " + Program.Surum);
            string hedef = Kurulum.HedefExe;
            bool hata = false;

            // 1) program
            Adim(0, DurumSimgesi.Tur.Calisiyor, "");
            try
            {
                Kurulum.ProgramiKoy(kaynakExe);
                Adim(0, DurumSimgesi.Tur.Tamam, Ayarlar.Klasor);
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Kurulum: " + ex.Message);
                Adim(0, DurumSimgesi.Tur.Hata, ex.Message);
                Bitti(false, "Kurulum tamamlanamadı.");
                return;
            }

            // 2) görevler
            Adim(1, DurumSimgesi.Tur.Calisiyor, "");
            bool g1 = Zamanlayici.KontrolGoreviKur(hedef, ayar.HaftalikGun, ayar.HaftalikSaat);
            bool g2 = Zamanlayici.AcGoreviKur(hedef);
            Zamanlayici.HatirlatmaSil();
            ayar.Hatirlatma = null;
            if (g1 && g2) Adim(1, DurumSimgesi.Tur.Tamam, "Her " + Bicim.GunAdi(ayar.HaftalikGun) + " " + ayar.HaftalikSaat.ToString(@"hh\:mm") + "; kaçan yedek için açılışta.");
            else
            {
                hata = true;
                Adim(1, DurumSimgesi.Tur.Hata, "Windows Görev Zamanlayıcı'ya eklenemedi (ayrıntı kayıt dosyasında).");
            }

            // 3) kısayol
            Adim(2, DurumSimgesi.Tur.Calisiyor, "");
            try
            {
                Kurulum.KisayolOlustur(hedef);
                Kurulum.EskiKisayollariSil();
                Kurulum.SimgeleriYenile(hedef);
                Adim(2, DurumSimgesi.Tur.Tamam, "Masaüstünde \"" + Program.Ad + "\"");
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Kısayol oluşturulamadı: " + ex);
                Adim(2, DurumSimgesi.Tur.Uyari, "Oluşturulamadı: " + ex.Message);
            }

            // 4) disk
            Adim(3, DurumSimgesi.Tur.Calisiyor, "Aranıyor…");
            DiskBilgi disk = null;
            try
            {
                disk = Diskler.SeriIleBul(ayar.DiskSeri);
                if (disk == null) disk = Diskler.YedekDiskiAra();
                if (disk != null)
                {
                    ayar.DiskSeri = disk.Seri;
                    ayar.DiskEtiket = disk.Etiket;
                    string kok = ayar.YedekKoku(disk);
                    try { Directory.CreateDirectory(kok); } catch { }
                    List<YedekKlasoru> yedekler = Diskler.Yedekler(kok);
                    if (yedekler.Count > 0 && (!ayar.SonYedek.HasValue || yedekler[0].Tarih > ayar.SonYedek.Value))
                    {
                        ayar.SonYedek = yedekler[0].Tarih;
                        ayar.SonYedekKlasor = yedekler[0].Ad;
                    }
                    string son = yedekler.Count > 0 ? " · son yedek " + yedekler[0].Ad : "";
                    string yer = ayar.HedefAltKlasor.Length > 0 ? kok + " · " : "";
                    Adim(3, disk.Ntfs ? DurumSimgesi.Tur.Tamam : DurumSimgesi.Tur.Uyari, yer + disk.Ozet() + son + (disk.Ntfs ? "" : " — NTFS değil, her seferinde tam kopya alınır"));
                    Kayit.Yaz("Yedek yeri: " + kok + " (" + disk.Ozet() + ")" + son);
                }
                else
                {
                    Adim(3, DurumSimgesi.Tur.Uyari, "Takılı değil. Yedeklerken takınca program kendisi bulur.");
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Disk aranamadı: " + ex);
                Adim(3, DurumSimgesi.Tur.Uyari, ex.Message);
            }
            ayar.Kurulu = !hata;
            ayar.Kaydet();

            // 5) anlık fotoğraf
            Adim(4, DurumSimgesi.Tur.Calisiyor, "");
            try
            {
                Stopwatch w = Stopwatch.StartNew();
                using (Golge g = Golge.Olustur(Path.GetPathRoot(ayar.Kaynak)))
                {
                    ayar.GolgeKimlik = g.Kimlik;
                    ayar.Kaydet();
                }
                ayar.GolgeKimlik = "";
                ayar.Kaydet();
                Adim(4, DurumSimgesi.Tur.Tamam, "Çalışıyor (" + Bicim.Sure(w.Elapsed) + "). Yedek sürerken kalıp çizmeye devam edilebilir.");
                Kayit.Yaz("Anlık fotoğraf denemesi tamam (" + Bicim.Sure(w.Elapsed) + ")");
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Anlık fotoğraf denemesi: " + ex);
                Adim(4, DurumSimgesi.Tur.Uyari, ex.Message + " Yedek yine alınır, ama yedek sürerken kalıp kaydetmeyin.");
            }

            // 6) hız ve tahmin
            string tahmin = "";
            Adim(5, DurumSimgesi.Tur.Calisiyor, "Kalıplar sayılıyor…");
            try
            {
                tahmin = HizOlc(disk);
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Hız ölçümü: " + ex);
                Adim(5, DurumSimgesi.Tur.Uyari, "Ölçülemedi: " + ex.Message);
            }

            Kayit.Yaz("=== Kurulum bitti" + (hata ? " (hatalı)" : ""));
            Bitti(!hata, hata ? "Kurulumda sorun çıktı. Ayrıntılar: " + Kayit.Dosya
                               : "Kurulum tamam. Tamam'a basınca program açılır.");
        }

        string HizOlc(DiskBilgi disk)
        {
            Stopwatch w = Stopwatch.StartNew();
            string kaynak = Path.GetFullPath(ayar.Kaynak).TrimEnd('\\');
            int son = 0;
            List<Girdi> liste = Tarayici.Tara(Yerel.Uzun(kaynak), null, delegate (int sayilan)
            {
                if (sayilan - son >= 4000) { son = sayilan; Adim(5, DurumSimgesi.Tur.Calisiyor, "Kalıplar sayılıyor… " + Bicim.Sayi(sayilan)); }
            });
            double taramaSn = w.Elapsed.TotalSeconds;
            var dosyalar = new List<Girdi>();
            long bayt = 0;
            foreach (Girdi g in liste) if (!g.Klasor) { dosyalar.Add(g); bayt += g.Boyut; }
            ayar.SonDosyaSayisi = dosyalar.Count;
            ayar.Kaydet();
            string sayim = Bicim.Sayi(dosyalar.Count) + " dosya (" + Bicim.Boyut(bayt) + ")";
            Kayit.Yaz("Kalıplar: " + sayim + ", tarama " + taramaSn.ToString("0.0") + " sn");
            if (disk == null || !disk.Ntfs)
            {
                Adim(5, DurumSimgesi.Tur.Uyari, sayim + ". Disk takılı olmadığı için hız ölçülemedi.");
                return "";
            }

            Adim(5, DurumSimgesi.Tur.Calisiyor, sayim + " · diske deneme yazılıyor…");
            string deneme = Path.Combine(ayar.YedekKoku(disk), "KalipYedek-deneme");
            string denemeUzun = Yerel.Uzun(deneme);
            double kopyaMs = 30, bagMs = 3;
            try
            {
                Tarayici.KlasoruSil(denemeUzun);
                Directory.CreateDirectory(deneme);
                var ornek = new List<Girdi>();
                foreach (Girdi g in dosyalar)
                {
                    if (g.Boyut > 0 && g.Boyut < 400 * 1024) ornek.Add(g);
                    if (ornek.Count >= 60) break;
                }
                Stopwatch k = Stopwatch.StartNew();
                int kopya = 0;
                for (int i = 0; i < ornek.Count; i++)
                    if (Yerel.CopyFileExW(Yerel.Uzun(Path.Combine(kaynak, ornek[i].Yol)), denemeUzun + "\\k" + i, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0)) kopya++;
                if (kopya > 0) kopyaMs = k.Elapsed.TotalMilliseconds / kopya;
                Stopwatch b = Stopwatch.StartNew();
                int bag = 0;
                for (int tur = 0; tur < 4; tur++)
                    for (int i = 0; i < kopya; i++)
                        if (Yerel.CreateHardLinkW(denemeUzun + "\\b" + tur + "_" + i, denemeUzun + "\\k" + i, IntPtr.Zero)) bag++;
                if (bag > 0) bagMs = b.Elapsed.TotalMilliseconds / bag;
                Kayit.Yaz("Hız: kopya " + kopyaMs.ToString("0.0") + " ms/dosya (" + kopya + "), bağlantı " + bagMs.ToString("0.00") + " ms/dosya (" + bag + ")");
                if (kopya > 0 && bag == 0) throw new Exception("Bu diskte sabit bağlantı yapılamıyor.");
            }
            finally
            {
                try { Tarayici.KlasoruSil(denemeUzun); } catch (Exception ex) { Kayit.Yaz("Deneme klasörü silinemedi: " + ex.Message); }
            }

            int n = dosyalar.Count;
            DateTime temelTarih = ayar.SonYedek ?? DateTime.MinValue;
            DateTime hafta = DateTime.Now.AddDays(-7);
            int degisenIlk = 0, degisenHafta = 0;
            foreach (Girdi g in dosyalar)
            {
                DateTime t = g.Zaman > 0 ? DateTime.FromFileTime(g.Zaman) : DateTime.MinValue;
                if (t >= temelTarih) degisenIlk++;
                if (t >= hafta) degisenHafta++;
            }
            if (!ayar.SonYedek.HasValue) degisenIlk = n;
            // tarama: kaynak + önceki yedek (ilk seferde diskten taranır) + kontrol taraması
            double ilkSn = taramaSn * 5 + (degisenIlk * kopyaMs + (n - degisenIlk) * bagMs) / 1000.0;
            double haftaSn = taramaSn * 3 + 5 + (degisenHafta * kopyaMs + (n - degisenHafta) * bagMs) / 1000.0;
            string sonuc = "İlk yedek " + Bicim.Yaklasik(ilkSn) + ", sonra her hafta " + Bicim.Yaklasik(haftaSn) + " sürer (tahmini).";
            Kayit.Yaz("Tahmin: ilk " + (int)ilkSn + " sn (" + degisenIlk + " kopya), haftalık " + (int)haftaSn + " sn (" + degisenHafta + " kopya)");
            Adim(5, DurumSimgesi.Tur.Tamam, sayim + ". " + sonuc);
            return sonuc;
        }

        void Bitti(bool tamamMi, string metin)
        {
            UI(delegate
            {
                basarili = tamamMi;
                ozet.Text = metin;
                ozet.ForeColor = tamamMi ? Tema.Soluk : Tema.Hata;
                tamam.Enabled = true;
                tamam.Text = tamamMi ? "Tamam" : "Kapat";
                tamam.Focus();
            });
        }

        void Bitir()
        {
            if (basarili)
            {
                try { Process.Start(new ProcessStartInfo(Kurulum.HedefExe, "/ac") { UseShellExecute = false, WorkingDirectory = Ayarlar.Klasor }); }
                catch (Exception ex) { Kayit.Yaz("Program açılamadı: " + ex.Message); }
                if (!string.Equals(Path.GetFullPath(kaynakExe), Path.GetFullPath(Kurulum.HedefExe), StringComparison.OrdinalIgnoreCase))
                    Kurulum.KendiniSil(kaynakExe);
            }
            Close();
        }
    }

    internal sealed class AdimSatiri : Panel
    {
        readonly DurumSimgesi simge;
        readonly Label ayrinti;

        public AdimSatiri(string baslik)
        {
            BackColor = Color.White;
            simge = new DurumSimgesi { Bounds = new Rectangle(0, 2, 18, 18) };
            var metin = new Label { AutoSize = true, Text = baslik, Font = Tema.Yari(10f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(28, 0) };
            ayrinti = new Label { AutoSize = false, Bounds = new Rectangle(29, 21, 374, 31), Text = "", Font = Tema.Yazi(8.75f), ForeColor = Tema.Soluk, BackColor = Color.White };
            Controls.AddRange(new Control[] { simge, metin, ayrinti });
        }

        public void Durum(DurumSimgesi.Tur t, string detay)
        {
            simge.Durum = t;
            ayrinti.Text = detay ?? "";
            ayrinti.ForeColor = t == DurumSimgesi.Tur.Hata ? Tema.Hata : (t == DurumSimgesi.Tur.Uyari ? Tema.Uyari : Tema.Soluk);
        }
    }
}
