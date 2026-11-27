import math, sys
from PIL import Image, ImageDraw

def logo(boy):
    S = 1024
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    # degrade arka plan
    grad = Image.new("RGBA", (S, S))
    gd = ImageDraw.Draw(grad)
    c1, c2 = (136, 104, 255), (90, 54, 228)
    for y in range(S):
        t = y / (S - 1)
        gd.line([(0, y), (S, y)], fill=tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(3)) + (255,))
    maske = Image.new("L", (S, S), 0)
    ImageDraw.Draw(maske).rounded_rectangle([0, 0, S - 1, S - 1], radius=int(S * 0.24), fill=255)
    im.paste(grad, (0, 0), maske)
    d = ImageDraw.Draw(im)
    cx = cy = S / 2
    R, kal = S * 0.33, S * 0.075
    # yay: GDI+ -50 -> 240 (saat yönü, y aşağı). PIL arc da saat yönü, açılar aynı kural.
    d.arc([cx - R - kal / 2, cy - R - kal / 2, cx + R + kal / 2, cy + R + kal / 2], start=-50, end=240, fill="white", width=int(kal))
    # yuvarlak başlangıç ucu
    a0 = math.radians(-50)
    x0, y0 = cx + R * math.cos(a0), cy + R * math.sin(a0)
    d.ellipse([x0 - kal / 2, y0 - kal / 2, x0 + kal / 2, y0 + kal / 2], fill="white")
    a = math.radians(240)
    ux, uy = cx + R * math.cos(a), cy + R * math.sin(a)
    tx, ty = -math.sin(a), math.cos(a)
    nx, ny = math.cos(a), math.sin(a)
    L, W = S * 0.12, S * 0.105
    d.polygon([(ux + tx * L, uy + ty * L), (ux + nx * W, uy + ny * W), (ux - nx * W, uy - ny * W)], fill="white")
    tis = [(0.40,0.10),(0.45,0.16),(0.50,0.18),(0.55,0.16),(0.60,0.10),(0.78,0.16),(0.95,0.36),(0.84,0.46),(0.74,0.38),(0.74,0.92),(0.26,0.92),(0.26,0.38),(0.16,0.46),(0.05,0.36),(0.22,0.16)]
    ts = S * 0.36; ox = cx - ts / 2; oy = cy - ts / 2 + S * 0.005
    d.polygon([(ox + x * ts, oy + y * ts) for x, y in tis], fill="white")
    return im.resize((boy, boy), Image.LANCZOS)

buyuk = logo(256)
buyuk.save(sys.argv[1], format="ICO", sizes=[(16,16),(20,20),(24,24),(32,32),(40,40),(48,48),(64,64),(128,128),(256,256)])
buyuk.save(sys.argv[2])
