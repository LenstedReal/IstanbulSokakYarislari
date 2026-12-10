#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - far layers: sky dome, layered skyline rings, landmarks (Galata Tower, mosques,
Bosphorus bridge with red lights, towers with aviation lights). Everything uses ONE unlit material 'sky_far'
(LR/Sky: texture * colour * (1 + alpha * glow), horizon haze toward the fog colour) on a 2048x1024 RGBA page.
"""
import math
import numpy as np
from PIL import Image, ImageDraw
from geo import MeshBuilder
import tex as T

FW, FH = 2048, 1024


class FarAtlas:
    def __init__(self, rng, mood):
        self.rng = rng
        self.img = np.zeros((FH, FW, 4), np.float32)
        self.cells = {}
        self._sky(mood)
        self._band('city', 512, 256, density=0.75, lights=0.55, mood=mood)
        self._band('near', 768, 128, density=0.95, lights=0.35, mood=mood)
        self._landmarks(mood)

    def _put(self, name, x, y, arr):
        h, w = arr.shape[:2]
        self.img[y:y + h, x:x + w] = arr
        self.cells[name] = ((x + 0.5) / FW, (y + 0.5) / FH, (x + w - 0.5) / FW, (y + h - 0.5) / FH)

    def _sky(self, mood):
        rng = self.rng
        h, w = 512, FW
        v = (np.arange(h) + 0.5)[:, None] / h       # 0 zenith .. 1 horizon
        zen = np.array(mood['zenith']); hor = np.array(mood['horizon'])
        g = v ** 2.2
        col = zen[None, None, :] * (1 - g[..., None]) + hor[None, None, :] * g[..., None]
        # low rain clouds lit from below by the city (brighter toward the horizon)
        n = T.fbm(rng, h, w, 90, 5, ax=0.35, ay=1.0)
        n2 = T.fbm(rng, h, w, 25, 4, ax=0.5, ay=1.0)
        cl = T.s01(n * 0.7 + n2 * 0.3, -0.4, 1.2)
        lit = (0.25 + 0.75 * v ** 1.5)
        col = col * (1 - cl[..., None] * 0.35) + np.array(mood['cloud'])[None, None, :] * (cl * lit)[..., None]
        # sparse stars through gaps (barely)
        st = (rng.random((h, w)) > 0.9993) & (cl < 0.2) & (v < 0.5)
        col[st] += 0.25
        a = np.zeros((h, w, 1), np.float32)
        self._put('sky', 0, 0, np.concatenate([col, a], -1))

    def _band(self, name, y0, h, density, lights, mood):
        """Tileable skyline strip: silhouette blocks (dark, slightly lit by city glow at the base) with windows."""
        rng = self.rng
        w = FW
        col = np.zeros((h, w, 3), np.float32); a = np.zeros((h, w), np.float32)
        base = np.array(mood['silhouette'])
        col[:] = base
        x = 0
        yy = np.arange(h)[:, None] / h
        col *= (0.6 + 0.8 * yy)[..., None] ** 1.0
        # windows lights in a grid with random blocks
        while x < w:
            bw = int(rng.integers(10, 40))
            on = rng.random() < density
            wx = np.arange(x, min(w, x + bw))
            if on:
                rows = np.arange(2, h - 2, int(rng.integers(5, 8)))
                for r in rows:
                    for cx in range(x + 2, min(w, x + bw) - 2, int(rng.integers(4, 7))):
                        if rng.random() < lights * (0.4 + 0.6 * r / h):
                            c = np.array([(1.0, 0.75, 0.45), (1.0, 0.85, 0.6), (0.8, 0.9, 1.0), (1.0, 0.6, 0.35)][rng.integers(4)])
                            k = rng.uniform(0.35, 1.0)
                            col[r:r + 2, cx:cx + 2] = c * k
                            a[r:r + 2, cx:cx + 2] = k * 0.6
            x += bw
        # street light strings near the bottom (shore roads)
        for r in (int(h * 0.88), int(h * 0.94)):
            for cx in range(0, w, int(rng.integers(5, 9))):
                if rng.random() < 0.7:
                    col[r:r + 2, cx:cx + 2] = (1.0, 0.7, 0.4); a[r:r + 2, cx:cx + 2] = 1.0
        self._put(name, 0, y0, np.concatenate([col, a[..., None]], -1))

    def _landmarks(self, mood):
        rng = self.rng
        y = 896; x = 0
        h = 128
        # floodlit stone (warm), with window slits and gradient (bright at bottom where floodlights are)
        v = (np.arange(h) + 0.5)[:, None] / h
        def lit_stone(w, warm=(1.0, 0.78, 0.48), k=1.0, slits=True):
            n = T.fbm(rng, h, w, 6, 3)
            c = np.array(warm)[None, None, :] * (0.55 + 0.45 * v[..., None]) * k * (1 + 0.1 * n[..., None])
            a = np.full((h, w), 0.35 * k, np.float32)
            if slits:
                for r in range(10, h - 10, 22):
                    for cx in range(6, w - 4, 16):
                        c[r:r + 8, cx:cx + 4] = (0.25, 0.15, 0.08); a[r:r + 8, cx:cx + 4] = 0
            return np.concatenate([c, a[..., None]], -1)
        self._put('stone_lit', x, y, lit_stone(128)); x += 132
        self._put('mosque_lit', x, y, lit_stone(128, (0.95, 0.85, 0.65), 0.8, slits=False)); x += 132
        # lead roof / dome: dark grey with a top highlight
        dome = np.concatenate([np.array((0.10, 0.11, 0.13))[None, None, :] * (1.3 - v[..., None]) * np.ones((1, 64, 1)),
                               np.zeros((h, 64, 1))], -1)
        self._put('dome', x, y, dome.astype(np.float32)); x += 68
        # red glow and white glow, aviation red, deck lamp string (alpha = glow)
        def solid(c, a, w=32):
            arr = np.zeros((h, w, 4), np.float32); arr[..., :3] = c; arr[..., 3] = a; return arr
        self._put('red', x, y, solid((1.0, 0.06, 0.05), 1.0)); x += 36
        self._put('white', x, y, solid((1.0, 0.92, 0.8), 1.0)); x += 36
        self._put('dark', x, y, solid(mood['silhouette'], 0.0)); x += 36
        self._put('water_glint', x, y, solid((0.9, 0.6, 0.35), 0.6)); x += 36
        # glass tower: cool lit floors (strips), alpha on lit strips
        gt = np.zeros((h, 128, 4), np.float32)
        gt[..., :3] = (0.03, 0.05, 0.08)
        for r in range(2, h, 6):
            for cx in range(0, 128, 8):
                if rng.random() < 0.45:
                    c = (0.7, 0.85, 1.0) if rng.random() < 0.6 else (1.0, 0.85, 0.6)
                    gt[r:r + 3, cx:cx + 7, :3] = np.array(c) * rng.uniform(0.4, 0.9); gt[r:r + 3, cx:cx + 7, 3] = 0.5
        self._put('tower', x, y, gt); x += 132
        # ferry: white hull + lit window row
        fe = np.zeros((h, 128, 4), np.float32)
        fe[..., :3] = (0.75, 0.75, 0.72)
        fe[: h // 2, :, :3] = (0.6, 0.6, 0.6)
        for cx in range(4, 124, 9):
            fe[h // 4:h // 4 + 14, cx:cx + 6, :3] = (1.0, 0.85, 0.55); fe[h // 4:h // 4 + 14, cx:cx + 6, 3] = 0.8
        fe[int(h * 0.75):, :, :3] = (0.12, 0.12, 0.14)
        self._put('ferry', x, y, fe); x += 132
        # bridge deck: dark girder with a white lamp row on top and red lamp dots underneath
        bd = np.zeros((h, 128, 4), np.float32)
        bd[..., :3] = (0.05, 0.05, 0.06)
        for cx in range(0, 128, 16):
            bd[0:10, cx:cx + 6, :3] = (1.0, 0.95, 0.85); bd[0:10, cx:cx + 6, 3] = 1.0
        bd[60:80, :, :3] = (0.9, 0.06, 0.06); bd[60:80, :, 3] = 0.7
        self._put('deck', x, y, bd); x += 132

    def png(self):
        c = np.clip(self.img, 0, 1)
        return Image.fromarray((c * 255 + 0.5).astype(np.uint8), 'RGBA')


# ------------------------------------------------------------------------------------------------ geometry
def dome(B, fa, R=1600.0, seg=32, rings=10):
    """Hemisphere (plus a skirt below the horizon) mapped to the sky cell: u = azimuth, v = zenith -> horizon."""
    u0, v0, u1, v1 = fa.cells['sky']
    P = []; N = []; U = []
    for j in range(rings + 2):
        if j <= rings:
            el = math.pi / 2 * (1 - j / rings)
            vv = v0 + (v1 - v0) * (j / rings)
        else:
            el = -0.12; vv = v1
        for i in range(seg + 1):
            az = 2 * math.pi * i / seg
            d = np.array([math.cos(el) * math.cos(az), math.sin(el), math.cos(el) * math.sin(az)])
            P.append(d * R); N.append(-d); U.append([u0 + (u1 - u0) * (i / seg) * 4 % (u1 - u0 + 1e-9) if False else u0 + (u1 - u0) * i / seg, vv])
    Tt = []
    for j in range(rings + 1):
        for i in range(seg):
            a = j * (seg + 1) + i; b = a + seg + 1
            Tt += [[a, b, b + 1], [a, b + 1, a + 1]]
    B.add('sky_far', P, N, U, Tt)


def ring(B, fa, cell, R, h_fn, base=-40.0, seg=256, az0=0.0, az1=2 * math.pi, center=(0, 0), reps=6, vtop=0.0):
    """Skyline ring segment: azimuth az (0 = +x, pi/2 = +z), top height h_fn(az). Faces inward."""
    u0, v0, u1, v1 = fa.cells[cell]
    P = []; N = []; U = []
    cx, cz = center
    for i in range(seg + 1):
        az = az0 + (az1 - az0) * i / seg
        d = np.array([math.cos(az), 0, math.sin(az)])
        top = h_fn(az)
        uu = (i / seg) * reps
        frac = uu - math.floor(uu) if i < seg else 1.0
        if i > 0 and frac < 1e-6:
            frac = 1.0
        for (yy, vv) in ((base, v1), (top, v0 + (v1 - v0) * vtop)):
            P.append([cx + d[0] * R, yy, cz + d[2] * R]); N.append(-d); U.append([u0 + (u1 - u0) * frac, vv])
    Tt = []
    for i in range(seg):
        a = 2 * i
        # break the strip where the u wraps (duplicated vertices keep the tiling clean)
        Tt += [[a, a + 2, a + 3], [a, a + 3, a + 1]]
    P = np.array(P, np.float32); U = np.array(U, np.float32)
    # fix wrap seams: when u drops, duplicate (handled by frac=1 at multiples above for the closing vertex)
    for i in range(seg):
        if U[2 * i + 2, 0] < U[2 * i, 0] - 1e-6:
            # next vertex starts a new tile: give this quad the tile end instead
            U = U.copy()
    B.add('sky_far', P, N, U, Tt)


def skyline_fn(rng, base_h, var, block=0.012, smooth_hills=None):
    """Blocky city top contour: piecewise constant heights over azimuth with a hill profile underneath."""
    n = int(2 * math.pi / block) + 2
    hs = base_h + rng.gamma(2.0, var / 2.0, n)
    tall = rng.random(n) < 0.06
    hs[tall] += rng.uniform(var, var * 3, tall.sum())

    def f(az):
        az = az % (2 * math.pi)
        k = int(az / block)
        h = hs[k]
        if smooth_hills:
            h += smooth_hills(az)
        return h
    return f


def tower_galata(B, fa, pos, scale=1.0):
    """Galata Tower: stone cylinder, gallery band, conical roof, warm floodlight."""
    x, y, z = pos
    s = scale
    B.cyl('sky_far', (x, y, z), 10 * s, 9 * s, 44 * s, seg=12, uv=fa.cells['stone_lit'], cap=False)
    B.cyl('sky_far', (x, y + 44 * s, z), 10.6 * s, 10.6 * s, 7 * s, seg=12, uv=fa.cells['white'], cap=False)   # lit gallery
    B.cyl('sky_far', (x, y + 51 * s, z), 9.5 * s, 0.3 * s, 17 * s, seg=12, uv=fa.cells['dome'], cap=False)
    B.cyl('sky_far', (x, y + 68 * s, z), 0.4 * s, 0.1 * s, 4 * s, seg=4, uv=fa.cells['white'], cap=False)


def mosque(B, fa, pos, scale=1.0, minarets=4, big=True):
    x, y, z = pos
    s = scale
    w = 46 * s if big else 22 * s
    B.box('sky_far', (x, y + 9 * s, z), (w, 18 * s, w), uv=fa.cells['mosque_lit'], faces='xXzZ')
    B.cyl('sky_far', (x, y + 18 * s, z), w * 0.36, w * 0.36, 7 * s, seg=16, uv=fa.cells['mosque_lit'], cap=False)
    B.sphere('sky_far', (x, y + 25 * s, z), w * 0.36, seg=16, rings=5, uv=fa.cells['dome'], hemi=True, squash=0.9)
    for k in (-1, 1):
        B.sphere('sky_far', (x + k * w * 0.42, y + 16 * s, z), w * 0.2, seg=10, rings=4, uv=fa.cells['dome'], hemi=True)
        B.sphere('sky_far', (x, y + 16 * s, z + k * w * 0.42), w * 0.2, seg=10, rings=4, uv=fa.cells['dome'], hemi=True)
    pts = [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1.6, 0), (1.6, 0)][:minarets]
    for (a, b) in pts:
        mx, mz = x + a * w * 0.62, z + b * w * 0.62
        mh = (62 if big else 38) * s
        B.cyl('sky_far', (mx, y, mz), 2.0 * s, 1.6 * s, mh, seg=8, uv=fa.cells['mosque_lit'], cap=False)
        B.cyl('sky_far', (mx, y + mh * 0.72, mz), 2.6 * s, 2.6 * s, 1.2 * s, seg=8, uv=fa.cells['white'], cap=False)
        B.cyl('sky_far', (mx, y + mh, mz), 1.7 * s, 0.05, 9 * s, seg=8, uv=fa.cells['dome'], cap=False)


def bridge(B, fa, x, z0, z1, deck_y=64.0, tower_h=165.0, ta=None, tb=None):
    """Suspension bridge along z at distance x: towers lit red, deck with white lamp row, red-lit main cables
    (catenary) made of camera-facing ribbons (facing +x)."""
    ta = ta if ta is not None else z0 + (z1 - z0) * 0.15
    tb = tb if tb is not None else z0 + (z1 - z0) * 0.85
    red = fa.cells['red']; deck = fa.cells['deck']
    # deck as two faces (side + underside)
    B.quad('sky_far', (x, deck_y - 5, z0), (0, 0, z1 - z0), (0, 5, 0), deck, n=(1, 0, 0))
    B.quad('sky_far', (x - 30, deck_y - 5, z0), (0, 0, z1 - z0), (30, 0, 0), fa.cells['dark'], n=(0, -1, 0))
    for tz in (ta, tb):
        for dx in (0.0, -28.0):
            B.box('sky_far', (x + dx, tower_h / 2, tz), (6, tower_h, 8), uv=red, faces='xXzZ')
        B.box('sky_far', (x - 14, tower_h - 6, tz), (30, 5, 6), uv=red, faces='xXzZy')
        B.box('sky_far', (x - 14, deck_y + 30, tz), (30, 4, 6), uv=red, faces='xXzZy')

    def cable(za, zb, ya, yb, sag, n=24, w=2.2):
        P = []; N = []; U = []
        for i in range(n + 1):
            t = i / n
            zz = za + (zb - za) * t
            yy = ya + (yb - ya) * t - sag * 4 * t * (1 - t)
            for k, off in ((0, -w / 2), (1, w / 2)):
                P.append([x + 2, yy + off, zz]); N.append([1, 0, 0]); U.append([red[0] + (red[2] - red[0]) * k, red[1] + (red[3] - red[1]) * t])
        Tt = []
        for i in range(n):
            a = 2 * i
            Tt += [[a, a + 2, a + 3], [a, a + 3, a + 1]]
        B.add('sky_far', P, N, U, Tt)
    cable(ta, tb, tower_h - 4, tower_h - 4, tower_h - deck_y - 10)
    cable(z0, ta, deck_y + 2, tower_h - 4, -15, n=10)
    cable(tb, z1, tower_h - 4, deck_y + 2, -15, n=10)
    # suspenders (thin, sparse)
    for i in range(1, 24):
        t = i / 24
        zz = ta + (tb - ta) * t
        yy = tower_h - 4 - (tower_h - deck_y - 10) * 4 * t * (1 - t)
        B.quad('sky_far', (x + 2, deck_y, zz - 0.4), (0, 0, 0.8), (0, yy - deck_y, 0), fa.cells['red'], n=(1, 0, 0))


def tall_tower(B, fa, pos, w, d, h):
    x, y, z = pos
    B.box('sky_far', (x, y + h / 2, z), (w, h, d), uv=fa.cells['tower'], faces='xXzZ')
    B.box('sky_far', (x, y + h + 2, z), (w * 0.5, 4, d * 0.5), uv=fa.cells['dark'], faces='xXzZ')
    B.box('sky_far', (x, y + h + 5, z), (2.5, 2.5, 2.5), uv=fa.cells['red'])


def ferry(B, fa, pos, L=70.0):
    x, y, z = pos
    B.box('sky_far', (x, y + 4, z), (12, 8, L), uv=fa.cells['ferry'], faces='xXzZY')
    B.box('sky_far', (x, y + 10, z - 4), (9, 4, L * 0.5), uv=fa.cells['ferry'], faces='xXzZY')
