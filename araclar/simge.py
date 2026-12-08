"""Program simgesi: mor zemin, ön beden kalıbı (dikiş payı çizgisi, boy ipliği oku, yan pens)
ve sağ altta harici disk.

Kullanım:  python3 araclar/simge.py          (proje kökünden; pip install pillow shapely)
Üretir:    simge.ico (16-256), logo.png (256, pencere logosu), logo_kucuk.png (88, küçük logo),
           araclar/simge_onizleme.png
"""
import math, os
from PIL import Image, ImageDraw
from shapely.geometry import Polygon

S = 1024
MOR1, MOR2 = (136, 104, 255), (90, 54, 228)
CIZGI = (96, 60, 232, 255)
BEYAZ = (255, 255, 255, 255)


def bez(p0, p1, p2, p3, n=40):
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c, d = (1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3
        out.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return out


def arka():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    grad = Image.new("RGBA", (S, S))
    gd = ImageDraw.Draw(grad)
    for y in range(S):
        t = y / (S - 1)
        gd.line([(0, y), (S, y)], fill=tuple(int(MOR1[i] + (MOR2[i] - MOR1[i]) * t) for i in range(3)) + (255,))
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, S - 1, S - 1], radius=int(S * 0.24), fill=255)
    im.paste(grad, (0, 0), m)
    return im


def beden():
    """Ön beden kalıbı, birim kutuda (x 0..1, y 0..1.15). Sol kenar ön orta."""
    P0, P1, P2, P3, P4, P5 = (0.00, 0.22), (0.36, 0.00), (0.84, 0.11), (1.00, 0.52), (0.95, 1.15), (0.00, 1.15)
    yol = bez(P0, (0.22, 0.22), (0.36, 0.13), P1)      # yaka
    yol += [P2]                                          # omuz
    yol += bez(P2, (0.77, 0.30), (0.80, 0.50), P3)[1:]  # kol oyuğu
    yol += [P4, P5]                                      # yan dikiş, etek
    return yol


def kesikli(d, pts, kal, renk, dolu, bos):
    pts = list(pts) + [pts[0]]
    kalan, ciz = dolu, True
    for i in range(len(pts) - 1):
        (x1, y1), (x2, y2) = pts[i], pts[i + 1]
        L = math.hypot(x2 - x1, y2 - y1)
        t = 0.0
        while L > 0 and t < L:
            adim = min(kalan, L - t)
            if ciz:
                d.line([(x1 + (x2 - x1) * t / L, y1 + (y2 - y1) * t / L),
                        (x1 + (x2 - x1) * (t + adim) / L, y1 + (y2 - y1) * (t + adim) / L)], fill=renk, width=int(kal))
            t += adim
            kalan -= adim
            if kalan <= 1e-6:
                ciz = not ciz
                kalan = dolu if ciz else bos


def ok(d, a, b, kal, renk, uc):
    d.line([a, b], fill=renk, width=int(kal))
    for p, q in ((a, b), (b, a)):
        vx, vy = q[0] - p[0], q[1] - p[1]
        L = math.hypot(vx, vy); vx /= L; vy /= L
        nx, ny = -vy, vx
        d.polygon([p, (p[0] + vx * uc + nx * uc * 0.62, p[1] + vy * uc + ny * uc * 0.62),
                   (p[0] + vx * uc - nx * uc * 0.62, p[1] + vy * uc - ny * uc * 0.62)], fill=renk)


def kalip(im, ox, oy, k, detay):
    """detay 0: sadece parça; 1: + boy ipliği oku ve pens; 2: + dikiş payı çizgisi"""
    T = lambda pts: [(ox + x * k, oy + y * k) for x, y in pts]
    d = ImageDraw.Draw(im)
    d.polygon(T(beden()), fill=BEYAZ)
    if detay >= 2:
        ic = Polygon(beden()).buffer(-0.075, join_style=2)
        kesikli(d, T(list(ic.exterior.coords)[:-1]), k * 0.03, CIZGI, k * 0.075, k * 0.05)
    if detay >= 1:
        a, b = T([(0.24, 0.36), (0.24, 0.98)])
        ok(d, a, b, k * 0.05, CIZGI, k * 0.12)
        p1, tepe, p2 = T([(0.985, 0.62), (0.58, 0.70), (0.98, 0.78)])   # yan pens
        d.line([p1, tepe, p2], fill=CIZGI, width=int(k * 0.045), joint="curve")


def disk(im, x0, y0, x1, y1, detay):
    d = ImageDraw.Draw(im)
    govde, ust, led = (42, 28, 98, 255), (70, 52, 150, 255), (84, 238, 160, 255)
    h = y1 - y0; r = h * 0.22; ust_h = h * 0.26
    d.rounded_rectangle([x0, y0, x1, y1], radius=r, fill=govde)
    d.rounded_rectangle([x0, y0, x1, y0 + ust_h + r], radius=r, fill=ust)
    d.rectangle([x0, y0 + ust_h, x1, y0 + ust_h + r], fill=govde)
    cy = y0 + ust_h + (h - ust_h) / 2
    lr = h * (0.085 if detay else 0.11)
    d.ellipse([x1 - h * 0.42 - lr, cy - lr, x1 - h * 0.42 + lr, cy + lr], fill=led)
    if detay:
        for i in range(3):
            xx = x0 + h * 0.34 + i * h * 0.17
            d.rounded_rectangle([xx, cy - h * 0.16, xx + h * 0.07, cy + h * 0.16], radius=h * 0.035, fill=ust)


def simge(detay):
    im = arka()
    kalip(im, S * 0.12, S * 0.09, S * 0.57, detay)
    x0, y0, x1, y1 = S * 0.42, S * 0.60, S * 0.90, S * 0.86
    g = S * 0.032
    ImageDraw.Draw(im).rounded_rectangle([x0 - g, y0 - g, x1 + g, y1 + g], radius=(y1 - y0) * 0.22 + g, fill=(104, 72, 238, 255))
    disk(im, x0, y0, x1, y1, detay)
    return im


if __name__ == "__main__":
    kok = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    b = {d: simge(d) for d in (0, 1, 2)}
    boy = lambda n: b[0 if n <= 24 else 1 if n <= 48 else 2].resize((n, n), Image.LANCZOS)
    olculer = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    kareler = [boy(n) for n in olculer]
    kareler[-1].save(os.path.join(kok, "simge.ico"), format="ICO", sizes=[(n, n) for n in olculer], append_images=kareler[:-1])
    boy(256).save(os.path.join(kok, "logo.png"))
    b[1].resize((88, 88), Image.LANCZOS).save(os.path.join(kok, "logo_kucuk.png"))
    on = Image.new("RGBA", (sum(olculer) + 20 * len(olculer) + 20, 300), (246, 245, 250, 255))
    x = 20
    for n, im in zip(olculer, kareler):
        on.paste(im, (x, 150 - n // 2), im); x += n + 20
    on.save(os.path.join(kok, "araclar", "simge_onizleme.png"))
    print("simge.ico, logo.png, logo_kucuk.png yazıldı")
