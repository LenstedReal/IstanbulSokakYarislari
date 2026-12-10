#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - worldforge texture painters (numpy + PIL).

Atlas: one 2048 page per track with three aligned layers
  albedo  (sRGB RGB)                       -> baseColorTexture of 'w_atlas'
  emission(sRGB RGB, lit windows / signs)  -> emissiveTexture of 'w_atlas'
  mask    (R,G = tangent normal xy, B = smoothness), written at 1024 as <track>_v2_mask.bytes (linear)
Cells are packed with a shelf packer (4 px gutter, edge-extended) and addressed by name; tiling wall cells
repeat inside their cell because the geometry is split on the cell grid (geo.grid_rect).
"""
import math, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

GF = '/usr/share/fonts/truetype/google-fonts/ofl/'
FONTS = {
    'anton': GF + 'anton/Anton-Regular.ttf',
    'archivo': GF + 'archivoblack/ArchivoBlack-Regular.ttf',
    'fira': GF + 'firasans/FiraSans-Black.ttf',
    'firab': GF + 'firasans/FiraSans-Bold.ttf',
    'serif': '/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf',
    'sans': '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf',
    'mont': os.path.join(os.path.dirname(__file__), '..', '..', 'Assets', '_Project', 'Resources', 'Fonts', 'Montserrat-Bold.ttf'),
}


def font(name, size):
    try:
        return ImageFont.truetype(FONTS[name], int(size))
    except Exception:
        return ImageFont.truetype(FONTS['sans'], int(size))


# ------------------------------------------------------------------------------------------------ noise
def noise(rng, h, w, scale, ax=1.0, ay=1.0):
    """Periodic gaussian filtered noise (tiles in both axes), unit variance; scale = feature size px."""
    wn = rng.standard_normal((h, w)).astype(np.float32)
    fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.rfftfreq(w)[None, :]
    s = 1.0 / max(scale, 0.5)
    G = np.exp(-((fx * ax) ** 2 + (fy * ay) ** 2) / (2 * s * s))
    o = np.fft.irfft2(np.fft.rfft2(wn) * G, s=(h, w)).astype(np.float32)
    return (o - o.mean()) / (o.std() + 1e-9)


def fbm(rng, h, w, base, octaves=4, gain=0.55, ax=1.0, ay=1.0):
    o = np.zeros((h, w), np.float32); a = 1.0; t = 0.0
    for i in range(octaves):
        o += noise(rng, h, w, max(base / 2 ** i, 0.6), ax, ay) * a; t += a * a; a *= gain
    return o / math.sqrt(t)


def s01(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rgb(c):
    return np.asarray(c, np.float32).reshape(1, 1, 3)


class Cell:
    """A painted cell: albedo (h,w,3), emission (h,w,3), height (h,w), smooth (h,w) all float32."""

    def __init__(self, h, w, col=(0.5, 0.5, 0.5), sm=0.3):
        self.a = np.ones((h, w, 3), np.float32) * rgb(col)
        self.e = np.zeros((h, w, 3), np.float32)
        self.h = np.zeros((h, w), np.float32)
        self.s = np.full((h, w), sm, np.float32)

    @property
    def shape(self):
        return self.h.shape

    def rect(self, x0, y0, x1, y1, col=None, e=None, ht=None, sm=None):
        x0, y0, x1, y1 = [int(round(v)) for v in (x0, y0, x1, y1)]
        if col is not None:
            self.a[y0:y1, x0:x1] = rgb(col)
        if e is not None:
            self.e[y0:y1, x0:x1] = rgb(e)
        if ht is not None:
            self.h[y0:y1, x0:x1] = ht
        if sm is not None:
            self.s[y0:y1, x0:x1] = sm

    def paste(self, other, x, y):
        h, w = other.shape
        self.a[y:y + h, x:x + w] = other.a; self.e[y:y + h, x:x + w] = other.e
        self.h[y:y + h, x:x + w] = other.h; self.s[y:y + h, x:x + w] = other.s

    def grime(self, rng, amt=0.25, streak=True):
        h, w = self.shape
        n = fbm(rng, h, w, max(h, w) / 3, 4)
        d = 1 - amt * s01(n, -0.3, 1.6)
        if streak:
            st = noise(rng, h, w, 3, ax=0.08, ay=1.0)
            d *= 1 - amt * 0.6 * s01(st, 0.6, 2.2) * np.linspace(0.4, 1.0, h)[:, None]
        self.a *= d[..., None]


def text_layer(size, text, fnt, fsize, pos='center', fill=255, stroke=0, spacing=0):
    """Grayscale mask (h,w) with text."""
    w, h = size
    im = Image.new('L', (w, h), 0)
    d = ImageDraw.Draw(im)
    f = font(fnt, fsize)
    bb = d.textbbox((0, 0), text, font=f, stroke_width=stroke)
    tw, th = bb[2] - bb[0], bb[3] - bb[1]
    # shrink to fit
    while tw > w * 0.92 and fsize > 8:
        fsize *= 0.9; f = font(fnt, fsize)
        bb = d.textbbox((0, 0), text, font=f, stroke_width=stroke); tw, th = bb[2] - bb[0], bb[3] - bb[1]
    x = (w - tw) / 2 - bb[0]; y = (h - th) / 2 - bb[1]
    if pos == 'left':
        x = w * 0.05 - bb[0]
    d.text((x, y), text, font=f, fill=fill, stroke_width=stroke, stroke_fill=fill)
    return np.asarray(im, np.float32) / 255.0


# ------------------------------------------------------------------------------------------------ atlas
class Atlas:
    def __init__(self, size=2048, pad=4):
        self.S = size; self.pad = pad
        self.A = np.zeros((size, size, 3), np.float32)
        self.E = np.zeros((size, size, 3), np.float32)
        self.Hh = np.zeros((size, size), np.float32)
        self.Sm = np.full((size, size), 0.3, np.float32)
        self.cells = {}
        self.x = 0; self.y = 0; self.row = 0

    def put(self, name, cell, tile=False):
        h, w = cell.shape
        p = self.pad
        if self.x + w + 2 * p > self.S:
            self.x = 0; self.y += self.row; self.row = 0
        if self.y + h + 2 * p > self.S:
            raise RuntimeError('atlas full at ' + name)
        x0, y0 = self.x + p, self.y + p
        sl = (slice(y0, y0 + h), slice(x0, x0 + w))
        self.A[sl] = cell.a; self.E[sl] = cell.e; self.Hh[sl] = cell.h; self.Sm[sl] = cell.s
        # gutter: wrap (tiling) or clamp
        for L in (self.A, self.E, self.Hh, self.Sm):
            blk = L[y0:y0 + h, x0:x0 + w]
            if tile:
                ext = np.take(np.take(blk, np.arange(-p, w + p) % w, axis=1), np.arange(-p, h + p) % h, axis=0)
            else:
                ext = np.take(np.take(blk, np.clip(np.arange(-p, w + p), 0, w - 1), axis=1), np.clip(np.arange(-p, h + p), 0, h - 1), axis=0)
            L[y0 - p:y0 + h + p, x0 - p:x0 + w + p] = ext
        S = float(self.S)
        ins = 0.5 if tile else 1.0
        self.cells[name] = ((x0 + ins) / S, (y0 + ins) / S, (x0 + w - ins) / S, (y0 + h - ins) / S)
        self.x += w + 2 * p; self.row = max(self.row, h + 2 * p)
        return self.cells[name]

    def uv(self, name):
        return self.cells[name]

    def sub(self, name, fx0, fy0, fx1, fy1):
        """Sub rectangle of a cell in fractions (fy from top)."""
        u0, v0, u1, v1 = self.cells[name]
        return (u0 + (u1 - u0) * fx0, v0 + (v1 - v0) * fy0, u0 + (u1 - u0) * fx1, v0 + (v1 - v0) * fy1)

    def fill_ratio(self):
        return (self.y + self.row) / self.S

    def images(self, mask_size=1024):
        a = Image.fromarray((np.clip(self.A, 0, 1) * 255 + 0.5).astype(np.uint8))
        e = Image.fromarray((np.clip(self.E, 0, 1) * 255 + 0.5).astype(np.uint8))
        # normal from height (height in metres-ish units scaled per px)
        H = self.Hh
        gx = (np.roll(H, -1, 1) - np.roll(H, 1, 1)) * 0.5
        gy = (np.roll(H, -1, 0) - np.roll(H, 1, 0)) * 0.5
        k = 3.0
        nx = -gx * k; ny = gy * k     # image y down -> tangent +v is up
        nz = np.ones_like(nx)
        L = np.sqrt(nx * nx + ny * ny + nz * nz)
        m = np.stack([nx / L * 0.5 + 0.5, ny / L * 0.5 + 0.5, np.clip(self.Sm, 0, 1) * 0.5], -1)
        mi = Image.fromarray((m * 255 + 0.5).astype(np.uint8)).resize((mask_size, mask_size), Image.BOX)
        return a, e, mi


# ------------------------------------------------------------------------------------------------ surfaces
def plaster(rng, w, h, col, dirt=0.3, sm=0.22):
    c = Cell(h, w, col, sm)
    n = fbm(rng, h, w, w / 6, 5)
    c.a *= (1 + 0.07 * n)[..., None]
    # patched / repainted areas
    p = s01(fbm(rng, h, w, w / 3, 3), 0.4, 0.9)
    c.a = c.a * (1 - 0.12 * p[..., None]) + rgb(col) * 0.92 * 0.12 * p[..., None]
    c.h += n * 0.15 + p * 0.3
    cr = np.clip(1 - np.abs(fbm(rng, h, w, w / 4, 4)) * 14, 0, 1) ** 4
    c.a *= (1 - 0.25 * cr)[..., None]; c.h -= cr * 0.4
    c.grime(rng, dirt)
    return c


def ashlar(rng, w, h, col, rows=4, cols=2, joint=3, rustic=False, sm=0.25):
    c = Cell(h, w, col, sm)
    n = fbm(rng, h, w, w / 8, 5)
    rh = h / rows
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    r = np.floor(yy / rh)
    off = (r % 2) * (w / cols / 2)
    bx = (xx + off) % (w / cols)
    by = yy % rh
    dj = np.minimum(np.minimum(bx, w / cols - bx), np.minimum(by, rh - by))
    j = dj < joint
    bev = s01(dj, joint, joint + (10 if rustic else 3))
    tone = noise(rng, rows * 2, cols * 2 + 2, 1.0)
    ti = tone[(r.astype(int) % (rows * 2)), (np.floor((xx + off) / (w / cols)).astype(int) % (cols * 2 + 2))]
    c.a *= (1 + 0.06 * ti + 0.06 * n)[..., None]
    c.a = np.where(j[..., None], c.a * 0.55, c.a)
    c.h = bev * (1.2 if rustic else 0.6) + n * 0.12
    c.s = np.where(j, 0.15, sm)
    c.grime(rng, 0.25)
    return c


def brick(rng, w, h, col, rows=16, cols=4, sm=0.2):
    c = Cell(h, w, col, sm)
    rh = h / rows; bw = w / cols
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    r = np.floor(yy / rh); off = (r % 2) * bw / 2
    bx = (xx + off) % bw; by = yy % rh
    dj = np.minimum(np.minimum(bx, bw - bx), np.minimum(by, rh - by))
    tone = rng.uniform(-1, 1, (rows, cols * 2 + 2)).astype(np.float32)
    ti = tone[r.astype(int) % rows, np.floor((xx + off) / bw).astype(int) % (cols * 2 + 2)]
    n = fbm(rng, h, w, 6, 3)
    c.a *= (1 + 0.12 * ti + 0.05 * n)[..., None]
    mort = dj < 1.6
    c.a = np.where(mort[..., None], rgb((0.42, 0.40, 0.37)), c.a)
    c.h = s01(dj, 1.0, 2.5) * 0.6 + n * 0.1
    c.grime(rng, 0.2)
    return c


def boards(rng, w, h, col, n_boards=10, sm=0.25):
    c = Cell(h, w, col, sm)
    yy = np.arange(h, dtype=np.float32)[:, None]
    bh = h / n_boards
    f = (yy % bh) / bh
    c.h = (np.broadcast_to(f, (h, w)) * 0.6).copy()
    shade = 0.75 + 0.25 * f
    grain = noise(rng, h, w, 2, ax=0.05, ay=1.0)
    c.a *= (shade * (1 + 0.05 * grain))[..., None]
    c.grime(rng, 0.2)
    return c


def concrete(rng, w, h, col, panels=2, sm=0.2):
    c = Cell(h, w, col, sm)
    n = fbm(rng, h, w, w / 5, 5)
    c.a *= (1 + 0.08 * n)[..., None]
    for k in range(1, panels):
        x = int(w * k / panels); c.rect(x - 1, 0, x + 1, h, col=np.array(col) * 0.6, ht=-0.5)
    for i in range(6):
        x, y = rng.integers(8, w - 8), rng.integers(8, h - 8)
        c.rect(x - 2, y - 2, x + 2, y + 2, col=np.array(col) * 0.7)
    c.grime(rng, 0.35)
    return c


def curtain_glass(rng, w, h, tint=(0.08, 0.11, 0.14), lit=0.35, cols=4, rows=4, warm=False):
    """Office curtain wall: mullion grid, glass panes with some lit rooms."""
    c = Cell(h, w, tint, 0.92)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    grad = np.linspace(0.6, 1.4, h)[:, None]
    c.a *= grad[..., None]
    pw, ph = w / cols, h / rows
    for i in range(cols):
        for j in range(rows):
            if rng.random() < lit:
                col = np.array((1.0, 0.86, 0.66) if (warm or rng.random() < 0.35) else (0.78, 0.88, 1.0))
                x0, y0 = i * pw + 2, j * ph + 2
                inten = rng.uniform(0.25, 0.8)
                c.a[int(y0):int(y0 + ph - 4), int(x0):int(x0 + pw - 4)] = col * 0.45 * inten
                e = col * inten
                sub = c.e[int(y0):int(y0 + ph - 4), int(x0):int(x0 + pw - 4)]
                gy = np.linspace(1.0, 0.55, sub.shape[0])[:, None, None]
                c.e[int(y0):int(y0 + ph - 4), int(x0):int(x0 + pw - 4)] = e * gy
                # ceiling lights strip
                c.e[int(y0) + 2:int(y0) + 4, int(x0) + 4:int(x0 + pw - 8)] = col * 1.0
    m = (np.minimum(xx % pw, pw - xx % pw) < 2.5) | (np.minimum(yy % ph, ph - yy % ph) < 2.5)
    c.a[m] = (0.10, 0.105, 0.11); c.e[m] = 0; c.h = np.where(m, 0.8, 0.0); c.s = np.where(m, 0.6, 0.93)
    return c


# ------------------------------------------------------------------------------------------------ windows
def window(rng, w, h, kind='lit', frame=(0.85, 0.83, 0.78), arch=False, wall=(0.7, 0.6, 0.5), shutters=False):
    """Window glass cell: frame + mullions + interior (lit warm/cool, dim TV, dark reflective)."""
    c = Cell(h, w, (0.02, 0.025, 0.035), 0.95)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w; v = yy / h
    if kind in ('lit', 'warm', 'cool', 'tv'):
        if kind == 'cool':
            base = np.array((0.75, 0.85, 1.0))
        elif kind == 'tv':
            base = np.array((0.45, 0.55, 1.0))
        else:
            base = np.array([(1.0, 0.78, 0.5), (1.0, 0.85, 0.62), (1.0, 0.72, 0.45)][rng.integers(3)])
        lamp = np.exp(-((u - rng.uniform(0.35, 0.65)) ** 2 / 0.08 + (v - 0.15) ** 2 / 0.12))
        room = (0.35 + 0.65 * lamp) * (0.5 + 0.5 * v * 0)
        inten = rng.uniform(0.45, 1.0) * (0.5 if kind == 'tv' else 1.0)
        intr = base[None, None, :] * room[..., None] * inten
        # interior furniture silhouettes (lower half), curtains on the sides
        fur = s01(v, 0.62, 0.66) * (rng.random() < 0.7)
        intr *= (1 - 0.6 * fur)[..., None]
        cw = rng.uniform(0.12, 0.3)
        cur = ((u < cw) | (u > 1 - cw)).astype(np.float32)
        ccol = np.array([(0.85, 0.75, 0.55), (0.7, 0.25, 0.2), (0.9, 0.9, 0.85), (0.5, 0.6, 0.4)][rng.integers(4)])
        folds = 0.75 + 0.25 * np.sin(xx * 0.9)
        intr = intr * (1 - cur[..., None]) + (ccol * base * 0.7 * inten)[None, None, :] * (cur * folds)[..., None]
        c.a = intr * 0.5 + 0.03
        c.e = intr
        c.s[:] = 0.9
    else:
        # dark glass with sky reflection gradient and a faint streetlight smear
        g = np.linspace(0.10, 0.02, h)[:, None]
        c.a = np.broadcast_to((g[..., None] * np.array([0.55, 0.65, 1.0])), (h, w, 3)).copy()
        sm = s01(noise(rng, h, w, w / 3), 0.8, 2.0)
        c.a += sm[..., None] * np.array([0.10, 0.08, 0.05])
        c.s[:] = 0.97
        if kind == 'curtain':
            ccol = np.array([(0.55, 0.45, 0.35), (0.5, 0.2, 0.15), (0.6, 0.6, 0.55)][rng.integers(3)])
            c.a = ccol * (0.75 + 0.25 * np.sin(xx * 0.8))[..., None] * 0.25
            c.e = ccol * 0.06 * np.ones((h, w, 1))
            c.s[:] = 0.5
    if shutters:
        # Ottoman wooden shutters (kepenk) half closed on the lower part
        sh = (v > 0.45)
        sl = 0.7 + 0.3 * ((yy % 6) / 6)
        wood = np.array((0.30, 0.20, 0.12)) if rng.random() < 0.5 else np.array((0.18, 0.28, 0.22))
        c.a[sh] = (wood[None, :] * sl[sh][:, None])
        c.e[sh] = 0; c.s[sh] = 0.3; c.h[sh] = (yy[sh] % 6) / 6 * 0.5
    # frame + mullions
    fr = max(2, int(w * 0.06))
    f = (xx < fr) | (xx >= w - fr) | (yy < fr) | (yy >= h - fr)
    f |= (np.abs(xx - w / 2) < fr * 0.6)
    f |= (np.abs(yy - h * 0.32) < fr * 0.6)
    if arch:
        # round arch: above the springing line the corners are wall/stone
        cy = w / 2
        out = (yy < cy) & ((xx - w / 2) ** 2 + (yy - cy) ** 2 > (w / 2 - 1) ** 2)
        ring = (yy < cy) & ~out & ((xx - w / 2) ** 2 + (yy - cy) ** 2 > (w / 2 - fr - 1) ** 2)
        c.a[out] = wall; c.e[out] = 0; c.s[out] = 0.25; c.h[out] = 0.6
        f |= ring
        f &= ~out
    c.a[f] = frame; c.e[f] = 0; c.s[f] = 0.4; c.h[f] = 1.0
    return c


# ------------------------------------------------------------------------------------------------ shops & signs
SHOPS = {
    'cafe': ((1.0, 0.74, 0.45), 'cafe'), 'market': ((0.85, 0.95, 1.0), 'shelves'), 'kebap': ((1.0, 0.8, 0.55), 'counter'),
    'jewel': ((1.0, 0.92, 0.75), 'cases'), 'books': ((1.0, 0.8, 0.55), 'shelves'), 'pharmacy': ((0.85, 1.0, 0.92), 'shelves'),
    'fashion': ((1.0, 0.95, 0.9), 'mannequin'), 'bakery': ((1.0, 0.82, 0.5), 'counter'), 'phone': ((0.8, 0.9, 1.0), 'cases'),
}


def shopfront(rng, w, h, kind='cafe', frame=(0.12, 0.12, 0.12)):
    """Lit shop interior seen through glass (emissive), with mullions."""
    if kind == 'shutter':
        c = Cell(h, w, (0.42, 0.43, 0.45), 0.45)
        yy = np.arange(h)[:, None].astype(np.float32)
        c.h = np.broadcast_to(((yy % 5) / 5) * 0.6, (h, w)).copy()
        c.a *= (0.8 + 0.2 * ((yy % 5) / 5))[..., None]
        # graffiti tags
        im = Image.new('RGB', (w, h)); d = ImageDraw.Draw(im)
        for _ in range(3):
            col = tuple(int(x) for x in rng.integers(60, 255, 3))
            d.text((rng.integers(0, w // 2), rng.integers(0, h // 2)), rng.choice(['ZEK', 'KRAL', '34', 'ASİ', 'BOZ']),
                   font=font('anton', h * rng.uniform(0.25, 0.4)), fill=col)
        g = np.asarray(im, np.float32) / 255.0
        msk = g.max(2) > 0.05
        c.a[msk] = c.a[msk] * 0.3 + g[msk] * 0.6
        c.grime(rng, 0.3)
        return c
    col, layout = SHOPS[kind]
    col = np.array(col)
    c = Cell(h, w, (0.1, 0.1, 0.1), 0.92)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    u = xx / w; v = yy / h
    light = 0.55 + 0.45 * np.exp(-((v - 0.05) ** 2) / 0.05)
    inter = col[None, None, :] * light[..., None]
    im = Image.new('RGB', (w, h), (0, 0, 0)); d = ImageDraw.Draw(im)
    pal = [(200, 60, 50), (60, 140, 200), (230, 200, 80), (90, 170, 90), (220, 120, 40), (240, 240, 240), (150, 80, 160)]
    if layout == 'shelves':
        for r in range(4):
            y = int(h * (0.25 + r * 0.17))
            d.rectangle([0, y, w, y + 3], fill=(60, 50, 40))
            x = 2
            while x < w:
                bw = int(rng.integers(4, 12)); bh = int(rng.integers(10, int(h * 0.14)))
                d.rectangle([x, y - bh, x + bw, y - 1], fill=tuple(int(c_ * rng.uniform(0.6, 1)) for c_ in pal[rng.integers(len(pal))]))
                x += bw + 1
    elif layout == 'cafe':
        for k in range(4):
            x = int(w * (0.12 + 0.24 * k))
            d.ellipse([x - 10, int(h * 0.62), x + 10, int(h * 0.66)], fill=(70, 45, 30))
            d.rectangle([x - 2, int(h * 0.64), x + 2, int(h * 0.85)], fill=(40, 30, 20))
            # seated people silhouettes
            if rng.random() < 0.7:
                px = x + int(rng.integers(-16, 16))
                d.ellipse([px - 5, int(h * 0.45), px + 5, int(h * 0.52)], fill=(35, 25, 20))
                d.rectangle([px - 8, int(h * 0.52), px + 8, int(h * 0.72)], fill=tuple(int(c_ * 0.5) for c_ in pal[rng.integers(len(pal))]))
        for k in range(3):
            x = int(w * (0.2 + 0.3 * k))
            d.ellipse([x - 6, int(h * 0.06), x + 6, int(h * 0.12)], fill=(255, 230, 170))
    elif layout == 'counter':
        d.rectangle([0, int(h * 0.55), w, int(h * 0.75)], fill=(150, 140, 130))
        d.rectangle([int(w * 0.1), int(h * 0.25), int(w * 0.9), int(h * 0.5)], fill=(120, 60, 30))
        for k in range(6):
            x = int(w * (0.12 + 0.13 * k))
            d.rectangle([x, int(h * 0.3), x + int(w * 0.08), int(h * 0.36)], fill=(230, 200, 120))
        px = int(w * rng.uniform(0.3, 0.7))
        d.ellipse([px - 8, int(h * 0.28), px + 8, int(h * 0.38)], fill=(60, 40, 30))
        d.rectangle([px - 12, int(h * 0.38), px + 12, int(h * 0.56)], fill=(235, 235, 235))
    elif layout == 'cases':
        for k in range(3):
            x0 = int(w * (0.05 + 0.32 * k))
            d.rectangle([x0, int(h * 0.55), x0 + int(w * 0.28), int(h * 0.8)], fill=(200, 200, 210))
            for j in range(5):
                d.ellipse([x0 + 6 + j * 12, int(h * 0.6), x0 + 12 + j * 12, int(h * 0.64)], fill=(255, 240, 180))
        d.rectangle([0, int(h * 0.15), w, int(h * 0.45)], fill=(90, 90, 100))
    elif layout == 'mannequin':
        for k in range(3):
            x = int(w * (0.2 + 0.3 * k))
            d.ellipse([x - 6, int(h * 0.2), x + 6, int(h * 0.28)], fill=(220, 200, 180))
            d.polygon([(x - 14, int(h * 0.3)), (x + 14, int(h * 0.3)), (x + 18, int(h * 0.75)), (x - 18, int(h * 0.75))],
                      fill=pal[rng.integers(len(pal))])
    g = np.asarray(im, np.float32) / 255.0
    msk = g.max(2) > 0
    inter = np.where(msk[..., None], g * light[..., None] * 1.1, inter * 0.55)
    c.e = inter * 0.9
    c.a = inter * 0.35 + 0.02
    # mullions + door frame
    fr = 3
    m = (xx < fr) | (xx >= w - fr) | (yy < fr) | (yy >= h - fr) | (np.abs(xx - w * 0.5) < 2)
    m |= (np.abs(yy - h * 0.82) < 2)
    c.a[m] = frame; c.e[m] = 0; c.s[m] = 0.5; c.h[m] = 1.0
    # posters/stickers on glass bottom
    return c


SIGN_STYLES = [
    # bg, text colour, font, emissive part ('text' | 'bg' | 'both')
    ((0.55, 0.04, 0.05), (1.0, 0.95, 0.85), 'archivo', 'both'),
    ((0.03, 0.03, 0.03), (1.0, 0.78, 0.35), 'serif', 'text'),
    ((0.05, 0.25, 0.12), (0.95, 1.0, 0.95), 'fira', 'both'),
    ((0.9, 0.88, 0.82), (0.6, 0.05, 0.05), 'anton', 'bg'),
    ((0.04, 0.08, 0.25), (0.9, 0.95, 1.0), 'fira', 'both'),
    ((0.08, 0.06, 0.05), (1.0, 0.35, 0.55), 'mont', 'text'),
    ((0.95, 0.75, 0.1), (0.1, 0.08, 0.05), 'anton', 'bg'),
    ((0.03, 0.03, 0.04), (0.3, 0.9, 1.0), 'mont', 'text'),
]


def sign(rng, w, h, text, style=None, sub=None):
    bg, fg, fnt, emis = SIGN_STYLES[style if style is not None else rng.integers(len(SIGN_STYLES))]
    c = Cell(h, w, bg, 0.6)
    t = text_layer((w, h if not sub else int(h * 0.72)), text, fnt, h * (0.62 if not sub else 0.5))
    if sub:
        tt = np.zeros((h, w), np.float32); tt[:t.shape[0]] = t
        ts = text_layer((w, h - t.shape[0]), sub, 'firab', (h - t.shape[0]) * 0.7)
        tt[t.shape[0]:] = np.maximum(tt[t.shape[0]:], ts)
        t = tt
    c.a = c.a * (1 - t[..., None]) + rgb(fg) * t[..., None]
    glow = np.asarray(Image.fromarray((t * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(h * 0.05)), np.float32) / 255
    if emis == 'text':
        c.e = rgb(fg) * np.maximum(t, glow * 0.4)[..., None]
    elif emis == 'bg':
        c.e = rgb(bg) * (1 - t)[..., None] * 0.8 + rgb(fg) * t[..., None] * 0.15
    else:
        c.e = rgb(bg) * 0.35 * (1 - t)[..., None] + rgb(fg) * t[..., None]
    c.h = t * 0.6
    # frame
    b = max(2, h // 14)
    c.rect(0, 0, w, b, col=(0.15, 0.15, 0.16), e=(0, 0, 0), ht=1.0); c.rect(0, h - b, w, h, col=(0.15, 0.15, 0.16), e=(0, 0, 0), ht=1.0)
    c.rect(0, 0, b, h, col=(0.15, 0.15, 0.16), e=(0, 0, 0), ht=1.0); c.rect(w - b, 0, w, h, col=(0.15, 0.15, 0.16), e=(0, 0, 0), ht=1.0)
    return c


def billboard(rng, w, h, title, sub, bg1, bg2, fg=(1, 1, 1), fnt='anton', car=False):
    """LED ad screen (fully emissive) with gradient, title, subtitle and a stylised car or product shape."""
    c = Cell(h, w, (0, 0, 0), 0.85)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    g = (xx / w * 0.6 + yy / h * 0.4)[..., None]
    img = rgb(bg1) * (1 - g) + rgb(bg2) * g
    im = Image.new('L', (w, h)); d = ImageDraw.Draw(im)
    if car:
        # sleek car silhouette with light streaks
        cx, cy = w * 0.68, h * 0.66
        d.polygon([(cx - w * 0.26, cy), (cx - w * 0.2, cy - h * 0.12), (cx - w * 0.05, cy - h * 0.2), (cx + w * 0.12, cy - h * 0.2),
                   (cx + w * 0.25, cy - h * 0.08), (cx + w * 0.28, cy)], fill=255)
        for k in (-1, 1):
            d.ellipse([cx + k * w * 0.15 - h * 0.08, cy - h * 0.07, cx + k * w * 0.15 + h * 0.08, cy + h * 0.09], fill=90)
    sil = np.asarray(im, np.float32) / 255
    img = img * (1 - sil[..., None] * 0.85) + rgb((0.05, 0.05, 0.06)) * sil[..., None] * 0.85
    streak = np.exp(-((yy - h * 0.72) / (h * 0.02)) ** 2) * s01(xx / w, 0.0, 0.5)
    img += rgb(fg) * streak[..., None] * 0.6
    t = text_layer((int(w * (0.55 if car else 0.95)), int(h * 0.42)), title, fnt, h * 0.36)
    tt = np.zeros((h, w), np.float32)
    x0 = int(w * 0.03) if car else int(w * 0.025)
    tt[int(h * 0.08):int(h * 0.08) + t.shape[0], x0:x0 + t.shape[1]] = t
    s = text_layer((int(w * (0.55 if car else 0.95)), int(h * 0.18)), sub, 'firab', h * 0.13)
    ts = np.zeros((h, w), np.float32)
    ts[int(h * 0.55):int(h * 0.55) + s.shape[0], x0:x0 + s.shape[1]] = s
    img = img * (1 - tt[..., None]) + rgb(fg) * tt[..., None]
    img = img * (1 - ts[..., None]) + rgb(fg) * 0.9 * ts[..., None]
    # LED pixel grid
    grid = 0.82 + 0.18 * ((xx % 3 < 2) & (yy % 3 < 2))
    img *= grid[..., None]
    c.e = img; c.a = img * 0.3
    c.rect(0, 0, w, 3, col=(0.05, 0.05, 0.05), e=(0, 0, 0)); c.rect(0, h - 3, w, h, col=(0.05, 0.05, 0.05), e=(0, 0, 0))
    c.rect(0, 0, 3, h, col=(0.05, 0.05, 0.05), e=(0, 0, 0)); c.rect(w - 3, 0, w, h, col=(0.05, 0.05, 0.05), e=(0, 0, 0))
    return c


def awning(rng, w, h, c1, c2, stripes=8, text=None):
    c = Cell(h, w, c1, 0.3)
    xx = np.arange(w)[None, :]
    st = ((xx // (w // stripes)) % 2 == 1)
    c.a = np.where(st[..., None], rgb(c2), rgb(c1)) * np.ones((h, 1, 1))
    c.a *= (0.85 + 0.15 * np.sin(np.arange(h)[:, None] / h * math.pi))[..., None]
    # scalloped valance (bottom 18%)
    v0 = int(h * 0.8)
    c.a[v0:] *= 0.8
    if text:
        t = text_layer((w, h - v0), text, 'firab', (h - v0) * 0.7)
        c.a[v0:] = c.a[v0:] * (1 - t[..., None]) + t[..., None] * 0.95
    c.grime(rng, 0.25)
    c.h = np.broadcast_to(np.sin(xx / (w / stripes) * math.pi) * 0.3, (h, w)).copy()
    return c


# ------------------------------------------------------------------------------------------------ props
def solid(col, sm=0.3, e=None, w=32, h=32, ht=0.0):
    c = Cell(h, w, col, sm)
    if e is not None:
        c.e[:] = rgb(e)
    c.h[:] = ht
    return c


def plastic_barrier(rng, w, h, col):
    c = Cell(h, w, col, 0.55)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    rib = (np.abs(yy / h - 0.35) < 0.04) | (np.abs(yy / h - 0.7) < 0.04)
    c.h = rib * 1.0 + fbm(rng, h, w, 6, 3) * 0.05
    c.a *= (1 - 0.15 * rib)[..., None]
    c.grime(rng, 0.3)
    # reflective strip
    rs = (np.abs(yy / h - 0.18) < 0.05) & (xx > w * 0.1) & (xx < w * 0.9)
    c.a[rs] = (0.9, 0.9, 0.9); c.s[rs] = 0.8
    return c


def jersey(rng, w, h):
    """Concrete barrier with red/white diagonal paint."""
    c = Cell(h, w, (0.62, 0.61, 0.58), 0.2)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    band = (((xx + yy) / (w / 4)) % 2) < 1
    paint = yy < h * 0.75
    col = np.where(band[..., None], rgb((0.75, 0.06, 0.05)), rgb((0.92, 0.92, 0.9)))
    c.a = np.where(paint[..., None], col, c.a)
    n = fbm(rng, h, w, w / 6, 4)
    chips = s01(n, 1.0, 1.6) * paint
    c.a = c.a * (1 - chips[..., None]) + rgb((0.55, 0.54, 0.5)) * chips[..., None]
    c.grime(rng, 0.35)
    c.s = np.where(paint, 0.45, 0.2)
    return c


def checker(w, h, n=8, rows=2):
    c = Cell(h, w, (1, 1, 1), 0.4)
    yy, xx = np.mgrid[0:h, 0:w]
    b = ((xx // (w // n)) + (yy // (h // rows))) % 2 == 0
    c.a = np.where(b[..., None], rgb((0.92, 0.92, 0.92)), rgb((0.03, 0.03, 0.03)))
    c.e = c.a * 0.5
    return c


def lamp_glow(w=32, h=32, col=(1.0, 0.85, 0.6)):
    c = Cell(h, w, col, 0.9)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    d = np.sqrt(((xx + 0.5) / w - 0.5) ** 2 + ((yy + 0.5) / h - 0.5) ** 2)
    k = 0.75 + 0.25 * np.exp(-d * d / 0.05)
    c.e = rgb(col) * k[..., None]
    c.a = rgb(col) * 0.8
    return c


def tram_side(rng, w, h):
    """Nostalgic Istanbul tram side: red body, cream band, lit windows."""
    c = Cell(h, w, (0.55, 0.05, 0.04), 0.6)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    v = yy / h
    c.rect(0, int(h * 0.62), w, int(h * 0.68), col=(0.88, 0.82, 0.68))
    c.rect(0, 0, w, int(h * 0.08), col=(0.85, 0.8, 0.66))
    nwin = 6
    for i in range(nwin):
        x0 = int(w * (0.04 + i * 0.16)); x1 = x0 + int(w * 0.12)
        c.rect(x0, int(h * 0.16), x1, int(h * 0.55), col=(0.35, 0.3, 0.2), e=(1.0, 0.8, 0.5), sm=0.9)
        c.rect(x0, int(h * 0.16), x1, int(h * 0.19), col=(0.85, 0.8, 0.66), e=(0, 0, 0))
    t = text_layer((int(w * 0.5), int(h * 0.12)), 'TAKSİM – TÜNEL', 'firab', h * 0.1)
    tt = np.zeros((h, w), np.float32); tt[int(h * 0.75):int(h * 0.75) + t.shape[0], int(w * 0.25):int(w * 0.25) + t.shape[1]] = t
    c.a = c.a * (1 - tt[..., None]) + rgb((0.95, 0.85, 0.5)) * tt[..., None]
    c.grime(rng, 0.15)
    return c


def wood_door(rng, w, h):
    c = Cell(h, w, (0.28, 0.16, 0.08), 0.35)
    grain = noise(rng, h, w, 2, ax=1.0, ay=0.06)
    c.a *= (1 + 0.1 * grain)[..., None]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    for (x0, x1) in ((0.08, 0.46), (0.54, 0.92)):
        for (y0, y1) in ((0.06, 0.45), (0.52, 0.94)):
            m = (xx > w * x0) & (xx < w * x1) & (yy > h * y0) & (yy < h * y1)
            e = (np.abs(xx - w * x0) < 2) | (np.abs(xx - w * x1) < 2) | (np.abs(yy - h * y0) < 2) | (np.abs(yy - h * y1) < 2)
            c.h[m] = 0.5; c.h[e & m] = 0.0
            c.a[e & m] *= 0.6
    # fanlight glass top lit
    c.rect(w * 0.1, 0, w * 0.9, h * 0.05, col=(0.4, 0.3, 0.15), e=(0.9, 0.7, 0.4))
    c.rect(w * 0.44, h * 0.5, w * 0.48, h * 0.56, col=(0.8, 0.65, 0.3), sm=0.8, ht=1)
    return c


def molding(rng, w, h, col, steps=5):
    """Cornice band: horizontal stepped light/dark bands (baked shading for extruded profiles)."""
    c = Cell(h, w, col, 0.25)
    v = np.arange(h)[:, None] / h
    sh = 0.7 + 0.45 * np.abs(np.sin(v * steps * math.pi))
    c.a *= sh[..., None]
    c.h = np.broadcast_to(np.abs(np.sin(v * steps * math.pi)), (h, w)).copy()
    # dentils
    dn = (v > 0.75) & (v < 0.9) & ((np.arange(w)[None, :] % 10) < 5)
    c.a[dn] *= 1.2; c.h[dn] = 1
    c.grime(rng, 0.3, streak=False)
    return c


def roof_tiles(rng, w, h):
    c = Cell(h, w, (0.45, 0.2, 0.13), 0.25)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    rows = 10
    r = (yy / (h / rows)) % 1
    off = (np.floor(yy / (h / rows)) % 2) * 8
    cu = np.sin(((xx + off) % 16) / 16 * math.pi)
    c.h = cu * 0.6 + r * 0.6
    c.a *= (0.6 + 0.4 * cu * (0.4 + 0.6 * r))[..., None]
    c.a *= (1 + 0.15 * fbm(rng, h, w, 12, 3))[..., None]
    c.grime(rng, 0.3)
    return c


# ------------------------------------------------------------------------------------------------ cutout (RGBA)
class CutAtlas:
    """RGBA cutout page (iron railings, fences, trusses, foliage, crowd); albedo only, alpha tested at 0.5."""

    def __init__(self, size=1024):
        self.S = size
        self.img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
        self.cells = {}
        self.x = 0; self.y = 0; self.row = 0

    def put(self, name, im, tile=False):
        w, h = im.size; p = 2
        if self.x + w + 2 * p > self.S:
            self.x = 0; self.y += self.row; self.row = 0
        x0, y0 = self.x + p, self.y + p
        self.img.paste(im, (x0, y0))
        S = float(self.S)
        self.cells[name] = ((x0 + 0.5) / S, (y0 + 0.5) / S, (x0 + w - 0.5) / S, (y0 + h - 0.5) / S)
        self.x += w + 2 * p; self.row = max(self.row, h + 2 * p)
        return self.cells[name]


def iron_railing(w, h, ornate=True, col=(28, 30, 32)):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    c = col + (255,)
    lw = max(2, h // 28)
    d.rectangle([0, 0, w, lw * 2], fill=c); d.rectangle([0, h - lw * 2, w, h], fill=c)
    d.rectangle([0, int(h * 0.78), w, int(h * 0.78) + lw], fill=c)
    n = 12
    for i in range(n):
        x = int((i + 0.5) * w / n)
        d.rectangle([x - lw // 2, 0, x + lw // 2, h], fill=c)
        if ornate:
            r = w / n * 0.42
            cy = h * 0.45
            d.ellipse([x + w / n / 2 - r, cy - r * 1.6, x + w / n / 2 + r, cy + r * 1.6], outline=c, width=lw)
            d.ellipse([x - r * 0.4, h * 0.82, x + r * 0.4, h * 0.95], outline=c, width=max(1, lw - 1))
    return im


def crowd_fence(w, h):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    c = (170, 172, 176, 255); lw = max(2, h // 30)
    d.rectangle([0, int(h * 0.05), w, int(h * 0.05) + lw * 2], fill=c)
    d.rectangle([0, int(h * 0.8), w, int(h * 0.8) + lw * 2], fill=c)
    d.rectangle([0, 0, lw * 2, h], fill=c); d.rectangle([w - lw * 2, 0, w, h], fill=c)
    for i in range(1, 14):
        x = int(i * w / 14); d.rectangle([x - lw // 2, int(h * 0.05), x + lw // 2, int(h * 0.8)], fill=c)
    # sponsor banner panel on lower half
    return im


def truss(w, h, col=(55, 56, 60)):
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    c = col + (255,); lw = max(3, h // 10)
    d.rectangle([0, 0, w, lw], fill=c); d.rectangle([0, h - lw, w, h], fill=c)
    n = max(2, w // h)
    for i in range(n + 1):
        x = int(i * w / n)
        d.rectangle([x - lw // 2, 0, x + lw // 2, h], fill=c)
        if i < n:
            d.line([(x, lw), (int((i + 1) * w / n), h - lw)], fill=c, width=max(2, lw - 1))
    return im


def foliage(rng, w, h, base=(40, 62, 30), autumn=False):
    """Tree canopy card: clustered leaf blobs with depth shading, alpha cut-out."""
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    cx, cy = w / 2, h * 0.5
    for i in range(900):
        a = rng.uniform(0, 2 * math.pi); r = abs(rng.normal(0, 0.28)) * w
        x = cx + math.cos(a) * r; y = cy + math.sin(a) * r * 0.9 - h * 0.02
        if x < 4 or x > w - 4 or y < 4 or y > h - 4:
            continue
        s = rng.uniform(3, 8)
        lit = np.clip(1.0 - (y / h) * 0.6 + rng.normal(0, 0.15), 0.3, 1.4)
        col = np.array(base) * lit
        if autumn and rng.random() < 0.3:
            col = np.array((120, 80, 30)) * lit
        d.ellipse([x - s, y - s * 0.8, x + s, y + s * 0.8], fill=tuple(int(np.clip(v, 0, 255)) for v in col) + (255,))
    # a few branches
    for i in range(5):
        a = rng.uniform(-2.4, -0.7)
        d.line([(cx, h), (cx + math.cos(a) * w * 0.3, h * 0.55 + math.sin(a) * h * 0.25)], fill=(45, 35, 28, 255), width=3)
    return im


def person(rng, w, h, pose=0):
    """Spectator card (front view), stylised but readable at 10-30 m: head, hair, jacket, arms, legs, phone."""
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    skin = [(224, 180, 150), (200, 150, 115), (160, 110, 80), (235, 200, 170)][rng.integers(4)]
    jacket = [(25, 25, 28), (110, 20, 20), (30, 45, 85), (60, 60, 62), (150, 120, 70), (20, 70, 50), (200, 200, 205), (180, 60, 20)][rng.integers(8)]
    pants = [(25, 30, 45), (30, 30, 30), (70, 70, 75), (90, 75, 55)][rng.integers(4)]
    hair = [(20, 15, 10), (60, 40, 25), (120, 90, 50), (15, 15, 15)][rng.integers(4)]
    s = w / 64.0
    cx = w / 2
    head_y = h * 0.1
    sh = 1.0 if rng.random() < 0.5 else 0.92      # shorter people
    top = h * (1 - sh)
    def Y(f):
        return top + f * (h - top)
    # legs
    d.rectangle([cx - 11 * s, Y(0.55), cx - 2 * s, Y(0.99)], fill=pants + (255,))
    d.rectangle([cx + 2 * s, Y(0.55), cx + 11 * s, Y(0.99)], fill=pants + (255,))
    # torso
    d.rounded_rectangle([cx - 15 * s, Y(0.2), cx + 15 * s, Y(0.6)], radius=int(6 * s), fill=jacket + (255,))
    # arms by pose: 0 down, 1 one arm up (cheer), 2 both up, 3 phone up (light)
    ac = tuple(int(c * 0.85) for c in jacket) + (255,)
    if pose == 0:
        d.rectangle([cx - 20 * s, Y(0.22), cx - 14 * s, Y(0.52)], fill=ac); d.rectangle([cx + 14 * s, Y(0.22), cx + 20 * s, Y(0.52)], fill=ac)
    if pose in (1, 3):
        d.rectangle([cx - 20 * s, Y(0.22), cx - 14 * s, Y(0.52)], fill=ac)
        d.polygon([(cx + 13 * s, Y(0.24)), (cx + 19 * s, Y(0.22)), (cx + 25 * s, Y(0.0)), (cx + 19 * s, Y(0.0))], fill=ac)
        d.ellipse([cx + 18 * s, Y(-0.03), cx + 26 * s, Y(0.03)], fill=skin + (255,))
        if pose == 3:
            d.rectangle([cx + 19 * s, Y(-0.07), cx + 25 * s, Y(-0.02)], fill=(235, 245, 255, 255))
    if pose == 2:
        for k in (-1, 1):
            d.polygon([(cx + k * 13 * s, Y(0.24)), (cx + k * 19 * s, Y(0.22)), (cx + k * 24 * s, Y(0.0)), (cx + k * 18 * s, Y(0.0))], fill=ac)
            d.ellipse([cx + k * 21 * s - 4 * s, Y(-0.03), cx + k * 21 * s + 4 * s, Y(0.03)], fill=skin + (255,))
    # head
    d.ellipse([cx - 8 * s, Y(0.04), cx + 8 * s, Y(0.2)], fill=skin + (255,))
    d.chord([cx - 8.5 * s, Y(0.03), cx + 8.5 * s, Y(0.17)], 180, 360, fill=hair + (255,))
    if rng.random() < 0.25:      # cap / hood
        d.chord([cx - 9 * s, Y(0.02), cx + 9 * s, Y(0.14)], 180, 360, fill=jacket + (255,))
    # simple shading: darker lower body
    a = np.asarray(im, np.float32)
    g = np.linspace(1.05, 0.7, h)[:, None, None]
    a[..., :3] *= g
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))


# ------------------------------------------------------------------------------------------------ road surfaces (RGBA, A = puddle hint)
def asphalt(rng, size, width_m, len_m, lines, rails=(), tint=(0.11, 0.11, 0.115), manholes=1, seed_wear=0):
    """Road texture spanning the full road width (u) and len_m (v, tiles). lines: list of (x_m, width_m, dash_m,
    gap_m, colour). Returns RGBA uint8 (sRGB) where alpha is the puddle hint (1 dry .. 0 pooled)."""
    H = W = size
    mx = W / width_m; my = H / len_m
    agg = fbm(rng, H, W, 1.2, 3) * 0.5 + fbm(rng, H, W, 10, 4) * 0.5
    big = fbm(rng, H, W, 60, 3)
    col = rgb(tint) * (1 + 0.18 * agg + 0.12 * big)[..., None]
    # stones (bright aggregate specks)
    sp = noise(rng, H, W, 0.7)
    col += s01(sp, 2.2, 3.2)[..., None] * 0.06
    xx = (np.arange(W) + 0.5) / mx - width_m / 2
    yy = (np.arange(H) + 0.5) / my
    X, Y = np.meshgrid(xx, yy)
    wet_hint = np.ones((H, W), np.float32)
    # rubber marks in wheel tracks (drag strip: dark bands where cars launch)
    for lx in (-1.75, 1.75):
        for wx in (-0.8, 0.8):
            band = np.exp(-((X - lx - wx) / 0.22) ** 2) * (0.5 + 0.5 * s01(fbm(rng, H, W, 30, 3, ax=0.1, ay=1), -0.5, 1))
            col *= (1 - 0.35 * band)[..., None]
            wet_hint -= band * 0.35
    # tar seams and patches
    seam = np.exp(-((X - 0.0) / 0.04) ** 2) * 0.6
    for _ in range(3):
        px, py = rng.uniform(-4.5, 4.5), rng.uniform(0, len_m); pw, ph = rng.uniform(0.8, 2.5), rng.uniform(1, 3)
        m = (np.abs(X - px) < pw / 2) & (np.abs(Y - py) < ph / 2)
        col[m] *= 0.75
        e = m & ((np.abs(np.abs(X - px) - pw / 2) < 0.04) | (np.abs(np.abs(Y - py) - ph / 2) < 0.04))
        col[e] *= 0.5
    col *= (1 - seam * 0.4)[..., None]
    # rails (tram): steel head + groove
    for rx in rails:
        for o in (-0.0, ):
            st = np.abs(X - rx) < 0.035
            gr = (np.abs(X - rx - 0.055) < 0.02)
            col[st] = (0.42, 0.42, 0.44); col[gr] = (0.03, 0.03, 0.03); wet_hint[gr] = 0.0
            cb = (np.abs(X - rx) < 0.35) & ~st & ~gr
            col[cb] *= 1.12
    # paint lines (worn)
    for (lx, lw, dash, gap, pc) in lines:
        m = np.abs(X - lx) < lw / 2
        if dash > 0:
            m &= ((Y % (dash + gap)) < dash)
        wear = s01(fbm(rng, H, W, 6, 4) + 0.6, 0.0, 0.8)
        a = m * wear
        col = col * (1 - a[..., None]) + rgb(pc) * a[..., None] * (0.85 + 0.15 * agg[..., None])
        wet_hint = np.maximum(wet_hint, a * 0.95)
    # gutters near curbs collect water
    for sx in (-1, 1):
        gut = np.exp(-((X - sx * (width_m / 2 - 0.25)) / 0.35) ** 2)
        wet_hint -= gut * 0.8
        col *= (1 - 0.15 * gut)[..., None]
    # manhole
    for _ in range(manholes):
        mxp, myp = rng.choice([-3.6, 3.6, 0.0]), rng.uniform(2, len_m - 2)
        r = np.sqrt((X - mxp) ** 2 + (Y - myp) ** 2)
        m = r < 0.32
        ring = np.abs(r - 0.32) < 0.03
        pat = ((np.floor((X - mxp) / 0.06) + np.floor((Y - myp) / 0.06)) % 2 == 0)
        col[m] = np.where(pat[m][:, None], 0.09, 0.13) * np.array([1, 1, 1.05])
        col[ring] = 0.05
    # random puddles
    pn = fbm(rng, H, W, 40, 3)
    wet_hint -= s01(pn, 0.8, 1.5) * 0.7
    wet_hint = np.clip(wet_hint, 0, 1)
    out = np.concatenate([np.clip(col, 0, 1), wet_hint[..., None]], -1)
    return (out * 255 + 0.5).astype(np.uint8)


def pavers(rng, size, tile_m, style='slab', col=(0.42, 0.40, 0.37)):
    """Sidewalk pavers (tiles every tile_m). style slab | cobble | deck | herring. RGBA with puddle hint."""
    H = W = size
    c = Cell(H, W, col, 0.3)
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    n = fbm(rng, H, W, 6, 4)
    hint = np.ones((H, W), np.float32)
    if style == 'slab':
        k = 5                       # 0.5 m slabs on 2.5 m tile
        s = W / k
        bx = xx % s; by = yy % s
        dj = np.minimum(np.minimum(bx, s - bx), np.minimum(by, s - by))
        idx = (np.floor(xx / s) * 7 + np.floor(yy / s) * 13) % 5
        c.a *= (0.9 + 0.05 * idx[..., None] / 4 + 0.05 * n[..., None])
        j = dj < 2.5
        c.a[j] *= 0.45; hint[j] = 0.35
    elif style == 'cobble':
        k = 18
        s = W / k
        r = np.floor(yy / s); off = (r % 2) * s / 2
        bx = (xx + off) % s; by = yy % s
        d = np.sqrt((bx - s / 2) ** 2 + (by - s / 2) ** 2) / (s / 2)
        dome = np.clip(1 - d ** 2, 0, 1)
        tone = noise(rng, H, W, s * 0.8)
        c.a *= (0.55 + 0.5 * dome[..., None]) * (1 + 0.12 * tone[..., None])
        hint = np.clip(dome * 1.4, 0, 1)
        c.s = 0.25 + 0.3 * dome
    elif style == 'deck':
        k = 16
        s = W / k
        bx = xx % s
        grain = noise(rng, H, W, 2, ax=1.0, ay=0.05)
        plank = np.floor(xx / s)
        tone = (np.sin(plank * 12.9898) * 43758.5453) % 1
        c.a = rgb((0.32, 0.22, 0.14)) * (0.8 + 0.3 * tone[..., None]) * (1 + 0.1 * grain[..., None])
        j = (bx < 2) | (bx > s - 2)
        c.a[j] *= 0.3; hint[j] = 0.2
    elif style == 'herring':
        s = W / 20
        u = (xx + yy) / s; v = (xx - yy) / s
        a = (np.floor(u) + np.floor(v / 2)) % 2
        bx = np.where(a == 0, u % 1, (v / 2) % 1); by = np.where(a == 0, (v / 2) % 1, u % 1)
        dj = np.minimum(np.minimum(bx, 1 - bx) * 2, np.minimum(by, 1 - by) * 4)
        c.a *= (0.85 + 0.1 * a[..., None] + 0.05 * n[..., None])
        j = dj < 0.12
        c.a[j] *= 0.5; hint[j] = 0.4
    c.grime(rng, 0.25, streak=False)
    hint *= np.clip(1 - s01(fbm(rng, H, W, 40, 3), 0.9, 1.6) * 0.6, 0, 1)
    out = np.concatenate([np.clip(c.a, 0, 1), hint[..., None]], -1)
    return (out * 255 + 0.5).astype(np.uint8)


def granite_curb(rng, size=256):
    c = Cell(size, size, (0.5, 0.49, 0.47), 0.3)
    n = fbm(rng, size, size, 2, 3)
    c.a *= (1 + 0.15 * n)[..., None]
    sp = noise(rng, size, size, 0.6)
    c.a += s01(sp, 2.0, 3.0)[..., None] * 0.1
    xx = np.arange(size)[None, :]
    j = (xx % (size // 2)) < 2
    c.a[np.broadcast_to(j, (size, size))] *= 0.4
    c.grime(rng, 0.3)
    out = np.concatenate([np.clip(c.a, 0, 1), np.ones((size, size, 1))], -1)
    return (out * 255 + 0.5).astype(np.uint8)


def glow_tex(size=128):
    """RGBA white with alpha: left half radial pool, right half vertical cone gradient (v=0 top bright)."""
    w, h = size * 2, size
    a = np.zeros((h, w), np.float32)
    yy, xx = np.mgrid[0:h, 0:size].astype(np.float32)
    d = np.sqrt(((xx + 0.5) / size - 0.5) ** 2 + ((yy + 0.5) / h - 0.5) ** 2) * 2
    a[:, :size] = np.clip(1 - d, 0, 1) ** 2.2
    u = (xx + 0.5) / size; v = (yy + 0.5) / h
    edge = np.sin(u * math.pi) ** 1.5
    a[:, size:] = edge * (1 - v) ** 1.6 * 0.9
    out = np.zeros((h, w, 4), np.uint8)
    out[..., :3] = 255; out[..., 3] = (a * 255 + 0.5).astype(np.uint8)
    return out
