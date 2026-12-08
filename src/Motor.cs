using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace KalipYedek
{
    internal static class Asama
    {
        public const string Hazirlaniyor = "Hazırlanıyor";
        public const string EskiSiliniyor = "Yarım kalmış eski deneme siliniyor";
        public const string Fotograf = "Anlık fotoğraf alınıyor";
        public const string Taraniyor = "Kalıplar taranıyor";
        public const string TemelOkunuyor = "Önceki yedek okunuyor";
        public const string Klasorler = "Klasörler hazırlanıyor";
        public const string Yedekleniyor = "Yedekleniyor";
        public const string Kontrol = "Kontrol ediliyor";
        public const string Bitiriliyor = "Bitiriliyor";
        public const string Siliniyor = "Yarım kalan klasör siliniyor";
    }

    /// <summary>Arayüzün okuduğu canlı ilerleme bilgisi (tek iş parçacığı yazar).</summary>
    internal sealed class Ilerleme
    {
        public volatile string Asama = KalipYedek.Asama.Hazirlaniyor;
        public volatile int Taranan, TemelTaranan, DosyaToplam;
        public volatile int KopyaToplam, KopyaYapilan, BagToplam, BagYapilan, KontrolYapilan;
        public readonly DateTime Baslangic = DateTime.Now;
        public DateTime IsBaslangic;
        public volatile bool Golge;
    }

    internal sealed class YedekSonucu
    {
        public bool Basarili, Iptal, KontrolTamam, GolgeKullanildi;
        public string Hata = "", GolgeHata = "", TemelAdi = "", KlasorAdi = "", KlasorYolu = "";
        public int DosyaSayisi, Kopyalanan, Baglanan, BagHatasi, Basarisiz, KontrolHata;
        public long ToplamBayt, KopyalananBayt;
        public TimeSpan Sure;
        public DateTime Zaman;
        public List<string> BasarisizListe = new List<string>();
        public bool Kaydedildi { get { return KlasorAdi.Length > 0; } }
    }

    internal sealed class YedekHatasi : Exception
    {
        public YedekHatasi(string m) : base(m) { }
    }

    /// <summary>Yedeği alan motor: anlık fotoğraf → tarama → değişmeyenleri bağla, değişenleri kopyala → kontrol.</summary>
    internal sealed class Motor
    {
        readonly Ayarlar ayar;
        public readonly Ilerleme I = new Ilerleme();
        volatile bool iptal;

        public Motor(Ayarlar a) { ayar = a; }

        public void Iptal() { iptal = true; }
        bool IptalMi() { return iptal; }

        public YedekSonucu Calistir(DiskBilgi disk)
        {
            var s = new YedekSonucu { Zaman = DateTime.Now };
            Stopwatch sure = Stopwatch.StartNew();
            Golge golge = null;
            string gecici = null;
            bool tamamlandi = false;
            Yerel.SetThreadExecutionState(Yerel.ES_CONTINUOUS | Yerel.ES_SYSTEM_REQUIRED);
            Kayit.Yaz("=== Yedek başladı. Kaynak: " + ayar.Kaynak + "  Hedef: " + ayar.YedekKoku(disk) + "  Disk: " + disk.Ozet());
            try
            {
                I.Asama = Asama.Hazirlaniyor;
                string kaynak = Path.GetFullPath(ayar.Kaynak).TrimEnd('\\');
                if (!Directory.Exists(kaynak)) throw new YedekHatasi("Kalıp klasörü bulunamadı: " + kaynak);
                if (!Directory.Exists(disk.Kok)) throw new YedekHatasi("Yedek diski bulunamadı.");
                string kok = ayar.YedekKoku(disk);
                if (!Directory.Exists(kok))
                {
                    try { Directory.CreateDirectory(kok); Kayit.Yaz("Yedek klasörü oluşturuldu: " + kok); }
                    catch (Exception ex) { throw new YedekHatasi("Yedek klasörü oluşturulamadı: " + kok + " (" + ex.Message + ")"); }
                }
                if (!disk.Ntfs) Kayit.Yaz("Disk NTFS değil (" + disk.DosyaSistemi + "): sabit bağlantı yapılamaz, her şey kopyalanacak.");

                EskiGecicileriSil(kok);

                YedekKlasoru temel = disk.Ntfs ? Diskler.TemelBul(kok, ayar.SonYedekKlasor) : null;
                string ad = YeniAd(kok, s.Zaman);
                gecici = Path.Combine(kok, ad + YedekAdi.GeciciEk);

                // Yedeklenecek klasörler: kalıplar (storage) + Gerber ayar klasörleri. Yedekte hepsi kendi adıyla yan yana durur.
                var kaynaklar = new List<KeyValuePair<string, string>>();
                kaynaklar.Add(new KeyValuePair<string, string>("storage", kaynak));
                foreach (string ek in ayar.EkKlasorler)
                {
                    string tam;
                    try { tam = Path.GetFullPath(ek).TrimEnd('\\'); }
                    catch { Kayit.Yaz("Ayar klasörü yolu geçersiz, atlandı: " + ek); continue; }
                    string adi = Path.GetFileName(tam);
                    bool ayni = string.IsNullOrEmpty(adi);
                    foreach (KeyValuePair<string, string> k in kaynaklar)
                        if (string.Equals(k.Key, adi, StringComparison.OrdinalIgnoreCase)) ayni = true;
                    if (ayni) { Kayit.Yaz("Ayar klasörü adı çakışıyor, atlandı: " + ek); continue; }
                    if (!Directory.Exists(tam)) { Kayit.Yaz("Ayar klasörü bulunamadı, atlandı: " + tam); continue; }
                    kaynaklar.Add(new KeyValuePair<string, string>(adi, tam));
                }

                // 1) Anlık fotoğraf
                I.Asama = Asama.Fotograf;
                string birim = Path.GetPathRoot(kaynak);
                try
                {
                    if (ayar.GolgeKimlik.Length > 0) { Golge.Sil(ayar.GolgeKimlik); ayar.GolgeKimlik = ""; }
                    golge = Golge.Olustur(birim);
                    ayar.GolgeKimlik = golge.Kimlik;
                    ayar.Kaydet();
                    s.GolgeKullanildi = true;
                    I.Golge = true;
                    Kayit.Yaz("Anlık fotoğraf alındı: " + golge.Aygit);
                }
                catch (Exception ex)
                {
                    s.GolgeHata = ex.Message;
                    Kayit.Yaz("Anlık fotoğraf alınamadı, doğrudan kopyalanacak: " + ex.Message);
                    if (golge != null) { golge.Dispose(); golge = null; }
                }
                var kokler = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, string> k in kaynaklar)
                {
                    string r = Path.GetPathRoot(k.Value);
                    kokler[k.Key] = golge != null && string.Equals(r, birim, StringComparison.OrdinalIgnoreCase)
                        ? golge.Aygit + "\\" + k.Value.Substring(r.Length).TrimStart('\\')
                        : Yerel.Uzun(k.Value);
                }

                // 2) Tarama
                I.Asama = Asama.Taraniyor;
                Stopwatch t1 = Stopwatch.StartNew();
                var liste = new List<Girdi>(131072);
                int oncekiSayi = 0;
                foreach (KeyValuePair<string, string> k in kaynaklar)
                {
                    liste.Add(new Girdi { Yol = k.Key, Klasor = true });
                    int taban = oncekiSayi;
                    int dSay = 0;
                    long dBayt = 0;
                    foreach (Girdi g in Tarayici.Tara(kokler[k.Key], IptalMi, delegate (int n) { I.Taranan = taban + n; }))
                    {
                        g.Yol = k.Key + "\\" + g.Yol;
                        liste.Add(g);
                        if (!g.Klasor) { dSay++; dBayt += g.Boyut; }
                    }
                    oncekiSayi += dSay;
                    if (k.Key != "storage") Kayit.Yaz("Ayar klasörü " + k.Value + ": " + dSay + " dosya, " + Bicim.Boyut(dBayt));
                    else if (dSay == 0) throw new YedekHatasi("Kalıp klasöründe hiç dosya bulunamadı: " + kaynak);
                }
                var dosyalar = new List<Girdi>(liste.Count);
                var klasorler = new List<Girdi>();
                foreach (Girdi g in liste) (g.Klasor ? klasorler : dosyalar).Add(g);
                s.DosyaSayisi = dosyalar.Count;
                foreach (Girdi g in dosyalar) s.ToplamBayt += g.Boyut;
                I.DosyaToplam = dosyalar.Count;
                Kayit.Yaz("Tarama: " + dosyalar.Count + " dosya, " + klasorler.Count + " klasör, " + Bicim.Boyut(s.ToplamBayt) + " (" + Sn(t1) + ")");

                // 3) Önceki yedek (yollar tarihli klasöre göre: "storage\...", "bprmtbl\...")
                Dictionary<string, Girdi> temelDizin = null;
                string temelKok = null;
                if (temel != null)
                {
                    I.Asama = Asama.TemelOkunuyor;
                    Stopwatch t2 = Stopwatch.StartNew();
                    temelKok = Yerel.Uzun(temel.Yol);
                    string listeDosyasi = Path.Combine(temel.Yol, Liste.DosyaAdi);
                    if (File.Exists(listeDosyasi))
                    {
                        try { temelDizin = Liste.Oku(listeDosyasi); }
                        catch (Exception ex) { Kayit.Yaz("Önceki yedeğin listesi okunamadı, klasör taranacak: " + ex.Message); }
                    }
                    if (temelDizin == null)
                    {
                        temelDizin = new Dictionary<string, Girdi>(StringComparer.OrdinalIgnoreCase);
                        foreach (KeyValuePair<string, string> k in kaynaklar)
                        {
                            string alt = Path.Combine(temel.Yol, k.Key);
                            if (!Directory.Exists(alt)) continue;
                            string onEk = k.Key + "\\";
                            foreach (Girdi g in Tarayici.Tara(Yerel.Uzun(alt), IptalMi, delegate (int n) { I.TemelTaranan = n; }))
                            {
                                if (g.Klasor) continue;
                                g.Yol = onEk + g.Yol;
                                temelDizin[g.Yol] = g;
                            }
                        }
                    }
                    s.TemelAdi = temel.Ad;
                    Kayit.Yaz("Önceki yedek: " + temel.Ad + " (" + temelDizin.Count + " dosya, " + (temel.Listeli ? "listeden" : "taranarak") + ", " + Sn(t2) + ")");
                }

                // 4) Plan ve yer kontrolü
                int bagSay, kopyaSay;
                long kopyaBayt;
                Planlayici.Planla(dosyalar, temelDizin, out bagSay, out kopyaSay, out kopyaBayt);
                I.BagToplam = bagSay;
                I.KopyaToplam = kopyaSay;
                Kayit.Yaz("Plan: " + kopyaSay + " dosya kopyalanacak (" + Bicim.Boyut(kopyaBayt) + "), " + bagSay + " dosya önceki yedekten bağlanacak.");
                DiskBilgi guncel = Diskler.Bilgi(disk.Kok);
                long gerekli = kopyaBayt + 512L * 1024 * 1024;
                if (guncel != null && guncel.Bos < gerekli)
                    throw new YedekHatasi("Yedek diskinde yer yok. Gereken: " + Bicim.Boyut(gerekli) + ", boş: " + Bicim.Boyut(guncel.Bos) + ".");

                // 5) Klasörler
                I.Asama = Asama.Klasorler;
                string geciciUzun = Yerel.Uzun(gecici);
                string hedefKok = geciciUzun;   // içine storage, bprmtbl, system... yan yana açılır
                KlasorAc(geciciUzun);
                foreach (Girdi k in klasorler)
                {
                    if (iptal) throw new OperationCanceledException();
                    KlasorAc(hedefKok + "\\" + k.Yol);
                }

                // 6) Dosyalar: değişmeyenler bağlanır, yeni/değişenler fotoğraftan kopyalanır
                I.Asama = Asama.Yedekleniyor;
                I.IsBaslangic = DateTime.Now;
                var bagSaat = new Stopwatch();
                var kopyaSaat = new Stopwatch();
                var sorunlular = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (Girdi g in dosyalar)
                {
                    if (iptal) throw new OperationCanceledException();
                    string hedef = hedefKok + "\\" + g.Yol;
                    if (g.TemelYol != null)
                    {
                        bagSaat.Start();
                        bool ok = Yerel.CreateHardLinkW(hedef, temelKok + "\\" + g.TemelYol, IntPtr.Zero);
                        int hata = ok ? 0 : Marshal.GetLastWin32Error();
                        bagSaat.Stop();
                        I.BagYapilan++;
                        if (ok) { s.Baglanan++; continue; }
                        DiskKontrol(kok, hata);
                        if (s.BagHatasi < 20) Kayit.Yaz("Bağlanamadı (" + Bicim.Hata(hata) + "), kopyalanacak: " + g.Yol);
                        s.BagHatasi++;
                        I.KopyaToplam++;
                    }
                    kopyaSaat.Start();
                    int kHata;
                    bool kOk = Kopyala(KaynakYolu(kokler, g.Yol), hedef, out kHata);
                    kopyaSaat.Stop();
                    I.KopyaYapilan++;
                    if (kOk)
                    {
                        s.Kopyalanan++;
                        s.KopyalananBayt += g.Boyut;
                    }
                    else
                    {
                        DiskKontrol(kok, kHata);
                        s.Basarisiz++;
                        sorunlular.Add(g.Yol);
                        if (s.BasarisizListe.Count < 200) s.BasarisizListe.Add(g.Yol + "  (" + Bicim.Hata(kHata) + ")");
                        Kayit.Yaz("Kopyalanamadı (" + Bicim.Hata(kHata) + "): " + g.Yol);
                    }
                }
                Kayit.Yaz("Bağlanan: " + s.Baglanan + " (" + Ms(bagSaat, s.Baglanan + s.BagHatasi) + "/dosya), kopyalanan: " + s.Kopyalanan + " (" + Bicim.Boyut(s.KopyalananBayt) + ", " + Ms(kopyaSaat, s.Kopyalanan + s.Basarisiz) + "/dosya), kopyalanamayan: " + s.Basarisiz);

                // 7) Kontrol: yedekteki her dosya var mı, boyutu doğru mu
                I.Asama = Asama.Kontrol;
                Stopwatch t3 = Stopwatch.StartNew();
                var hedefDizin = new Dictionary<string, long>(dosyalar.Count, StringComparer.OrdinalIgnoreCase);
                foreach (Girdi g in Tarayici.Tara(hedefKok, IptalMi, delegate (int n) { I.KontrolYapilan = n; }))
                    if (!g.Klasor) hedefDizin[g.Yol] = g.Boyut;
                foreach (Girdi g in dosyalar)
                {
                    if (sorunlular.Contains(g.Yol)) continue;
                    long b;
                    if (!hedefDizin.TryGetValue(g.Yol, out b) || b != g.Boyut)
                    {
                        s.KontrolHata++;
                        sorunlular.Add(g.Yol);
                        if (s.KontrolHata <= 50) Kayit.Yaz("Kontrolde eksik ya da farklı: " + g.Yol);
                    }
                }
                s.KontrolTamam = s.KontrolHata == 0;
                Kayit.Yaz("Kontrol: " + (s.KontrolTamam ? "tamam" : s.KontrolHata + " sorun") + " (" + Sn(t3) + ")");

                // 8) Liste, bilgi dosyası, ad verme
                I.Asama = Asama.Bitiriliyor;
                var kaynakYollari = new List<string>();
                foreach (KeyValuePair<string, string> k in kaynaklar) kaynakYollari.Add(k.Value);
                Liste.Yaz(Path.Combine(gecici, Liste.DosyaAdi), string.Join(";", kaynakYollari), liste, sorunlular);
                if (golge != null)
                {
                    golge.Dispose();
                    golge = null;
                    ayar.GolgeKimlik = "";
                    ayar.Kaydet();
                }
                s.Sure = sure.Elapsed;
                BilgiYaz(Path.Combine(gecici, Program.Ad + " bilgisi.txt"), s, kaynakYollari, ad);
                string son = Path.Combine(kok, ad);
                int adHatasi = 0;
                for (int deneme = 0; deneme < 15; deneme++)
                {
                    if (Yerel.MoveFileExW(geciciUzun, Yerel.Uzun(son), 0)) { adHatasi = 0; break; }
                    adHatasi = Marshal.GetLastWin32Error();
                    Thread.Sleep(1000);   // klasör o an açık tutuluyorsa (ör. Dosya Gezgini) biraz bekle
                }
                if (adHatasi != 0) throw new YedekHatasi("Yedek klasörüne ad verilemedi (" + Bicim.Hata(adHatasi) + "). Dosya Gezgini'nde yedek klasörü açıksa kapatıp tekrar dene.");
                gecici = null;
                s.KlasorAdi = ad;
                s.KlasorYolu = son;
                Yerel.DiskiBosalt(disk.Kok);
                s.Basarili = s.Basarisiz == 0 && s.KontrolTamam;
                tamamlandi = true;
            }
            catch (OperationCanceledException)
            {
                s.Iptal = true;
                Kayit.Yaz("Yedek durduruldu.");
            }
            catch (YedekHatasi ex)
            {
                s.Hata = ex.Message;
                Kayit.Yaz("Yedek alınamadı: " + ex.Message);
            }
            catch (Exception ex)
            {
                s.Hata = ex.Message;
                Kayit.Yaz("Yedek alınamadı: " + ex);
            }
            finally
            {
                if (golge != null)
                {
                    try { golge.Dispose(); } catch { }
                    ayar.GolgeKimlik = "";
                    ayar.Kaydet();
                }
                if (!tamamlandi && gecici != null)
                {
                    I.Asama = Asama.Siliniyor;
                    try { Tarayici.KlasoruSil(Yerel.Uzun(gecici)); }
                    catch (Exception ex) { Kayit.Yaz("Yarım kalan klasör silinemedi (bir sonraki yedekte silinecek): " + ex.Message); }
                }
                Yerel.SetThreadExecutionState(Yerel.ES_CONTINUOUS);
                s.Sure = sure.Elapsed;
                Kayit.Yaz("=== Yedek bitti: " + (tamamlandi ? (s.Basarili ? "başarılı" : "uyarılı") : (s.Iptal ? "durduruldu" : "alınamadı")) + ", süre " + Bicim.Sure(s.Sure));
            }
            return s;
        }

        static string Sn(Stopwatch w) { return w.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " sn"; }

        /// <summary>"bprmtbl\P-BATCH.bpm" → fotoğraftaki (ya da diskteki) gerçek yol.</summary>
        static string KaynakYolu(Dictionary<string, string> kokler, string goreli)
        {
            int i = goreli.IndexOf('\\');
            return kokler[goreli.Substring(0, i)] + "\\" + goreli.Substring(i + 1);
        }

        static string Ms(Stopwatch w, int adet)
        {
            if (adet <= 0) return "-";
            return (w.Elapsed.TotalMilliseconds / adet).ToString("0.0", CultureInfo.InvariantCulture) + " ms";
        }

        static void KlasorAc(string yol)
        {
            if (Yerel.CreateDirectoryW(yol, IntPtr.Zero)) return;
            int h = Marshal.GetLastWin32Error();
            if (h == Yerel.ERROR_ALREADY_EXISTS) return;
            throw new YedekHatasi("Yedek klasörü oluşturulamadı (" + Bicim.Hata(h) + "): " + yol);
        }

        /// <summary>Kopyala; dosya kilitliyse birkaç kez dener (fotoğraf yoksa gerekir).</summary>
        static bool Kopyala(string kaynak, string hedef, out int hata)
        {
            hata = 0;
            for (int deneme = 0; deneme < 4; deneme++)
            {
                if (Yerel.CopyFileExW(kaynak, hedef, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 0)) return true;
                hata = Marshal.GetLastWin32Error();
                if (hata != Yerel.ERROR_SHARING_VIOLATION && hata != Yerel.ERROR_LOCK_VIOLATION) return false;
                Thread.Sleep(400);
            }
            return false;
        }

        /// <summary>Disk çıkarıldıysa ya da dolduysa yedeği hemen durdurur.</summary>
        static void DiskKontrol(string kok, int hata)
        {
            if (hata == Yerel.ERROR_DISK_FULL) throw new YedekHatasi("Yedek diskinde yer kalmadı.");
            if (hata == Yerel.ERROR_PATH_NOT_FOUND || hata == Yerel.ERROR_NOT_READY || hata == Yerel.ERROR_INVALID_DRIVE ||
                hata == Yerel.ERROR_DEV_NOT_EXIST || hata == Yerel.ERROR_DEVICE_NOT_CONNECTED || hata == Yerel.ERROR_IO_DEVICE)
            {
                if (!Directory.Exists(kok)) throw new YedekHatasi("Yedek diski çıkarıldı ya da bağlantısı koptu. Yedek tamamlanamadı.");
            }
        }

        void EskiGecicileriSil(string kok)
        {
            try
            {
                foreach (string k in Directory.GetDirectories(kok))
                {
                    if (!Path.GetFileName(k).EndsWith(YedekAdi.GeciciEk, StringComparison.Ordinal)) continue;
                    I.Asama = Asama.EskiSiliniyor;
                    Kayit.Yaz("Yarım kalmış eski yedek siliniyor: " + k);
                    Tarayici.KlasoruSil(Yerel.Uzun(k));
                }
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Yarım kalmış eski yedek silinemedi: " + ex.Message);
            }
        }

        static string YeniAd(string kok, DateTime t)
        {
            string taban = YedekAdi.Ad(t);
            string ad = taban;
            int n = 2;
            while (Directory.Exists(Path.Combine(kok, ad)) || Directory.Exists(Path.Combine(kok, ad + YedekAdi.GeciciEk)))
                ad = taban + " (" + (n++) + ")";
            return ad;
        }

        static void BilgiYaz(string dosya, YedekSonucu s, List<string> kaynaklar, string ad)
        {
            try
            {
                var sb = new StringBuilder();
                sb.Append(Program.Ad + " — ").Append(ad).Append("\r\n");
                sb.Append("Alındığı zaman : ").Append(s.Zaman.ToString("dd.MM.yyyy HH:mm", Bicim.Tr)).Append("\r\n");
                sb.Append("Yedeklenenler  : ").Append(kaynaklar.Count > 0 ? kaynaklar[0] : "").Append("\r\n");
                for (int i = 1; i < kaynaklar.Count; i++) sb.Append("                 ").Append(kaynaklar[i]).Append("  (Gerber ayarları)\r\n");
                sb.Append("Dosya          : ").Append(Bicim.Sayi(s.DosyaSayisi)).Append(" (").Append(Bicim.Boyut(s.ToplamBayt)).Append(")\r\n");
                sb.Append("Kopyalanan     : ").Append(Bicim.Sayi(s.Kopyalanan)).Append(" yeni ya da değişmiş dosya\r\n");
                sb.Append("Bağlanan       : ").Append(Bicim.Sayi(s.Baglanan)).Append(" değişmemiş dosya");
                if (s.TemelAdi.Length > 0) sb.Append(" (önceki yedek: ").Append(s.TemelAdi).Append(")");
                sb.Append("\r\n");
                sb.Append("Kontrol        : ").Append(s.KontrolTamam ? "tamam, eksik yok" : s.KontrolHata + " dosyada sorun").Append("\r\n");
                sb.Append("Anlık fotoğraf : ").Append(s.GolgeKullanildi ? "kullanıldı" : "kullanılamadı (" + s.GolgeHata + ")").Append("\r\n");
                sb.Append("Süre           : ").Append(Bicim.Sure(s.Sure)).Append("\r\n");
                if (s.BasarisizListe.Count > 0)
                {
                    sb.Append("\r\nKopyalanamayan dosyalar:\r\n");
                    foreach (string b in s.BasarisizListe) sb.Append("  ").Append(b).Append("\r\n");
                }
                sb.Append("\r\nGeri yükleme: Gerber'i kapat, bu klasördeki storage (ve gerekirse ayar klasörlerini)\r\n");
                sb.Append("kopyalayıp C:\\userroot içine yapıştır. Tek müşteri için storage\\<MÜŞTERİ> klasörünü\r\n");
                sb.Append("C:\\userroot\\storage içine yapıştırman yeterli.\r\n");
                sb.Append("\r\nNot: Değişmemiş dosyalar önceki yedeklerle ortaktır (sabit bağlantı). Bu klasördeki dosyaları\r\n");
                sb.Append("burada açıp değiştirme; önce kopyala.\r\n");
                File.WriteAllText(dosya, sb.ToString(), new UTF8Encoding(true));
            }
            catch (Exception ex)
            {
                Kayit.Yaz("Bilgi dosyası yazılamadı: " + ex.Message);
            }
        }
    }
}
