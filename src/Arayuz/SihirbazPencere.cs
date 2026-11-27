using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Üç adımlı kurulum/ayar sihirbazı: neyi yedekleyelim, nereye, ne zaman.
    /// Yeni bilgisayarda ilk kurulumda, kurulu programda ise "Ayarlar"dan açılır.</summary>
    internal sealed class SihirbazPencere : Form
    {
        public enum Mod { Kurulum, Ayarlar }

        readonly Ayarlar ayar;
        readonly Mod mod;
        public bool Onaylandi { get; private set; }

        int sayfa;
        readonly Panel[] sayfalar = new Panel[3];
        readonly Label adimYazisi;
        readonly YuvarlakDugme geri, ileri;

        // 1) neyi
        readonly TextBox kaynakKutu;
        readonly CheckedListBox ekListe;
        // 2) nereye
        readonly FlowLayoutPanel diskAkis;
        readonly Label secilenYer, diskUyari;
        DiskBilgi secilenDisk;
        string secilenAlt = "";
        bool diskSecimiYapiliyor;
        // 3) ne zaman
        readonly ComboBox gunKutu;
        readonly DateTimePicker saatKutu;
        readonly Label ozetYazisi;

        static readonly DayOfWeek[] Gunler =
        {
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        };

        public SihirbazPencere(Ayarlar a, Mod m, int baslangicSayfasi = 0)
        {
            ayar = a;
            mod = m;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = m == Mod.Kurulum ? "Kalıp Yedek — Kurulum" : "Kalıp Yedek — Ayarlar";
            Icon = Tema.Simge;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = m == Mod.Kurulum;
            ShowInTaskbar = m == Mod.Kurulum;
            StartPosition = m == Mod.Kurulum ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            BackColor = Tema.Arka;
            Font = Tema.Yazi(9.75f);
            ClientSize = new Size(540, 478);

            var logo = new LogoKutusu { Bounds = new Rectangle(24, 20, 42, 42) };
            var baslik = new Label
            {
                AutoSize = true, Font = Tema.Kalin(14f), ForeColor = Tema.YaziRengi, BackColor = Tema.Arka, Location = new Point(78, 17),
                Text = m == Mod.Kurulum ? "Kalıp Yedek kurulumu" : "Kalıp Yedek ayarları"
            };
            adimYazisi = new Label { AutoSize = true, Font = Tema.Yazi(9f), ForeColor = Tema.Soluk, BackColor = Tema.Arka, Location = new Point(80, 46) };
            var kart = new Kart { Bounds = new Rectangle(24, 80, 492, 318) };
            for (int i = 0; i < 3; i++)
            {
                sayfalar[i] = new Panel { Bounds = new Rectangle(18, 16, 456, 290), BackColor = Color.White, Visible = false };
                kart.Controls.Add(sayfalar[i]);
            }

            // ---------------- 1) Neyi yedekleyelim?
            Panel s1 = sayfalar[0];
            s1.Controls.Add(Baslik("Neyi yedekleyelim?"));
            s1.Controls.Add(AltBaslik("Kalıp klasörü (Gerber storage)", 38));
            kaynakKutu = new TextBox { Bounds = new Rectangle(0, 62, 322, 28), ReadOnly = true, BackColor = Color.White, Font = Tema.Yazi(10f) };
            var kaynakDegistir = KucukDugme("Değiştir…", new Rectangle(334, 59, 122, 32));
            kaynakDegistir.Click += delegate { KaynakSec(); };
            s1.Controls.Add(kaynakKutu);
            s1.Controls.Add(kaynakDegistir);
            s1.Controls.Add(AltBaslik("Yanında yedeklenecek klasörler", 106));
            s1.Controls.Add(new Label { AutoSize = true, Font = Tema.Yazi(8.75f), ForeColor = Tema.Soluk, BackColor = Color.White, Location = new Point(0, 127), Text = "İşaretli olanlar da yedeklenir (Gerber ayarları ve eklediklerin)." });
            ekListe = new CheckedListBox
            {
                Bounds = new Rectangle(0, 150, 322, 128), CheckOnClick = true, IntegralHeight = false,
                BorderStyle = BorderStyle.FixedSingle, Font = Tema.Yazi(9.75f), BackColor = Color.White
            };
            var ekle = KucukDugme("Klasör ekle…", new Rectangle(334, 150, 122, 32));
            var cikar = KucukDugme("Çıkar", new Rectangle(334, 190, 122, 32));
            ekle.Click += delegate { KlasorEkle(); };
            cikar.Click += delegate { if (ekListe.SelectedIndex >= 0) ekListe.Items.RemoveAt(ekListe.SelectedIndex); };
            s1.Controls.Add(ekListe);
            s1.Controls.Add(ekle);
            s1.Controls.Add(cikar);

            // ---------------- 2) Nereye?
            Panel s2 = sayfalar[1];
            s2.Controls.Add(Baslik("Yedekler nereye alınsın?"));
            s2.Controls.Add(AltBaslik("Takılı diskler", 38));
            var yenile = new LinkLabel
            {
                AutoSize = true, Text = "Yenile", Font = Tema.Yazi(9f), BackColor = Color.White, Location = new Point(410, 40),
                LinkColor = Tema.Vurgu, ActiveLinkColor = Tema.VurguKoyu, LinkBehavior = LinkBehavior.HoverUnderline
            };
            yenile.LinkClicked += delegate { DiskleriDoldur(); };
            s2.Controls.Add(yenile);
            diskAkis = new FlowLayoutPanel
            {
                Bounds = new Rectangle(0, 62, 456, 120), FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, BackColor = Color.White
            };
            s2.Controls.Add(diskAkis);
            var baskaKlasor = KucukDugme("Başka bir klasör seç…", new Rectangle(0, 190, 200, 32));
            baskaKlasor.Click += delegate { HedefKlasorSec(); };
            s2.Controls.Add(baskaKlasor);
            secilenYer = new Label { AutoSize = false, Bounds = new Rectangle(0, 232, 456, 22), Font = Tema.Yari(10f), ForeColor = Tema.YaziRengi, BackColor = Color.White };
            diskUyari = new Label { AutoSize = false, Bounds = new Rectangle(0, 254, 456, 36), Font = Tema.Yazi(9f), ForeColor = Tema.Uyari, BackColor = Color.White };
            s2.Controls.Add(secilenYer);
            s2.Controls.Add(diskUyari);

            // ---------------- 3) Ne zaman?
            Panel s3 = sayfalar[2];
            s3.Controls.Add(Baslik("Ne zaman hatırlatayım?"));
            s3.Controls.Add(AltBaslik("Gün", 42));
            gunKutu = new ComboBox { Bounds = new Rectangle(0, 66, 200, 28), DropDownStyle = ComboBoxStyle.DropDownList, Font = Tema.Yazi(10f) };
            foreach (DayOfWeek g in Gunler) gunKutu.Items.Add(Bicim.GunAdi(g));
            s3.Controls.Add(gunKutu);
            s3.Controls.Add(new Label { AutoSize = true, Text = "Saat", Font = Tema.Yari(9.75f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(224, 42) });
            saatKutu = new DateTimePicker
            {
                Bounds = new Rectangle(224, 66, 110, 28), Format = DateTimePickerFormat.Custom, CustomFormat = "HH:mm",
                ShowUpDown = true, Font = Tema.Yazi(10f)
            };
            s3.Controls.Add(saatKutu);
            s3.Controls.Add(new Label
            {
                AutoSize = false, Bounds = new Rectangle(0, 108, 456, 46), Font = Tema.Yazi(9.5f), ForeColor = Tema.Soluk, BackColor = Color.White,
                Text = "O gün o saatte sağ altta küçük bir pencere çıkar, Yedekle'ye sen basarsın. O hafta yedek alınmazsa bilgisayar açılınca sorar."
            });
            s3.Controls.Add(AltBaslik("Özet", 164));
            ozetYazisi = new Label { AutoSize = false, Bounds = new Rectangle(0, 188, 456, 100), Font = Tema.Yazi(9.5f), ForeColor = Tema.YaziRengi, BackColor = Color.White };
            s3.Controls.Add(ozetYazisi);
            gunKutu.SelectedIndexChanged += delegate { OzetiYaz(); };
            saatKutu.ValueChanged += delegate { OzetiYaz(); };

            // ---------------- düğmeler
            geri = new YuvarlakDugme { Text = "Geri", Birincil = false, Bounds = new Rectangle(24, 414, 130, 44) };
            ileri = new YuvarlakDugme { Text = "İleri", Bounds = new Rectangle(386, 414, 130, 44) };
            geri.Click += delegate { SayfaGoster(sayfa - 1); };
            ileri.Click += delegate { IleriTiklandi(); };

            Controls.AddRange(new Control[] { logo, baslik, adimYazisi, kart, geri, ileri });
            ResumeLayout(false);
            PerformLayout();

            Doldur();
            SayfaGoster(Math.Max(0, Math.Min(2, baslangicSayfasi)));
        }

        // ------------------------------------------------------------------ yardımcılar
        static Label Baslik(string metin)
        {
            return new Label { AutoSize = true, Text = metin, Font = Tema.Kalin(12f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(0, 0) };
        }

        static Label AltBaslik(string metin, int y)
        {
            return new Label { AutoSize = true, Text = metin, Font = Tema.Yari(9.75f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(0, y) };
        }

        static YuvarlakDugme KucukDugme(string metin, Rectangle r)
        {
            return new YuvarlakDugme { Text = metin, Birincil = false, Bounds = r, Font = Tema.Yari(9.5f) };
        }

        void Doldur()
        {
            string kaynak = ayar.Kaynak;
            if (mod == Mod.Kurulum && !Directory.Exists(kaynak))
            {
                string bulunan = Diskler.KaynakBul();
                if (bulunan.Length > 0) kaynak = bulunan;
            }
            kaynakKutu.Text = kaynak;

            var ekler = new List<string>(ayar.EkKlasorler);
            if (mod == Mod.Kurulum)
            {
                // yeni bilgisayarda: kalıp klasörünün yanında hangi ayar klasörleri varsa onlar
                ekler = Diskler.AyarKlasorleri(kaynak);
            }
            foreach (string e in ekler) ekListe.Items.Add(e, Directory.Exists(e));

            DiskleriDoldur();
            if (secilenDisk == null && ayar.DiskSeri != 0)
            {
                DiskBilgi d = Diskler.SeriIleBul(ayar.DiskSeri);
                if (d != null) DiskSec(d, ayar.HedefAltKlasor);
            }

            int gi = Array.IndexOf(Gunler, ayar.HaftalikGun);
            gunKutu.SelectedIndex = gi >= 0 ? gi : 4;
            saatKutu.Value = DateTime.Today.Add(ayar.HaftalikSaat);
        }

        void DiskleriDoldur()
        {
            diskAkis.SuspendLayout();
            diskAkis.Controls.Clear();
            DiskBilgi onerilen = null;
            DateTime enYeni = DateTime.MinValue;
            foreach (DiskBilgi d in Diskler.Hepsi())
            {
                List<YedekKlasoru> y = Diskler.Yedekler(d.Kok);
                string metin = d.Harf + "  " + (d.Etiket.Length > 0 ? d.Etiket + " · " : "") + Bicim.Boyut(d.Bos) + " boş";
                if (y.Count > 0) metin += " · son yedek " + y[0].Ad;
                if (!d.Ntfs) metin += " · " + d.DosyaSistemi;
                var r = new RadioButton { AutoSize = true, Text = metin, Tag = d, Font = Tema.Yazi(10f), BackColor = Color.White, Margin = new Padding(0, 2, 0, 6) };
                DiskBilgi bu = d;
                r.CheckedChanged += delegate { if (r.Checked && !diskSecimiYapiliyor) DiskSec(bu, ""); };
                diskAkis.Controls.Add(r);
                if (y.Count > 0 && y[0].Tarih > enYeni) { enYeni = y[0].Tarih; onerilen = d; }
            }
            if (diskAkis.Controls.Count == 0)
                diskAkis.Controls.Add(new Label { AutoSize = true, Text = "Takılı harici disk yok. Diski takıp \"Yenile\"ye bas.", Font = Tema.Yazi(9.5f), ForeColor = Tema.Uyari, BackColor = Color.White, Margin = new Padding(0, 4, 0, 0) });
            diskAkis.ResumeLayout();

            if (secilenDisk != null)
            {
                DiskBilgi guncel = null;
                foreach (DiskBilgi d in Diskler.Hepsi(true)) if (d.Seri == secilenDisk.Seri) guncel = d;
                if (guncel != null) DiskSec(guncel, secilenAlt);
                else DiskSec(null, "");
            }
            else if (onerilen != null && mod == Mod.Kurulum && ayar.DiskSeri == 0)
            {
                DiskSec(onerilen, "");
            }
            else YeriYaz();
        }

        void DiskSec(DiskBilgi d, string alt)
        {
            secilenDisk = d;
            secilenAlt = alt ?? "";
            diskSecimiYapiliyor = true;
            foreach (Control c in diskAkis.Controls)
            {
                var r = c as RadioButton;
                if (r == null) continue;
                var rd = (DiskBilgi)r.Tag;
                r.Checked = d != null && rd.Seri == d.Seri;
            }
            diskSecimiYapiliyor = false;
            YeriYaz();
        }

        string SecilenYol()
        {
            if (secilenDisk == null) return "";
            return secilenAlt.Length == 0 ? secilenDisk.Kok : Path.Combine(secilenDisk.Kok, secilenAlt);
        }

        void YeriYaz()
        {
            if (secilenDisk == null)
            {
                secilenYer.Text = "Yedek yeri seçilmedi";
                secilenYer.ForeColor = Tema.Uyari;
                diskUyari.Text = "";
                OzetiYaz();
                return;
            }
            secilenYer.Text = "Yedekler şuraya alınacak:  " + SecilenYol();
            secilenYer.ForeColor = Tema.YaziRengi;
            var uyarilar = new List<string>();
            string sistem = "";
            try { sistem = Path.GetPathRoot(Environment.SystemDirectory); } catch { }
            string kaynakKok = "";
            try { kaynakKok = Path.GetPathRoot(kaynakKutu.Text); } catch { }
            if (string.Equals(secilenDisk.Kok, sistem, StringComparison.OrdinalIgnoreCase) || string.Equals(secilenDisk.Kok, kaynakKok, StringComparison.OrdinalIgnoreCase))
                uyarilar.Add("Yedek kalıplarla aynı diskte olur; disk bozulursa ikisi birden gider. Harici disk daha güvenli.");
            if (!secilenDisk.Ntfs)
                uyarilar.Add("Disk NTFS değil: değişmeyenler bağlanamaz, her yedek tam kopya olur (yavaş).");
            diskUyari.Text = string.Join(" ", uyarilar);
            OzetiYaz();
        }

        void OzetiYaz()
        {
            if (ozetYazisi == null || gunKutu == null || gunKutu.SelectedIndex < 0) return;
            int ek = ekListe.CheckedItems.Count;
            string ne = Path.GetFileName(kaynakKutu.Text.TrimEnd('\\'));
            if (ne.Length == 0) ne = kaynakKutu.Text;
            ozetYazisi.Text =
                "• Yedeklenen: " + ne + (ek > 0 ? " ve " + ek + " klasör daha" : "") + "\n" +
                "• Yer: " + (secilenDisk != null ? SecilenYol() : "seçilmedi (disk takılınca Ayarlar'dan seçersin)") + "\n" +
                "• Hatırlatma: her " + gunKutu.Text + " " + saatKutu.Value.ToString("HH:mm");
        }

        // ------------------------------------------------------------------ seçimler
        void KaynakSec()
        {
            using (var d = new FolderBrowserDialog { Description = "Gerber kalıp klasörünü (storage) seç", ShowNewFolderButton = false })
            {
                if (Directory.Exists(kaynakKutu.Text)) d.SelectedPath = kaynakKutu.Text;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                kaynakKutu.Text = d.SelectedPath;
                // yeni kalıp klasörünün yanındaki ayar klasörlerini ekle
                foreach (string p in Diskler.AyarKlasorleri(d.SelectedPath))
                    if (!ListedeVar(p)) ekListe.Items.Add(p, true);
                OzetiYaz();
            }
        }

        void KlasorEkle()
        {
            using (var d = new FolderBrowserDialog { Description = "Yedeklenecek klasörü seç", ShowNewFolderButton = false })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string p = d.SelectedPath.TrimEnd('\\');
                string ad = Path.GetFileName(p);
                if (string.IsNullOrEmpty(ad))
                {
                    MessageBox.Show(this, "Bütün bir disk seçilemez, bir klasör seç.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (string.Equals(ad, "storage", StringComparison.OrdinalIgnoreCase) || string.Equals(p, kaynakKutu.Text.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Bu klasör zaten kalıp klasörü olarak yedekleniyor.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                foreach (object o in ekListe.Items)
                {
                    if (string.Equals(Path.GetFileName(((string)o).TrimEnd('\\')), ad, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show(this, "Listede aynı adlı bir klasör var (" + ad + "). Yedekte iki klasör aynı adı taşıyamaz.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                }
                ekListe.Items.Add(p, true);
                OzetiYaz();
            }
        }

        bool ListedeVar(string p)
        {
            foreach (object o in ekListe.Items)
                if (string.Equals(((string)o).TrimEnd('\\'), p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        void HedefKlasorSec()
        {
            using (var d = new FolderBrowserDialog { Description = "Yedeklerin alınacağı klasörü seç (harici diskte olması önerilir)", ShowNewFolderButton = true })
            {
                if (secilenDisk != null) d.SelectedPath = SecilenYol();
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string p = d.SelectedPath.TrimEnd('\\');
                string kok = Path.GetPathRoot(p);
                if (string.IsNullOrEmpty(kok) || kok.StartsWith(@"\\", StringComparison.Ordinal))
                {
                    MessageBox.Show(this, "Ağ klasörü seçilemez; bilgisayara takılı bir disk seç.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string kaynak = kaynakKutu.Text.TrimEnd('\\');
                if (kaynak.Length > 0 && (p + "\\").StartsWith(kaynak + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show(this, "Yedek, kalıp klasörünün içine alınamaz.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DiskBilgi b = Diskler.Bilgi(kok);
                if (b == null)
                {
                    MessageBox.Show(this, "Bu disk okunamadı.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                DiskSec(b, p.Substring(kok.Length).Trim('\\'));
            }
        }

        // ------------------------------------------------------------------ sayfalar
        void SayfaGoster(int i)
        {
            if (i < 0 || i > 2) return;
            sayfa = i;
            for (int k = 0; k < 3; k++) sayfalar[k].Visible = k == i;
            adimYazisi.Text = "Adım " + (i + 1) + " / 3";
            geri.Visible = i > 0;
            ileri.Text = i < 2 ? "İleri" : (mod == Mod.Kurulum ? "Kur" : "Kaydet");
            if (i == 2) OzetiYaz();
        }

        void IleriTiklandi()
        {
            if (sayfa == 0)
            {
                if (!Directory.Exists(kaynakKutu.Text))
                {
                    MessageBox.Show(this, "Kalıp klasörü bulunamadı. \"Değiştir…\" ile Gerber'in storage klasörünü seç.", "Kalıp Yedek", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                SayfaGoster(1);
                return;
            }
            if (sayfa == 1)
            {
                if (secilenDisk == null &&
                    MessageBox.Show(this, "Yedek yeri seçilmedi. Diski sonra takıp Ayarlar'dan seçebilirsin.\n\nDisk seçmeden devam edilsin mi?", "Kalıp Yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                SayfaGoster(2);
                return;
            }
            Bitir();
        }

        void Bitir()
        {
            ayar.Kaynak = kaynakKutu.Text.TrimEnd('\\');
            var ekler = new List<string>();
            foreach (object o in ekListe.CheckedItems) ekler.Add(((string)o).TrimEnd('\\'));
            ayar.EkKlasorler = ekler;
            if (secilenDisk != null)
            {
                ayar.DiskSeri = secilenDisk.Seri;
                ayar.DiskEtiket = secilenDisk.Etiket;
                ayar.HedefAltKlasor = secilenAlt;
            }
            ayar.HaftalikGun = Gunler[gunKutu.SelectedIndex];
            ayar.HaftalikSaat = new TimeSpan(saatKutu.Value.Hour, saatKutu.Value.Minute, 0);
            Kayit.Yaz("Ayarlar seçildi: kaynak " + ayar.Kaynak + ", ek " + string.Join(";", ayar.EkKlasorler) +
                      ", yer " + (secilenDisk != null ? SecilenYol() + " (" + secilenDisk.Ozet() + ")" : "seçilmedi") +
                      ", her " + Bicim.GunAdi(ayar.HaftalikGun) + " " + ayar.HaftalikSaat.ToString(@"hh\:mm"));
            Onaylandi = true;
            Close();
        }
    }
}
