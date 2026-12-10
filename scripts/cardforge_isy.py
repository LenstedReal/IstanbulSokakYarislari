#!/usr/bin/env python3
"""LR / ISY - garage/shop card images (UI/Cars/k_<id>.png, 640x360) rendered from the car GLBs.

Night look: dimmed studio env + warm/red rim strips, procedural blurred city bokeh, wet reflective ground
(true mirrored render), LR emblem + LENSTEDREAL plate placed exactly like CarBranding.Measure().
Usage: python3 cardforge_isy.py [ids...]
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageFilter, ImageDraw
from scipy import ndimage as ndi

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import isy_render as R
from isy_glb import GlbIn

RES = os.path.join(HERE, '..', 'unity-game', 'Assets', '_Project', 'Resources')
CARS = os.path.join(RES, 'Cars'); OUT = os.path.join(RES, 'UI', 'Cars')
IDS = ['yildirim_hb', 'koray_v8', 'poyraz_zr', 'kivilcim_88', 'doruk_20t', 'zumrut_r', 'yanki_q', 'bozkurt_x',
       'tufan_k8', 'pars_400', 'ayaz_gt', 'ruzgar_s', 'safak_v10', 'alaz_x1', 'kuzgun_s9']
W, H, SS = 640, 360, 2


def night_env():
    D = R._dirs(R.ENV_W, R.ENV_H)
    x, y, z = D[..., 0], D[..., 1], D[..., 2]
    E = np.zeros(D.shape)
    E += np.array([0.010, 0.012, 0.02]) * (y >= 0)[..., None] + np.array([0.004, 0.004, 0.005]) * (y < 0)[..., None]
    el = np.degrees(np.arcsin(np.clip(y, -1, 1))); az = np.degrees(np.arctan2(x, z))

    def soft(v, a, b, w):
        return np.clip((v - a) / w + 0.5, 0, 1) * np.clip((b - v) / w + 0.5, 0, 1)
    yy = np.maximum(y, 1e-3)
    # cool neutral softbox above-front (key)
    E += 1.6 * (soft(x / yy, -0.45, 0.45, 0.08) * soft((z - 0.25 * y) / yy, -0.7, 0.9, 0.1) * (y > 0.3))[..., None] * np.array([0.88, 0.94, 1.05])
    # thin neutral horizontal strip both sides -> sharp shoulder highlight line
    for sg in (-1, 1):
        azs = np.degrees(np.arctan2(z, sg * x))
        E += 2.2 * (soft(el, 17, 20, 0.6) * soft(azs, -70, 70, 6))[..., None] * np.array([0.95, 0.98, 1.05])
        # red only as a thin low streak on the sides
        E += 0.35 * (soft(el, -3.0, -0.5, 0.5) * soft(azs, -30, 30, 6))[..., None] * np.array([1.0, 0.06, 0.04])
    # warm orange rim from rear-side only, low
    for a0 in (-140, 140):
        d = (az - a0 + 180) % 360 - 180
        E += 0.35 * (soft(d, -20, 20, 6) * soft(el, 28, 38, 2))[..., None] * np.array([1.0, 0.55, 0.25])
    lv = [E]
    for s in (3, 8, 18, 40):
        lv.append(ndi.gaussian_filter(E, (s * 0.5, s, 0), mode=('nearest', 'wrap', 'nearest')))
    return lv


def bokeh_bg(seed):
    rng = np.random.default_rng(seed)
    w, h = W * SS, H * SS
    yy = np.linspace(0, 1, h)[:, None, None]
    img = np.array([0.012, 0.014, 0.025]) * (1 - yy) + np.array([0.03, 0.022, 0.02]) * yy
    img = np.broadcast_to(img, (h, w, 3)).copy()
    hz = int(h * 0.42)
    layer = Image.new('RGB', (w, h), (0, 0, 0)); d = ImageDraw.Draw(layer)
    pal = [(255, 150, 60), (255, 110, 40), (230, 40, 30), (255, 200, 120), (80, 120, 230)]
    for _ in range(140):
        x = rng.uniform(0, w); y = rng.uniform(h * 0.05, hz)
        r = rng.uniform(3, 13) * SS
        c = pal[rng.integers(0, len(pal))]; a = rng.uniform(0.12, 0.55)
        d.ellipse([x - r, y - r, x + r, y + r], fill=tuple(int(v * a) for v in c))
    for _ in range(30):   # building windows / skyline
        x = rng.uniform(0, w); bw = rng.uniform(20, 80) * SS; bh = rng.uniform(30, 140) * SS
        d.rectangle([x, hz - bh, x + bw, hz], fill=(int(rng.uniform(8, 25)), int(rng.uniform(8, 20)), int(rng.uniform(12, 30))))
    lay = np.asarray(layer.filter(ImageFilter.GaussianBlur(6 * SS))).astype(float) / 255.0
    lay = lay ** 2.2 * 1.1
    img = img + lay
    # wet ground: vertically smeared reflection of the skyline
    top = img[max(0, 2 * hz - h):hz][::-1]
    refl = np.zeros_like(img); refl[hz:hz + len(top)] = top
    refl = ndi.gaussian_filter(refl, (12 * SS, 2 * SS, 0)) * 0.55
    g = np.zeros((h, w, 1)); g[hz:] = 1
    img = img * (1 - g) + (np.array([0.008, 0.008, 0.01]) + refl) * g
    return img, hz


def brand_layout(path):
    """Port of CarBranding.Measure (car root space == glTF space, X mirrored but symmetric)."""
    g = GlbIn(path)
    pts = []
    for nname, mname, Wp, N, UV, I in g.world_prims():
        n = nname or ''; l = n.lower()
        if n.startswith(('Wheel_', 'Caliper_', 'Driver', 'FX_', 'Brand_', 'Plate_', 'Emblem_')):
            continue
        if any(k in l for k in ('glass', 'window', 'cam_', 'light', 'lamp', 'tire', 'wheel')):
            continue
        m = g.material(mname)
        if m and m.get('alphaMode') == 'BLEND':
            continue
        pts.append(Wp)
    P = np.vstack(pts)
    minY, maxY = P[:, 1].min(), P[:, 1].max(); width = P[:, 0].max() - P[:, 0].min()
    hgt = maxY - minY

    def extreme(x, y, rx, ry, front):
        s = (np.abs(P[:, 0] - x) <= rx) & (np.abs(P[:, 1] - y) <= ry)
        if not s.any():
            return np.nan
        return P[s, 2].max() if front else P[s, 2].min()

    def surface(y, front, hw):
        zc = extreme(0, y, 0.06, 0.04, front)
        if np.isnan(zc):
            return None
        zl, zr = extreme(-hw, y, 0.05, 0.04, front), extreme(hw, y, 0.05, 0.04, front)
        z = zc
        if not np.isnan(zl) and not np.isnan(zr):
            z = max(zc, zl, zr) if front else min(zc, zl, zr)
        zu, zd = extreme(0, y + 0.06, 0.06, 0.03, front), extreme(0, y - 0.06, 0.06, 0.03, front)
        dz = 0.0 if (np.isnan(zu) or np.isnan(zd)) else (zu - zd)
        return np.array([0, y, z + (0.006 if front else -0.006)]), dz
    fp = surface(minY + np.clip(hgt * 0.30, 0.30, 0.48), True, 0.26)
    em = surface(minY + np.clip(hgt * 0.50, 0.52, 0.78), True, 0.10)
    if em and fp and em[0][1] - fp[0][1] < 0.17:
        em = (em[0] + np.array([0, fp[0][1] + 0.17 - em[0][1], 0]), em[1])
    ew = float(np.clip(width * 0.11, 0.17, 0.24))
    return [(fp, 0.52, 0.11, 'plaka'), (em, ew, ew / (2048 / 1040), 'amblem_lr')]


def quad_corners(fit, w, h):
    (p, dz) = fit
    up = np.array([0, 0.12, dz]); up /= np.linalg.norm(up)
    rt = np.array([1.0, 0, 0])
    return [p - rt * w / 2 + up * h / 2, p + rt * w / 2 + up * h / 2, p + rt * w / 2 - up * h / 2, p - rt * w / 2 - up * h / 2]


def render_card(cid):
    path = os.path.join(CARS, cid + '.bytes')
    sc = R.load_scene(path)
    R.ENV = night_env()
    R.irradiance = lambda N: (0.10 + 0.12 * np.clip(N[:, 1:2], 0, 1)) * np.array([0.85, 0.92, 1.05]) + 0.015
    shadow = R.Shadow(sc, np.array([-0.25, 1.0, 0.35]))
    P = sc['P']
    zc = (P[:, 2].min() + P[:, 2].max()) / 2
    w, h = W * SS, H * SS
    d = np.array([1.0, 0.16, 0.92])
    eye, tgt, fl = R.fit_camera(P, d, np.array([0, 0.5, zc]), 24, w, h, fill=0.92)
    tgt = tgt + np.array([0, 0.12, 0]); eye = eye + np.array([0, 0.12, 0])      # car sits a bit lower in frame
    r, u, f = R.look(eye, tgt)

    def raster(scn):
        sx, sy, sz = R.project(scn['P'], eye, r, u, f, fl, w, h)
        gl = scn['glass'][scn['M']]
        Tm = np.where(~gl)[0]
        tri, zb, b1, b2 = R.rasterize(sx, sy, sz, scn['T'][Tm], w, h)
        tri = np.where(tri >= 0, Tm[np.maximum(tri, 0)], -1)
        hit = tri >= 0
        img = np.zeros((h, w, 3))
        if hit.any():
            col, _, _, _ = R.shade_surface(scn, hit, tri, b1, b2, eye, shadow)
            img[hit] = col
        Tg = np.where(gl)[0]
        if len(Tg):
            trig, zg, g1, g2 = R.rasterize(sx, sy, sz, scn['T'][Tg], w, h)
            trig = np.where(trig >= 0, Tg[np.maximum(trig, 0)], -1)
            fr = (trig >= 0) & (zg < zb)
            if fr.any():
                t2 = np.where(fr, trig, -1)
                col, al, F, _ = R.shade_surface(scn, fr, t2, g1, g2, eye, shadow, alpha_layer=True)
                img[fr] = img[fr] * (1 - al[:, None]) + col
                hit = hit | fr
        return img, hit
    car, hit = raster(sc)
    mir = dict(sc); mir['P'] = sc['P'] * np.array([1, -1, 1]); mir['N'] = sc['N'] * np.array([1, -1, 1])
    refl, rhit = raster(mir)
    bg, hz = bokeh_bg(abs(hash(cid)) % 1000)
    img = bg.copy()
    rimg = ndi.gaussian_filter(refl * rhit[..., None], (6 * SS, 1.5 * SS, 0))
    ra = ndi.gaussian_filter(rhit.astype(float), (6 * SS, 1.5 * SS))
    img = img * (1 - 0.6 * ra[..., None]) + rimg * 0.22
    # contact shadow (ground under the car, from the floor shadow map projected into the image)
    yy, xx = np.mgrid[0:h, 0:w]
    Dv = f[None, None, :] + ((xx + 0.5 - w / 2) / fl)[..., None] * r + (-(yy + 0.5 - h / 2) / fl)[..., None] * u
    Dv /= np.linalg.norm(Dv, axis=2, keepdims=True)
    gm = Dv[..., 1] < -1e-4
    tg = -eye[1] / np.minimum(Dv[..., 1], -1e-6)
    G = eye + tg[..., None] * Dv
    sh, ao = shadow.ground(G[..., 0][gm], G[..., 2][gm])
    dark = np.zeros((h, w)); dark[gm] = np.clip(ao * 1.2, 0, 0.95)
    img *= (1 - dark)[..., None]
    img[hit] = car[hit]
    # tonemap
    x = img * 1.15
    img = np.clip((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14), 0, 1) ** (1 / 2.2)
    out = Image.fromarray((img * 255).astype(np.uint8))
    # branding quads (perspective paste, they sit on the front surface facing the camera)
    for fit, qw, qh, tex in ([] if os.environ.get('CARD_PASTE') != '1' else brand_layout(path)):  # plates/emblems are baked into the GLB
        if fit is None:
            continue
        C = quad_corners(fit, qw, qh)
        sx, sy, sz = R.project(np.array(C), eye, r, u, f, fl, w, h)
        src = Image.open(os.path.join(RES, 'Brand', tex + '.png')).convert('RGBA')
        if tex == 'amblem_lr':
            a = np.asarray(src).astype(float)
            a[..., :3] = a[..., :3] * 0.55
            src = Image.fromarray(a.astype(np.uint8))
        else:
            a = np.asarray(src).astype(float); a[..., :3] *= 0.75; src = Image.fromarray(a.astype(np.uint8))
        sw, sh_ = src.size
        dst = [(sx[i], sy[i]) for i in range(4)]
        coeffs = persp_coeffs(dst, [(0, 0), (sw, 0), (sw, sh_), (0, sh_)])
        warped = src.transform((w, h), Image.PERSPECTIVE, coeffs, Image.BICUBIC)
        out.paste(warped, (0, 0), warped)
    # vignette + slight grade
    o = np.asarray(out).astype(float) / 255
    vx = np.linspace(-1, 1, w)[None, :]; vy = np.linspace(-1, 1, h)[:, None]
    o *= (1 - 0.35 * (vx ** 2 * 0.6 + vy ** 2 * 0.4))[..., None]
    out = Image.fromarray((np.clip(o, 0, 1) * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS)
    out.save(os.path.join(OUT, 'k_%s.png' % cid))
    return out


def persp_coeffs(dst, src):
    A = []; B = []
    for (x, y), (X, Y) in zip(dst, src):
        A.append([x, y, 1, 0, 0, 0, -X * x, -X * y]); B.append(X)
        A.append([0, 0, 0, x, y, 1, -Y * x, -Y * y]); B.append(Y)
    return np.linalg.solve(np.array(A, float), np.array(B, float)).tolist()


if __name__ == '__main__':
    ids = sys.argv[1:] or IDS
    for c in ids:
        render_card(c); print('card', c)
