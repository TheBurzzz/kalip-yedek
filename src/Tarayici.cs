using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace KalipYedek
{
    /// <summary>Klasör ağacını Windows API ile hızlı tarar; kendi geçici klasörlerimizi siler.</summary>
    internal static class Tarayici
    {
        /// <param name="kok">\\?\ önekli tam yol (sonunda \ olmadan).</param>
        public static List<Girdi> Tara(string kok, Func<bool> iptalMi, Action<int> sayac)
        {
            var sonuc = new List<Girdi>(131072);
            var yigin = new Stack<string>();
            yigin.Push("");
            int dosyaSay = 0;
            while (yigin.Count > 0)
            {
                if (iptalMi != null && iptalMi()) throw new OperationCanceledException();
                string goreli = yigin.Pop();
                string klasor = goreli.Length == 0 ? kok : kok + "\\" + goreli;
                Yerel.BULMA v;
                IntPtr h = Yerel.FindFirstFileExW(klasor + "\\*", Yerel.FindExInfoBasic, out v, Yerel.FindExSearchNameMatch, IntPtr.Zero, Yerel.FIND_FIRST_EX_LARGE_FETCH);
                if (h == Yerel.GECERSIZ)
                {
                    int hata = Marshal.GetLastWin32Error();
                    if (hata == Yerel.ERROR_FILE_NOT_FOUND) continue;
                    throw new IOException("Klasör okunamadı: " + klasor + " (" + Bicim.Hata(hata) + ")");
                }
                try
                {
                    do
                    {
                        string ad = v.Ad;
                        if (ad == "." || ad == "..") continue;
                        string g = goreli.Length == 0 ? ad : goreli + "\\" + ad;
                        if ((v.Ozellik & Yerel.FILE_ATTRIBUTE_DIRECTORY) != 0)
                        {
                            sonuc.Add(new Girdi { Yol = g, Klasor = true });
                            if ((v.Ozellik & Yerel.FILE_ATTRIBUTE_REPARSE_POINT) == 0) yigin.Push(g);
                        }
                        else
                        {
                            sonuc.Add(new Girdi { Yol = g, Boyut = ((long)v.BoyutYuksek << 32) | v.BoyutDusuk, Zaman = v.Yazma.Deger });
                            dosyaSay++;
                            if (sayac != null && (dosyaSay & 255) == 0) sayac(dosyaSay);
                        }
                    } while (Yerel.FindNextFileW(h, out v));
                }
                finally
                {
                    Yerel.FindClose(h);
                }
            }
            if (sayac != null) sayac(dosyaSay);
            return sonuc;
        }

        /// <summary>Klasörü içindekilerle birlikte siler (yalnız programın kendi geçici klasörleri için kullanılır).</summary>
        public static void KlasoruSil(string kok)
        {
            if (Yerel.GetFileAttributesW(kok) == Yerel.GECERSIZ_OZELLIK) return;
            var klasorler = new List<string>();
            var yigin = new Stack<string>();
            yigin.Push(kok);
            while (yigin.Count > 0)
            {
                string k = yigin.Pop();
                klasorler.Add(k);
                Yerel.BULMA v;
                IntPtr h = Yerel.FindFirstFileExW(k + "\\*", Yerel.FindExInfoBasic, out v, Yerel.FindExSearchNameMatch, IntPtr.Zero, Yerel.FIND_FIRST_EX_LARGE_FETCH);
                if (h == Yerel.GECERSIZ) continue;
                try
                {
                    do
                    {
                        if (v.Ad == "." || v.Ad == "..") continue;
                        string yol = k + "\\" + v.Ad;
                        if ((v.Ozellik & Yerel.FILE_ATTRIBUTE_DIRECTORY) != 0)
                        {
                            if ((v.Ozellik & Yerel.FILE_ATTRIBUTE_REPARSE_POINT) != 0) Yerel.RemoveDirectoryW(yol);
                            else yigin.Push(yol);
                        }
                        else if (!Yerel.DeleteFileW(yol))
                        {
                            Yerel.SetFileAttributesW(yol, Yerel.FILE_ATTRIBUTE_NORMAL);
                            Yerel.DeleteFileW(yol);
                        }
                    } while (Yerel.FindNextFileW(h, out v));
                }
                finally
                {
                    Yerel.FindClose(h);
                }
            }
            for (int i = klasorler.Count - 1; i >= 0; i--) Yerel.RemoveDirectoryW(klasorler[i]);
            if (Yerel.GetFileAttributesW(kok) != Yerel.GECERSIZ_OZELLIK) throw new IOException("Klasör tamamen silinemedi: " + kok);
        }
    }
}
