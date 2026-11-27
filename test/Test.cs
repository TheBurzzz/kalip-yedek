using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KalipYedek;

static class Test
{
    static int hata = 0, say = 0;
    static void Esit<T>(T beklenen, T gercek, string ad)
    {
        say++;
        if (!EqualityComparer<T>.Default.Equals(beklenen, gercek)) { hata++; Console.WriteLine("HATA " + ad + ": beklenen " + beklenen + ", çıkan " + gercek); }
    }
    static DateTime T(int g, int a, int h, int dk) { return new DateTime(2026, a, g, h, dk, 0); }

    static void Main()
    {
        var cuma = DayOfWeek.Friday; var saat = new TimeSpan(11, 58, 0);
        Func<DateTime, DateTime?, Zaman.Durum> D = (s, y) => Zaman.Degerlendir(s, y, cuma, saat);
        // 25.11.2026 Çarşamba
        Esit(DayOfWeek.Wednesday, new DateTime(2026,11,25).DayOfWeek, "gün");
        Esit(Zaman.Durum.Kacti, D(T(25,11,16,0), new DateTime(2026,4,23)), "kurulum günü, son yedek nisan");
        Esit(Zaman.Durum.Gerekmez, D(T(26,11,9,0), T(25,11,16,30)), "çarşamba yedek, perşembe");
        Esit(Zaman.Durum.Gerekmez, D(T(27,11,11,58), T(25,11,16,30)), "çarşamba yedek, cuma 11:58 -> bu hafta yapıldı");
        Esit(Zaman.Durum.Bekle, D(T(27,11,9,0), T(20,11,12,5)), "cuma sabah, geçen cuma yapılmış");
        Esit(Zaman.Durum.Bekle, D(T(27,11,11,57), T(20,11,12,5)), "cuma 11:57");
        Esit(Zaman.Durum.Hatirlat, D(T(27,11,11,58), T(20,11,12,5)), "cuma 11:58");
        Esit(Zaman.Durum.Hatirlat, D(T(27,11,15,0), T(20,11,12,5)), "cuma öğleden sonra");
        Esit(Zaman.Durum.Kacti, D(T(28,11,10,0), T(20,11,12,5)), "cumartesi kaçmış");
        Esit(Zaman.Durum.Kacti, D(T(30,11,8,30), T(20,11,12,5)), "pazartesi kaçmış");
        Esit(Zaman.Durum.Bekle, D(T(30,11,8,30), T(27,11,12,10)), "pazartesi, cuma yapılmış");
        Esit(Zaman.Durum.Gerekmez, D(new DateTime(2026,12,4,11,58,0), T(30,11,13,0)), "pazartesi telafi -> cuma gerekmez");
        Esit(Zaman.Durum.Kacti, D(T(27,11,9,0), new DateTime(2026,4,23)), "cuma sabah ama geçen hafta da yok -> kaçan");
        Esit(Zaman.Durum.Kacti, D(T(25,11,16,0), null), "hiç yedek yok");
        Esit(new DateTime(2026,11,23), Zaman.HaftaBasi(T(29,11,23,59)), "pazar -> pazartesi başı");
        Esit(new DateTime(2026,11,23), Zaman.HaftaBasi(T(23,11,0,0)), "pazartesi kendisi");
        Esit(new DateTime(2026,11,27,11,58,0), Zaman.SonrakiVade(T(25,11,16,0), new DateTime(2026,4,23), cuma, saat), "sonraki vade");
        Esit(new DateTime(2026,12,4,11,58,0), Zaman.SonrakiVade(T(26,11,10,0), T(26,11,9,0), cuma, saat), "yapıldıysa gelecek hafta");
        Esit(new DateTime(2026,11,30), Zaman.SonrakiIsGunu(T(27,11,15,0)), "cuma -> pazartesi");
        Esit(new DateTime(2026,11,26), Zaman.SonrakiIsGunu(T(25,11,15,0)), "çarşamba -> perşembe");

        // E: diskindeki gerçek klasör adları
        string[] adlar = { "$RECYCLE.BIN","10,08,2021","13,01,2022","14,07,2021","14,09,2021","15,06,2022","15.01.2025","17.03.2023","17.12.2024","18,04,2022","18.05.2023","18.07.2025","19.03.2025","19.09.2025","2-12-2021","20.09.2022","21,10,2021","22,06,2021","22.08.2025","23,02,2022","23.04.2026","26,08,2021","26052021","30-12-2022","5,08,2022","6.12.2024","System Volume Information", "27.11.2026 - yedekleniyor", "27.11.2026 (2)", "KalipYedek-deneme" };
        var cozulen = new List<Tuple<string, DateTime, int>>();
        foreach (var a in adlar) { DateTime t; int s; if (YedekAdi.Coz(a, out t, out s)) cozulen.Add(Tuple.Create(a, t, s)); }
        Esit(26, cozulen.Count, "çözülen klasör sayısı (25 eski + 27.11.2026 (2))");
        var sirali = cozulen.OrderByDescending(x => x.Item2).ThenByDescending(x => x.Item3).ToList();
        Esit("27.11.2026 (2)", sirali[0].Item1, "en yeni");
        Esit("23.04.2026", sirali[1].Item1, "eski en yeni");
        Esit(new DateTime(2021,5,26), cozulen.First(x => x.Item1 == "26052021").Item2, "bitişik ad");
        Esit(new DateTime(2021,12,2), cozulen.First(x => x.Item1 == "2-12-2021").Item2, "tireli ad");
        Esit(new DateTime(2022,8,5), cozulen.First(x => x.Item1 == "5,08,2022").Item2, "virgüllü ad");
        Esit(2, cozulen.First(x => x.Item1 == "27.11.2026 (2)").Item3, "sıra no");
        Esit("27.11.2026", YedekAdi.Ad(new DateTime(2026,11,27,12,3,0)), "yeni ad biçimi");
        DateTime tt; int ss;
        Esit(false, YedekAdi.Coz("31.02.2026", out tt, out ss), "geçersiz tarih");

        // Liste gidiş-dönüş
        string dosya = Path.Combine(Path.GetTempPath(), "liste_test.txt");
        var girdiler = new List<Girdi> {
            new Girdi { Yol = "STRİK-23", Klasor = true },
            new Girdi { Yol = "STRİK-23\\data", Klasor = true },
            new Girdi { Yol = "STRİK-23\\data\\piece.ctl", Boyut = 121280, Zaman = 134087829700000000 },
            new Girdi { Yol = "STRİK-23\\data\\pieceaaa.pce", Boyut = 45627, Zaman = 133353578787350000 },
            new Girdi { Yol = "users.dat", Boyut = 90, Zaman = 132998623168290000 },
            new Girdi { Yol = "BOZUK\\x.pce", Boyut = 5, Zaman = 1 },
        };
        // sürüm 2: yollar tarihli klasöre göre
        var girdiler2 = girdiler.Select(g => new Girdi { Yol = "storage\\" + g.Yol, Boyut = g.Boyut, Zaman = g.Zaman, Klasor = g.Klasor }).ToList();
        girdiler2.Add(new Girdi { Yol = "bprmtbl", Klasor = true });
        girdiler2.Add(new Girdi { Yol = "bprmtbl\\P-BATCH.bpm", Boyut = 4096, Zaman = 5 });
        Liste.Yaz(dosya, @"C:\userroot\storage;C:\userroot\bprmtbl", girdiler2, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "storage\\bozuk\\X.PCE" });
        var oku = Liste.Oku(dosya);
        Esit(4, oku.Count, "listede 4 dosya (klasörler ve hariç olan yok)");
        Esit(121280L, oku["storage\\STRİK-23\\data\\piece.ctl"].Boyut, "Türkçe ad okundu");
        Esit(133353578787350000L, oku["STORAGE\\STRİK-23\\DATA\\PIECEAAA.PCE"].Zaman, "büyük/küçük harf duyarsız");
        Esit(4096L, oku["bprmtbl\\P-BATCH.bpm"].Boyut, "ayar klasörü dosyası");
        // sürüm 1 (25.11.2026 yedeğindeki eski liste): başına storage\ eklenmeli
        string eski = Path.Combine(Path.GetTempPath(), "liste_v1.txt");
        File.WriteAllText(eski, "KALIPYEDEK-LISTE 1\nkaynak\tC:\\userroot\\storage\nD\tSORGEN23\nF\t45627\t133353578787350000\tSORGEN23\\data\\pieceaaa.pce\nF\t90\t1\tusers.dat\n", new System.Text.UTF8Encoding(false));
        var okuEski = Liste.Oku(eski);
        Esit(2, okuEski.Count, "v1 dosya sayısı");
        Esit(true, okuEski.ContainsKey("storage\\SORGEN23\\data\\pieceaaa.pce"), "v1 yoluna storage eklendi");
        Esit(true, okuEski.ContainsKey("storage\\users.dat"), "v1 kök dosyası");
        Esit("storage\\users.dat", okuEski["STORAGE\\USERS.DAT"].Yol, "v1 Yol alanı da önekli");

        // Plan
        var temel = new Dictionary<string, Girdi>(StringComparer.OrdinalIgnoreCase) {
            { "A\\data\\a.pce", new Girdi { Yol = "A\\data\\a.pce", Boyut = 10, Zaman = 100 } },
            { "A\\data\\b.pce", new Girdi { Yol = "A\\data\\b.pce", Boyut = 10, Zaman = 100 } },
            { "A\\data\\c.pce", new Girdi { Yol = "A\\DATA\\c.pce", Boyut = 10, Zaman = 100 } },
        };
        var kaynak = new List<Girdi> {
            new Girdi { Yol = "A\\data\\a.pce", Boyut = 10, Zaman = 100 },   // aynı -> bağ
            new Girdi { Yol = "A\\data\\b.pce", Boyut = 10, Zaman = 200 },   // tarih değişmiş -> kopya
            new Girdi { Yol = "a\\data\\C.pce", Boyut = 10, Zaman = 100 },   // harf farkı -> bağ, temel yolu kullan
            new Girdi { Yol = "A\\data\\d.pce", Boyut = 7, Zaman = 300 },    // yeni -> kopya
            new Girdi { Yol = "A\\data\\e.pce", Boyut = 0, Zaman = 0 },      // yeni boş -> kopya
        };
        int bag, kopya; long kb;
        Planlayici.Planla(kaynak, temel, out bag, out kopya, out kb);
        Esit(2, bag, "bağlanacak"); Esit(3, kopya, "kopyalanacak"); Esit(17L, kb, "kopya bayt");
        Esit("A\\DATA\\c.pce", kaynak[2].TemelYol, "temel yolu");
        Esit(null, kaynak[1].TemelYol, "değişen kopya");
        Planlayici.Planla(kaynak, null, out bag, out kopya, out kb);
        Esit(0, bag, "temel yoksa bağ yok"); Esit(5, kopya, "temel yoksa hepsi kopya");

        Console.WriteLine(say + " kontrol, " + hata + " hata");
        Environment.Exit(hata == 0 ? 0 : 1);
    }
}
