using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace KalipYedek
{
    /// <summary>Windows Görev Zamanlayıcı görevleri. Program kapalıyken de Windows onu zamanında açar.</summary>
    internal static class Zamanlayici
    {
        public const string Klasor = "KalipYedek";
        /// <summary>Bilgisayar açılınca ve hafta içi her gün 11:58'de "yedek zamanı geldi mi" diye bakar.</summary>
        public const string KontrolGorevi = Klasor + "\\Kontrol";
        /// <summary>Masaüstü kısayolu bunu çalıştırır: pencere her seferinde izin sormadan açılır.</summary>
        public const string AcGorevi = Klasor + "\\Ac";
        /// <summary>Seçilen saatte tek seferlik hatırlatma.</summary>
        public const string HatirlatGorevi = Klasor + "\\Hatirlat";

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static string Kullanici()
        {
            using (WindowsIdentity k = WindowsIdentity.GetCurrent()) return k.Name;
        }

        static string X(string s) { return SecurityElement.Escape(s); }

        static string Tarih(DateTime t) { return t.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss", Inv); }

        static string GorevXml(string aciklama, string tetikleyiciler, string exe, string arguman, string coklu)
        {
            string k = X(Kullanici());
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n");
            sb.Append("<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\r\n");
            sb.Append("  <RegistrationInfo>\r\n");
            sb.Append("    <Author>" + Program.Ad + "</Author>\r\n");
            sb.Append("    <Description>").Append(X(aciklama)).Append("</Description>\r\n");
            sb.Append("  </RegistrationInfo>\r\n");
            sb.Append("  <Triggers>").Append(tetikleyiciler.Replace("{KULLANICI}", k)).Append("</Triggers>\r\n");
            sb.Append("  <Principals>\r\n");
            sb.Append("    <Principal id=\"Author\">\r\n");
            sb.Append("      <UserId>").Append(k).Append("</UserId>\r\n");
            sb.Append("      <LogonType>InteractiveToken</LogonType>\r\n");
            sb.Append("      <RunLevel>HighestAvailable</RunLevel>\r\n");
            sb.Append("    </Principal>\r\n");
            sb.Append("  </Principals>\r\n");
            sb.Append("  <Settings>\r\n");
            sb.Append("    <MultipleInstancesPolicy>").Append(coklu).Append("</MultipleInstancesPolicy>\r\n");
            sb.Append("    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>\r\n");
            sb.Append("    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>\r\n");
            sb.Append("    <AllowHardTerminate>true</AllowHardTerminate>\r\n");
            sb.Append("    <StartWhenAvailable>true</StartWhenAvailable>\r\n");
            sb.Append("    <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>\r\n");
            sb.Append("    <IdleSettings>\r\n");
            sb.Append("      <StopOnIdleEnd>false</StopOnIdleEnd>\r\n");
            sb.Append("      <RestartOnIdle>false</RestartOnIdle>\r\n");
            sb.Append("    </IdleSettings>\r\n");
            sb.Append("    <AllowStartOnDemand>true</AllowStartOnDemand>\r\n");
            sb.Append("    <Enabled>true</Enabled>\r\n");
            sb.Append("    <Hidden>false</Hidden>\r\n");
            sb.Append("    <RunOnlyIfIdle>false</RunOnlyIfIdle>\r\n");
            sb.Append("    <WakeToRun>false</WakeToRun>\r\n");
            sb.Append("    <ExecutionTimeLimit>PT0S</ExecutionTimeLimit>\r\n");
            sb.Append("    <Priority>5</Priority>\r\n");
            sb.Append("  </Settings>\r\n");
            sb.Append("  <Actions Context=\"Author\">\r\n");
            sb.Append("    <Exec>\r\n");
            sb.Append("      <Command>").Append(X(exe)).Append("</Command>\r\n");
            if (!string.IsNullOrEmpty(arguman)) sb.Append("      <Arguments>").Append(X(arguman)).Append("</Arguments>\r\n");
            sb.Append("      <WorkingDirectory>").Append(X(Path.GetDirectoryName(exe))).Append("</WorkingDirectory>\r\n");
            sb.Append("    </Exec>\r\n");
            sb.Append("  </Actions>\r\n");
            sb.Append("</Task>\r\n");
            return sb.ToString();
        }

        /// <summary>Her gün seçilen saatte ve bilgisayar açılınca bakar; asıl karar (o günün yedek günü mü, kaçan yedek var mı) programda.</summary>
        public static bool KontrolGoreviKur(string exe, DayOfWeek gun, TimeSpan saat)
        {
            DateTime bas = DateTime.Today.Add(saat);
            if (bas <= DateTime.Now) bas = bas.AddDays(1);
            string tet =
                "\r\n    <LogonTrigger>\r\n      <Enabled>true</Enabled>\r\n      <UserId>{KULLANICI}</UserId>\r\n      <Delay>PT1M</Delay>\r\n    </LogonTrigger>" +
                "\r\n    <CalendarTrigger>\r\n      <StartBoundary>" + Tarih(bas) + "</StartBoundary>\r\n      <Enabled>true</Enabled>\r\n" +
                "      <ScheduleByDay>\r\n        <DaysInterval>1</DaysInterval>\r\n      </ScheduleByDay>\r\n    </CalendarTrigger>\r\n  ";
            string aciklama = Program.Ad + ": her " + Bicim.GunAdi(gun) + " " + saat.ToString(@"hh\:mm", Inv) + "'de yedek hatırlatır; yedek kaçarsa bilgisayar açılınca sorar.";
            return Kaydet(KontrolGorevi, GorevXml(aciklama, tet, exe, "/kontrol", "IgnoreNew"));
        }

        public static bool AcGoreviKur(string exe)
        {
            return Kaydet(AcGorevi, GorevXml(Program.Ad + " penceresini her seferinde izin sormadan açar (masaüstü kısayolu kullanır).", "", exe, "/ac", "Parallel"));
        }

        public static bool HatirlatmaKur(string exe, DateTime zaman)
        {
            string tet = "\r\n    <TimeTrigger>\r\n      <StartBoundary>" + Tarih(zaman) + "</StartBoundary>\r\n      <Enabled>true</Enabled>\r\n    </TimeTrigger>\r\n  ";
            return Kaydet(HatirlatGorevi, GorevXml(Program.Ad + ": seçtiğin saatte yedek hatırlatması.", tet, exe, "/hatirlat", "IgnoreNew"));
        }

        public static void HatirlatmaSil()
        {
            string c;
            if (Schtasks("/query /tn \"" + HatirlatGorevi + "\"", out c) == 0) Schtasks("/delete /tn \"" + HatirlatGorevi + "\" /f", out c);
        }

        public static bool Calistir(string gorev)
        {
            string c;
            return Schtasks("/run /tn \"" + gorev + "\"", out c) == 0;
        }

        public static bool VarMi(string gorev)
        {
            string c;
            return Schtasks("/query /tn \"" + gorev + "\"", out c) == 0;
        }

        public static void HepsiniSil()
        {
            string c;
            foreach (string g in new[] { KontrolGorevi, AcGorevi, HatirlatGorevi })
                if (Schtasks("/query /tn \"" + g + "\"", out c) == 0) Schtasks("/delete /tn \"" + g + "\" /f", out c);
        }

        static bool Kaydet(string gorev, string xml)
        {
            string dosya = Path.Combine(Ayarlar.Klasor, "gorev.xml");
            try
            {
                Directory.CreateDirectory(Ayarlar.Klasor);
                File.WriteAllText(dosya, xml, Encoding.Unicode);
                string cikti;
                int kod = Schtasks("/create /tn \"" + gorev + "\" /xml \"" + dosya + "\" /f", out cikti);
                if (kod != 0) Kayit.Yaz("Görev kurulamadı (" + gorev + ", kod " + kod + "): " + cikti);
                return kod == 0;
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Görev kurulamadı (" + gorev + "): " + ex.Message);
                return false;
            }
            finally
            {
                try { File.Delete(dosya); } catch { }
            }
        }

        static int Schtasks(string arguman, out string cikti)
        {
            cikti = "";
            try
            {
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguman)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    p.WaitForExit(30000);
                    cikti = (o + " " + e).Trim();
                    return p.HasExited ? p.ExitCode : -1;
                }
            }
            catch (Exception ex)
            {
                cikti = ex.Message;
                return -1;
            }
        }
    }
}
