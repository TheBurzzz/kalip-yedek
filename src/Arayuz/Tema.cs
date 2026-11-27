using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace KalipYedek
{
    /// <summary>Renkler, yazı tipleri ve çizim yardımcıları. Kalıp Yedek'in rengi mor.</summary>
    internal static class Tema
    {
        public static readonly Color Arka = Color.FromArgb(246, 245, 251);
        public static readonly Color KartRengi = Color.White;
        public static readonly Color YaziRengi = Color.FromArgb(28, 27, 38);
        public static readonly Color Soluk = Color.FromArgb(108, 106, 124);
        public static readonly Color Silik = Color.FromArgb(178, 176, 192);
        public static readonly Color Vurgu = Color.FromArgb(109, 76, 255);
        public static readonly Color VurguUzerinde = Color.FromArgb(124, 95, 255);
        public static readonly Color VurguKoyu = Color.FromArgb(86, 56, 220);
        public static readonly Color VurguAcik = Color.FromArgb(238, 234, 255);
        public static readonly Color Cizgi = Color.FromArgb(226, 223, 238);
        public static readonly Color Basari = Color.FromArgb(22, 146, 70);
        public static readonly Color Uyari = Color.FromArgb(206, 116, 8);
        public static readonly Color Hata = Color.FromArgb(212, 46, 48);

        public static Font Yazi(float boy) { return new Font("Segoe UI", boy, FontStyle.Regular); }
        public static Font Yari(float boy) { return new Font("Segoe UI Semibold", boy, FontStyle.Regular); }
        public static Font Kalin(float boy) { return new Font("Segoe UI", boy, FontStyle.Bold); }

        public static float Olcek(Control c)
        {
            try { return DpiOlcek(c); }
            catch (MissingMethodException) { return 1f; }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static float DpiOlcek(Control c) { return c.DeviceDpi / 96f; }

        public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
        {
            var p = new GraphicsPath();
            float d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d < 1f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static readonly PointF[] Tisort =
        {
            new PointF(0.40f, 0.10f), new PointF(0.45f, 0.16f), new PointF(0.50f, 0.18f), new PointF(0.55f, 0.16f), new PointF(0.60f, 0.10f),
            new PointF(0.78f, 0.16f), new PointF(0.95f, 0.36f), new PointF(0.84f, 0.46f), new PointF(0.74f, 0.38f), new PointF(0.74f, 0.92f),
            new PointF(0.26f, 0.92f), new PointF(0.26f, 0.38f), new PointF(0.16f, 0.46f), new PointF(0.05f, 0.36f), new PointF(0.22f, 0.16f)
        };

        /// <summary>Logo: mor kare içinde dairesel yedek oku ve tişört (kalıp).</summary>
        public static void LogoCiz(Graphics g, RectangleF r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = Math.Min(r.Width, r.Height);
            using (GraphicsPath yol = Yuvarlak(r, s * 0.24f))
            using (var b = new LinearGradientBrush(r, Color.FromArgb(136, 104, 255), Color.FromArgb(90, 54, 228), 90f))
                g.FillPath(b, yol);

            float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
            float R = s * 0.33f, kal = s * 0.075f;
            using (var p = new Pen(Color.White, kal))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Flat;
                g.DrawArc(p, cx - R, cy - R, 2 * R, 2 * R, -50f, 290f);
            }
            double a = 240 * Math.PI / 180;
            var uc = new PointF(cx + R * (float)Math.Cos(a), cy + R * (float)Math.Sin(a));
            float tx = -(float)Math.Sin(a), ty = (float)Math.Cos(a);
            float nx = (float)Math.Cos(a), ny = (float)Math.Sin(a);
            float L = s * 0.12f, W = s * 0.105f;
            var ok = new[]
            {
                new PointF(uc.X + tx * L, uc.Y + ty * L),
                new PointF(uc.X + nx * W, uc.Y + ny * W),
                new PointF(uc.X - nx * W, uc.Y - ny * W)
            };
            float ts = s * 0.36f, ox = cx - ts / 2, oy = cy - ts / 2 + s * 0.005f;
            var tis = new PointF[Tisort.Length];
            for (int i = 0; i < Tisort.Length; i++) tis[i] = new PointF(ox + Tisort[i].X * ts, oy + Tisort[i].Y * ts);
            using (var b = new SolidBrush(Color.White))
            {
                g.FillPolygon(b, ok);
                g.FillPolygon(b, tis);
            }
        }

        static Icon simge;
        public static Icon Simge
        {
            get
            {
                if (simge == null)
                {
                    try { simge = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
                    catch { simge = SystemIcons.Application; }
                }
                return simge;
            }
        }
    }

    internal sealed class LogoKutusu : Control
    {
        public LogoKutusu()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent != null ? Parent.BackColor : Tema.Arka);
            Tema.LogoCiz(e.Graphics, new RectangleF(0, 0, Width - 1, Height - 1));
        }
    }

    /// <summary>Yuvarlak köşeli düğme. Birincil: dolu mor; değilse beyaz çerçeveli.</summary>
    internal sealed class YuvarlakDugme : Control
    {
        bool birincil = true, ok, uzerinde, basili;

        public bool Birincil { get { return birincil; } set { birincil = value; Invalidate(); } }
        /// <summary>Sağda küçük aşağı ok (açılır menü).</summary>
        public bool Ok { get { return ok; } set { ok = value; Invalidate(); } }

        public YuvarlakDugme()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand;
            Font = Tema.Yari(10f);
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; basili = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { basili = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { basili = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Arka);
            float o = Tema.Olcek(this);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color dolgu, kenar, yazi;
            if (!Enabled)
            {
                dolgu = Color.FromArgb(232, 231, 238); kenar = dolgu; yazi = Color.FromArgb(160, 158, 172);
            }
            else if (birincil)
            {
                dolgu = basili ? Tema.VurguKoyu : (uzerinde ? Tema.VurguUzerinde : Tema.Vurgu); kenar = dolgu; yazi = Color.White;
            }
            else
            {
                dolgu = basili ? Color.FromArgb(226, 220, 252) : (uzerinde ? Tema.VurguAcik : Color.White); kenar = uzerinde ? Color.FromArgb(205, 196, 250) : Tema.Cizgi; yazi = Tema.VurguKoyu;
            }
            using (GraphicsPath yol = Tema.Yuvarlak(r, 10f * o))
            {
                using (var b = new SolidBrush(dolgu)) g.FillPath(b, yol);
                using (var p = new Pen(kenar, 1f)) g.DrawPath(p, yol);
            }
            Rectangle metinAlani = Rectangle.Round(r);
            if (ok)
            {
                float ow = 9f * o, oh = 5f * o, ox = Width - 18f * o - ow, oy = Height / 2f - oh / 2f + 1f;
                using (var p = new Pen(yazi, 1.6f * o))
                {
                    p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                    g.DrawLines(p, new[] { new PointF(ox, oy), new PointF(ox + ow / 2, oy + oh), new PointF(ox + ow, oy) });
                }
                metinAlani.Width -= (int)(14f * o);
            }
            TextRenderer.DrawText(g, Text, Font, metinAlani, yazi, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (Focused && ShowFocusCues)
            {
                using (GraphicsPath yol = Tema.Yuvarlak(new RectangleF(3f * o, 3f * o, Width - 7f * o, Height - 7f * o), 8f * o))
                using (var p = new Pen(birincil ? Color.FromArgb(180, 255, 255, 255) : Tema.Vurgu, 1f) { DashStyle = DashStyle.Dot })
                    g.DrawPath(p, yol);
            }
        }
    }

    /// <summary>Beyaz, yuvarlak köşeli kart.</summary>
    internal sealed class Kart : Panel
    {
        public Kart()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Tema.Arka);
            float o = Tema.Olcek(this);
            using (GraphicsPath yol = Tema.Yuvarlak(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 12f * o))
            using (var b = new SolidBrush(Color.White))
            using (var p = new Pen(Tema.Cizgi))
            {
                g.FillPath(b, yol);
                g.DrawPath(p, yol);
            }
        }
    }

    internal sealed class IlerlemeCubugu : Control
    {
        float deger;
        public float Deger
        {
            get { return deger; }
            set { float v = Math.Max(0f, Math.Min(1f, value)); if (Math.Abs(v - deger) > 0.0005f) { deger = v; Invalidate(); } }
        }

        public IlerlemeCubugu()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (GraphicsPath yol = Tema.Yuvarlak(r, r.Height / 2))
            using (var b = new SolidBrush(Tema.VurguAcik)) g.FillPath(b, yol);
            if (deger > 0)
            {
                float w = Math.Max(r.Height, r.Width * deger);
                using (GraphicsPath yol = Tema.Yuvarlak(new RectangleF(0, 0, w, r.Height), r.Height / 2))
                using (var b = new SolidBrush(Tema.Vurgu)) g.FillPath(b, yol);
            }
        }
    }

    /// <summary>Küçük durum simgesi: bekliyor / çalışıyor / tamam / uyarı / hata.</summary>
    internal sealed class DurumSimgesi : Control
    {
        public enum Tur { Bekliyor, Calisiyor, Tamam, Uyari, Hata }
        Tur durum = Tur.Bekliyor;
        public Tur Durum { get { return durum; } set { durum = value; Invalidate(); } }

        public DurumSimgesi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            float s = Math.Min(Width, Height) - 1.5f;
            var r = new RectangleF(0.75f, 0.75f, s, s);
            float k = Math.Max(1.5f, s * 0.11f);
            if (durum == Tur.Bekliyor)
            {
                using (var p = new Pen(Tema.Silik, k * 0.8f)) g.DrawEllipse(p, r.X + k / 2, r.Y + k / 2, s - k, s - k);
                return;
            }
            Color renk = durum == Tur.Tamam ? Tema.Basari : durum == Tur.Uyari ? Tema.Uyari : durum == Tur.Hata ? Tema.Hata : Tema.Vurgu;
            using (var b = new SolidBrush(renk)) g.FillEllipse(b, r);
            using (var p = new Pen(Color.White, k))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                float x = r.X, y = r.Y;
                switch (durum)
                {
                    case Tur.Tamam:
                        g.DrawLines(p, new[] { new PointF(x + s * 0.28f, y + s * 0.52f), new PointF(x + s * 0.44f, y + s * 0.68f), new PointF(x + s * 0.73f, y + s * 0.36f) });
                        break;
                    case Tur.Hata:
                        g.DrawLine(p, x + s * 0.33f, y + s * 0.33f, x + s * 0.67f, y + s * 0.67f);
                        g.DrawLine(p, x + s * 0.67f, y + s * 0.33f, x + s * 0.33f, y + s * 0.67f);
                        break;
                    case Tur.Uyari:
                        g.DrawLine(p, x + s * 0.5f, y + s * 0.26f, x + s * 0.5f, y + s * 0.56f);
                        g.DrawLine(p, x + s * 0.5f, y + s * 0.74f, x + s * 0.5f, y + s * 0.745f);
                        break;
                    default:
                        using (var b2 = new SolidBrush(Color.White)) g.FillEllipse(b2, x + s * 0.36f, y + s * 0.36f, s * 0.28f, s * 0.28f);
                        break;
                }
            }
        }
    }

    /// <summary>Kenarlıksız pencerelerde sağ üstteki küçük kapatma çarpısı.</summary>
    internal sealed class KapatDugmesi : Control
    {
        bool uzerinde;

        public KapatDugmesi()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { uzerinde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { uzerinde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.White);
            float o = Tema.Olcek(this);
            if (uzerinde)
            {
                using (GraphicsPath yol = Tema.Yuvarlak(new RectangleF(0, 0, Width - 1, Height - 1), 6f * o))
                using (var b = new SolidBrush(Color.FromArgb(240, 239, 245))) g.FillPath(b, yol);
            }
            float m = Width * 0.34f;
            using (var p = new Pen(uzerinde ? Tema.YaziRengi : Tema.Soluk, 1.5f * o))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                g.DrawLine(p, m, m, Width - m, Height - m);
                g.DrawLine(p, Width - m, m, m, Height - m);
            }
        }
    }
}
