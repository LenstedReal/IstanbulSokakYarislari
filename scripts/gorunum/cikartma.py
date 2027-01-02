"""Yan cikartmalar (4:1, saydam) ve plaka harf tablosu. Cikti: Resources/Brand."""
import math, io, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R = Path(__file__).resolve().parents[2] / 'unity-game/Assets/_Project/Resources'
W, H, K = 2048, 512, 2
F = str(R / 'Fonts/Montserrat-BlackItalic.ttf')
TUR, BEY, SIY = (255, 106, 26, 255), (245, 246, 250, 255), (12, 13, 17, 255)


def yeni(): return Image.new('RGBA', (W * K, H * K), (0, 0, 0, 0))
def pol(d, p, c): d.polygon([(x * K, y * K) for x, y in p], fill=c)
def bant(d, x0, x1, y0, y1, c, e=.45): pol(d, [(x0 + (y1 - y0) * e, y0), (x1 + (y1 - y0) * e, y0), (x1, y1), (x0, y1)], c)


def kenar(im, n=7, renk=SIY):
    """Koyu dis cizgi: cikartma her boyada okunur."""
    a = im.getchannel('A').resize((W, H), Image.LANCZOS)
    g = a.filter(ImageFilter.MaxFilter(2 * n + 1)).resize(im.size, Image.LANCZOS)
    o = Image.new('RGBA', im.size, renk); o.putalpha(g); o.alpha_composite(im); return o


def yaz(im, t, boy, cx, cy, c, dis=None, kal=0):
    f = ImageFont.truetype(F, int(boy * K)); d = ImageDraw.Draw(im); b = d.textbbox((0, 0), t, font=f)
    x, y = cx * K - (b[0] + b[2]) / 2, cy * K - (b[1] + b[3]) / 2
    if dis: d.text((x, y), t, font=f, fill=dis, stroke_width=int(kal * K), stroke_fill=dis)
    d.text((x, y), t, font=f, fill=c)


def no34():
    im = yeni(); d = ImageDraw.Draw(im)
    for i, (y, h, x0, x1) in enumerate([(120, 26, 330, 760), (166, 54, 120, 720), (240, 34, 40, 690), (294, 62, 170, 650), (376, 24, 300, 600)]):
        c = BEY if i in (0, 2, 4) else TUR
        bant(d, x0, x1, y, y + h, c); bant(d, W - x1 - 60 - (y - 256) * .9, W - x0 - 60 - (y - 256) * .9, y, y + h, c)
    yaz(im, '34', 500, W / 2, H / 2, TUR, BEY, 17); return kenar(im, 9)


def oklar():
    im = yeni(); d = ImageDraw.Draw(im)
    for yon in (-1, 1):
        for i in range(7):
            x = W / 2 + yon * (150 + i * 122); k = 62 - i * 6.5; h = 200 - i * 17; u = yon * 92
            pol(d, [(x, 256 - h), (x + yon * k, 256 - h), (x + yon * k + u, 256), (x + yon * k, 256 + h), (x, 256 + h), (x + u, 256)], TUR if i % 2 == 0 else BEY)
    pol(d, [(W / 2 - 150, 256), (W / 2, 106), (W / 2 + 150, 256), (W / 2, 406)], BEY); pol(d, [(W / 2 - 118, 256), (W / 2, 138), (W / 2 + 118, 256), (W / 2, 374)], TUR)
    yaz(im, 'LR', 120, W / 2 - 2, 256, BEY); return kenar(im, 6)


def pence():
    im = yeni(); d = ImageDraw.Draw(im)
    for i in range(4):
        x = 330 + i * 330; c = TUR if i % 2 == 0 else BEY; u, a = [], []
        for t in np.linspace(0, 1, 50):
            px = x + 560 * t + 60 * math.sin(t * 3); py = 30 + 452 * (1 - t); w = 50 * math.sin(math.pi * min(1, t * 1.02)) ** .7 + 1
            u.append((px - w, py)); a.append((px + w, py))
        pol(d, u + a[::-1], c)
    return kenar(im, 7)


def istanbul():
    im = yeni(); d = ImageDraw.Draw(im)
    bant(d, 90, 1870, 26, 54, TUR); bant(d, 60, 1840, 436, 466, TUR);
    yaz(im, 'İSTANBUL', 280, W / 2, H / 2 + 2, BEY, SIY, 10); return kenar(im, 7)


def petek():
    im = yeni(); d = ImageDraw.Draw(im); r = 46
    for j in range(7):
        for i in range(30):
            x = 60 + i * r * 1.80 + (j % 2) * r * .90; y = 32 + j * r * 1.56; u = abs(x - W / 2) / (W / 2)
            if x < 50 or x > W - 50: continue
            q = r * .92 * max(0, 1.12 - u ** 1.5 * 1.05)
            if q < 7: continue
            pol(d, [(x + q * math.sin(a), y + q * math.cos(a)) for a in np.arange(6) * math.pi / 3], TUR if (i * 7 + j * 5) % 4 else BEY)
    return kenar(im, 3)


def dalga():
    im = yeni(); d = ImageDraw.Draw(im)
    for i, (c, k, y0) in enumerate([(BEY, 24, 120), (TUR, 56, 205), (BEY, 34, 300), (TUR, 26, 375)]):
        u, a = [], []
        for t in np.linspace(0, 1, 160):
            x = 50 + (W - 100) * t; y = y0 + 52 * math.sin(t * 2 * math.pi * 1.5 + .35 * i); w = k * math.sin(math.pi * t) ** .45 * (.75 + .25 * math.cos(t * 9.4))
            u.append((x, y - w)); a.append((x, y + w))
        pol(d, u + a[::-1], c)
    return kenar(im, 6)


def buyut(no):
    """1..6: duz renkli eski cizimleri iki kat cozunurluge keskin tasir."""
    p = R / f'Brand/cikartma_{no}.png'; im = Image.open(p).convert('RGBA')
    if im.width >= W: return
    b = np.asarray(im).astype(float); al = b[..., 3:] / 255; rgb = b[..., :3] * al
    bg = lambda x: np.stack([np.asarray(Image.fromarray(x[..., i].astype('f4')).resize((W * 2, H * 2), Image.BICUBIC)) for i in range(x.shape[-1])], -1)
    A = bg(al); C = bg(rgb) / np.maximum(A, .02); pal = np.array([TUR[:3], BEY[:3], SIY[:3]], float)
    k = ((C[..., None, :] - pal) ** 2).sum(-1).argmin(-1)
    o = np.dstack([pal[k], (A[..., 0] > .5) * 255]).astype('u1'); Image.fromarray(o).resize((W, H), Image.LANCZOS).save(p, optimize=True)


def sizdir(im):
    """Saydam piksellerin rengi komsudan gelir: kucuk mip'lerde koyu/acik hale olmaz."""
    a = np.asarray(im).copy(); m = a[..., 3] < 8; a[m, :3] = SIY[:3]; return Image.fromarray(a)


HARF = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789ÇĞİÖŞÜÄÑ-.'
def harfler():
    """Plaka harfleri: tek satir, gri; buyuk harf 160 px, ust bosluk 50, alt bosluk 46."""
    f = ImageFont.truetype('/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf', 225 * 4)
    ax = [str(a['name']) for a in f.get_variation_axes()]; f.set_variation_by_axes([700 if 'eight' in a else 84 for a in ax])
    bb = f.getbbox('H'); olc = 160 / (bb[3] - bb[1]); ust = bb[1]; g = []; w = []
    for ch in HARF:
        b = f.getbbox(ch); t = Image.new('L', (b[2] - b[0] + 8, 2000)); ImageDraw.Draw(t).text((4 - b[0], 400), ch, font=f, fill=255)
        y0 = 400 + ust - 50 / olc; t = t.crop((0, int(y0), t.width, int(y0 + 256 / olc))); t = t.resize((max(8, round(t.width * olc)), 256), Image.LANCZOS); g.append(t); w.append(t.width)
    im = Image.new('L', (sum(w) + 2 * len(w), 256)); x = 0; X = []
    for t in g: im.paste(t, (x, 0)); X.append(x); x += t.width + 2
    q = io.BytesIO(); im.save(q, 'PNG', optimize=True); (R / 'Brand/plaka_harf.bytes').write_bytes(q.getvalue())
    print('EN =', ', '.join(map(str, w))); print(im.size, len(q.getvalue())); im.save('/tmp/harf.png')


if __name__ == '__main__':
    for n in range(1, 7): buyut(n)
    for n, fn in enumerate((no34, oklar, pence, istanbul, petek, dalga), 7): sizdir(fn().resize((W, H), Image.LANCZOS)).save(R / f'Brand/cikartma_{n}.png', optimize=True)
    harfler()
