#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - preview renderer for car GLBs (numpy + scipy + PIL only).

Vectorised z-buffer rasteriser (triangles binned by screen size), deferred shading with
 - studio HDR environment (softbox + strip lights) prefiltered per roughness, fresnel, clearcoat layer,
 - key light with PCF shadow map (self shadowing) and a soft ground shadow + contact occlusion,
 - screen-space depth AO, emissive bloom, glass layer composited over the opaque pass, ACES tonemap.
Material behaviour follows LRMaterials.Tune() (name based) so previews resemble the in-game look.

Usage: python3 isy_render.py model.glb out.png [title]
"""
import io, math, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as ndi

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from isy_glb import GlbIn


# ----------------------------------------------------------------------------------------------- materials
def mat_props(name, m, tex_img):
    """(base rgb linear, metal, rough, clearcoat, emissive rgb, alpha, texture array|None)."""
    pbr = m.get('pbrMetallicRoughness', {}) if m else {}
    bc = np.array(pbr.get('baseColorFactor', [1, 1, 1, 1]), float)
    met = float(pbr.get('metallicFactor', 1.0)); rough = float(pbr.get('roughnessFactor', 1.0))
    em = np.array(m.get('emissiveFactor', [0, 0, 0]), float) if m else np.zeros(3)
    alpha = bc[3] if (m and m.get('alphaMode') == 'BLEND') else 1.0
    n = (name or '').lower(); base = bc[:3].copy(); cc = 0.0
    if 'paint' in n or 'body' in n or 'boya' in n:
        cc = 1.0; met = min(met, 0.75); rough = 0.10
    elif 'tire' in n or 'tyre' in n or 'lastik' in n or 'rubber' in n:
        base = base * 0.45 + np.array([.028, .028, .03]) * 0.55; met = 0; rough = 0.84
    elif 'glass' in n or n == 'cam' or 'window' in n or 'visor' in n:
        met = 0 if n != 'visor' else min(met, 0.6); rough = 0.03
    elif n == 'metal' or 'chrome' in n or 'krom' in n or n == 'lens' or n == 'hl_house':
        met = 1; rough = 0.1 if n == 'hl_house' else 0.05
    elif 'trim' in n or 'plastic' in n or 'liner' in n or n == 'gap' or 'grille' in n:
        met = 0; rough = 0.9 if n == 'gap' else 0.82 if 'liner' in n else 0.62 if 'grille' in n else 0.58
    elif n == 'rim' or 'wheel' in n or 'jant' in n:
        met = max(met, 0.85); rough = 0.26
    elif 'carbon' in n or 'karbon' in n:
        met = min(met, 0.2); rough = 0.14; cc = 0.8
    elif n == 'rotor':
        met = 0.95; rough = 0.45
    elif n == 'caliper':
        met = 0.1; rough = 0.18; cc = 0.6
    elif n in ('interior', 'seat', 'suit'):
        met = 0; rough = max(rough, 0.7)
    if em.max() > 0:
        em = em * 2.2
    return dict(base=base, metal=met, rough=rough, cc=cc, emis=em, alpha=alpha, tex=tex_img)


def load_scene(path):
    g = GlbIn(path)
    texcache = {}
    P, N, U, T, MI = [], [], [], [], []
    mats = []; matid = {}; nodes = []
    base = 0
    for nname, mname, W, Nw, UV, I in g.world_prims():
        if mname not in matid:
            m = g.material(mname)
            tex = None
            ti = g.image_of_material(mname)
            if ti is not None:
                key = ti[2]
                if key not in texcache:
                    texcache[key] = np.asarray(Image.open(io.BytesIO(ti[0])).convert('RGB')).astype(np.float32) / 255.0 ** 1.0
                    texcache[key] = (texcache[key]) ** 2.2
                tex = texcache[key]
            matid[mname] = len(mats); mats.append(mat_props(mname, m, tex))
        if Nw is None:
            Nw = np.zeros_like(W); Nw[:, 1] = 1
        P.append(W); N.append(Nw); U.append(UV if UV is not None else np.zeros((len(W), 2)))
        T.append(I + base); MI.append(np.full(len(I), matid[mname])); base += len(W)
        nodes.append((nname, mname, len(I)))
    sc = dict(P=np.concatenate(P), N=np.concatenate(N), U=np.concatenate(U), T=np.concatenate(T),
              M=np.concatenate(MI), mats=mats, names=list(matid), nodes=nodes)
    sc['glass'] = np.array([m['alpha'] < 0.999 for m in mats])
    return sc


# ----------------------------------------------------------------------------------------------- rasteriser
def rasterize(sx, sy, sz, T, W, H, persp=True):
    """Returns (tri index per pixel or -1, depth, b1, b2) with perspective-correct barycentrics."""
    tri = np.full(H * W, -1, np.int32); zb = np.full(H * W, np.inf, np.float32)
    b1b = np.zeros(H * W, np.float32); b2b = np.zeros(H * W, np.float32)
    if len(T) == 0:
        return tri.reshape(H, W), zb.reshape(H, W), b1b.reshape(H, W), b2b.reshape(H, W)
    ax, ay, az = sx[T[:, 0]], sy[T[:, 0]], sz[T[:, 0]]
    bx, by, bz = sx[T[:, 1]], sy[T[:, 1]], sz[T[:, 1]]
    cx, cy, cz = sx[T[:, 2]], sy[T[:, 2]], sz[T[:, 2]]
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    x0 = np.ceil(np.minimum(np.minimum(ax, bx), cx) - 0.5).astype(np.int64)
    x1 = np.floor(np.maximum(np.maximum(ax, bx), cx) - 0.5).astype(np.int64)
    y0 = np.ceil(np.minimum(np.minimum(ay, by), cy) - 0.5).astype(np.int64)
    y1 = np.floor(np.maximum(np.maximum(ay, by), cy) - 0.5).astype(np.int64)
    x0 = np.maximum(x0, 0); y0 = np.maximum(y0, 0); x1 = np.minimum(x1, W - 1); y1 = np.minimum(y1, H - 1)
    ok = (np.abs(den) > 1e-12) & (x1 >= x0) & (y1 >= y0)
    if persp:
        ok &= (az > 0.05) & (bz > 0.05) & (cz > 0.05)
    ids = np.nonzero(ok)[0]
    ext = np.maximum(x1[ids] - x0[ids], y1[ids] - y0[ids]) + 1
    cls = np.ceil(np.log2(np.maximum(ext, 1))).astype(int)
    for k in np.unique(cls):
        S = 1 << int(k)
        sel = ids[cls == k]
        chunk = max(1, int(2_500_000 // (S * S)))
        oy, ox = np.divmod(np.arange(S * S), S)
        for c0 in range(0, len(sel), chunk):
            t = sel[c0:c0 + chunk]
            px = x0[t][:, None] + ox[None, :]; py = y0[t][:, None] + oy[None, :]
            v = (px <= x1[t][:, None]) & (py <= y1[t][:, None])
            gx = px + 0.5; gy = py + 0.5
            d = den[t][:, None]
            w0 = ((by[t] - cy[t])[:, None] * (gx - cx[t][:, None]) + (cx[t] - bx[t])[:, None] * (gy - cy[t][:, None])) / d
            w1 = ((cy[t] - ay[t])[:, None] * (gx - cx[t][:, None]) + (ax[t] - cx[t])[:, None] * (gy - cy[t][:, None])) / d
            w2 = 1 - w0 - w1
            v &= (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
            if not v.any():
                continue
            r, cidx = np.nonzero(v)
            w0 = w0[r, cidx]; w1 = w1[r, cidx]; w2 = w2[r, cidx]
            tt = t[r]
            if persp:
                iz = w0 / az[tt] + w1 / bz[tt] + w2 / cz[tt]
                z = 1.0 / iz
                q1 = w1 / bz[tt] * z; q2 = w2 / cz[tt] * z
            else:
                z = w0 * az[tt] + w1 * bz[tt] + w2 * cz[tt]; q1 = w1; q2 = w2
            pix = py[r, cidx] * W + px[r, cidx]
            o = np.lexsort((z, pix))
            pix = pix[o]; z = z[o]
            first = np.ones(len(pix), bool); first[1:] = pix[1:] != pix[:-1]
            o2 = o[first]; pix = pix[first]; z = z[first]
            better = z < zb[pix]
            pix = pix[better]; o2 = o2[better]
            zb[pix] = z[better]; tri[pix] = tt[o2]; b1b[pix] = q1[o2]; b2b[pix] = q2[o2]
    return tri.reshape(H, W), zb.reshape(H, W), b1b.reshape(H, W), b2b.reshape(H, W)


def interp(A, T, tri, b1, b2):
    m = tri >= 0
    t = tri[m]; q1 = b1[m][:, None]; q2 = b2[m][:, None]; q0 = 1 - q1 - q2
    return m, q0 * A[T[t, 0]] + q1 * A[T[t, 1]] + q2 * A[T[t, 2]]


# ----------------------------------------------------------------------------------------------- environment
ENV_W, ENV_H = 512, 256


def _dirs(W, H):
    u = (np.arange(W) + 0.5) / W; v = (np.arange(H) + 0.5) / H
    phi = (u - 0.5) * 2 * np.pi; th = v * np.pi
    th, phi = np.meshgrid(th, phi, indexing='ij')
    return np.stack([np.sin(th) * np.sin(phi), np.cos(th), np.sin(th) * np.cos(phi)], -1)


def build_env():
    D = _dirs(ENV_W, ENV_H)
    x, y, z = D[..., 0], D[..., 1], D[..., 2]
    E = np.zeros(D.shape)
    sky = np.clip(y, 0, 1)
    E += (np.array([0.030, 0.032, 0.038]) + np.array([0.05, 0.055, 0.065]) * sky[..., None]) * (y >= 0)[..., None]
    E += np.array([0.012, 0.012, 0.013]) * (y < 0)[..., None]
    E += 0.10 * np.exp(-(y / 0.05) ** 2)[..., None] * np.array([0.9, 0.95, 1.0])       # horizon glow

    def soft(v, a, b, w):
        return np.clip((v - a) / w + 0.5, 0, 1) * np.clip((b - v) / w + 0.5, 0, 1)
    # overhead softbox (long along z)
    yy = np.maximum(y, 1e-3)
    sb = soft(x / yy, -0.45, 0.45, 0.06) * soft(z / yy, -1.1, 1.1, 0.08) * (y > 0.2)
    E += 2.6 * sb[..., None] * np.array([1.0, 0.99, 0.97])
    # horizontal strip lights left/right at ~20 deg elevation (shoulder highlight lines)
    el = np.degrees(np.arcsin(np.clip(y, -1, 1)))
    for sgn in (-1, 1):
        az = np.degrees(np.arctan2(z, sgn * x))
        st = soft(el, 14, 21, 1.2) * soft(az, -65, 65, 6)
        E += 2.2 * st[..., None] * np.array([1.0, 1.0, 1.02])
        st2 = soft(el, 34, 37, 1.0) * soft(az, -40, 40, 6)
        E += 1.6 * st2[..., None]
    # front and rear verticals
    az0 = np.degrees(np.arctan2(x, z))
    for a0, inten, col in ((35, 2.2, (1.0, 0.97, 0.92)), (-150, 2.0, (0.85, 0.92, 1.0)), (150, 1.5, (1, 1, 1))):
        d = (az0 - a0 + 180) % 360 - 180
        st = soft(d, -5, 5, 1.5) * soft(el, 2, 50, 3)
        E += inten * st[..., None] * np.array(col)
    levels = [E]
    for s in (3, 8, 18, 40):
        levels.append(ndi.gaussian_filter(E, (s * 0.5, s, 0), mode=('nearest', 'wrap', 'nearest')))
    return levels


ENV = None


def env_lookup(R, rough):
    global ENV
    if ENV is None:
        ENV = build_env()
    R = R / (np.linalg.norm(R, axis=-1, keepdims=True) + 1e-9)
    u = (np.arctan2(R[:, 0], R[:, 2]) / (2 * np.pi) + 0.5) * ENV_W - 0.5
    v = np.arccos(np.clip(R[:, 1], -1, 1)) / np.pi * ENV_H - 0.5
    rough = np.broadcast_to(np.asarray(rough, float), (len(R),))
    lv = np.clip(np.sqrt(np.clip(rough, 0, 1)) * 4.0 * 1.15, 0, 4)
    out = np.zeros((len(R), 3))
    i0 = np.floor(lv).astype(int); f = lv - i0; i1 = np.minimum(i0 + 1, 4)
    for L in range(5):
        w = (1 - f) * (i0 == L) + f * (i1 == L)
        sel = w > 0
        if not sel.any():
            continue
        c = np.stack([ndi.map_coordinates(ENV[L][..., k], [v[sel], u[sel]], order=1, mode='grid-wrap') for k in range(3)], 1)
        out[sel] += c * w[sel][:, None]
    return out


def irradiance(N):
    return env_lookup(N, 1.0) * 1.6 + np.array([0.02, 0.02, 0.022])


# ----------------------------------------------------------------------------------------------- camera
def look(eye, tgt):
    f = tgt - eye; f = f / np.linalg.norm(f)
    r = np.cross(f, np.array([0, 1.0, 0])); r /= np.linalg.norm(r)
    u = np.cross(r, f)
    return r, u, f


def project(P, eye, r, u, f, fl, W, H):
    rel = P - eye
    cx = rel @ r; cy = rel @ u; cz = rel @ f
    return W / 2 + fl * cx / cz, H / 2 - fl * cy / cz, cz


def fit_camera(P, direction, tgt, fov, W, H, fill=0.86):
    d = np.asarray(direction, float); d /= np.linalg.norm(d)
    fl = 0.5 * H / math.tan(math.radians(fov) / 2)
    dist = 8.0
    for _ in range(4):
        eye = tgt + d * dist
        r, u, f = look(eye, tgt)
        sx, sy, sz = project(P, eye, r, u, f, fl, W, H)
        ex = max(np.abs(sx - W / 2).max() / (W / 2), np.abs(sy - H / 2).max() / (H / 2))
        dist *= ex / fill
    eye = tgt + d * dist
    r, u, f = look(eye, tgt)
    sx, sy, sz = project(P, eye, r, u, f, fl, W, H)
    # recentre
    cxs = (sx.min() + sx.max()) / 2 - W / 2; cys = (sy.min() + sy.max()) / 2 - H / 2
    tgt2 = tgt + r * cxs / fl * dist - u * cys / fl * dist
    eye = tgt2 + d * dist
    return eye, tgt2, fl


# ----------------------------------------------------------------------------------------------- shadows
class Shadow:
    def __init__(self, sc, Ldir):
        self.L = Ldir / np.linalg.norm(Ldir)
        P = sc['P']; T = sc['T']
        opaque = ~sc['glass'][sc['M']]
        self.T = T[opaque]
        f = -self.L
        r = np.cross(f, [0, 0, 1.0]); r /= np.linalg.norm(r); u = np.cross(r, f)
        self.r, self.u, self.f = r, u, f
        self.res = 2048
        lx = P @ r; ly = P @ u
        self.c = np.array([(lx.min() + lx.max()) / 2, (ly.min() + ly.max()) / 2])
        self.ext = max(lx.max() - lx.min(), ly.max() - ly.min()) * 0.55 + 0.2
        sx, sy, sz = self._proj(P)
        tri, zb, _, _ = rasterize(sx, sy, sz, self.T, self.res, self.res, persp=False)
        self.z = zb
        # ground shadow map (floor y=0): project along light onto floor grid
        self.gx0, self.gz0 = P[:, 0].min() - 2.0, P[:, 2].min() - 2.0
        self.gx1, self.gz1 = P[:, 0].max() + 2.0, P[:, 2].max() + 2.0
        self.gres = 0.01
        GW = int((self.gx1 - self.gx0) / self.gres); GH = int((self.gz1 - self.gz0) / self.gres)
        Q = P - self.L[None, :] * (P[:, 1:2] / self.L[1])
        gsx = (Q[:, 0] - self.gx0) / self.gres; gsy = (Q[:, 2] - self.gz0) / self.gres
        tri, zg, _, _ = rasterize(gsx, gsy, P[:, 1].astype(float), self.T, GW, GH, persp=False)
        cov = (tri >= 0).astype(np.float32)
        hgt = np.where(tri >= 0, zg, 3.0)
        soft = ndi.gaussian_filter(cov, 0.05 / self.gres) * 0.65 + ndi.gaussian_filter(cov, 0.16 / self.gres) * 0.35
        # contact/ambient occlusion from straight above (low parts darken more)
        gsx2 = (P[:, 0] - self.gx0) / self.gres; gsy2 = (P[:, 2] - self.gz0) / self.gres
        tri2, z2, _, _ = rasterize(gsx2, gsy2, P[:, 1].astype(float), self.T, GW, GH, persp=False)
        occ = np.where(tri2 >= 0, np.exp(-np.clip(z2, 0, 5) / 0.35), 0).astype(np.float32)
        ao = ndi.gaussian_filter(occ, 0.10 / self.gres) * 0.6 + ndi.gaussian_filter(occ, 0.45 / self.gres) * 0.55
        self.ground_sh = np.clip(soft, 0, 1); self.ground_ao = np.clip(ao, 0, 0.92)

    def _proj(self, P):
        rel = P[:, :2] * 0
        lx = P @ self.r - self.c[0]; ly = P @ self.u - self.c[1]
        s = self.res / (2 * self.ext)
        return lx * s + self.res / 2, -ly * s + self.res / 2, (P @ self.f).astype(float)

    def lit(self, P, Nrm):
        """PCF visibility of world points (with normal offset)."""
        Q = P + Nrm * 0.012 + self.L * 0.004
        sx, sy, sz = self._proj(Q)
        vis = np.zeros(len(P))
        k = 0
        for dx in (-1.5, -0.5, 0.5, 1.5):
            for dy in (-1.5, -0.5, 0.5, 1.5):
                ix = np.clip((sx + dx * 1.3).astype(int), 0, self.res - 1); iy = np.clip((sy + dy * 1.3).astype(int), 0, self.res - 1)
                vis += sz <= self.z[iy, ix] + 0.01
                k += 1
        return vis / k

    def ground(self, X, Z):
        gi = (X - self.gx0) / self.gres; gj = (Z - self.gz0) / self.gres
        sh = ndi.map_coordinates(self.ground_sh, [gj, gi], order=1, mode='constant', cval=0)
        ao = ndi.map_coordinates(self.ground_ao, [gj, gi], order=1, mode='constant', cval=0)
        return sh, ao


# ----------------------------------------------------------------------------------------------- shading
def shade_surface(sc, m, tri, b1, b2, eye, shadow, alpha_layer=False):
    T = sc['T']
    _, Pw = interp(sc['P'], T, tri, b1, b2)
    _, Nw = interp(sc['N'], T, tri, b1, b2)
    _, Uv = interp(sc['U'], T, tri, b1, b2)
    Nw /= np.linalg.norm(Nw, axis=1, keepdims=True) + 1e-9
    V = eye - Pw; V /= np.linalg.norm(V, axis=1, keepdims=True)
    ndv0 = (Nw * V).sum(1)
    Nw[ndv0 < 0] *= -1
    ndv = np.abs(ndv0)
    mid = sc['M'][tri[m]]
    n = len(mid)
    base = np.zeros((n, 3)); met = np.zeros(n); rough = np.ones(n); cc = np.zeros(n); em = np.zeros((n, 3)); al = np.ones(n)
    for i, mp in enumerate(sc['mats']):
        s = mid == i
        if not s.any():
            continue
        b = np.broadcast_to(mp['base'], (s.sum(), 3)).copy()
        if mp['tex'] is not None:
            tx = mp['tex']; th, tw = tx.shape[:2]
            uu = np.clip(((Uv[s, 0] % 1.0) * tw).astype(int), 0, tw - 1)
            vv = np.clip(((Uv[s, 1] % 1.0) * th).astype(int), 0, th - 1)
            b = b * tx[vv, uu]
        base[s] = b; met[s] = mp['metal']; rough[s] = mp['rough']; cc[s] = mp['cc']; em[s] = mp['emis']; al[s] = mp['alpha']
    L = shadow.L
    vis = shadow.lit(Pw, Nw)
    ndl = np.clip((Nw * L).sum(1), 0, 1)
    Hh = L[None, :] + V; Hh /= np.linalg.norm(Hh, axis=1, keepdims=True)
    ndh = np.clip((Nw * Hh).sum(1), 0, 1)
    a2 = np.maximum(rough, 0.04) ** 4
    D = a2 / (np.pi * (ndh ** 2 * (a2 - 1) + 1) ** 2)
    R = 2 * ndv[:, None] * Nw - V
    Espec = env_lookup(R, rough)
    Eirr = irradiance(Nw)
    F0 = 0.04 * (1 - met[:, None]) + base * met[:, None]
    fw = (1 - ndv) ** 5
    F = F0 + (np.maximum(1 - rough, F0.max(1))[:, None] - F0) * fw[:, None]
    keyc = np.array([2.2, 2.15, 2.05])
    diff = base * (1 - met[:, None]) * (Eirr + keyc * (ndl * vis)[:, None] / np.pi * 1.3)
    spec = F * Espec + F * (D * ndl * vis * 0.25)[:, None] * keyc * 0.6
    if cc.any():
        Ec = env_lookup(R, np.full(n, 0.02))
        Fc = (0.04 + 0.96 * fw) * cc
        Dc = (0.03 ** 2) / (np.pi * (ndh ** 2 * (0.03 ** 2 - 1) + 1) ** 2)
        col = (diff + spec) * (1 - Fc[:, None]) + Fc[:, None] * (Ec + (Dc * ndl * vis * 0.25)[:, None] * keyc * 0.15)
    else:
        col = diff + spec
    # crude cavity darkening for undersides
    col *= (0.55 + 0.45 * np.clip((Pw[:, 1] - 0.05) / 0.3, 0, 1))[:, None] ** 0.7 if not alpha_layer else 1
    col += em
    shade_surface.em = em
    return col, al, F, Pw


def render_view(sc, shadow, direction, tgt, fov, W, H, floor_y=0.0):
    P = sc['P']; T = sc['T']
    eye, tgt, fl = fit_camera(P, direction, np.asarray(tgt, float), fov, W, H)
    r, u, f = look(eye, tgt)
    sx, sy, sz = project(P, eye, r, u, f, fl, W, H)
    gl = sc['glass'][sc['M']]
    Tm = np.where(~gl)[0]; Tg = np.where(gl)[0]
    tri, zb, b1, b2 = rasterize(sx, sy, sz, T[Tm], W, H)
    tri = np.where(tri >= 0, Tm[np.maximum(tri, 0)], -1)
    hit = tri >= 0
    img = np.zeros((H, W, 3))
    # background + floor
    yy, xx = np.mgrid[0:H, 0:W]
    Dv = f[None, None, :] + ((xx + 0.5 - W / 2) / fl)[..., None] * r + (-(yy + 0.5 - H / 2) / fl)[..., None] * u
    Dv /= np.linalg.norm(Dv, axis=2, keepdims=True)
    tg = (floor_y - eye[1]) / np.minimum(Dv[..., 1], -1e-6)
    G = eye + tg[..., None] * Dv
    gm = (Dv[..., 1] < -1e-4) & ~hit
    vgrad = (yy / H)[..., None]
    back = np.array([0.020, 0.021, 0.025]) * (1 - vgrad) + np.array([0.055, 0.057, 0.064]) * vgrad
    img[:] = back
    if gm.any():
        X = G[..., 0][gm]; Z = G[..., 2][gm]
        sh, ao = shadow.ground(X, Z)
        rad = np.sqrt(X ** 2 + (Z * 0.7) ** 2)
        spot = 0.10 + 0.26 * np.exp(-(rad / 4.2) ** 2)
        fl_col = np.array([1.0, 1.0, 1.04]) * spot[:, None]
        fl_col = fl_col * (1 - 0.82 * sh)[:, None] * (1 - ao)[:, None]
        dist = tg[gm]
        fade = np.clip((dist - 14) / 18, 0, 1)[:, None]
        img[gm] = fl_col * (1 - fade) + back[gm] * fade
    # opaque car
    if hit.any():
        col, _, _, Pw = shade_surface(sc, hit, tri, b1, b2, eye, shadow)
        emb = np.zeros((H, W, 3)); emb[hit] = shade_surface.em
        # screen-space depth AO
        zl = np.where(hit, zb, 0).astype(np.float32)
        wgt = hit.astype(np.float32)
        s = max(2.0, W / 260.0)
        zbl = ndi.gaussian_filter(zl, s) / (ndi.gaussian_filter(wgt, s) + 1e-6)
        occl = np.clip((zl - zbl) * 6.0, 0, 0.55)
        col *= (1 - occl[hit])[:, None]
        img[hit] = col
    # glass layer (nearest glass in front of the opaque surface)
    if len(Tg):
        trig, zg, gb1, gb2 = rasterize(sx, sy, sz, T[Tg], W, H)
        trig = np.where(trig >= 0, Tg[np.maximum(trig, 0)], -1)
        front = (trig >= 0) & (zg < zb)
        if front.any():
            trig2 = np.where(front, trig, -1)
            col, al, F, _ = shade_surface(sc, front, trig2, gb1, gb2, eye, shadow, alpha_layer=True)
            base = np.stack([sc['mats'][i]['base'] for i in sc['M'][trig2[front]]])
            behind = img[front]
            a = al[:, None]
            img[front] = behind * (1 - a) + base * a * 0.3 + col * 0.5 + F * 0.0
    # bloom
    lum = img.max(2)
    bright = emb if hit.any() else np.zeros_like(img)
    if bright.max() > 0:
        bl = sum(ndi.gaussian_filter(bright, (s_, s_, 0)) * w_ for s_, w_ in ((W / 500, 0.5), (W / 150, 0.25)))
        img = img + bl
    # ACES
    x = img * 1.15
    img = np.clip((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14), 0, 1)
    img = img ** (1 / 2.2)
    return (img * 255 + 0.5).astype(np.uint8)


def render_sheet(path, out, title='', ss=2):
    sc = load_scene(path)
    P = sc['P']
    L = np.array([0.35, 1.0, 0.45])
    shadow = Shadow(sc, L)
    zc = (P[:, 2].min() + P[:, 2].max()) / 2
    ty = 0.55
    views = [
        ((1.0, 0.30, 1.05), (0, ty, zc), 26, 1600, 540),     # 3/4 front (driver side, glTF +x)
        ((1.0, 0.035, 0.0), (0, ty, zc), 18, 800, 360),      # side
        ((-0.95, 0.33, -1.0), (0, ty, zc), 26, 800, 360),    # 3/4 rear
    ]
    o = Image.new('RGB', (1600, 900), (8, 8, 10))
    pos = [(0, 0), (0, 540), (800, 540)]
    for (d, t, fov, w, h), p in zip(views, pos):
        a = render_view(sc, shadow, d, t, fov, w * ss, h * ss)
        im = Image.fromarray(a)
        if ss > 1:
            im = im.resize((w, h), Image.LANCZOS)
        o.paste(im, p)
    d = ImageDraw.Draw(o)
    d.line([(0, 540), (1600, 540)], fill=(10, 10, 12), width=2); d.line([(800, 540), (800, 900)], fill=(10, 10, 12), width=2)
    if title:
        try:
            font = ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 22)
        except Exception:
            font = None
        d.text((18, 14), title, fill=(230, 230, 235), font=font)
    o.save(out)
    return o


if __name__ == '__main__':
    import time
    t = time.time()
    render_sheet(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else '')
    print('render %.1fs' % (time.time() - t))


def render_views(path, out, views, size=(800, 450), ss=2):
    """Debug helper: list of (direction, target, fov) rendered side by side."""
    sc = load_scene(path)
    shadow = Shadow(sc, np.array([0.35, 1.0, 0.45]))
    w, h = size
    o = Image.new('RGB', (w * len(views), h))
    for k, (d, t, fov) in enumerate(views):
        a = render_view(sc, shadow, d, t, fov, w * ss, h * ss)
        o.paste(Image.fromarray(a).resize((w, h), Image.LANCZOS), (k * w, 0))
    o.save(out)
