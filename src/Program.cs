using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace KalipYedek
{
    internal static class Program
    {
        public const string Surum = "1.4.0";
        /// <summary>Programın görünen adı (pencere, kısayol, bildirim). Klasör ve görev adları değişmez.</summary>
        public const string Ad = "Kalıp Yedek";
        public const string TekKopyaAdi = "Local\\KalipYedek_Tek";
        public const string YedekSuruyorAdi = "Local\\KalipYedek_Yedekleniyor";

        [STAThread]
        static int Main(string[] args)
        {
            string komut = args.Length > 0 ? args[0].Trim().TrimStart('/', '-').ToLowerInvariant() : "";
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate (object s, ThreadExceptionEventArgs e) { BeklenmedikHata(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate (object s, UnhandledExceptionEventArgs e) { BeklenmedikHata(e.ExceptionObject as Exception); };

#if ONIZLEME
            if (komut == "onizleme") { Onizleme.Goster(args.Length > 1 ? args[1] : "ana"); return 0; }
#endif
            try
            {
                string buExe = Path.GetFullPath(Application.ExecutablePath);
                bool kuruluKopya = string.Equals(buExe, Path.GetFullPath(Kurulum.HedefExe), StringComparison.OrdinalIgnoreCase);
                bool yonetici = YoneticiMi();

                if (komut == "kaldir")
                {
                    if (!yonetici) { Yukselt(buExe, "/kaldir"); return 0; }
                    Kurulum.Kaldir();
                    return 0;
                }

                // Program içinden güncelleme: indirilen yeni sürüm kendini yerine koyar.
                if (komut == "guncelle")
                {
                    if (!yonetici) { Yukselt(buExe, string.Join(" ", args)); return 0; }
                    int eskiPid;
                    int.TryParse(args.Length > 1 ? args[1] : "0", out eskiPid);
                    return Guncelleme.Uygula(eskiPid);
                }

                // İlk çalıştırma (masaüstündeki kurulum dosyası) ya da kurulum eksik: kur.
                if (!kuruluKopya || !Kurulum.KuruluMu())
                {
                    if (!yonetici) { Yukselt(buExe, "/kur"); return 0; }
                    Ayarlar a = Ayarlar.Yukle();
                    // Yeni bilgisayar (ayar dosyası yok): önce sihirbaz sorar — neyi, nereye, ne zaman.
                    // Güncellemede ayarlar korunur, sihirbaz çıkmaz (sonradan Ayarlar'dan değiştirilebilir).
                    if (!File.Exists(Ayarlar.Dosya))
                    {
                        var sihirbaz = new SihirbazPencere(a, SihirbazPencere.Mod.Kurulum);
                        Application.Run(sihirbaz);
                        if (!sihirbaz.Onaylandi) return 0;
                    }
                    Application.Run(new KurulumPencere(buExe, a));
                    return 0;
                }

                // Masaüstü kısayolundan açıldı (komutsuz): her seferinde izin sormamak için görev üzerinden yönetici olarak aç.
                // Görevin kendisi komutla (/ac, /kontrol...) başlatır; o yüzden komutlu çalıştırmada tekrar görev çağrılmaz (döngü olmaz).
                if (!yonetici && komut.Length == 0)
                {
                    try { Yerel.AllowSetForegroundWindow(-1); } catch { }
                    if (Zamanlayici.Calistir(Zamanlayici.AcGorevi)) return 0;
                    Yukselt(buExe, "/ac");
                    return 0;
                }
                if (!yonetici) Kayit.Yaz("Uyarı: yönetici izni olmadan çalışıyor (" + komut + "); anlık fotoğraf alınamayabilir.");

                Mutex tek = null;
                bool ilk;
                try { tek = new Mutex(true, TekKopyaAdi, out ilk); }
                catch (UnauthorizedAccessException) { ilk = false; }
                try
                {
                    if (!ilk)
                    {
                        Ipc.Gonder(komut.Length == 0 ? "ac" : komut);
                        return 0;
                    }
                    var baglam = new Baglam();
                    if (baglam.Baslat(komut)) Application.Run(baglam);
                }
                finally
                {
                    if (tek != null) tek.Dispose();
                }
                return 0;
            }
            catch (Exception ex)
            {
                BeklenmedikHata(ex);
                return 1;
            }
        }

        public static bool YoneticiMi()
        {
            try
            {
                using (WindowsIdentity k = WindowsIdentity.GetCurrent())
                    return new WindowsPrincipal(k).IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }

        public static void Yukselt(string exe, string arguman)
        {
            try
            {
                Process.Start(new ProcessStartInfo(exe, arguman) { UseShellExecute = true, Verb = "runas", WorkingDirectory = Path.GetDirectoryName(exe) });
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    MessageBox.Show("Programın çalışması için Windows'un sorduğu izne \"Evet\" demen gerekiyor.", Ad, MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    BeklenmedikHata(ex);
            }
        }

        static int hataAcik;

        public static void BeklenmedikHata(Exception ex)
        {
            Kayit.Yaz("BEKLENMEDİK HATA: " + ex);
            if (Interlocked.Exchange(ref hataAcik, 1) == 1) return;
            try
            {
                MessageBox.Show("Beklenmedik bir hata oldu:\n\n" + (ex != null ? ex.Message : "?") + "\n\nAyrıntı: " + Kayit.Dosya, Ad, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref hataAcik, 0);
            }
        }
    }
}
