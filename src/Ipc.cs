using System;
using System.IO;
using System.Threading;

namespace KalipYedek
{
    /// <summary>Program zaten açıkken gelen ikinci çalıştırma, isteğini açık olana iletir ve kapanır.</summary>
    internal static class Ipc
    {
        const string OlayAdi = "Local\\KalipYedek_Komut";
        static string Dosya { get { return Path.Combine(Ayarlar.Klasor, "komut.txt"); } }

        public static void Gonder(string komut)
        {
            try
            {
                File.WriteAllText(Dosya, komut);
                using (EventWaitHandle e = EventWaitHandle.OpenExisting(OlayAdi)) e.Set();
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Açık pencereye iletilemedi: " + ex.Message);
            }
        }

        public static void Dinle(Action<string> isle)
        {
            var olay = new EventWaitHandle(false, EventResetMode.AutoReset, OlayAdi);
            var t = new Thread(delegate ()
            {
                while (true)
                {
                    olay.WaitOne();
                    string k = "";
                    try { k = File.ReadAllText(Dosya).Trim(); } catch { }
                    try { isle(k); } catch { }
                }
            });
            t.IsBackground = true;
            t.Name = "Komut";
            t.Start();
        }
    }
}
