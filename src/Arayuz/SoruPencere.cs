using System;
using System.Drawing;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Sağ altta sessizce çıkan küçük pencere. Odağı çalmaz (yazdığın yerde kalırsın).
    /// Hatirlat: "Kalıp yedeği zamanı" — Yedekle / Sonra.  Kacti: "Cuma yedeği yapılmadı" — Şimdi / 11:58'de / Saat seç.</summary>
    internal sealed class SoruPencere : Form
    {
        public enum Tur { Hatirlat, Kacti }

        public sealed class Secim
        {
            public bool Simdi;
            public DateTime? Zaman;
        }

        public event Action<Secim> Secildi;

        readonly Ayarlar ayar;
        readonly Tur tur;
        bool secimYapildi;
        readonly Label diskYazi;
        readonly DurumSimgesi diskSimge;
        readonly Timer diskSaati;
        bool diskVardi, sonradanTakildi;

        public SoruPencere(Ayarlar a, Tur t)
        {
            ayar = a;
            tur = t;
            SuspendLayout();
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            TopMost = true;
            BackColor = Color.White;
            Text = "Kalıp Yedek";
            Icon = Tema.Simge;
            Font = Tema.Yazi(9.75f);
            ClientSize = new Size(420, 176);

            DateTime simdi = DateTime.Now;
            var logo = new LogoKutusu { Bounds = new Rectangle(20, 20, 40, 40) };
            var baslik = new Label
            {
                AutoSize = true, Font = Tema.Kalin(12.5f), ForeColor = Tema.YaziRengi, BackColor = Color.White, Location = new Point(72, 17),
                Text = t == Tur.Hatirlat ? "Kalıp yedeği zamanı" : Bicim.GunAdi(a.HaftalikGun) + " yedeği yapılmadı"
            };
            var alt = new Label { AutoSize = true, Font = Tema.Yazi(9.5f), ForeColor = Tema.Soluk, BackColor = Color.White, Location = new Point(73, 46), Text = SonYedekYazisi(simdi) };
            // disk satırı canlı: diski takınca yeşile döner ("şimdi yedekleyebilirsin")
            diskSimge = new DurumSimgesi { Bounds = new Rectangle(74, 70, 14, 14), BackColor = Color.White };
            diskYazi = new Label { AutoSize = true, Font = Tema.Yazi(9.5f), BackColor = Color.White, Location = new Point(92, 67) };
            DiskDurumu(Diskler.SeriIleBul(ayar.DiskSeri), false);
            diskSaati = new Timer { Interval = 1500 };
            diskSaati.Tick += delegate { DiskDurumu(Diskler.SeriIleBul(ayar.DiskSeri), true); };
            var kapat = new KapatDugmesi { Bounds = new Rectangle(386, 8, 26, 26) };
            kapat.Click += delegate { Close(); };
            Controls.AddRange(new Control[] { logo, baslik, alt, diskSimge, diskYazi, kapat });

            if (t == Tur.Hatirlat)
            {
                var yedekle = new YuvarlakDugme { Text = "Yedekle", Bounds = new Rectangle(20, 112, 232, 44) };
                var sonra = new YuvarlakDugme { Text = "Sonra", Birincil = false, Ok = true, Bounds = new Rectangle(264, 112, 136, 44) };
                yedekle.Click += delegate { Sec(new Secim { Simdi = true }); };
                sonra.Click += delegate { SaatMenusu(true).Show(sonra, new Point(0, sonra.Height)); };
                Controls.AddRange(new Control[] { yedekle, sonra });
            }
            else
            {
                DateTime mola = simdi.Date.Add(ayar.HaftalikSaat);
                bool molaVar = mola > simdi.AddMinutes(2);
                var simdiDugme = new YuvarlakDugme { Text = "Şimdi yedekle", Bounds = new Rectangle(20, 112, molaVar ? 140 : 232, 44) };
                simdiDugme.Click += delegate { Sec(new Secim { Simdi = true }); };
                Controls.Add(simdiDugme);
                if (molaVar)
                {
                    var molaDugme = new YuvarlakDugme { Text = mola.ToString("HH:mm", Bicim.Tr) + "'de", Birincil = false, Bounds = new Rectangle(170, 112, 104, 44) };
                    molaDugme.Click += delegate { Sec(new Secim { Zaman = mola }); };
                    Controls.Add(molaDugme);
                }
                var saatDugme = new YuvarlakDugme { Text = "Saat seç", Birincil = false, Ok = true, Bounds = molaVar ? new Rectangle(284, 112, 116, 44) : new Rectangle(264, 112, 136, 44) };
                saatDugme.Click += delegate { SaatMenusu(false).Show(saatDugme, new Point(0, saatDugme.Height)); };
                Controls.Add(saatDugme);
            }

            foreach (Control c in Controls)
                if (c is Label || c is LogoKutusu) c.MouseDown += Surukle;
            MouseDown += Surukle;
            ResumeLayout(false);
            PerformLayout();
        }

        void DiskDurumu(DiskBilgi d, bool canli)
        {
            if (d != null)
            {
                if (canli && !diskVardi) sonradanTakildi = true;
                diskSimge.Durum = DurumSimgesi.Tur.Tamam;
                diskYazi.Font = sonradanTakildi ? Tema.Yari(9.5f) : Tema.Yazi(9.5f);
                diskYazi.ForeColor = sonradanTakildi ? Tema.Basari : Tema.Soluk;
                diskYazi.Text = sonradanTakildi ? "Yedek diski takıldı, şimdi yedekleyebilirsin" : "Yedek diski " + d.Harf + " takılı";
            }
            else
            {
                sonradanTakildi = false;
                diskSimge.Durum = DurumSimgesi.Tur.Uyari;
                diskYazi.Font = Tema.Yazi(9.5f);
                diskYazi.ForeColor = Tema.Uyari;
                diskYazi.Text = "Yedek diski takılı değil, diski tak";
            }
            diskVardi = d != null;
        }

        string SonYedekYazisi(DateTime simdi)
        {
            if (!ayar.SonYedek.HasValue) return "Henüz yedek alınmadı.";
            return "Son yedek: " + Bicim.Tarih(ayar.SonYedek.Value) + " (" + Bicim.Once(ayar.SonYedek.Value, simdi) + ")";
        }

        ContextMenuStrip SaatMenusu(bool sonraSecenekleri)
        {
            var m = new ContextMenuStrip { Font = Tema.Yazi(9.75f), ShowImageMargin = false };
            DateTime simdi = DateTime.Now;
            if (sonraSecenekleri)
            {
                Ekle(m, "15 dakika sonra", simdi.AddMinutes(15));
                Ekle(m, "30 dakika sonra", simdi.AddMinutes(30));
                Ekle(m, "1 saat sonra", simdi.AddHours(1));
                m.Items.Add(new ToolStripSeparator());
            }
            DateTime t = simdi.Date.AddHours(simdi.Hour).AddMinutes(simdi.Minute < 30 ? 30 : 60);
            if ((t - simdi).TotalMinutes < 10) t = t.AddMinutes(30);
            DateTime aksam = simdi.Date.AddHours(18);
            int say = 0;
            for (; t <= aksam; t = t.AddMinutes(30))
            {
                Ekle(m, "Bugün " + t.ToString("HH:mm", Bicim.Tr), t);
                say++;
            }
            if (say > 0) m.Items.Add(new ToolStripSeparator());
            DateTime gun = Zaman.SonrakiIsGunu(simdi);
            DateTime yarin = gun.Add(ayar.HaftalikSaat);
            string gunAdi = gun == simdi.Date.AddDays(1) ? "Yarın" : Bicim.GunAdi(gun);
            Ekle(m, gunAdi + " " + yarin.ToString("HH:mm", Bicim.Tr), yarin);
            return m;
        }

        void Ekle(ContextMenuStrip m, string yazi, DateTime zaman)
        {
            var oge = new ToolStripMenuItem(yazi);
            DateTime z = zaman;
            oge.Click += delegate { Sec(new Secim { Zaman = z }); };
            m.Items.Add(oge);
        }

        void Sec(Secim s)
        {
            if (secimYapildi) return;
            secimYapildi = true;
            Action<Secim> h = Secildi;
            if (h != null) h(s);
            Close();
        }

        public void OneGetir()
        {
            if (!Visible) Show();
            BringToFront();
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // gölge
                return cp;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            diskSaati.Start();
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int m = (int)(16 * Tema.Olcek(this));
            Location = new Point(wa.Right - Width - m, wa.Bottom - Height - m);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var p = new Pen(Tema.Cizgi)) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            diskSaati.Stop();
            diskSaati.Dispose();
            // çarpıyla kapatılırsa 1 saat sonra tekrar sorar
            if (!secimYapildi)
            {
                secimYapildi = true;
                Action<Secim> h = Secildi;
                if (h != null) h(new Secim { Zaman = DateTime.Now.AddHours(1) });
            }
            base.OnFormClosed(e);
        }

        void Surukle(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            Yerel.ReleaseCapture();
            Yerel.SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero);
        }
    }
}
