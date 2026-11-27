using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace KalipYedek
{
    /// <summary>Taranan bir dosya ya da klasör. Yol, kaynak klasöre göre göreli (ör. "DEER-LAU\data\piece.ctl").</summary>
    internal sealed class Girdi
    {
        public string Yol;
        public long Boyut;
        /// <summary>Son değişiklik zamanı (FILETIME, UTC).</summary>
        public long Zaman;
        public bool Klasor;
        /// <summary>Önceki yedekte aynısı varsa onun göreli yolu (sabit bağlantı yapılır); yoksa null (kopyalanır).</summary>
        public string TemelYol;
    }

    /// <summary>Her yedeğin içine yazılan dosya listesi. Bir sonraki yedek, değişmeyenleri bu listeden bulur.</summary>
    internal static class Liste
    {
        public const string DosyaAdi = "KalipYedek-liste.txt";
        /// <summary>Sürüm 1: yollar storage klasörüne göre. Sürüm 2: yollar tarihli yedek klasörüne göre ("storage\...", "bprmtbl\...").</summary>
        const string Baslik1 = "KALIPYEDEK-LISTE 1";
        const string Baslik2 = "KALIPYEDEK-LISTE 2";

        /// <summary>Yollar tarihli yedek klasörüne göre yazılır (sürüm 2).</summary>
        public static void Yaz(string dosya, string kaynak, IEnumerable<Girdi> girdiler, ICollection<string> haric)
        {
            using (var w = new StreamWriter(dosya, false, new UTF8Encoding(false), 1 << 16))
            {
                w.Write(Baslik2); w.Write('\n');
                w.Write("kaynak\t"); w.Write(kaynak); w.Write('\n');
                foreach (Girdi g in girdiler)
                {
                    if (g.Klasor)
                    {
                        w.Write("D\t"); w.Write(g.Yol); w.Write('\n');
                    }
                    else
                    {
                        if (haric != null && haric.Contains(g.Yol)) continue;
                        w.Write("F\t");
                        w.Write(g.Boyut.ToString(CultureInfo.InvariantCulture)); w.Write('\t');
                        w.Write(g.Zaman.ToString(CultureInfo.InvariantCulture)); w.Write('\t');
                        w.Write(g.Yol); w.Write('\n');
                    }
                }
            }
        }

        /// <summary>Listedeki dosyaları (klasörler hariç) okur. Yollar her zaman tarihli yedek klasörüne göre döner
        /// (eski sürüm 1 listelerinin başına "storage\" eklenir).</summary>
        public static Dictionary<string, Girdi> Oku(string dosya)
        {
            var d = new Dictionary<string, Girdi>(StringComparer.OrdinalIgnoreCase);
            using (var r = new StreamReader(dosya, new UTF8Encoding(false), false, 1 << 16))
            {
                string s = r.ReadLine();
                string onEk;
                if (s == Baslik2) onEk = "";
                else if (s == Baslik1) onEk = "storage\\";
                else throw new InvalidDataException("Liste dosyası tanınmadı.");
                while ((s = r.ReadLine()) != null)
                {
                    if (s.Length < 3 || s[0] != 'F' || s[1] != '\t') continue;
                    int a = s.IndexOf('\t', 2);
                    int b = a < 0 ? -1 : s.IndexOf('\t', a + 1);
                    if (b < 0) continue;
                    long boyut, zaman;
                    if (!long.TryParse(s.Substring(2, a - 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out boyut)) continue;
                    if (!long.TryParse(s.Substring(a + 1, b - a - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out zaman)) continue;
                    string yol = s.Substring(b + 1);
                    if (yol.Length == 0) continue;
                    yol = onEk + yol;
                    d[yol] = new Girdi { Yol = yol, Boyut = boyut, Zaman = zaman };
                }
            }
            return d;
        }
    }

    /// <summary>Hangi dosya kopyalanacak, hangisi önceki yedekten bağlanacak.</summary>
    internal static class Planlayici
    {
        public static void Planla(List<Girdi> dosyalar, Dictionary<string, Girdi> temel, out int bag, out int kopya, out long kopyaBayt)
        {
            bag = 0; kopya = 0; kopyaBayt = 0;
            foreach (Girdi g in dosyalar)
            {
                Girdi t;
                if (temel != null && temel.TryGetValue(g.Yol, out t) && t.Boyut == g.Boyut && t.Zaman == g.Zaman)
                {
                    g.TemelYol = t.Yol;
                    bag++;
                }
                else
                {
                    g.TemelYol = null;
                    kopya++;
                    kopyaBayt += g.Boyut;
                }
            }
        }
    }
}
