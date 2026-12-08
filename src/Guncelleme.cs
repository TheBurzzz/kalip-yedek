using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace KalipYedek
{
    internal sealed class GuncellemeBilgisi
    {
        public string Surum = "";
        public long Boyut;
        public string Sha256 = "";
        public string Notlar = "";
    }

    /// <summary>Program içinden güncelleme: GitHub'daki surum.txt'ye bakar, yeni sürüm varsa exe'yi indirir,
    /// doğrular (boyut + SHA-256) ve kendini değiştirip yeniden açar. Kurulum dosyası gerekmez.</summary>
    internal static class Guncelleme
    {
        const string Depo = "https://raw.githubusercontent.com/TheBurzzz/kalip-yedek/main/";
        const string SurumAdresi = Depo + "surum.txt";
        const string ExeAdresi = Depo + "KalipYedek-Kurulum.exe";

        public static string Klasor { get { return Path.Combine(Ayarlar.Klasor, "guncelleme"); } }

        sealed class ZamanliIstemci : WebClient
        {
            readonly int sure;
            public ZamanliIstemci(int ms) { sure = ms; }
            protected override WebRequest GetWebRequest(Uri adres)
            {
                WebRequest r = base.GetWebRequest(adres);
                r.Timeout = sure;
                var h = r as HttpWebRequest;
                if (h != null) { h.ReadWriteTimeout = sure; h.UserAgent = "KalipYedek/" + Program.Surum; }
                return r;
            }
        }

        static void Hazirla()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        /// <summary>Daha yeni sürüm varsa bilgisini, yoksa (ya da internet yoksa) null döner.</summary>
        public static GuncellemeBilgisi Kontrol()
        {
            try
            {
                Hazirla();
                string metin;
                using (var w = new ZamanliIstemci(10000))
                {
                    w.Encoding = Encoding.UTF8;
                    metin = w.DownloadString(SurumAdresi + "?t=" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
                }
                var b = new GuncellemeBilgisi();
                foreach (string ham in metin.Split('\n'))
                {
                    string satir = ham.Trim().TrimStart('\uFEFF');
                    int i = satir.IndexOf('=');
                    if (i <= 0) continue;
                    string k = satir.Substring(0, i).Trim(), v = satir.Substring(i + 1).Trim();
                    if (k == "surum") b.Surum = v;
                    else if (k == "boyut") long.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out b.Boyut);
                    else if (k == "sha256") b.Sha256 = v.ToLowerInvariant();
                    else if (k == "notlar") b.Notlar = v;
                }
                Version yeni, simdiki;
                if (!Version.TryParse(b.Surum, out yeni) || !Version.TryParse(Program.Surum, out simdiki)) return null;
                if (yeni <= simdiki || b.Sha256.Length != 64) return null;
                Kayit.Yaz("Yeni sürüm var: " + b.Surum + (b.Notlar.Length > 0 ? " (" + b.Notlar + ")" : ""));
                return b;
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Güncelleme kontrol edilemedi: " + ex.Message);
                return null;
            }
        }

        /// <summary>Yeni exe'yi indirir ve doğrular; doğrulanmış dosyanın yolunu döner.</summary>
        public static string Indir(GuncellemeBilgisi b)
        {
            Hazirla();
            Directory.CreateDirectory(Klasor);
            string yol = Path.Combine(Klasor, "KalipYedek-" + b.Surum + ".exe");
            if (File.Exists(yol)) File.Delete(yol);
            using (var w = new ZamanliIstemci(60000))
                w.DownloadFile(ExeAdresi + "?t=" + DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture), yol);
            long boyut = new FileInfo(yol).Length;
            string ozet = Ozet(yol);
            if ((b.Boyut > 0 && boyut != b.Boyut) || ozet != b.Sha256)
            {
                try { File.Delete(yol); } catch { }
                throw new Exception("İndirilen dosya doğrulanamadı (yarım inmiş olabilir). Birazdan tekrar dene.");
            }
            Yerel.DeleteFileW(yol + ":Zone.Identifier");
            Kayit.Yaz("Güncelleme indirildi ve doğrulandı: " + b.Surum);
            return yol;
        }

        static string Ozet(string yol)
        {
            using (var s = SHA256.Create())
            using (FileStream f = File.OpenRead(yol))
            {
                var sb = new StringBuilder();
                foreach (byte x in s.ComputeHash(f)) sb.Append(x.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        /// <summary>İndirilen yeni sürüm "/guncelle eskiPid" ile çalışır: eski pencerenin kapanmasını bekler,
        /// kendini C:\KalipYedek'e koyar, Windows görevlerini yeniler ve programı yeniden açar.</summary>
        public static int Uygula(int eskiPid)
        {
            Kayit.Yaz("=== Güncelleme uygulanıyor: " + Program.Surum);
            try
            {
                if (eskiPid > 0)
                {
                    try { using (Process p = Process.GetProcessById(eskiPid)) p.WaitForExit(20000); }
                    catch { }
                }
                YeriniAl(Path.GetFullPath(Application.ExecutablePath), Kurulum.HedefExe);
                Yerel.DeleteFileW(Kurulum.HedefExe + ":Zone.Identifier");
                Ayarlar a = Ayarlar.Yukle();
                Zamanlayici.KontrolGoreviKur(Kurulum.HedefExe, a.HaftalikGun, a.HaftalikSaat);
                Zamanlayici.AcGoreviKur(Kurulum.HedefExe);
                Kurulum.KisayolYenile(Kurulum.HedefExe);
                Kayit.Yaz("Güncellendi: " + Program.Surum);
                Process.Start(new ProcessStartInfo(Kurulum.HedefExe, "/guncellendi") { UseShellExecute = false, WorkingDirectory = Ayarlar.Klasor });
                return 0;
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Güncelleme uygulanamadı: " + ex);
                MessageBox.Show("Güncelleme tamamlanamadı:\n\n" + ex.Message + "\n\nProgram eski sürümüyle açılacak.", Program.Ad, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                try { Process.Start(new ProcessStartInfo(Kurulum.HedefExe, "/ac") { UseShellExecute = false, WorkingDirectory = Ayarlar.Klasor }); } catch { }
                return 1;
            }
        }

        /// <summary>Yeni exe'yi C:\KalipYedek'e koyar. Eski exe hâlâ açıksa (üzerine yazılamaz)
        /// adını değiştirir — çalışan dosyanın adı değiştirilebilir — ve yenisini koyar.</summary>
        static void YeriniAl(string kaynak, string hedef)
        {
            Exception son = null;
            for (int i = 0; i < 12; i++)
            {
                try { File.Copy(kaynak, hedef, true); return; }
                catch (Exception ex) { son = ex; Thread.Sleep(500); }
            }
            string eski = hedef + ".eski";
            try { if (File.Exists(eski)) File.Delete(eski); }
            catch { eski = hedef + "." + DateTime.Now.Ticks.ToString(CultureInfo.InvariantCulture) + ".eski"; }
            File.Move(hedef, eski);
            try
            {
                File.Copy(kaynak, hedef, true);
                Kayit.Yaz("Eski program dosyası açıktı; adı değiştirildi, yenisi kondu.");
            }
            catch (Exception ex)
            {
                try { File.Move(eski, hedef); } catch { }
                throw new Exception("Program dosyası değiştirilemedi: " + ex.Message + (son != null ? " / " + son.Message : ""));
            }
        }

        /// <summary>Güncellemeden kalan dosyaları (indirilen exe, eski exe) birkaç saniye sonra siler.</summary>
        public static void SonraTemizle()
        {
            var t = new Thread(delegate ()
            {
                Thread.Sleep(5000);
                try
                {
                    if (Directory.Exists(Klasor))
                        foreach (string f in Directory.GetFiles(Klasor))
                            try { File.Delete(f); } catch { }
                    foreach (string f in Directory.GetFiles(Ayarlar.Klasor, "*.eski"))
                        try { File.Delete(f); } catch { }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Name = "GuncellemeTemizle";
            t.Start();
        }
    }
}
