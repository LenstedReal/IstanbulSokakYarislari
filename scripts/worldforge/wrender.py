#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - worldforge preview renderer (numpy + scipy + PIL only).

Renders a street scene in Unity coordinates (x right, y up, z = race direction) the way the game draws it:
 - z-buffer rasteriser with near-plane clipping, large triangles split into screen tiles (bounded memory),
   alpha test for cutout materials, additive glow pass (light pools / lamp cones) with depth test,
 - Unity built-in forward look: trilight ambient, moon (directional), point lights with Unity-like attenuation
   and gamma-space intensity (lightsUseLinearIntensity = false), GGX specular, normal/smoothness mask,
 - LR/WetRoad: darkened wet albedo, puddle noise, planar reflection from a mirrored render pass, fresnel,
 - exp2 distance fog, unlit sky/backdrop, rain streaks, bloom + ACES like LR_PostFX.
"""
import math
import numpy as np
from scipy import ndimage as ndi
from PIL import Image


def s2l(a):
    a = np.asarray(a, np.float32)
    return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4).astype(np.float32)


def l2s(a):
    a = np.clip(a, 0, 1)
    return np.where(a <= 0.0031308, a * 12.92, 1.055 * np.power(a, 1 / 2.4) - 0.055)


# --------------------------------------------------------------------------------------------- textures
class Tex:
    """Mip pyramid of a float32 image (H, W, C), nearest sampling per level."""

    def __init__(self, arr, wrap=True):
        a = np.asarray(arr, np.float32)
        if a.ndim == 2:
            a = a[..., None]
        self.levels = [a]
        while min(a.shape[0], a.shape[1]) > 4 and len(self.levels) < 10:
            h, w = a.shape[0] // 2 * 2, a.shape[1] // 2 * 2
            a = a[:h, :w].reshape(h // 2, 2, w // 2, 2, -1).mean((1, 3))
            self.levels.append(a)
        self.wrap = wrap
        self.h, self.w = self.levels[0].shape[:2]

    def sample(self, uv, lod=None):
        u = uv[:, 0]; v = uv[:, 1]
        if self.wrap:
            u = u - np.floor(u); v = v - np.floor(v)
        else:
            u = np.clip(u, 0, 1); v = np.clip(v, 0, 1)
        out = np.empty((len(u), self.levels[0].shape[2]), np.float32)
        if lod is None:
            lod = np.zeros(len(u))
        L = np.clip(np.floor(lod), 0, len(self.levels) - 1).astype(int)
        for l in np.unique(L):
            s = L == l
            A = self.levels[l]; h, w = A.shape[:2]
            # glTF uv: v = 0 is the top row of the image
            x = np.clip((u[s] * w).astype(np.int64), 0, w - 1)
            y = np.clip((v[s] * h).astype(np.int64), 0, h - 1)
            out[s] = A[y, x]
        return out


# --------------------------------------------------------------------------------------------- scene
class Scene:
    def __init__(self):
        self.mats = []; self.matidx = {}
        self.P = []; self.N = []; self.U = []; self.T = []; self.M = []; self.nv = 0
        self.lights = []      # (pos(3), lin colour(3) already * intensity, range)
        self.env = dict(amb_sky=(0.03, 0.04, 0.07), amb_eq=(0.018, 0.02, 0.03), amb_gnd=(0.006, 0.006, 0.008),
                        fog=(0.004, 0.005, 0.009), fog_density=0.0035, moon_dir=(0.4, -0.7, 0.5),
                        moon=(0.05, 0.06, 0.11), wet=0.6, rain=True, refl_far=2200.0, bg=(0.002, 0.0025, 0.004))

    def mat(self, name, **kw):
        if name in self.matidx:
            return self.matidx[name]
        m = dict(name=name, kind='lit', col=np.ones(3, np.float32), tex=None, alpha=None, etex=None,
                 ecol=np.zeros(3, np.float32), mask=None, smooth=0.3, metal=0.0, tint=np.ones(3, np.float32),
                 wetboost=1.0, cutoff=0.5)
        for k, v in kw.items():
            m[k] = v
        for k in ('col', 'ecol', 'tint'):
            m[k] = np.asarray(m[k], np.float32)
        self.matidx[name] = len(self.mats); self.mats.append(m)
        return self.matidx[name]

    def add(self, P, N, U, T, mats):
        P = np.asarray(P, np.float32); T = np.asarray(T, np.int64)
        if len(T) == 0:
            return
        self.P.append(P); self.N.append(np.asarray(N, np.float32))
        self.U.append(np.asarray(U, np.float32) if U is not None else np.zeros((len(P), 2), np.float32))
        self.T.append(T + self.nv); self.nv += len(P)
        self.M.append(np.broadcast_to(np.asarray(mats, np.int32), (len(T),)).copy())

    def finalize(self):
        self.Pa = np.concatenate(self.P); self.Na = np.concatenate(self.N); self.Ua = np.concatenate(self.U)
        self.Ta = np.concatenate(self.T); self.Ma = np.concatenate(self.M)
        kinds = np.array([m['kind'] for m in self.mats])
        self.kind_t = kinds[self.Ma]
        # tangent frame per triangle (for normal maps)
        p0, p1, p2 = self.Pa[self.Ta[:, 0]], self.Pa[self.Ta[:, 1]], self.Pa[self.Ta[:, 2]]
        u0, u1, u2 = self.Ua[self.Ta[:, 0]], self.Ua[self.Ta[:, 1]], self.Ua[self.Ta[:, 2]]
        e1 = p1 - p0; e2 = p2 - p0; d1 = u1 - u0; d2 = u2 - u0
        r = d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1]
        r = np.where(np.abs(r) < 1e-12, 1e-12, r)
        tg = (e1 * d2[:, 1:2] - e2 * d1[:, 1:2]) / r[:, None]
        bt = (e2 * d1[:, 0:1] - e1 * d2[:, 0:1]) / r[:, None]
        tg /= np.linalg.norm(tg, axis=1, keepdims=True) + 1e-9
        bt /= np.linalg.norm(bt, axis=1, keepdims=True) + 1e-9
        self.Tg = tg.astype(np.float32); self.Bt = bt.astype(np.float32)
        return self

    @property
    def tris(self):
        return sum(len(t) for t in self.T)


# --------------------------------------------------------------------------------------------- camera
class Cam:
    def __init__(self, pos, target, vfov, W, H):
        self.pos = np.asarray(pos, np.float64); f = np.asarray(target, np.float64) - self.pos
        f /= np.linalg.norm(f); up = np.array([0, 1.0, 0])
        r = np.cross(up, f); r /= np.linalg.norm(r); u = np.cross(f, r)
        self.r, self.u, self.f = r, u, f
        self.W, self.H = W, H
        self.fl = 0.5 * H / math.tan(math.radians(vfov) / 2)

    def to_cam(self, P):
        rel = P - self.pos
        return np.stack([rel @ self.r, rel @ self.u, rel @ self.f], 1)


def clip_near(C, T, near=0.1):
    """C camera-space verts (n,3); returns (C2, T2, src_tri, bary-of-verts) where new vertices are expressed as
    weights over the source triangle corners: Wv (n2, 3) and owner triangle, for attribute interpolation."""
    ins = C[T][:, :, 2] > near
    cnt = ins.sum(1)
    out_tris = []; out_w = []; out_src = []
    full = np.nonzero(cnt == 3)[0]
    I3 = np.eye(3, dtype=np.float32)
    # every output triangle stores its 3 corners as weights over the source triangle's corners
    if len(full):
        out_src.append(full); out_w.append(np.broadcast_to(I3, (len(full), 3, 3)))
    zc = C[T][:, :, 2]

    def cut(sel, a, b):
        za = zc[sel, a]; zb = zc[sel, b]
        t = (near - za) / (zb - za)
        w = np.zeros((len(sel), 3), np.float32)
        w[np.arange(len(sel)), a] = 1 - t; w[np.arange(len(sel)), b] += t
        return w
    s2 = np.nonzero(cnt == 2)[0]
    if len(s2):
        o = np.argmin(ins[s2], 1); a = (o + 1) % 3; b = (o + 2) % 3
        Ia = cut(s2, o, a); Ib = cut(s2, o, b)
        Va = I3[a]; Vb = I3[b]
        out_src.append(s2); out_w.append(np.stack([Ia, Va, Vb], 1))
        out_src.append(s2); out_w.append(np.stack([Ia, Vb, Ib], 1))
    s1 = np.nonzero(cnt == 1)[0]
    if len(s1):
        i = np.argmax(ins[s1], 1); a = (i + 1) % 3; b = (i + 2) % 3
        Ia = cut(s1, i, a); Ib = cut(s1, i, b)
        out_src.append(s1); out_w.append(np.stack([I3[i], Ia, Ib], 1))
    if not out_src:
        return np.zeros(0, np.int64), np.zeros((0, 3, 3), np.float32)
    return np.concatenate(out_src), np.concatenate(out_w).astype(np.float32)


# --------------------------------------------------------------------------------------------- raster
def rasterize(sx, sy, sz, W, H, alpha_fn=None, mode='min', splat=None, zlimit=None):
    """sx, sy, sz: (m,3) per-triangle screen coords + view depth. Returns per-pixel tri index, depth, b1, b2
    (perspective-correct barycentrics of corner 1, 2). mode 'splat': calls splat(pix, tri, q0, q1, q2, z)
    for every covered fragment (no depth write) - used for additive glows."""
    tri = np.full(H * W, -1, np.int64); zb = np.full(H * W, np.inf, np.float32)
    b1b = np.zeros(H * W, np.float32); b2b = np.zeros(H * W, np.float32)
    m = len(sx)
    if m == 0:
        return tri.reshape(H, W), zb.reshape(H, W), b1b.reshape(H, W), b2b.reshape(H, W)
    ax, bx, cx = sx[:, 0], sx[:, 1], sx[:, 2]; ay, by, cy = sy[:, 0], sy[:, 1], sy[:, 2]
    az, bz, cz = sz[:, 0], sz[:, 1], sz[:, 2]
    den = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
    x0 = np.maximum(np.ceil(np.minimum(np.minimum(ax, bx), cx) - 0.5), 0).astype(np.int64)
    x1 = np.minimum(np.floor(np.maximum(np.maximum(ax, bx), cx) - 0.5), W - 1).astype(np.int64)
    y0 = np.maximum(np.ceil(np.minimum(np.minimum(ay, by), cy) - 0.5), 0).astype(np.int64)
    y1 = np.minimum(np.floor(np.maximum(np.maximum(ay, by), cy) - 0.5), H - 1).astype(np.int64)
    ok = (np.abs(den) > 1e-9) & (x1 >= x0) & (y1 >= y0)
    ids = np.nonzero(ok)[0]
    TILE = 128
    # split big triangles into (triangle, tile) jobs
    ext = np.maximum(x1[ids] - x0[ids], y1[ids] - y0[ids]) + 1
    big = ids[ext > TILE]; small = ids[ext <= TILE]
    jobs_t = [small]; jobs_x0 = [x0[small]]; jobs_y0 = [y0[small]]; jobs_x1 = [x1[small]]; jobs_y1 = [y1[small]]
    for t in big:
        xs = np.arange(x0[t], x1[t] + 1, TILE); ys = np.arange(y0[t], y1[t] + 1, TILE)
        gx, gy = np.meshgrid(xs, ys)
        gx = gx.ravel(); gy = gy.ravel()
        jobs_t.append(np.full(len(gx), t)); jobs_x0.append(gx); jobs_y0.append(gy)
        jobs_x1.append(np.minimum(gx + TILE - 1, x1[t])); jobs_y1.append(np.minimum(gy + TILE - 1, y1[t]))
    JT = np.concatenate(jobs_t); JX0 = np.concatenate(jobs_x0); JY0 = np.concatenate(jobs_y0)
    JX1 = np.concatenate(jobs_x1); JY1 = np.concatenate(jobs_y1)
    jext = np.maximum(JX1 - JX0, JY1 - JY0) + 1
    cls = np.ceil(np.log2(np.maximum(jext, 1))).astype(int)
    for k in np.unique(cls):
        S = 1 << int(k)
        selj = np.nonzero(cls == k)[0]
        chunk = max(1, int(1_500_000 // (S * S)))
        oy, ox = np.divmod(np.arange(S * S), S)
        for c0 in range(0, len(selj), chunk):
            j = selj[c0:c0 + chunk]; t = JT[j]
            px = JX0[j][:, None] + ox[None, :]; py = JY0[j][:, None] + oy[None, :]
            v = (px <= JX1[j][:, None]) & (py <= JY1[j][:, None])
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
            iz = w0 / az[tt] + w1 / bz[tt] + w2 / cz[tt]
            z = (1.0 / iz).astype(np.float32)
            q1 = (w1 / bz[tt] * z).astype(np.float32); q2 = (w2 / cz[tt] * z).astype(np.float32)
            pix = py[r, cidx] * W + px[r, cidx]
            if zlimit is not None:
                keep = z < zlimit[pix]
                pix, tt, z, q1, q2 = pix[keep], tt[keep], z[keep], q1[keep], q2[keep]
            if alpha_fn is not None and len(pix):
                keep = alpha_fn(tt, 1 - q1 - q2, q1, q2)
                pix, tt, z, q1, q2 = pix[keep], tt[keep], z[keep], q1[keep], q2[keep]
            if not len(pix):
                continue
            if mode == 'splat':
                splat(pix, tt, 1 - q1 - q2, q1, q2, z)
                continue
            o = np.lexsort((z, pix))
            pix = pix[o]; z = z[o]
            first = np.ones(len(pix), bool); first[1:] = pix[1:] != pix[:-1]
            o2 = o[first]; pix = pix[first]; z = z[first]
            better = z < zb[pix]
            pix = pix[better]; o2 = o2[better]
            zb[pix] = z[better]; tri[pix] = tt[o2]; b1b[pix] = q1[o2]; b2b[pix] = q2[o2]
    return tri.reshape(H, W), zb.reshape(H, W), b1b.reshape(H, W), b2b.reshape(H, W)


# --------------------------------------------------------------------------------------------- noise (WetRoad)
def _hash12(p):
    p3 = np.stack([p[..., 0], p[..., 1], p[..., 0]], -1) * 0.1031
    p3 = p3 - np.floor(p3)
    d = (p3 * (p3[..., [1, 2, 0]] + 33.33)).sum(-1, keepdims=True)
    p3 = p3 + d
    v = (p3[..., 0] + p3[..., 1]) * p3[..., 2]
    return v - np.floor(v)


def vnoise(x):
    i = np.floor(x); f = x - i
    f = f * f * (3 - 2 * f)
    a = _hash12(i); b = _hash12(i + [1, 0]); c = _hash12(i + [0, 1]); d = _hash12(i + [1, 1])
    return (a + (b - a) * f[..., 0]) + ((c + (d - c) * f[..., 0]) - (a + (b - a) * f[..., 0])) * f[..., 1]


# --------------------------------------------------------------------------------------------- render
class Frame:
    pass


def _geometry(sc, cam, select, mirror=False):
    P = sc.Pa.copy()
    if mirror:
        P[:, 1] = -P[:, 1]
    C = cam.to_cam(P.astype(np.float64)).astype(np.float32)
    tsel = np.nonzero(select)[0]
    T = sc.Ta[tsel]
    src, Wv = clip_near(C, T, 0.1)
    src_global = tsel[src]
    Ct = C[sc.Ta[src_global]]                       # (m,3,3) corners in camera space
    Cn = np.einsum('mij,mjk->mik', Wv, Ct)          # clipped corners
    sx = cam.W / 2 + cam.fl * Cn[:, :, 0] / Cn[:, :, 2]
    sy = cam.H / 2 - cam.fl * Cn[:, :, 1] / Cn[:, :, 2]
    return src_global, Wv, sx, sy, Cn[:, :, 2]


def _attr(sc, A, src_global, Wv, tri, b1, b2):
    """Interpolate a vertex attribute A at pixels."""
    m = tri >= 0
    t = tri[m]
    q = np.stack([1 - b1[m] - b2[m], b1[m], b2[m]], 1)          # weights over clipped corners
    wsrc = np.einsum('pi,pij->pj', q, Wv[t])                     # weights over source corners
    corners = A[sc.Ta[src_global[t]]]                            # (p,3,C)
    return np.einsum('pj,pjc->pc', wsrc, corners)


def shade(sc, cam, opaque_mask, mirror=False, refl=None, glow=True, ss_lod=1.0):
    """Returns HDR linear image (H,W,3) and depth."""
    W, H = cam.W, cam.H
    kinds = sc.kind_t
    sel = opaque_mask & (kinds != 'glow')
    if mirror:
        ymax = sc.Pa[sc.Ta][:, :, 1].max(1)
        sel &= ymax > 0.06                       # oblique clip plane: road surface and anything below are cut
        sel &= kinds != 'water'
    src, Wv, sx, sy, sz = _geometry(sc, cam, sel, mirror)
    cut_ids = np.array([i for i, m in enumerate(sc.mats) if m['kind'] == 'cut'])

    def alpha_fn(tt, q0, q1, q2):
        g = src[tt]
        mi = sc.Ma[g]
        keep = np.ones(len(tt), bool)
        if not len(cut_ids):
            return keep
        cs = np.isin(mi, cut_ids)
        if not cs.any():
            return keep
        ii = np.nonzero(cs)[0]
        q = np.stack([q0[ii], q1[ii], q2[ii]], 1)
        wsrc = np.einsum('pi,pij->pj', q, Wv[tt[ii]])
        uv = np.einsum('pj,pjc->pc', wsrc, sc.Ua[sc.Ta[g[ii]]])
        for mid in np.unique(mi[ii]):
            s = mi[ii] == mid
            al = sc.mats[mid]['alpha']
            if al is None:
                continue
            a = al.sample(uv[s], np.full(s.sum(), 1.0))[:, 0]
            keep[ii[s]] = a >= sc.mats[mid]['cutoff']
        return keep
    tri, zb, b1, b2 = rasterize(sx, sy, sz, W, H, alpha_fn=alpha_fn)
    env = sc.env
    img = np.zeros((H, W, 3), np.float32)
    img[:] = np.asarray(env['bg'], np.float32)
    hit = tri >= 0
    if hit.any():
        t = tri[hit]; g = src[t]
        Pw = _attr(sc, sc.Pa, src, Wv, tri, b1, b2)
        if mirror:
            Pw = Pw.copy(); Pw[:, 1] = -Pw[:, 1]
        Nw = _attr(sc, sc.Na, src, Wv, tri, b1, b2)
        if mirror:
            Nw = Nw.copy(); Nw[:, 1] = -Nw[:, 1]
        Uv = _attr(sc, sc.Ua, src, Wv, tri, b1, b2)
        Nw /= np.linalg.norm(Nw, axis=1, keepdims=True) + 1e-9
        eyep = cam.pos.copy()
        if mirror:
            eyep[1] = -eyep[1]
        Vv = eyep[None, :] - Pw
        dist = np.linalg.norm(Vv, axis=1)
        Vv /= dist[:, None] + 1e-9
        flip = (Nw * Vv).sum(1) < 0
        Nw[flip] *= -1
        # uv derivative -> mip level
        Ug = np.zeros((H, W, 2), np.float32); Ug[hit] = Uv
        du = np.abs(np.diff(Ug, axis=1, append=Ug[:, -1:])).max(2)
        dv = np.abs(np.diff(Ug, axis=0, append=Ug[-1:])).max(2)
        du2 = np.abs(np.diff(Ug, axis=1, prepend=Ug[:, :1])).max(2)
        dv2 = np.abs(np.diff(Ug, axis=0, prepend=Ug[:1])).max(2)
        dd = np.maximum(np.minimum(du, du2), np.minimum(dv, dv2))[hit] * ss_lod
        mid = sc.Ma[g]
        n = len(g)
        alb = np.zeros((n, 3), np.float32); em = np.zeros((n, 3), np.float32)
        smooth = np.zeros(n, np.float32); metal = np.zeros(n, np.float32)
        kind = kinds[g]
        Nm = Nw.copy()
        tex_alpha = np.ones(n, np.float32)
        for mi in np.unique(mid):
            s = mid == mi
            mp = sc.mats[mi]
            c = np.broadcast_to(mp['col'], (s.sum(), 3)).copy()
            if mp['tex'] is not None:
                lod = np.log2(np.maximum(dd[s] * max(mp['tex'].w, mp['tex'].h), 1e-6))
                tx = mp['tex'].sample(Uv[s], lod)
                c *= tx[:, :3]
                if tx.shape[1] > 3:
                    tex_alpha[s] = tx[:, 3]
            alb[s] = c
            e = np.broadcast_to(mp['ecol'], (s.sum(), 3)).copy()
            if mp['etex'] is not None:
                lod = np.log2(np.maximum(dd[s] * max(mp['etex'].w, mp['etex'].h), 1e-6))
                e = e * mp['etex'].sample(Uv[s], lod)[:, :3]
            em[s] = e
            smooth[s] = mp['smooth']; metal[s] = mp['metal']
            if mp['mask'] is not None:
                lod = np.log2(np.maximum(dd[s] * max(mp['mask'].w, mp['mask'].h), 1e-6))
                mk = mp['mask'].sample(Uv[s], lod)
                nx = mk[:, 0] * 2 - 1; ny = mk[:, 1] * 2 - 1
                nz = np.sqrt(np.clip(1 - nx * nx - ny * ny, 0, 1))
                tg = sc.Tg[g[s]]; bt = sc.Bt[g[s]]
                if mirror:
                    tg = tg.copy(); tg[:, 1] *= -1; bt = bt.copy(); bt[:, 1] *= -1
                nn = Nw[s]
                # glTF v points down the image; bitangent along +v -> flip ny
                Nm[s] = tg * nx[:, None] - bt * ny[:, None] + nn * nz[:, None]
                smooth[s] = mk[:, 2] * mp['smooth'] * 2.0
        Nm /= np.linalg.norm(Nm, axis=1, keepdims=True) + 1e-9
        smooth = np.clip(smooth, 0, 0.98)
        wet = env['wet']
        # --- LR/World wet look: up-facing surfaces darker and glossier
        isworld = (kind == 'lit') | (kind == 'cut')
        up = np.clip(Nw[:, 1], 0, 1) * isworld
        alb *= (1 - 0.35 * wet * up)[:, None]
        smooth = np.maximum(smooth, smooth + (0.75 - smooth) * wet * up * 0.8)
        # --- WetRoad
        isroad = (kind == 'road') | (kind == 'water')
        puddle = np.zeros(n, np.float32)
        refl_amt = np.zeros(n, np.float32)
        if isroad.any():
            r = np.nonzero(isroad)[0]
            wb = np.array([sc.mats[i]['wetboost'] for i in mid[r]], np.float32)
            w = np.clip(wet * wb, 0, 1)
            lum = alb[r] @ np.array([0.3, 0.59, 0.11], np.float32)
            xz = Pw[r][:, [0, 2]]
            nz = vnoise(xz * 0.28) * 0.65 + vnoise(xz * 1.35 + 7.3) * 0.35
            lo = 0.62 - w * 0.42
            pool = np.clip((nz + (0.5 - lum) * 0.25 - lo) / 0.12, 0, 1); pool = pool * pool * (3 - 2 * pool)
            pool = np.maximum(pool, (1 - tex_alpha[r]) * 1.0)
            pd = np.clip(np.maximum(pool * w * 1.15, w * np.clip(1.25 - lum * 0.9, 0, 1) * 0.45), 0, 1)
            pd = np.where(wb > 1.2, np.maximum(pd, w), pd)
            puddle[r] = pd
            alb[r] *= ((1 - 0.38 * w) * (1 - 0.45 * pd))[:, None]
            sm0 = smooth[r]
            smooth[r] = (sm0 + (0.8 - sm0) * w) * (1 - pd) + 0.96 * pd
            refl_amt[r] = w * 0.45 * (1 - pd) + pd
        # --- lighting
        ny_ = Nm[:, 1]
        a_s = s2l(env['amb_sky']); a_e = s2l(env['amb_eq']); a_g = s2l(env['amb_gnd'])
        kup = np.clip(ny_, 0, 1)[:, None]; kdn = np.clip(-ny_, 0, 1)[:, None]
        amb = a_e * (1 - kup - kdn) + a_s * kup + a_g * kdn
        diff = amb.astype(np.float32)
        spec = np.zeros((n, 3), np.float32)
        rough = 1 - smooth
        a2 = np.maximum(rough * rough, 0.002) ** 2
        F0 = 0.04 * (1 - metal[:, None]) + alb * metal[:, None]

        def add_light(Ld, col, att):
            nonlocal diff, spec
            ndl = np.clip((Nm * Ld).sum(1), 0, 1) * att
            Hh = Ld + Vv; Hh /= np.linalg.norm(Hh, axis=1, keepdims=True) + 1e-9
            ndh = np.clip((Nm * Hh).sum(1), 0, 1)
            D = a2 / (np.pi * (ndh * ndh * (a2 - 1) + 1) ** 2)
            vis = 0.25 / np.maximum(((Ld * Hh).sum(1)) ** 2, 0.05)
            diff += col[None, :] * ndl[:, None]
            spec += col[None, :] * (np.minimum(D * vis, 60) * ndl * np.pi)[:, None]
        md = -np.asarray(env['moon_dir'], np.float32); md /= np.linalg.norm(md)
        add_light(md, np.asarray(env['moon'], np.float32), np.ones(n, np.float32))
        for (lp, lc, lr) in sc.lights:
            dvec = np.asarray(lp, np.float32)[None, :] - Pw
            d2 = (dvec * dvec).sum(1)
            near = d2 < lr * lr
            if not near.any():
                continue
            idx = np.nonzero(near)[0]
            dd_ = np.sqrt(d2[idx]); Ld = dvec[idx] / dd_[:, None]
            q = d2[idx] / (lr * lr)
            att = 1.0 / (1.0 + 25.0 * q) * np.clip((1 - q) * 5.0, 0, 1)
            sub = np.zeros(n, np.float32); sub[idx] = att
            Lfull = np.zeros((n, 3), np.float32); Lfull[idx] = Ld
            add_light(Lfull, np.asarray(lc, np.float32), sub)
        nv = np.clip((Nm * Vv).sum(1), 0, 1)
        Fr = F0 + (np.maximum(smooth[:, None], F0) - F0) * ((1 - nv) ** 5)[:, None]
        envspec = (s2l(env['amb_sky']) * 0.6 + s2l(env['fog']) * 0.4)[None, :] * smooth[:, None]
        col = alb * (1 - metal[:, None]) * diff + spec * F0 + envspec * Fr
        col = col + em
        # unlit / sky
        un = (kind == 'unlit') | (kind == 'sky')
        if un.any():
            col[un] = alb[un] + em[un]
        # planar reflection on road
        if refl is not None and isroad.any():
            r = np.nonzero(isroad)[0]
            pyx = np.argwhere(hit)[r]
            yy = pyx[:, 0]; xx = pyx[:, 1]
            vy = np.abs(Vv[r, 1]); x = 1 - vy
            fres = 0.08 + 0.92 * x ** 5
            kk = ((1 - puddle[r]) * 0.018 * H).astype(int)
            R0 = refl[yy, xx]
            R1 = refl[np.clip(yy - kk, 0, H - 1), xx]
            R2 = refl[np.clip(yy - (kk * 2.2).astype(int), 0, H - 1), xx]
            rr = R0 * 0.5 + R1 * 0.3 + R2 * 0.2
            col[r] += rr * (refl_amt[r] * fres)[:, None]
        # fog (not on sky)
        fd = env['fog_density']
        zc = zb[hit]
        fogf = np.exp(-(zc * fd) ** 2)[:, None]
        fogc = s2l(env['fog'])[None, :]
        nofog = (kind == 'sky')
        col = np.where(nofog[:, None], col, col * fogf + fogc * (1 - fogf))
        img[hit] = col
    # additive glows
    if glow:
        gsel = (kinds == 'glow') & opaque_mask
        if mirror:
            gsel &= sc.Pa[sc.Ta][:, :, 1].max(1) > 0.06
        if gsel.any():
            gsrc, gW, gx, gy, gz = _geometry(sc, cam, gsel, mirror)
            acc = np.zeros((H * W, 3), np.float32)
            zflat = zb.reshape(-1)

            def splat(pix, tt, q0, q1, q2, z):
                g_ = gsrc[tt]
                q = np.stack([q0, q1, q2], 1)
                wsrc = np.einsum('pi,pij->pj', q, gW[tt])
                uv = np.einsum('pj,pjc->pc', wsrc, sc.Ua[sc.Ta[g_]])
                for mi in np.unique(sc.Ma[g_]):
                    s = sc.Ma[g_] == mi
                    mp = sc.mats[mi]
                    a = mp['tex'].sample(uv[s])[:, -1] if mp['tex'] is not None else np.ones(s.sum())
                    fogf = np.exp(-(z[s] * sc.env['fog_density']) ** 2)
                    near = np.clip((z[s] - 0.6) / 2.5, 0, 1)
                    np.add.at(acc, pix[s], mp['tint'][None, :] * (a * fogf * near)[:, None])
            rasterize(gx, gy, gz, W, H, mode='splat', splat=splat, zlimit=zflat)
            img += acc.reshape(H, W, 3)
    return img, zb


def rain_overlay(img, seed=3, n=2600, strength=1.0):
    H, W = img.shape[:2]
    rng = np.random.default_rng(seed)
    lay = np.zeros((H, W), np.float32)
    for _ in range(n):
        x = rng.uniform(0, W); y = rng.uniform(-0.2 * H, H)
        depth = rng.uniform(0.15, 1.0)
        L = (0.03 + 0.10 * depth) * H; th = max(1, int(depth * W / 900))
        x2 = x - L * 0.06; y2 = y + L
        k = int(L)
        xs = np.linspace(x, x2, k).astype(int); ys = np.linspace(y, y2, k).astype(int)
        ok = (xs >= 0) & (xs < W) & (ys >= 0) & (ys < H)
        w = np.sin(np.linspace(0, np.pi, k))[ok] * (0.25 + 0.75 * depth)
        for o in range(th):
            np.add.at(lay, (ys[ok], np.clip(xs[ok] + o, 0, W - 1)), w)
    lay = ndi.gaussian_filter(lay, 0.6)
    # streaks pick up the scene light behind them (lamp glow makes rain visible)
    lum = ndi.gaussian_filter(img.mean(2), W / 60)
    vis = 0.012 + lum * 0.35
    return img + (lay * vis * strength)[..., None] * np.array([0.85, 0.9, 1.0], np.float32)


def post(img, bloom=0.32, threshold=1.15, sat=1.04, contrast=1.06, vignette=0.32, tint=(0.99, 1.0, 1.015)):
    H, W = img.shape[:2]
    br = np.clip(img - threshold * 0.6, 0, None)
    bl = np.zeros_like(img)
    for s_, w_ in ((W / 300, 0.35), (W / 110, 0.35), (W / 40, 0.3)):
        bl += ndi.gaussian_filter(br, (s_, s_, 0)) * w_
    l = bl @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    c = img + (l[..., None] * 0.3 + bl * 0.7) * bloom * 2.2
    c = np.clip((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14), 0, 1)
    l = c @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    c = l[..., None] + (c - l[..., None]) * sat
    c = np.power(np.maximum(c, 0) / 0.42, contrast) * 0.42
    c = np.clip(c * np.asarray(tint, np.float32), 0, 1)
    yy, xx = np.mgrid[0:H, 0:W]
    d = (xx / W - 0.5) ** 2 + (yy / H - 0.5) ** 2
    t = np.clip((d * 1.6 - 0.08) / 0.52, 0, 1)
    c *= (1 - vignette * t * t * (3 - 2 * t))[..., None]
    return (l2s(c) * 255 + 0.5).astype(np.uint8)


def render(sc, cam_pos, cam_tgt, vfov, W=1280, H=720, ss=2, rain=None, refl=True):
    Wr, Hr = W * ss, H * ss
    cam = Cam(cam_pos, cam_tgt, vfov, Wr, Hr)
    allm = np.ones(len(sc.Ta), bool)
    glazing = np.array([m["name"].endswith("car_glass") for m in sc.mats])[sc.Ma]
    allm &= ~glazing
    R = None
    if refl:
        # reflection pass at half resolution like PlanarReflection (ResolutionScale 0.5), upsampled
        camh = Cam(cam_pos, cam_tgt, vfov, Wr // 2, Hr // 2)
        Rh, _ = shade(sc, camh, allm, mirror=True, glow=True, ss_lod=1.0)
        R = np.repeat(np.repeat(Rh, 2, 0), 2, 1)[:Hr, :Wr]
        R = ndi.gaussian_filter(R, (1.0, 1.0, 0))
    img, _ = shade(sc, cam, allm, refl=R, ss_lod=1.0 / ss)
    if glazing.any():
        with_glass,_=shade(sc,cam,np.ones_like(allm),refl=R,ss_lod=1.0/ss)
        img=img*.86+with_glass*.14
    if rain is None:
        rain = sc.env.get('rain', False)
    if rain:
        img = rain_overlay(img, n=int(1400 * ss), strength=1.0)
    out = post(img)
    im = Image.fromarray(out)
    if ss > 1:
        im = im.resize((W, H), Image.LANCZOS)
    return im
