#!/usr/bin/env python3
"""
LR / Istanbul Sokak Yarislari - procedural car forge (Derby Arena "carforge" method, rebuilt for ISY).

Builds the 15 catalogue cars as parametric bodies and writes <id>_v2.bytes / <id>_v2_lod1.bytes next to the
original models (originals are never touched). Python 3 + numpy + scipy + PIL only.

Design space == glTF space: metres, +Y up, +Z = FRONT, +X = car's left (driver side), so the files load
through GlbLoader.cs exactly like the originals (X flip + winding swap happen in the loader).

Body construction (all surfaces evaluated analytically, then meshed):
  * shell      : z-lofted lower body. Half-section = 12 control points (underside, wheel-well wall/ceiling,
                 arch lip, rocker, sill crease, widest line, feature crease, shoulder, belt edge, crown) joined by
                 tangent-controlled Hermite segments; "hard" points give crisp creases (duplicated rows).
                 Wheel arches are cut by collapsing side rows onto the arch curve (rolled lip, liner tunnel).
  * end caps   : front / rear fascia patches attached to the last shell ring. Structured grid whose columns
                 are x and rows are y; openings (hex grille, intakes, diffuser) are REAL recesses with crisp
                 walls (duplicated in/out rows + columns), plan shape = superellipse wrap.
  * greenhouse : second loft on the belt line with tumblehome; glass / pillar / roof regions are grid-aligned
                 bands (crisp DLO edges), inner copy as headliner.
  * details    : honeycomb grille lattice (geometry), LED strip headlights + projector lenses, LED tail bars,
                 splitter, diffuser + fins, exhaust tips at the original FX_ExhaustTip empties, mirrors, door
                 handles, panel-line grooves, hood vents / side gills (louvred), side skirts, wing / ducktail,
                 widebody over-fenders with rivets, interior tub + dash.
  * wheels, calipers, driver (incl. seats) and FX empties are copied byte-for-byte from the original GLB.

Plates and emblems are NOT modelled: CarBranding.cs measures the body and places Brand_* parts at runtime.

Usage:
  python3 carforge_isy.py build  [ids...]        # writes Resources/Cars/<id>_v2.bytes + _v2_lod1.bytes
  python3 carforge_isy.py render [ids...]        # renders new + existing to /mnt/user-data/outputs/forge
  python3 carforge_isy.py sheet                  # contact sheet tumu.png
  python3 carforge_isy.py all    [ids...]        # build + render + sheet
"""
import io, json, math, os, sys, time
import numpy as np
from scipy.interpolate import PchipInterpolator
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from isy_glb import GlbIn, GlbOut
import fleet_detail
with open(os.path.join(HERE,'designs','new.json')) as stream:
    NEW_CARS=json.load(stream)

ROOT = os.path.normpath(os.path.join(HERE, '..'))
CARS = os.path.join(ROOT, 'unity-game', 'Assets', '_Project', 'Resources', 'Cars')
OUT_IMG = os.environ.get('ISY_SHOTS', os.path.join(ROOT, 'review'))
ORDER = ['yildirim_hb', 'koray_v8', 'poyraz_zr', 'kivilcim_88', 'doruk_20t', 'zumrut_r', 'yanki_q', 'bozkurt_x',
         'tufan_k8', 'pars_400', 'ayaz_gt', 'ruzgar_s', 'safak_v10', 'alaz_x1', 'kuzgun_s9']


# =============================================================================================== small math
def unit(v, eps=1e-12):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, eps)


def sstep(e0, e1, x):
    t = np.clip((np.asarray(x, float) - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def kf(pairs):
    """Monotone cubic (PCHIP) through (x, y) keyframes, clamped outside the range."""
    dd = {}
    for x_, y_ in pairs:
        dd[round(float(x_), 6)] = float(y_)
    a = np.asarray(sorted(dd.items()), float)
    if len(a) == 1:
        return lambda x: np.full(np.shape(x), a[0, 1])
    f = PchipInterpolator(a[:, 0], a[:, 1], extrapolate=False)
    lo, hi = a[0, 0], a[-1, 0]

    def g(x):
        x = np.asarray(x, float)
        return f(np.clip(x, lo, hi))
    return g


def lerp(a, b, t):
    return a + (b - a) * t


# =============================================================================================== mesh store
class Store:
    """Accumulates triangles per (node, material). Mirror helper for symmetric parts."""

    def __init__(self):
        self.parts = {}

    def add(self, node, mat, V, F, N=None, smooth=None, mirror=False, sym=False):
        V = np.asarray(V, float); F = np.asarray(F, np.int64).reshape(-1, 3)
        if len(F) == 0:
            return
        # drop degenerate triangles
        a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
        F = F[area > 1e-10]
        if len(F) == 0:
            return
        if N is None:
            V, F, N = autosmooth(V, F, 180.0 if smooth is None else smooth)
        if sym:
            on = np.abs(V[:, 0]) < 1e-6
            N = N.copy(); N[on, 0] = 0; N = unit(N)
        self.parts.setdefault((node, mat), []).append((V, N, F))
        if mirror:
            Vm = V * np.array([-1, 1, 1]); Nm = N * np.array([-1, 1, 1])
            self.parts[(node, mat)].append((Vm, Nm, F[:, [0, 2, 1]]))

    def tris(self, node=None):
        return sum(len(F) for (n, m), L in self.parts.items() for (_, _, F) in L if node is None or n == node)

    def merged(self):
        out = {}
        for (node, mat), L in self.parts.items():
            Vs, Ns, Fs, base = [], [], [], 0
            for V, N, F in L:
                Vs.append(V); Ns.append(N); Fs.append(F + base); base += len(V)
            out.setdefault(node, []).append((mat, np.concatenate(Vs), np.concatenate(Ns), np.concatenate(Fs)))
        return out


def face_normals(V, F):
    return np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]])


def autosmooth(V, F, angle):
    """Per-corner normals smoothed only across faces within `angle` degrees; vertices split where needed."""
    fn = face_normals(V, F)
    fu = unit(fn)
    n = len(V); m = len(F)
    cv = F.reshape(-1); cf = np.repeat(np.arange(m), 3)
    if angle >= 179.0:
        N = np.zeros_like(V)
        for k in range(3):
            np.add.at(N, F[:, k], fn)
        return V, F, unit(N)
    order = np.argsort(cv, kind='stable')
    cnt = np.bincount(cv, minlength=n)
    K = int(cnt.max())
    start = np.concatenate([[0], np.cumsum(cnt)[:-1]])
    inc = np.full((n, K), -1, np.int64)
    pos = np.arange(len(order)) - start[cv[order]]
    inc[cv[order], pos] = cf[order]
    cand = inc[cv]                                   # (3m, K)
    valid = cand >= 0
    cc = np.where(valid, cand, 0)
    d = np.einsum('ckj,cj->ck', fu[cc], fu[cf])
    w = valid & (d > math.cos(math.radians(angle)))
    Nc = unit(np.einsum('ck,ckj->cj', w.astype(float), fn[cc]))
    key = np.concatenate([cv[:, None].astype(np.int64), np.round(Nc * 2000).astype(np.int64)], 1)
    uk, inv = np.unique(key, axis=0, return_inverse=True)
    inv = inv.reshape(-1)
    V2 = V[uk[:, 0]]
    N2 = np.zeros((len(uk), 3)); np.add.at(N2, inv, Nc)
    return V2, inv.reshape(-1, 3), unit(N2)


def grid_faces(I, J, mask=None):
    """Two triangles per quad of an I x J vertex grid, oriented by cross(dP/di, dP/dj)."""
    idx = np.arange(I * J).reshape(I, J)
    a = idx[:-1, :-1]; b = idx[1:, :-1]; c = idx[:-1, 1:]; d = idx[1:, 1:]
    T1 = np.stack([a, b, c], -1); T2 = np.stack([b, d, c], -1)
    if mask is not None:
        return T1[mask], T2[mask]
    return T1.reshape(-1, 3), T2.reshape(-1, 3)


def add_grid(st, P, matmap, nodes_of, smooth=60.0, mirror=True, sym=True):
    """P (I,J,3) grid; matmap (I-1,J-1) array of material keys (None/'' = skip). nodes_of: mat -> node."""
    I, J = P.shape[:2]
    V = P.reshape(-1, 3)
    for mat in np.unique(matmap):
        if not mat or mat == 'skip':
            continue
        m = matmap == mat
        T1, T2 = grid_faces(I, J, m)
        F = np.concatenate([T1, T2])
        used = np.unique(F)
        remap = np.full(len(V), -1); remap[used] = np.arange(len(used))
        st.add(nodes_of(mat), mat, V[used], remap[F], smooth=smooth, mirror=mirror, sym=sym)


def ribbon(pts, nrm, width, lift=0.0, wall=0.0, closed=False):
    """Strip of quads along a 3D polyline on a surface. width scalar or per-point. wall>0 adds side walls."""
    pts = np.asarray(pts, float); nrm = unit(np.asarray(nrm, float))
    t = np.gradient(pts, axis=0); t = unit(t)
    wdir = unit(np.cross(nrm, t))
    w = np.broadcast_to(np.asarray(width, float), (len(pts),))[:, None] * 0.5
    base = pts + nrm * lift
    L = base + wdir * w; R = base - wdir * w
    if wall > 0:
        Lb = L - nrm * wall; Rb = R - nrm * wall
        P = np.stack([Lb, L, R, Rb], 0)
    else:
        P = np.stack([L, R], 0)
    I, J = P.shape[:2]
    T1, T2 = grid_faces(I, J)
    F = np.concatenate([T1, T2])
    V = P.reshape(-1, 3)
    # orient so that the top face normal agrees with nrm
    fn = face_normals(V, F)
    cen = V[F].mean(1)
    j = np.clip(np.round(np.interp(cen[:, 2], pts[:, 2], np.arange(len(pts))) if False else 0), 0, 0)
    return V, F


def orient_out(V, F, hint):
    """Flip triangles whose normal disagrees with hint (per-face vectors or one vector)."""
    fn = face_normals(V, F)
    h = np.broadcast_to(hint, fn.shape)
    flip = np.einsum('ij,ij->i', fn, h) < 0
    F = F.copy(); F[flip] = F[flip][:, [0, 2, 1]]
    return F


def rbox(c, s, r=0.0, k=1, R=None):
    """Rounded box (Minkowski box+sphere) centred at c, size s; optional rotation matrix R (columns = axes)."""
    c = np.asarray(c, float); s = np.asarray(s, float); h = s / 2.0
    r = min(r, float(h.min()) * 0.98) if k > 0 else 0.0
    Vs, Fs, base = [], [], 0
    for axis in range(3):
        for sign in (-1.0, 1.0):
            a1, a2 = [i for i in range(3) if i != axis]

            def samples(hh):
                if r <= 0 or k <= 0:
                    return np.array([-hh, hh])
                i = hh - r
                left = [-hh] + [-(i + r * math.tan(math.radians(45.0 * (k - j) / k))) for j in range(1, k)] + [-i]
                right = [i] + [i + r * math.tan(math.radians(45.0 * j / k)) for j in range(1, k)] + [hh]
                return np.array(left + right)
            u = samples(h[a1]); v = samples(h[a2])
            uu, vv = np.meshgrid(u, v, indexing='ij')
            P = np.zeros(uu.shape + (3,))
            P[..., a1] = uu; P[..., a2] = vv; P[..., axis] = sign * h[axis]
            if r > 0:
                inner = h - r
                Q = np.clip(P, -inner, inner); Q[..., axis] = sign * inner[axis]
                S = Q + r * unit(P - Q)
            else:
                S = P
            nu, nv = uu.shape
            T1, T2 = grid_faces(nu, nv)
            F = np.concatenate([T1, T2])
            Vf = S.reshape(-1, 3)
            o = np.zeros(3); o[axis] = sign
            F = orient_out(Vf, F, o if r <= 0 else unit(Vf[F].mean(1)))
            Vs.append(Vf); Fs.append(F + base); base += len(Vf)
    V = np.concatenate(Vs); F = np.concatenate(Fs)
    if R is not None:
        V = V @ np.asarray(R).T
    return V + c, F


def frame(d, up=(0, 1, 0)):
    f = unit(np.asarray(d, float)); u = np.asarray(up, float)
    if abs(np.dot(f, unit(u))) > 0.98:
        u = np.array([1.0, 0, 0])
    r = unit(np.cross(u, f)); u2 = np.cross(f, r)
    return np.stack([r, u2, f], 1)


def cyl(p0, p1, r0, r1=None, seg=16, cap0=True, cap1=True, up=(0, 1, 0)):
    p0 = np.asarray(p0, float); p1 = np.asarray(p1, float)
    r1 = r0 if r1 is None else r1
    R = frame(p1 - p0, up)
    ang = np.linspace(0, 2 * math.pi, seg, endpoint=False)
    ring = np.outer(np.cos(ang), R[:, 0]) + np.outer(np.sin(ang), R[:, 1])
    V = np.concatenate([p0 + ring * r0, p1 + ring * r1])
    i = np.arange(seg); j = (i + 1) % seg
    F = np.concatenate([np.stack([i, j, j + seg], 1), np.stack([i, j + seg, i + seg], 1)])
    F = orient_out(V, F, unit(V[F].mean(1) - (p0 + p1) / 2 - np.outer(((V[F].mean(1) - p0) @ R[:, 2]), R[:, 2]) + 0))
    parts = [(V, F)]
    for pc, rc, nn, on in ((p0, r0, -R[:, 2], cap0), (p1, r1, R[:, 2], cap1)):
        if not on or rc <= 0:
            continue
        Vc = np.concatenate([[pc], pc + ring * rc])
        Fc = np.stack([np.zeros(seg, int), 1 + i, 1 + j], 1)
        Fc = orient_out(Vc, Fc, nn)
        parts.append((Vc, Fc))
    return merge(parts)


def merge(parts):
    Vs, Fs, b = [], [], 0
    for V, F in parts:
        Vs.append(V); Fs.append(np.asarray(F) + b); b += len(V)
    return np.concatenate(Vs), np.concatenate(Fs)


def loft_rings(rings, closed=True, cap=False):
    """rings (S,K,3): quads between consecutive rings; closed ring loop. Returns V,F (outward from ring centre)."""
    S, K, _ = rings.shape
    P = rings if not closed else np.concatenate([rings, rings[:, :1]], 1)
    I, J = P.shape[1], P.shape[0]
    PT = np.transpose(P, (1, 0, 2))
    T1, T2 = grid_faces(I, J)
    F = np.concatenate([T1, T2]); V = PT.reshape(-1, 3)
    cen = rings.mean(1)
    fc = V[F].mean(1)
    # hint: from the ring centre of the nearest ring
    jj = (F[:, 0] % J)
    F = orient_out(V, F, fc - cen[np.clip(jj, 0, S - 1)])
    parts = [(V, F)]
    if cap:
        for s_, sg in ((0, -1), (S - 1, 1)):
            r = rings[s_]; c = r.mean(0)
            Vc = np.concatenate([[c], r]); i = np.arange(K); j = (i + 1) % K
            Fc = np.stack([np.zeros(K, int), 1 + i, 1 + j], 1)
            ax = unit(rings[-1].mean(0) - rings[0].mean(0)) * sg
            parts.append((Vc, orient_out(Vc, Fc, ax)))
    return merge(parts)


# =============================================================================================== Hermite sections
def herm_eval(C, hard, s, end_tan=None):
    """C (n,K,2) control points; hard (K,) bool; s (n,) in [0,K-1]. Tangent-direction Hermite (no overshoot)."""
    n, K, _ = C.shape
    k = np.clip(np.floor(s).astype(int), 0, K - 2)
    t = (s - k)[:, None]
    ar = np.arange(n)
    P0 = C[ar, k]; P1 = C[ar, k + 1]
    Pm = C[ar, np.maximum(k - 1, 0)]; Pn = C[ar, np.minimum(k + 2, K - 1)]
    seg = P1 - P0
    L = np.linalg.norm(seg, axis=1, keepdims=True)
    ds = unit(seg)
    d0s = unit(unit(P0 - Pm) + ds)
    d1s = unit(ds + unit(Pn - P1))
    h0 = hard[k] | (k == 0)
    h1 = hard[k + 1] | (k + 1 == K - 1)
    d0 = np.where(h0[:, None], ds, d0s)
    d1 = np.where(h1[:, None], ds, d1s)
    # zero-length neighbours give nan directions -> fall back to chord
    d0 = np.where(np.isfinite(d0).all(1, keepdims=True) & (np.linalg.norm(d0, axis=1, keepdims=True) > 0.5), d0, ds)
    d1 = np.where(np.isfinite(d1).all(1, keepdims=True) & (np.linalg.norm(d1, axis=1, keepdims=True) > 0.5), d1, ds)
    if end_tan is not None:
        e0, e1 = end_tan
        if e0 is not None:
            d0 = np.where((k == 0)[:, None], np.asarray(e0, float), d0)
        if e1 is not None:
            d1 = np.where((k + 1 == K - 1)[:, None], np.asarray(e1, float), d1)
    m0 = d0 * L; m1 = d1 * L
    t2 = t * t; t3 = t2 * t
    return (2 * t3 - 3 * t2 + 1) * P0 + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * P1 + (t3 - t2) * m1


def row_params(nseg, hard):
    """s samples for a section: nseg[k] intervals in segment k; hard joints keep a duplicate row."""
    s = []
    K = len(nseg) + 1
    for k, n in enumerate(nseg):
        ts = np.linspace(0, 1, n + 1)
        for i, t in enumerate(ts):
            if i == 0 and k > 0 and not hard[k]:
                continue
            s.append(k + t)
    return np.array(s)


# =============================================================================================== car specification
def src_info(cid):
    g = GlbIn(os.path.join(CARS, cid + '.bytes'))
    nodes = {}
    for i, n in enumerate(g.J['nodes']):
        nodes.setdefault(n.get('name'), []).append(n)
    w = {k: np.array(nodes[k][0]['translation']) for k in ('Wheel_FL', 'Wheel_FR', 'Wheel_RL', 'Wheel_RR')}
    wm = g.mesh_prims(nodes['Wheel_FL'][0]['mesh'])
    tire = [p for p in wm if p[0] == 'tire'][0][1]
    r = float(tire[:, 1].max()); tw = float(tire[:, 0].max() - tire[:, 0].min())
    pr = g.world_prims()
    body = np.vstack([p[2] for p in pr if not (p[0] or '').startswith(('Wheel', 'Caliper', 'Driver'))])
    fx = [np.array(n['translation']) for n in nodes.get('FX_ExhaustTip', [])]
    paint = g.material('paint')['pbrMetallicRoughness']['baseColorFactor']
    return dict(g=g, wheels=w, r=r, tw=tw, bmin=body.min(0), bmax=body.max(0), fx=fx, paint=paint,
                head=np.array(nodes['Driver_Head'][0]['translation']), names=[n.get('name') for n in g.J['nodes']])


DEF = dict(
    floor=0.15, floor_f=0.07, floor_r=0.06,       # underside height, rise at the very ends
    gap=0.045, arch_e=2.0, lip_in=0.035,
    y_rk=0.27, y_mid=0.50, y_fl=0.70, d_sh=0.075,  # sill crease, widest line, feature crease, shoulder below belt
    tuck=0.07, fl_in=0.004, tumble=0.022, bt_in=0.065,
    crown=0.04, hard=(1, 2, 3, 4, 5, 7, 8),
    flare=0.04, flare_k=1.3, flare_top=0.7,
    roof_crown=0.045, gh_bulge=0.012, roof_mat='paint', pillar_mat='dlo', bpillar=None,
    front_p=2.6, rear_p=2.6, chin=None, rear_black=None,
    grille=None, intakes=None, lower=None, f_extra=None, r_open=None,
    head=None, tail=None,
    wing=None, ducktail=None, splitter=0.05, diffuser=True, skirts=True, canards=False,
    vents=None, gills=None, side_intake=None, overfender=False, rivets=False,
    doors=2, roadster=False, roof_rails=False, fuel=True, scoop=None, black_roof=False,
    exhaust='round', ex_r=0.045,
)


def make_spec(cid):
    s = dict(DEF)
    s.update(CARSPEC[cid])
    s['id'] = cid
    si = src_info(NEW_CARS.get(cid,[cid])[0])
    s['src'] = si
    s['hard'] = (1,2,3,4,5,8)
    w = si['wheels']
    s['zw_f'] = float(w['Wheel_FL'][2]); s['zw_r'] = float(w['Wheel_RL'][2])
    s['wx_f'] = float(abs(w['Wheel_FL'][0])); s['wx_r'] = float(abs(w['Wheel_RL'][0]))
    s['wy'] = float(w['Wheel_FL'][1]); s['rw'] = si['r']; s['tw'] = si['tw']
    s.setdefault('zf', float(si['bmax'][2])); s.setdefault('zr', float(si['bmin'][2]))
    s.setdefault('hw', float(si['bmax'][0]) - 0.035)
    s['Ra'] = s['rw'] + s['gap']
    s['x_in'] = min(s['wx_f'], s['wx_r']) - s['tw'] / 2 - 0.035
    s['z_ff'] = s.get('z_ff', s['zw_f'] + s['Ra'] + 0.04)
    s['z_rr'] = s.get('z_rr', s['zw_r'] - s['Ra'] - 0.04)
    s['top_f'] = kf(s['top']); s['belt_f'] = kf(s['belt']); s['plan_f'] = kf(s['plan'])
    s['roof_f'] = kf(s['roof'])
    s['rx_f'] = kf(s.get('roof_x', [(0, s['hw'] - 0.2)]))
    return s


# =============================================================================================== shell
NSEG = [2, 1, 1, 1, 2, 3, 3, 2, 3, 3, 3]       # intervals per segment (P0..P11)


def arch_y(s, z):
    ya = np.full(np.shape(z), -1.0)
    for zw in (s['zw_f'], s['zw_r']):
        d = np.abs(z - zw) / s['Ra']
        e = s['arch_e']
        inside = d < 1
        v = s['wy'] + s['Ra'] * np.power(np.clip(1 - np.power(np.clip(d, 0, 1), e), 0, 1), 1 / e)
        ya = np.where(inside, np.maximum(ya, v), ya)
    return ya


def flare_amt(s, z):
    f = np.zeros(np.shape(z))
    for zw, amt in ((s['zw_f'], s.get('flare_f', s['flare'])), (s['zw_r'], s.get('flare_r', s['flare']))):
        d = np.abs(z - zw) / (s['Ra'] * s['flare_k'])
        f = f + amt * np.where(d < 1, 0.5 + 0.5 * np.cos(np.pi * np.clip(d, 0, 1)), 0)
    return f


def floor_y(s, z):
    yf = np.full(np.shape(z), s['floor'], float)
    yf = yf + s['floor_f'] * sstep(s['z_ff'] - 0.1, s['zf'], z) ** 1.5
    yf = yf + s['floor_r'] * sstep(s['z_rr'] + 0.1, s['zr'], z) ** 1.5
    return yf


def cabin_mask(s, z):
    if s['roadster']:
        z0, z1 = s['z_cab_r'], s['z_wb']
    else:
        z0, z1 = s['z_rb'], s['z_wb']
    return (z > z0 + 1e-6) & (z < z1 - 1e-6)


def shell_ctrl(s, z, cab=None):
    """Control points (n,12,2) of the right(+x) half-section at stations z."""
    z = np.asarray(z, float)
    n = len(z)
    yf = floor_y(s, z)
    fl = flare_amt(s, z)
    xm = s['plan_f'](z) + fl
    ybt = s['belt_f'](z); ytop = s['top_f'](z)
    ysh = ybt - s['d_sh']
    C = np.zeros((n, 12, 2))
    C[:, 0] = np.stack([np.zeros(n), yf], 1)
    C[:, 1] = np.stack([np.full(n, s['x_in']), yf], 1)
    C[:, 2] = C[:, 1]
    C[:, 3] = np.stack([xm - s['tuck'] - s['lip_in'], yf], 1)
    C[:, 4] = np.stack([xm - s['tuck'], yf + 0.03], 1)
    C[:, 5] = np.stack([xm - s['tuck'] * 0.55, np.full(n, s['y_rk'])], 1)
    sc_ = s.get('scallop', 0.03) * (1 - 0.6 * np.clip(fl / max(s['flare'], 1e-6), 0, 1))
    C[:, 6] = np.stack([xm - sc_, np.full(n, s['y_mid'])], 1)
    C[:, 7] = np.stack([xm - s['fl_in'] + 0.004, np.full(n, s['y_fl'])], 1)
    xsh = xm - s['tumble'] - fl * (1 - s['flare_top'])
    C[:, 8] = np.stack([xsh, ysh], 1)
    xbt = xsh - s['bt_in'] + fl * 0.0
    C[:, 9] = np.stack([xbt, ybt], 1)
    C[:, 10] = np.stack([xbt * 0.5, ytop - 0.25 * (ytop - ybt)], 1)
    C[:, 11] = np.stack([np.zeros(n), ytop], 1)
    # keep the feature/shoulder ordering sane when the belt is low
    C[:, 7, 1] = np.minimum(C[:, 7, 1], ysh - 0.03)
    C[:, 6, 1] = np.minimum(C[:, 6, 1], C[:, 7, 1] - 0.05)
    C[:, 5, 1] = np.minimum(C[:, 5, 1], C[:, 6, 1] - 0.06)
    if cab is None:
        cab = cabin_mask(s, z)
    C[cab, 10] = np.stack([C[cab, 9, 0] - 0.05, C[cab, 9, 1] - 0.012], 1)
    C[cab, 11] = np.stack([C[cab, 9, 0] - 0.09, C[cab, 9, 1] - 0.24], 1)
    return C


def shell_eval(s, z, sv, cab=None):
    """Evaluate the shell surface at stations z (n,) and section params sv (n,). Arch cut applied."""
    z = np.asarray(z, float); sv = np.asarray(sv, float)
    C = shell_ctrl(s, z, cab)
    hard = np.zeros(12, bool); hard[list(s['hard'])] = True
    ya = arch_y(s, z)
    # crossing of the side curve (segments 4..8) with the arch line
    ns = 48
    ss = np.linspace(4, 8, ns)
    Cr = np.repeat(C, ns, 0)
    pts = herm_eval(Cr, hard, np.tile(ss, len(z))).reshape(len(z), ns, 2)
    below = pts[..., 1] < ya[:, None]
    has = below.any(1) & (ya > C[:, 4, 1])
    k = np.clip(below.sum(1), 1, ns - 1)            # first index above
    ar = np.arange(len(z))
    pa = pts[ar, k - 1]; pb = pts[ar, k]
    f = np.clip((ya - pa[:, 1]) / np.maximum(pb[:, 1] - pa[:, 1], 1e-9), 0, 1)[:, None]
    xc = pa + (pb - pa) * f
    scross = ss[k - 1] + (ss[k] - ss[k - 1]) * f[:, 0]
    # arch: wall, ceiling, lip
    C2 = C.copy()
    C2[has, 2] = np.stack([np.full(has.sum(), s['x_in']), ya[has] + 0.02], 1)
    C2[has, 3] = np.stack([xc[has, 0] - s['lip_in'], ya[has] + 0.018], 1)
    C2[has, 4] = xc[has]
    P = herm_eval(C2, hard, sv, end_tan=((1.0, 0.0), (-1.0, 0.0)))
    clamp = has & (sv >= 4) & (sv < scross)
    P[clamp] = xc[clamp]
    # segment 3 (lip) when arched: straight lip from ceiling end to the crossing
    return P, has, ya


def shell_stations(s, q):
    zs = set()
    zr, zf = s['z_rr'], s['z_ff']
    for zw in (s['zw_f'], s['zw_r']):
        Ra = s['Ra']
        n = max(6, int(11 * q))
        for a in np.linspace(0, np.pi, n):
            zs.add(round(zw + Ra * 0.999 * math.cos(a), 5))
        zs.add(round(zw + Ra * 1.003, 5)); zs.add(round(zw - Ra * 1.003, 5))
        for d in (1.25, 1.55):
            zs.add(round(zw + Ra * d, 5)); zs.add(round(zw - Ra * d, 5))
    nmid = max(3, int(6 * q))
    a0 = s['zw_r'] + s['Ra'] * 1.003; a1 = s['zw_f'] - s['Ra'] * 1.003
    for z in np.linspace(a0, a1, nmid + 2)[1:-1]:
        zs.add(round(float(z), 5))
    for z in np.linspace(zr, s['zw_r'] - s['Ra'], max(2, int(3 * q)) + 1):
        zs.add(round(float(z), 5))
    for z in np.linspace(s['zw_f'] + s['Ra'], zf, max(2, int(2 * q)) + 1):
        zs.add(round(float(z), 5))
    zs = sorted(z for z in zs if zr <= z <= zf)
    # cabin edges: doubled stations
    edges = [s['z_wb'], s['z_cab_r'] if s['roadster'] else s['z_rb']]
    zs = [z for z in zs if min(abs(z - e) for e in edges) > 0.02]
    zs = sorted(zs + edges)
    cab = []
    out = []
    for z in zs:
        if any(abs(z - e) < 1e-9 for e in edges):
            # station on the edge: one copy closed (hood/deck) and one open (cabin)
            front_edge = abs(z - s['z_wb']) < 1e-9
            out += [z, z]
            cab += ([False, True] if not front_edge else [True, False])
        else:
            out.append(z); cab.append(bool(cabin_mask(s, np.array([z]))[0]))
    return np.array(out), np.array(cab)


def build_shell(st, s, q):
    zs, cab = shell_stations(s, q)
    hard = np.zeros(12, bool); hard[list(s['hard'])] = True
    nseg = [max(1, int(round(n * q))) for n in NSEG]
    if q < 1:
        nseg = [max(1, int(math.ceil(n * 0.55))) for n in NSEG]
    sv = row_params(nseg, hard)
    I, J = len(sv), len(zs)
    Z = np.repeat(zs[None, :], I, 0); S = np.repeat(sv[:, None], J, 1); CAB = np.repeat(cab[None, :], I, 0)
    P2, has, ya = shell_eval(s, Z.reshape(-1), S.reshape(-1), CAB.reshape(-1))
    P = np.stack([P2[:, 0], P2[:, 1], Z.reshape(-1)], 1).reshape(I, J, 3)
    # materials per quad
    sm = (sv[:-1] + sv[1:]) / 2
    mat = np.empty((I - 1, J - 1), object)
    mat[:] = 'paint'
    mat[sm < 3, :] = 'liner'
    cabq = cab[:-1] & cab[1:]
    top = sm > 9.0
    mat[np.ix_(top, cabq)] = 'interior'
    # cowl / rear bulkhead walls (between doubled stations)
    dbl = np.isclose(zs[:-1], zs[1:])
    mat[np.ix_(sm > 9.0, dbl)] = 'interior'
    add_grid(st, P, mat, NODE_OF, smooth=55.0)
    s['_shell'] = dict(zs=zs, sv=sv, P=P, cab=cab)
    return P


# =============================================================================================== end patches
class EndPatch:
    """Front (sign=+1) or rear (sign=-1) fascia attached to the last shell ring."""

    def __init__(self, s, ring, sign, cfg):
        self.s = s; self.sign = sign; self.cfg = cfg
        self.z0 = ring[0, 2]
        xy = ring[:, :2]
        imax = int(np.argmax(xy[:, 0]))
        self.Xe = float(xy[imax, 0])
        lo = xy[:imax + 1]; hi = xy[imax:][::-1]
        lo = np.maximum.accumulate(lo[:, 0]), lo[:, 1]
        hi = np.maximum.accumulate(hi[:, 0]), hi[:, 1]
        self.lo = self._mono(*lo); self.hi = self._mono(*hi)
        self.ring = ring
        self.D = kf(cfg['prof'])          # (yn, dz)
        self.p = cfg.get('p', 2.6)
        self.openings = cfg.get('open', [])

    @staticmethod
    def _mono(x, y):
        x = np.asarray(x); y = np.asarray(y)
        ux, idx = np.unique(x, return_index=True)
        return ux, y[idx]

    def y_lo(self, x):
        return np.interp(x, *self.lo)

    def y_hi(self, x):
        return np.interp(x, *self.hi)

    def px(self, x):
        u = np.clip(np.abs(x) / self.Xe, 0, 1)
        return np.power(np.clip(1 - np.power(u, self.p), 0, 1), 1 / self.p)

    def surf(self, x, y):
        """z of the outer surface (no recess)."""
        x = np.asarray(x, float); y = np.asarray(y, float)
        lo = self.y_lo(np.abs(x)); hi = self.y_hi(np.abs(x))
        yn = np.clip((y - lo) / np.maximum(hi - lo, 1e-6), 0, 1)
        return self.z0 + self.sign * self.px(x) * self.D(yn)

    def point(self, x, y, lift=0.0):
        x = np.asarray(x, float); y = np.asarray(y, float)
        z = self.surf(x, y)
        P = np.stack([x, y, z], -1)
        e = 1e-3
        dx = np.stack([np.full_like(x, 2 * e), np.zeros_like(x), self.surf(x + e, y) - self.surf(x - e, y)], -1)
        dy = np.stack([np.zeros_like(x), np.full_like(x, 2 * e), self.surf(x, y + e) - self.surf(x, y - e)], -1)
        N = unit(np.cross(dx, dy)) * self.sign
        return P + N * lift, N

    def open_at(self, o, x):
        k = np.asarray(o['k'], float)
        return np.interp(x, k[:, 0], k[:, 1]), np.interp(x, k[:, 0], k[:, 2])

    def build(self, st, q):
        s = self.s; cfg = self.cfg
        nc = max(8, int(cfg.get('nc', 22) * q))
        u = np.linspace(0, 1, nc)
        xb = self.Xe * (0.45 * u + 0.55 * (1 - (1 - u) ** 2.2))
        cols = [(float(x), None) for x in xb]
        for oi, o in enumerate(self.openings):
            x0, x1 = o['k'][0][0], o['k'][-1][0]
            for xe, side in ((x0, 0), (x1, 1)):
                if xe <= 1e-6:
                    continue
                cols = [c for c in cols if abs(c[0] - xe) > 0.012]
                cols += [(xe, ('edge', oi, side, 'out')), (xe, ('edge', oi, side, 'in'))]
            for xk in o['k'][1:-1]:
                cols = [c for c in cols if abs(c[0] - xk[0]) > 0.01]
                cols.append((float(xk[0]), None))
        order = {'out': 0, 'in': 1}

        def ckey(c):
            x, tag = c
            if tag is None:
                return (x, 0)
            _, oi, side, io = tag
            # left edge: out then in; right edge: in then out
            return (x, (order[io] if side == 0 else 1 - order[io]) - 0.5)
        cols.sort(key=ckey)
        R = int(cfg.get('nr', 20) * q) + 4 * max(1, len(self.openings))
        cols_x = np.array([c[0] for c in cols])
        Pg = np.zeros((R, len(cols), 3)); INS = np.zeros((R, len(cols)), int) - 1
        for j, (x, tag) in enumerate(cols):
            lo, hi = float(self.y_lo(x)), float(self.y_hi(x))
            if hi - lo < 1e-4:
                hi = lo + 1e-4
            levels = []          # (y, kind, opening) kind: 'b' boundary, 'o' outside-edge, 'i' inside-edge
            act = []
            for oi, o in enumerate(self.openings):
                x0, x1 = o['k'][0][0], o['k'][-1][0]
                if x0 - 1e-9 <= x <= x1 + 1e-9:
                    inside_col = True
                    if tag is not None and tag[1] == oi and tag[3] == 'out':
                        inside_col = False
                    elif tag is None and (abs(x - x0) < 1e-9 and x0 > 0 or abs(x - x1) < 1e-9):
                        inside_col = False
                    y0, y1 = self.open_at(o, x)
                    y0 = float(np.clip(y0, lo + 0.002, hi - 0.004)); y1 = float(np.clip(y1, y0 + 0.002, hi - 0.002))
                    act.append((y0, y1, oi, inside_col))
            act.sort()
            # merge overlapping openings defensively
            clean = []
            for a in act:
                if clean and a[0] < clean[-1][1] + 0.004:
                    continue
                clean.append(a)
            pts = [(lo, -1, False)]
            for y0, y1, oi, ic in clean:
                pts += [(y0, -1, False), (y0, oi, ic), (y1, oi, ic), (y1, -1, False)]
            pts.append((hi, -1, False))
            nfix = len(pts)
            nfree = R - nfix
            # free rows into the gaps (outside gaps between consecutive fixed points; also inside spans)
            gaps = []
            for a in range(nfix - 1):
                ya_, yb_ = pts[a][0], pts[a + 1][0]
                if yb_ - ya_ > 1e-5:
                    gaps.append((a, ya_, yb_))
            # arc-length weight of each gap along the column profile
            def arclen(ya_, yb_):
                yy = np.linspace(ya_, yb_, 12)
                zz = self.surf(np.full(12, x), yy)
                return float(np.sum(np.hypot(np.diff(yy), np.diff(zz))))
            wts = np.array([arclen(g[1], g[2]) for g in gaps]) if gaps else np.zeros(0)
            alloc = np.zeros(len(gaps), int)
            if nfree > 0 and len(gaps):
                raw = wts / max(wts.sum(), 1e-9) * nfree
                alloc = np.floor(raw).astype(int)
                rem = nfree - alloc.sum()
                for i in np.argsort(-(raw - alloc))[:rem]:
                    alloc[i] += 1
            rows = []
            gi = 0
            gmap = {g[0]: (g, alloc[i]) for i, g in enumerate(gaps)}
            for a in range(nfix):
                rows.append(pts[a])
                if a in gmap:
                    (ga, ya_, yb_), na = gmap[a]
                    if na > 0:
                        yy = np.linspace(ya_, yb_, 64)
                        zz = self.surf(np.full(64, x), yy)
                        cl = np.concatenate([[0], np.cumsum(np.hypot(np.diff(yy), np.diff(zz)))])
                        tt = np.linspace(0, cl[-1], na + 2)[1:-1]
                        oi_in = pts[a][1] if (pts[a][1] >= 0 and pts[a + 1][1] == pts[a][1]) else -1
                        ic = pts[a][2] if oi_in >= 0 else False
                        for yv in np.interp(tt, cl, yy):
                            rows.append((float(yv), oi_in, ic))
            while len(rows) < R:
                rows.insert(1, (lo, -1, False))
            rows = rows[:R]
            ys = np.array([r[0] for r in rows])
            zz = self.surf(np.full(R, x), ys)
            for i, (yv, oi, ic) in enumerate(rows):
                d = 0.0
                if oi >= 0 and ic:
                    d = self.openings[oi].get('depth', 0.05)
                    INS[i, j] = oi
                Pg[i, j] = (x, yv, zz[i] - self.sign * d)
        # materials
        mat = np.empty((R - 1, len(cols) - 1), object)
        ins = INS >= 0
        allin = ins[:-1, :-1] & ins[1:, :-1] & ins[:-1, 1:] & ins[1:, 1:]
        anyin = ins[:-1, :-1] | ins[1:, :-1] | ins[:-1, 1:] | ins[1:, 1:]
        cy = (Pg[:-1, :-1, 1] + Pg[1:, 1:, 1]) / 2
        cx = (Pg[:-1, :-1, 0] + Pg[1:, 1:, 0]) / 2
        mat[:] = 'paint'
        chin = cfg.get('chin')
        if chin is not None:
            mat[cy < chin] = 'trim'
        for zone in cfg.get('black', []):
            x0, x1, y0, y1 = zone
            mat[(cx >= x0) & (cx <= x1) & (cy >= y0) & (cy <= y1)] = 'trim'
        oid = np.maximum(np.maximum(INS[:-1, :-1], INS[1:, :-1]), np.maximum(INS[:-1, 1:], INS[1:, 1:]))
        for oi, o in enumerate(self.openings):
            mat[anyin & ~allin & (oid == oi)] = o.get('wall', 'paint')
            mat[allin & (oid == oi)] = o.get('back', 'grille')
        # orientation: rows go up (+y), columns go +x -> cross(+y,+x) = -z ; flip for the front
        if self.sign > 0:
            Pg2 = Pg[:, ::-1]; mat2 = mat[:, ::-1]
        else:
            Pg2 = Pg; mat2 = mat
        add_grid(st, Pg2, mat2, NODE_OF, smooth=72.0)
        self.grid = Pg; self.cols = cols
        # zipper between the shell ring and the patch boundary (fills chord slivers)
        bnd = np.concatenate([Pg[0, :, :], Pg[1:, -1, :], Pg[-1, ::-1, :][1:]], 0)
        V, F = zipper(self.ring, bnd)
        if len(F):
            F = orient_out(V, F, np.array([0, 0, self.sign]))
            st.add('Body', 'paint', V, F, smooth=50.0, mirror=True, sym=True)

    def lattice(self, st, oi, cell=0.062, bar=0.0075, depth_off=0.016, thick=0.012):
        """Honeycomb bars inside opening oi (half, mirrored)."""
        o = self.openings[oi]
        k = np.asarray(o['k'], float)
        x0, x1 = k[0, 0], k[-1, 0]
        a = cell / 2.0
        hx = 1.5 * a; hy = math.sqrt(3) * a * 0.62
        segs = set()
        ys_all = k[:, 1:].ravel()
        y_lo, y_hi = ys_all.min() - hy, ys_all.max() + hy
        i0 = int(math.floor(-x1 / hx)) - 1; i1 = int(math.ceil(x1 / hx)) + 1
        for i in range(i0, i1 + 1):
            cxh = i * hx
            off = (i % 2) * hy / 2
            for jj in range(int(math.floor(y_lo / hy)) - 1, int(math.ceil(y_hi / hy)) + 2):
                cyh = jj * hy + off
                vs = [(cxh + a * math.cos(t), cyh + hy / 2 * math.sin(t) / (math.sqrt(3) / 2)) for t in np.radians([0, 60, 120, 180, 240, 300])]
                for e in range(6):
                    p, r = vs[e], vs[(e + 1) % 6]
                    key = tuple(sorted([(round(p[0], 4), round(p[1], 4)), (round(r[0], 4), round(r[1], 4))]))
                    segs.add(key)

        def inside(x, y):
            y0, y1 = self.open_at(o, np.abs(x))
            return (np.abs(x) >= x0 - 1e-9) & (np.abs(x) <= x1) & (y > y0 + 0.006) & (y < y1 - 0.006) if x0 > 0 else \
                (np.abs(x) <= x1 - 0.004) & (y > y0 + 0.006) & (y < y1 - 0.006)
        parts = []
        for (p, r) in segs:
            p = np.array(p); r = np.array(r)
            if p[0] < -1e-9 and r[0] < -1e-9:
                continue
            tt = np.linspace(0, 1, 9)
            pts = p[None] + (r - p)[None] * tt[:, None]
            ok = inside(pts[:, 0], pts[:, 1]) & (pts[:, 0] >= -1e-9)
            if ok.sum() < 2:
                continue
            idx = np.nonzero(ok)[0]
            pa, pb = pts[idx[0]], pts[idx[-1]]
            if np.linalg.norm(pb - pa) < 0.004:
                continue
            d = unit(pb - pa); nn = np.array([-d[1], d[0]])
            q4 = np.array([pa + nn * bar / 2, pb + nn * bar / 2, pb - nn * bar / 2, pa - nn * bar / 2])
            zf = self.surf(q4[:, 0], q4[:, 1]) - self.sign * (o.get('depth', 0.05) - depth_off)
            top = np.stack([q4[:, 0], q4[:, 1], zf], 1)
            bot = top.copy(); bot[:, 2] -= self.sign * thick
            V = np.concatenate([top, bot])
            lowside = [3, 2, 6, 7] if nn[1] >= 0 else [0, 1, 5, 4]
            F = np.array([[0, 1, 2], [0, 2, 3], [lowside[0], lowside[1], lowside[2]], [lowside[0], lowside[2], lowside[3]]])
            sd = -1 if nn[1] >= 0 else 1
            hint = np.array([[0, 0, self.sign]] * 2 + [[sd * nn[0], sd * nn[1], 0]] * 2, float)
            F = orient_out(V, F, hint)
            parts.append((V, F))
        if parts:
            V, F = merge(parts)
            st.add('FRONT_GRILLE' if self.sign > 0 else 'Body', 'grille', V, F, smooth=30.0, mirror=True)

    def curve(self, pts2d, lift, step=0.012):
        """Densely resampled curve on the patch surface; returns P (n,3), N (n,3)."""
        p = np.asarray(pts2d, float)
        seg = np.linalg.norm(np.diff(p, axis=0), axis=1)
        cl = np.concatenate([[0], np.cumsum(seg)])
        for _ in range(2):
            P, N = self.point(np.interp(np.linspace(0, cl[-1], 200), cl, p[:, 0]),
                              np.interp(np.linspace(0, cl[-1], 200), cl, p[:, 1]), lift)
            c3 = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))])
            n = max(3, int(c3[-1] / step) + 1)
            tt = np.interp(np.linspace(0, c3[-1], n), c3, np.linspace(0, cl[-1], 200))
            x = np.interp(tt, cl, p[:, 0]); y = np.interp(tt, cl, p[:, 1])
            return self.point(x, y, lift)


def zipper(A, B):
    """Triangulate between two polylines describing the same curve (arc-length merge)."""
    A = np.asarray(A, float); B = np.asarray(B, float)
    if len(A) < 2 or len(B) < 2:
        return np.zeros((0, 3)), np.zeros((0, 3), int)
    ta = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(A, axis=0), axis=1))]); ta /= max(ta[-1], 1e-9)
    tb = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(B, axis=0), axis=1))]); tb /= max(tb[-1], 1e-9)
    V = np.concatenate([A, B]); nA = len(A)
    i = j = 0; F = []
    while i < len(A) - 1 or j < len(B) - 1:
        if j >= len(B) - 1 or (i < len(A) - 1 and ta[i + 1] <= tb[j + 1]):
            F.append((i, i + 1, nA + j)); i += 1
        else:
            F.append((i, nA + j + 1, nA + j)); j += 1
    return V, np.array(F)


# =============================================================================================== greenhouse
def gh_ctrl(s, z):
    z = np.asarray(z, float); n = len(z)
    zwb, zwt, zrt, zrb = s['z_wb'], s['z_wt'], s['z_rt'], s['z_rb']
    tws = np.clip((zwb - z) / (zwb - zwt), 0, 1)
    trw = np.clip((z - zrb) / (zrt - zrb), 0, 1) if not s['roadster'] else np.ones(n)
    a = np.minimum(tws, trw)
    C0 = shell_ctrl(s, z, cab=np.zeros(n, bool))
    xb, yb = C0[:, 9, 0], C0[:, 9, 1]
    yr = s['roof_f'](z)
    xr = s['rx_f'](z)
    crown = s['roof_crown']
    # corner = straight A/C-pillar line between the belt and the roof edge
    zc_ = np.where(z > (zwb + zwt) / 2 if False else tws < trw, zwt, zrt)
    yr_edge = s['roof_f'](zc_) - crown
    xr_edge = s['rx_f'](zc_)
    yc = lerp(yb, np.where(a >= 1, yr - crown, yr_edge), a)
    xc = lerp(xb, np.where(a >= 1, xr, xr_edge), a)
    yr_c = np.maximum(yr, yc + 1e-4)
    Q = np.zeros((n, 5, 2))
    Q[:, 0] = np.stack([xb, yb], 1)
    Q[:, 1] = np.stack([lerp(xb, xc, 0.5) + s['gh_bulge'] * a, lerp(yb, yc, 0.5)], 1)
    Q[:, 2] = np.stack([xc, yc], 1)
    Q[:, 3] = np.stack([xc * 0.5, yr_c - 0.25 * (yr_c - yc)], 1)
    Q[:, 4] = np.stack([np.zeros(n), yr_c], 1)
    return Q, a


GH_HARD = np.array([True, False, True, False, False])


def gh_eval(s, z, sv):
    Q, a = gh_ctrl(s, z)
    P = herm_eval(Q, GH_HARD, sv, end_tan=((0.0, 1.0), (-1.0, 0.0)))
    # tangent at the belt: up the side; fix: use chord when degenerate
    return P, a


def build_greenhouse(st, s, q):
    zwb, zwt, zrt, zrb = s['z_wb'], s['z_wt'], s['z_rt'], s['z_rb']
    rs = s['roadster']
    sv = [0.0, 0.14, 0.6, 1.0, 1.45, 1.84, 2.0, 2.0, 2.16, 2.5, 3.0, 3.5, 4.0]
    if q < 1:
        sv = [0.0, 0.14, 1.0, 1.84, 2.0, 2.0, 2.16, 3.0, 4.0]
    sv = np.array(sv)
    zl = set()
    nws = max(3, int(6 * q))
    for z in np.linspace(zwb, zwt, nws + 1):
        zl.add(round(float(z), 5))
    zl.add(round(zwb - 0.035, 5)); zl.add(round(zwt + 0.035, 5))
    ge = s.get('z_ge', zrt)
    a_end = s.get('z_ab', zwb - 0.14)
    if not rs:
        nrf = max(2, int(5 * q))
        for z in np.linspace(zwt, zrt, nrf + 1):
            zl.add(round(float(z), 5))
        nrw = max(2, int(4 * q))
        for z in np.linspace(zrt, zrb, nrw + 1):
            zl.add(round(float(z), 5))
        zl.add(round(zrt - 0.035, 5)); zl.add(round(zrb + 0.03, 5))
        bp = s.get('bpillar')
        if bp:
            zl.add(round(bp[0], 5)); zl.add(round(bp[1], 5))
        zl.add(round(ge, 5)); zl.add(round(a_end, 5))
        for e in s.get('gh_extra', []):
            zl.add(round(e, 5))
    else:
        zl.add(round(zwt - 0.07, 5))
    zs = np.array(sorted(zl, reverse=True))
    zs = zs[(zs <= zwb + 1e-9)]
    if not rs:
        zs = zs[zs >= zrb - 1e-9]
    else:
        zs = zs[zs >= zwt - 0.07 - 1e-9]
    I, J = len(sv), len(zs)
    Z = np.repeat(zs[None, :], I, 0); S = np.repeat(sv[:, None], J, 1)
    # slanted side-glass rear edge / B pillar lean: shift side-row z per height
    lean = s.get('lean', 0.0)
    side = S <= 2.0
    frac = np.clip(S / 2.0, 0, 1)
    Zs = Z.copy()
    for zc0, sl in s.get('slant', []):
        sel = np.isclose(Z, zc0) & side
        Zs[sel] = Z[sel] + sl * frac[sel]
    P2, a = gh_eval(s, Zs.reshape(-1), S.reshape(-1))
    P = np.stack([P2[:, 0], P2[:, 1], Zs.reshape(-1)], 1).reshape(I, J, 3)
    # exact match with the shell crown on the base columns (cowl / rear deck)
    for zb in ([zwb] + ([] if rs else [zrb])):
        jj = np.nonzero(np.isclose(zs, zb))[0]
        if not len(jj):
            continue
        jj = jj[0]
        ssh = np.where(sv <= 2.0, 9.0, 9.0 + (sv - 2.0))
        Pz, _, _ = shell_eval(s, np.full(I, zb), ssh, np.zeros(I, bool))
        P[:, jj, 0] = Pz[:, 0]; P[:, jj, 1] = Pz[:, 1]; P[:, jj, 2] = zb
    sm = (sv[:-1] + sv[1:]) / 2
    zm = (zs[:-1] + zs[1:]) / 2
    mat = np.empty((I - 1, J - 1), object); mat[:] = 'paint'
    in_ws = (zm < zwb - 0.035) & (zm > zwt + 0.035)
    in_rw = (zm < zrt - 0.035) & (zm > zrb + 0.03) if not rs else np.zeros_like(zm, bool)
    in_rf = (zm <= zwt + 0.035) & (zm >= zrt - 0.035) if not rs else np.zeros_like(zm, bool)
    ws_frame = ((zm >= zwb - 0.035) | ((zm <= zwt + 0.035) & (zm > zwt))) if True else None
    side_glass = (zm < a_end) & (zm > ge)
    crow = sm > 2.0
    srow = (sm > 0.14) & (sm < 1.84)
    trim_row = sm < 0.14
    band = (sm > 1.84) & (sm < 2.16)
    for j in range(J - 1):
        for i in range(I - 1):
            m = 'paint'
            if crow[i]:
                if sm[i] < 2.16:
                    m = 'dlo' if (in_ws[j] or in_rw[j] or (zm[j] > zwt and zm[j] < zwb) or (zm[j] < zrt and zm[j] > zrb)) else s['roof_mat']
                    if in_rf[j]:
                        m = s['roof_mat'] if s['roof_mat'] != 'paint' else ('paint' if s['pillar_mat'] == 'paint' else 'dlo')
                elif in_ws[j] or in_rw[j]:
                    m = 'glass'
                elif (zm[j] > zwt and zm[j] < zwb) or (zm[j] < zrt and zm[j] > zrb):
                    m = 'dlo'
                else:
                    m = s['roof_mat']
            elif band[i]:
                m = s['pillar_mat'] if not in_rf[j] else ('dlo' if s['pillar_mat'] == 'dlo' else s['roof_mat'])
            elif srow[i]:
                if rs:
                    m = 'skip'
                elif side_glass[j]:
                    m = 'glass'
                    bp = s.get('bpillar')
                    if bp and min(bp) < zm[j] < max(bp):
                        m = 'dlo'
                elif zm[j] >= a_end:
                    m = 'dlo'
                else:
                    m = s.get('cpillar_mat', 'paint')
            else:
                if rs:
                    m = 'skip'
                else:
                    m = 'dlo' if side_glass[j] or zm[j] >= a_end else s.get('cpillar_mat', 'paint')
            mat[i, j] = m
    # grid orientation: rows up/inwards, columns go -z (front->rear): cross(dP/di, dP/dj) points inward -> reverse cols
    P2g = P[:, ::-1]; mat2 = mat[:, ::-1]
    add_grid(st, P2g, mat2, NODE_OF, smooth=50.0)
    # headliner / inner pillars: inner copy (offset inward) of everything that is not glass
    N = grid_normals(P2g)
    Pin = P2g - N * 0.012
    matin = np.where((mat2 == 'glass') | (mat2 == 'skip'), 'skip', 'interior')
    matin[(sv[:-1] + sv[1:])[::1] / 2 < 1.8, :] = 'skip'
    if not rs:
        add_grid(st, Pin[:, ::-1], matin[:, ::-1], NODE_OF, smooth=50.0)
    s['_gh'] = dict(P=P, zs=zs, sv=sv)
    return P


def grid_normals(P):
    I, J = P.shape[:2]
    V = P.reshape(-1, 3)
    T1, T2 = grid_faces(I, J)
    F = np.concatenate([T1, T2])
    fn = face_normals(V, F)
    N = np.zeros_like(V)
    for k in range(3):
        np.add.at(N, F[:, k], fn)
    return unit(N).reshape(I, J, 3)


# =============================================================================================== routing
NODE_TABLE = {
    'paint': 'Body', 'liner': 'Body', 'trim': 'Body', 'interior': 'Body', 'carbon': 'CARBON_COMPONENTS',
    'glass': 'Glass', 'dlo': 'Window_Trim', 'grille': 'FRONT_GRILLE', 'gap': 'PANEL_LINES',
    'drl': 'Headlights', 'lens': 'Headlights', 'hl_house': 'Headlights', 'tl': 'Taillights', 'tl_trim': 'Taillights',
    'metal': 'Body', 'exh_in': 'Body',
}


def NODE_OF(mat):
    return NODE_TABLE.get(mat, 'Body')


# =============================================================================================== surface helpers
def side_point(s, z, y, upper=True):
    """Point on the shell side at station z and height y (above/below the widest line). Returns P, N."""
    z = np.atleast_1d(np.asarray(z, float)); y = np.atleast_1d(np.asarray(y, float))
    z, y = np.broadcast_arrays(z, y)
    ns = 60
    ss = np.linspace(6, 9.6, ns) if upper else np.linspace(4, 6, ns)
    zz = np.repeat(z, ns); sv = np.tile(ss, len(z))
    P, _, _ = shell_eval(s, zz, sv)
    P = P.reshape(len(z), ns, 2)
    out = np.zeros((len(z), 3)); N = np.zeros((len(z), 3))
    for i in range(len(z)):
        yy = P[i, :, 1]; xx = P[i, :, 0]
        if upper:
            k = np.searchsorted(yy, y[i])
        else:
            k = np.searchsorted(yy, y[i])
        k = int(np.clip(k, 1, ns - 1))
        f = (y[i] - yy[k - 1]) / max(yy[k] - yy[k - 1], 1e-9)
        f = float(np.clip(f, 0, 1))
        x = xx[k - 1] + (xx[k] - xx[k - 1]) * f
        out[i] = (x, y[i], z[i])
    # normals by finite differences in z and y
    e = 0.004
    if True:
        def X(zv, yv):
            return side_x(s, zv, yv, upper)
        xz = (X(z + e, y) - X(z - e, y)) / (2 * e)
        xy = (X(z, y + e) - X(z, y - e)) / (2 * e)
        N = unit(np.stack([np.ones_like(xz), -xy, -xz], 1))
    return out, N


def side_x(s, z, y, upper=True):
    ns = 60
    ss = np.linspace(6, 9.6, ns) if upper else np.linspace(4, 6, ns)
    zz = np.repeat(z, ns); sv = np.tile(ss, len(z))
    P, _, _ = shell_eval(s, zz, sv)
    P = P.reshape(len(z), ns, 2)
    res = np.zeros(len(z))
    for i in range(len(z)):
        res[i] = np.interp(y[i], P[i, :, 1], P[i, :, 0])
    return res


def top_point(s, z, x):
    """Point on the shell top (crown/belt region) at station z and lateral x."""
    z = np.atleast_1d(np.asarray(z, float)); x = np.atleast_1d(np.asarray(x, float))
    z, x = np.broadcast_arrays(z, x)
    ns = 50
    ss = np.linspace(8.0, 11.0, ns)
    zz = np.repeat(z, ns); sv = np.tile(ss, len(z))
    P, _, _ = shell_eval(s, zz, sv, np.zeros(len(zz), bool))
    P = P.reshape(len(z), ns, 2)
    y = np.array([np.interp(x[i], P[i, ::-1, 0], P[i, ::-1, 1]) for i in range(len(z))])
    return np.stack([x, y, z], 1)


def top_normal(s, z, x):
    e = 0.004
    yz = (top_point(s, z + e, x)[:, 1] - top_point(s, z - e, x)[:, 1]) / (2 * e)
    yx = (top_point(s, z, x + e)[:, 1] - top_point(s, z, x - e)[:, 1]) / (2 * e)
    return unit(np.stack([-yx, np.ones_like(yx), -yz], 1))


def surf_strip(P, N, width, lift):
    """Flat ribbon (2 x n) on a surface polyline."""
    P = np.asarray(P, float); N = unit(np.asarray(N, float))
    t = unit(np.gradient(P, axis=0))
    w = unit(np.cross(N, t))
    wd = np.broadcast_to(np.asarray(width, float), (len(P),))[:, None] / 2
    A = P + N * lift + w * wd; B = P + N * lift - w * wd
    G = np.stack([A, B], 0)
    T1, T2 = grid_faces(2, len(P))
    F = np.concatenate([T1, T2])
    V = G.reshape(-1, 3)
    F = orient_out(V, F, np.repeat(N[:-1], 2, 0) if False else unit(N[np.clip(F[:, 0] % len(P), 0, len(P) - 1)]))
    return V, F


def raised_strip(P, N, width, lift, h):
    """Ribbon with side walls (a thin raised bar on the surface)."""
    P = np.asarray(P, float); N = unit(np.asarray(N, float))
    t = unit(np.gradient(P, axis=0))
    w = unit(np.cross(N, t))
    wd = np.broadcast_to(np.asarray(width, float), (len(P),))[:, None] / 2
    top = P + N * (lift + h)
    bot = P + N * lift
    G = np.stack([bot + w * wd, top + w * wd, top - w * wd, bot - w * wd], 0)
    I, J = G.shape[:2]
    T1, T2 = grid_faces(I, J)
    F = np.concatenate([T1, T2])
    V = G.reshape(-1, 3)
    # hints: rows 0-1 outer wall (+w), 1-2 top (+N), 2-3 (-w)
    jj = F[:, 0] % J; ii = F[:, 0] // J
    ii = np.minimum(np.minimum(F[:, 0] // J, F[:, 1] // J), F[:, 2] // J)
    hint = np.where((ii == 0)[:, None], w[np.minimum(jj, J - 1)], np.where((ii == 1)[:, None], N[np.minimum(jj, J - 1)], -w[np.minimum(jj, J - 1)]))
    F = orient_out(V, F, hint)
    # end caps
    caps = []
    for e, sg in ((0, -1), (J - 1, 1)):
        q = G[:, e]
        Vc = q; Fc = np.array([[0, 1, 2], [0, 2, 3]])
        caps.append((Vc, orient_out(Vc, Fc, t[e] * sg)))
    return merge([(V, F)] + caps)


# =============================================================================================== details
def build_front(st, s, q):
    sh = s['_shell']
    ring = sh['P'][:, -1, :]
    fp = EndPatch(s, ring, +1, s['front'])
    fp.build(st, q)
    s['_fp'] = fp
    for oi, o in enumerate(fp.openings):
        if o.get('lattice') and q >= 1:
            fp.lattice(st, oi, cell=o.get('cell', 0.062) * LAT)
        elif o.get('lattice'):
            pass
    return fp


def build_rear(st, s, q):
    sh = s['_shell']
    ring = sh['P'][:, 0, :]
    rp = EndPatch(s, ring, -1, s['rear'])
    rp.build(st, q)
    s['_rp'] = rp
    for oi, o in enumerate(rp.openings):
        if o.get('lattice') and q >= 1:
            rp.lattice(st, oi, cell=o.get('cell', 0.055) * LAT)
    return rp


def lights(st, s, q):
    fp, rp = s['_fp'], s['_rp']
    step = 0.018 if q >= 1 else 0.04
    for L in s['head']:
        kind = L['kind']
        if kind == 'house':
            P, N = fp.curve(L['pts'], 0.002, step)
            V, F = surf_strip(P, N, L['w'], 0.0)
            st.add('Headlights', 'hl_house', V, F, smooth=60, mirror=True)
        elif kind == 'led':
            P, N = fp.curve(L['pts'], L.get('lift', 0.004), step)
            V, F = raised_strip(P, N, L['w'], 0.0, L.get('h', 0.004))
            st.add('Headlights', 'drl', V, F, smooth=40, mirror=True)
        elif kind == 'lens' and q >= 1:
            for (x, y, r) in L['pts']:
                P, N = fp.point(np.array([x]), np.array([y]), 0.0)
                V,F=cyl(P[0]-N[0]*.014,P[0]+N[0]*.005,r*1.41,r*1.18,seg=32)
                st.add('Headlights','hl_house',V,F,smooth=40,mirror=True)
                p0 = P[0] - N[0] * 0.01; p1 = P[0] + N[0] * 0.008
                V, F = cyl(p0, p1, r, r * 0.92, seg=32, cap0=False)
                st.add('Headlights', 'lens', V, F, smooth=40, mirror=True)
                V, F = cyl(p1 - N[0] * 0.002, p1 + N[0] * 0.003, r * 0.55, r * 0.5, seg=28, cap0=False)
                st.add('Headlights', 'drl', V, F, smooth=40, mirror=True)
    if s['id'] in ('alaz_x1','kivilcim_88'):
        # Rear light cassettes share a datum with the outer bumper.
        sport = s['id']=='alaz_x1'
        back = rp.z0 - max(d for _,d in rp.cfg['prof'])
        y = .779 if sport else .742
        def lamp(x,dy,z,w,h,depth,mat):
            V,F=rbox((x,y+dy,back+z),(w,h,depth),min(.016,h*.28,depth*.3),2)
            st.add('Taillights',mat,V,F,smooth=55,mirror=x>0)
        lamp(0,0,.043,1.59,.119,.098,'dlo')
        if sport:
            lamp(0,.033,-.009,1.52,.011,.012,'tl')
            for i in range(6):
                lamp(.453+.054*i,-.014,-.009,.031,.048,.012,'tl')
        else:
            for x in (.451,.588,.725):
                lamp(x,.022,-.009,.119,.037,.012,'tl')
                lamp(x,-.028,-.009,.119,.021,.012,'tl')
        return
    for L in s['tail']:
        kind = L['kind']
        if kind == 'house':
            P, N = rp.curve(L['pts'], 0.002, step)
            V, F = surf_strip(P, N, L['w'], 0.0)
            st.add('Taillights', 'tl_trim', V, F, smooth=60, mirror=True)
        elif kind == 'led':
            P, N = rp.curve(L['pts'], L.get('lift', 0.004), step)
            V, F = raised_strip(P, N, L['w'], 0.0, L.get('h', 0.004))
            st.add('Taillights', 'tl', V, F, smooth=40, mirror=True)


def build_splitter(st, s, q):
    fp = s['_fp']
    if not s.get('splitter'):
        return
    ov = s['splitter']
    y = floor_y(s, np.array([s['zf']]))[0] + 0.01
    xs = np.linspace(0, fp.Xe * 0.97, 12 if q >= 1 else 6)
    zs = fp.surf(xs, np.full_like(xs, y + 0.03)) + ov
    zs = np.maximum(zs, s['z_ff'] + 0.05)
    th = 0.014
    back = s['z_ff'] - 0.05
    top = np.stack([np.stack([xs, np.full_like(xs, y + th), zs], 1), np.stack([xs, np.full_like(xs, y + th), np.full_like(xs, back)], 1)], 0)
    bot = top.copy(); bot[..., 1] = y
    rings = np.stack([top[0], bot[0], bot[1], top[1]], 0)      # 4 x n : front-top, front-bot, back-bot, back-top
    P = np.concatenate([rings, rings[:1]], 0)
    V = P.reshape(-1, 3); I, J = P.shape[:2]
    T1, T2 = grid_faces(I, J); F = np.concatenate([T1, T2])
    cen = np.array([0, y + th / 2, (zs.mean() + back) / 2])
    F = orient_out(V, F, V[F].mean(1) - cen)
    st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=40, mirror=True, sym=True)
    # end plate
    x = xs[-1]
    Vb, Fb = rbox((x + 0.008, y + 0.045, (zs[-1] + back) / 2 + 0.02), (0.012, 0.075, zs[-1] - back - 0.04), 0.003, 1)
    st.add('CARBON_COMPONENTS', 'carbon', Vb, Fb, smooth=40, mirror=True)
    if s.get('canards') and q >= 1:
        for k, (yy, ln) in enumerate(((0.36, 0.16), (0.44, 0.13))):
            xx = fp.Xe * 0.9
            z0 = float(fp.surf(np.array([xx - 0.02]), np.array([yy]))[0])
            R = frame((1, 0.25, 0.35))
            Vc, Fc = rbox((xx + 0.03, yy, z0 - 0.02), (0.006, 0.04, ln), 0.002, 1, R=frame((0.0, 0.25, 1.0), up=(1, 0, 0)))
            st.add('CARBON_COMPONENTS', 'carbon', Vc, Fc, smooth=40, mirror=True)


def build_skirts(st, s, q):
    if not s.get('skirts'):
        return
    z0 = s['zw_r'] + s['Ra'] + 0.03; z1 = s['zw_f'] - s['Ra'] - 0.03
    zz = np.linspace(z0, z1, 10 if q >= 1 else 4)
    yb = floor_y(s, zz) + 0.035
    xs = side_x(s, zz, np.full_like(zz, s['y_rk'] - 0.02), upper=False)
    out = 0.035 + s.get('skirt_out', 0.0)
    prof = [(-0.03, 0.06), (0.0, 0.0), (out, -0.012), (out + 0.006, -0.03), (-0.02, -0.03)]
    rings = []
    for k in range(len(zz)):
        rings.append([(xs[k] + dx, yb[k] + dy + 0.03, zz[k]) for dx, dy in prof])
    rings = np.array(rings)
    V, F = loft_rings(rings, closed=True, cap=True)
    st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=40, mirror=True)


def build_diffuser(st, s, q):
    rp = s['_rp']
    if not s.get('diffuser'):
        return
    yb = floor_y(s, np.array([s['zr']]))[0]
    zr = s['zr']
    # base plate and vertical fins
    xs = rp.Xe * 0.78
    V, F = rbox((0, yb + 0.006, zr + 0.22), (2 * xs, 0.012, 0.42), 0.0, 0)
    st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=30)
    nf = s.get('fins', 3)
    for i in range(nf):
        x = 0.1 + i * (xs - 0.16) / max(nf - 1, 1)
        if s['src']['fx'] and min(abs(abs(fx[0]) - x) for fx in s['src']['fx']) < 0.09:
            continue
        zt = float(rp.surf(np.array([x]), np.array([yb + 0.08]))[0])
        V, F = rbox((x, yb + 0.08, zt + 0.1), (0.008, 0.15, 0.28), 0.0, 0)
        st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=30, mirror=True)


def build_exhaust(st, s, q):
    seg = 18 if q >= 1 else 10
    fxs = s['src']['fx']
    for p in fxs:
        p = np.array(p, float)
        node = 'Exhaust_L' if p[0] >= 0 else 'Exhaust_R'
        r = s['ex_r']
        if len(fxs) == 1:
            r = s['ex_r'] * 1.5
        p1 = p.copy(); p0 = p + np.array([0, 0.012, 0.28])
        if s['exhaust'] == 'round':
            V, F = cyl(p0, p1, r * 0.92, r, seg=seg, cap0=False, cap1=False)
            V2, F2 = cyl(p1 + np.array([0, 0, 0.002]), p1 + np.array([0, 0, 0.03]), r * 0.86, r * 0.86, seg=seg, cap0=False, cap1=False)
            V3, F3 = cyl(p1 + np.array([0, 0, 0.04]), p1 + np.array([0, 0, 0.041]), r * 0.85, r * 0.85, seg=seg, cap0=True, cap1=False)
            st.add(node, 'metal', *merge([(V, F)]), smooth=50)
            st.add(node, 'metal', V2, F2[:, [0, 2, 1]], smooth=50)
            st.add(node, 'exh_in', V3, F3, smooth=50)
        else:   # trapezoid / rectangular tips
            w, h = r * 1.6, r * 1.1
            V, F = rbox(p + np.array([0, 0, 0.12]), (w * 2, h * 2, 0.24), 0.012, 1)
            st.add(node, 'metal', V, F, smooth=40)
            V, F = rbox(p + np.array([0, 0, 0.004]), (w * 1.7, h * 1.65, 0.012), 0.008, 1)
            st.add(node, 'exh_in', V, F, smooth=40)


def build_mirrors(st, s, q):
    z = s['z_wb'] - s.get('mirror_dz', 0.17)
    C = shell_ctrl(s, np.array([z]), cab=np.zeros(1, bool))
    xb, yb = C[0, 9]
    yb = float(s['belt_f'](np.array([z]))[0])
    base = np.array([xb - 0.02, yb + 0.03, z])
    head = np.array([xb + 0.15, yb + 0.1, z - 0.03])
    V, F = rbox((head[0], head[1], head[2]), (0.15, 0.085, 0.085), 0.035, 1)
    st.add('Mirrors', 'paint', V, F, smooth=45, mirror=True)
    V, F = rbox((head[0], head[1], head[2] - 0.042), (0.125, 0.065, 0.004), 0.0, 0)
    st.add('Mirrors', 'dlo', V, F, smooth=30, mirror=True)
    R = frame(head - base)
    V, F = rbox((base + head) / 2 + np.array([0, -0.015, 0]), (0.025, 0.05, np.linalg.norm(head - base)), 0.008, 1, R=R)
    st.add('Mirrors', 'dlo', V, F, smooth=45, mirror=True)


def build_handles(st, s, q):
    if q < 1:
        return
    yb = float(s['belt_f'](np.array([0.0]))[0])
    zs = s.get('handles', [s['zw_r'] + s['Ra'] + 0.6])
    for z in zs:
        y = float(s['belt_f'](np.array([z]))[0]) - 0.085
        P, N = side_point(s, np.array([z]), np.array([y]))
        c = P[0] + N[0] * 0.004
        V, F = rbox(c, (0.016, 0.025, 0.15), 0.006, 2)
        st.add('Door_Handles', 'metal', V, F, smooth=45, mirror=True)


def build_panel_lines(st, s, q):
    if q < 1:
        return
    w = 0.006; lift = 0.0021
    parts = []
    belt = s['belt_f']
    # door cut lines (vertical) and bottom
    for z in s.get('door_cuts', []):
        ys = np.linspace(s['y_rk'] + 0.02, float(belt(np.array([z]))[0]) - 0.012, 14)
        P, N = side_point(s, np.full_like(ys, z), ys)
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
    dc = s.get('door_cuts', [])
    if len(dc) >= 2:
        zz = np.linspace(min(dc), max(dc), 18)
        P, N = side_point(s, zz, np.full_like(zz, s['y_rk'] + 0.025))
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
    # hood outline
    hd = s.get('hood')
    if hd:
        xh, z0 = hd
        zz = np.linspace(z0, s['z_wb'] - 0.03, 16)
        P = top_point(s, zz, np.full_like(zz, xh)); N = top_normal(s, zz, np.full_like(zz, xh))
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
        xx = np.linspace(0, xh, 10)
        P = top_point(s, np.full_like(xx, s['z_wb'] - 0.03), xx); N = top_normal(s, np.full_like(xx, s['z_wb'] - 0.03), xx)
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
    tk = s.get('trunk')
    if tk:
        xh, z1 = tk
        zz = np.linspace(s['z_rb'] + 0.03, z1, 12)
        P = top_point(s, zz, np.full_like(zz, xh)); N = top_normal(s, zz, np.full_like(zz, xh))
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
        xx = np.linspace(0, xh, 10)
        P = top_point(s, np.full_like(xx, s['z_rb'] + 0.03), xx); N = top_normal(s, np.full_like(xx, s['z_rb'] + 0.03), xx)
        parts.append(raised_strip(P, N, w, lift-.0018, .002))
    # fuel cap (circle on the rear quarter)
    if s.get('fuel'):
        zc = s['zw_r'] + s['Ra'] + 0.05 if s.get('fuel_z') is None else s['fuel_z']
        yc = float(belt(np.array([zc]))[0]) - 0.11
        t = np.linspace(0, 2 * np.pi, 20)
        zz = zc + 0.055 * np.cos(t); yy = yc + 0.055 * np.sin(t)
        P, N = side_point(s, zz, yy)
        parts.append(surf_strip(P, N, 0.004, lift))
    for V, F in parts:
        st.add('PANEL_LINES', 'gap', V, F, smooth=60, mirror=True)


def build_vents(st, s, q):
    """Louvred hood vents (on the shell top) and side gills (on the shell side)."""
    for v in s.get('vents') or []:
        x0, x1, z0, z1 = v['box']
        sk = v.get('skew', 0.0)
        nu, nv = 5, 6
        uu, vv = np.meshgrid(np.linspace(0, 1, nu), np.linspace(0, 1, nv), indexing='ij')
        xx = lerp(x0, x1, uu); zz = lerp(z0, z1, vv) + sk * uu
        P = top_point(s, zz.ravel(), xx.ravel()); N = top_normal(s, zz.ravel(), xx.ravel())
        Pi = (P - N * 0.0 + N * 0.002).reshape(nu, nv, 3)
        mat = np.full((nu - 1, nv - 1), 'grille', object)
        add_grid(st, Pi[:, ::-1] if True else Pi, mat, lambda m: 'Body', smooth=60, mirror=True, sym=False)
        # raised paint surround (frame) + louvres
        ring_uv = [(0, 0), (1, 0), (1, 1), (0, 1), (0, 0)]
        pts = []
        for a in range(4):
            (u0, v0), (u1, v1) = ring_uv[a], ring_uv[a + 1]
            for t in np.linspace(0, 1, 6)[:-1]:
                pts.append((lerp(u0, u1, t), lerp(v0, v1, t)))
        pts.append(pts[0])
        pts = np.array(pts)
        xs = lerp(x0, x1, pts[:, 0]); zs = lerp(z0, z1, pts[:, 1]) + sk * pts[:, 0]
        P = top_point(s, zs, xs); N = top_normal(s, zs, xs)
        V, F = raised_strip(P, N, 0.012, 0.0, 0.006)
        st.add('Body', v.get('frame', 'paint'), V, F, smooth=50, mirror=True)
        nl = v.get('louvres', 4)
        for k in range(nl):
            vt = (k + 0.6) / (nl + 0.2)
            xs = np.linspace(x0 + 0.01, x1 - 0.01, 6); zs = np.full_like(xs, lerp(z0, z1, vt)) + sk * (xs - x0) / max(x1 - x0, 1e-6)
            P = top_point(s, zs, xs); N = top_normal(s, zs, xs)
            V, F = raised_strip(P, N, 0.008, 0.0, 0.005)
            st.add('Body', 'trim', V, F, smooth=50, mirror=True)
    for g in s.get('gills') or []:
        z0, z1, y0, y1 = g['box']
        nsl = g.get('n', 3)
        # dark recess panel
        zz, yy = np.meshgrid(np.linspace(z0, z1, 5), np.linspace(y0, y1, 5), indexing='ij')
        sl = g.get('slant', 0.0)
        zz = zz + sl * (yy - y0) / max(y1 - y0, 1e-6)
        P, N = side_point(s, zz.ravel(), yy.ravel())
        P = (P + N * 0.002).reshape(5, 5, 3)
        add_grid(st, P[:, ::-1] if False else P, np.full((4, 4), 'grille', object), lambda m: 'Body', smooth=60, mirror=True, sym=False)
        # frame and vertical slats
        ring = [(z0, y0), (z1, y0), (z1 + sl, y1), (z0 + sl, y1), (z0, y0)]
        pts = []
        for a in range(4):
            (za, ya_), (zb, yb_) = ring[a], ring[a + 1]
            for t in np.linspace(0, 1, 5)[:-1]:
                pts.append((lerp(za, zb, t), lerp(ya_, yb_, t)))
        pts.append(pts[0]); pts = np.array(pts)
        P, N = side_point(s, pts[:, 0], pts[:, 1])
        V, F = raised_strip(P, N, 0.010, 0.0, 0.005)
        st.add('Body', g.get('frame', 'paint'), V, F, smooth=50, mirror=True)
        for k in range(nsl):
            t = (k + 1) / (nsl + 1)
            yy = np.linspace(y0 + 0.01, y1 - 0.01, 5); zz = lerp(z0, z1, t) + sl * (yy - y0) / max(y1 - y0, 1e-6)
            P, N = side_point(s, zz, yy)
            V, F = raised_strip(P, N, 0.009, 0.0, 0.006)
            st.add('Body', g.get('slat', 'paint'), V, F, smooth=50, mirror=True)


def build_overfenders(st, s, q):
    if not s.get('overfender'):
        return
    for zw in (s['zw_f'], s['zw_r']):
        ang = np.linspace(-0.02, np.pi + 0.02, 22 if q >= 1 else 10)
        zz = zw + s['Ra'] * np.cos(ang)
        ya = arch_y(s, zz)
        ya = np.where(ya < 0, s['wy'], ya)
        zz2 = np.concatenate([[zz[0]], zz, [zz[-1]]]); yy2 = np.concatenate([[s['y_rk']], ya, [s['y_rk']]])
        # sample the arch edge on the shell (x at height y), then extrude outward
        x = side_x(s, zz2, yy2 + 0.004, upper=True)
        rings = []
        for k in range(len(zz2)):
            c = np.array([x[k], yy2[k], zz2[k]])
            # radial (in side view) outward direction from the wheel centre
            rdir = np.array([0, yy2[k] - s['wy'], zz2[k] - zw]); rdir = unit(rdir) if np.linalg.norm(rdir) > 1e-6 else np.array([0, 1, 0])
            o = s.get('of_out', 0.022); h = s.get('of_w', 0.06)
            rings.append([c + np.array([-0.005, 0, 0]) - rdir * 0.004,
                          c + np.array([o, 0, 0]) - rdir * 0.004,
                          c + np.array([o * 0.7, 0, 0]) + rdir * h * 0.6,
                          c + np.array([-0.004, 0, 0]) + rdir * h])
        rings = np.array(rings)
        V, F = loft_rings(rings, closed=True, cap=True)
        st.add('Body', s.get('of_mat', 'paint'), V, F, smooth=40, mirror=True)
        if s.get('rivets') and q >= 1:
            for k in range(2, len(zz2) - 2, 4):
                c = rings[k, 2] + (rings[k, 1] - rings[k, 2]) * 0.3
                V, F = cyl(c - np.array([0.002, 0, 0]), c + np.array([0.006, 0, 0]), 0.006, 0.004, seg=6, cap0=False)
                st.add('Body', 'metal', V, F, smooth=60, mirror=True)


def build_wing(st, s, q):
    w = s.get('wing')
    if not w:
        return
    span, chord, y, z = w['span'], w['chord'], w['y'], w['z']
    th = w.get('th', 0.12)
    aoa = math.radians(w.get('aoa', 8))
    # airfoil (chord along -z from the leading edge)
    t = np.linspace(0, 1, 9 if q >= 1 else 5)
    yt = 5 * th * (0.2969 * np.sqrt(t) - 0.126 * t - 0.3516 * t ** 2 + 0.2843 * t ** 3 - 0.1036 * t ** 4)
    camber = 0.05 * np.sin(np.pi * t)
    up = np.stack([t, camber + yt], 1); lo = np.stack([t, camber - yt], 1)
    prof = np.concatenate([up, lo[::-1][1:-1]], 0) * chord
    ca, sa = math.cos(aoa), math.sin(aoa)
    xs = np.linspace(-span / 2, span / 2, 9 if q >= 1 else 3)
    rings = []
    for x in xs:
        sweep = w.get('sweep', 0.0) * (abs(x) / (span / 2)) ** 2
        dip = w.get('dip', 0.0) * (abs(x) / (span / 2)) ** 2
        ring = []
        for (u, v) in prof:
            zz = z - (u * ca + v * sa) - sweep
            yy = y + (v * ca - u * sa) + dip
            ring.append((x, yy, zz))
        rings.append(ring)
    rings = np.array(rings)
    V, F = loft_rings(rings, closed=True, cap=True)
    st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=35)
    # endplates
    for sg in (-1, 1):
        x = sg * span / 2
        zc = z - chord * 0.45 - w.get('sweep', 0.0); yc = y + w.get('dip', 0.0) - 0.01
        V, F = rbox((x + sg * 0.006, yc, zc), (0.01, w.get('ep_h', 0.16), chord * 1.25), 0.004, 1)
        st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=40)
    # uprights
    up_x = w.get('up_x', span * 0.3)
    base_y = w.get('base_y'); base_z = w.get('base_z', z - chord * 0.4)
    if base_y is None:
        base_y = float(top_point(s, np.array([base_z]), np.array([up_x]))[0, 1])
    for sg in (-1, 1):
        if w.get('swan'):
            p0 = np.array([sg * up_x, base_y - 0.01, base_z]); p1 = np.array([sg * up_x, y + 0.04, z - chord * 0.35])
        else:
            p0 = np.array([sg * up_x, base_y - 0.01, base_z]); p1 = np.array([sg * up_x, y - 0.01, z - chord * 0.5])
        R = frame(p1 - p0, up=(1, 0, 0))
        V, F = rbox((p0 + p1) / 2, (0.012, chord * 0.45, np.linalg.norm(p1 - p0)), 0.004, 1, R=frame(p1 - p0, up=(0, 0, 1)) if False else R)
        st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=40)


def build_ducktail(st, s, q):
    d = s.get('ducktail')
    if not d:
        return
    xh, h, ln = d
    zr = s['z_rr'] + 0.02
    xs = np.linspace(0, xh, 8)
    P = top_point(s, np.full_like(xs, zr), xs)
    rings = []
    for p in P:
        rings.append([p + np.array([0, -0.01, 0.06]), p + np.array([0, 0.004, 0.05]), p + np.array([0, h, -ln]), p + np.array([0, h - 0.012, -ln - 0.004]), p + np.array([0, -0.01, -0.01])])
    rings = np.array(rings)
    V, F = loft_rings(rings, closed=True, cap=True)
    st.add('CARBON_COMPONENTS', 'carbon', V, F, smooth=40, mirror=True)


def roof_point(s, z, x):
    z = np.atleast_1d(np.asarray(z, float)); x = np.atleast_1d(np.asarray(x, float))
    ns = 30
    ss = np.linspace(2.0, 4.0, ns)
    P, _ = gh_eval(s, np.repeat(z, ns), np.tile(ss, len(z)))
    P = P.reshape(len(z), ns, 2)
    y = np.array([np.interp(x[i], P[i, ::-1, 0], P[i, ::-1, 1]) for i in range(len(z))])
    return np.stack([x, y, z], 1)


def build_stripes(st, s, q):
    sp = s.get('stripes')
    if not sp:
        return
    x0, x1 = sp
    xc = (x0 + x1) / 2; w = x1 - x0
    lift = 0.0018
    fp, rp = s['_fp'], s['_rp']
    segs = []
    # front patch (hood nose), shell hood, greenhouse (ws+roof+rear glass excluded: roof only), deck, rear patch top
    yle = s.get('stripe_le', None)
    y_hi = float(fp.y_hi(xc))
    ylo = yle if yle is not None else y_hi - 0.12
    P, N = fp.curve([(xc, ylo), (xc, y_hi - 0.002)], lift, 0.03)
    segs.append((P, N))
    zz = np.linspace(s['z_ff'], s['z_wb'] - 0.01, 10)
    P = top_point(s, zz, np.full_like(zz, xc)); N = top_normal(s, zz, np.full_like(zz, xc))
    segs.append((P + N * lift, N))
    if not s['roadster']:
        zz = np.linspace(s['z_wt'] - 0.01, s['z_rt'] + 0.01, 10)
        P = roof_point(s, zz, np.full_like(zz, xc))
        e = 0.005
        Pz = roof_point(s, zz + e, np.full_like(zz, xc)); Px = roof_point(s, zz, np.full_like(zz, xc + e))
        N = unit(np.cross(Px - P, Pz - P)); N[N[:, 1] < 0] *= -1
        segs.append((P + N * lift, N))
    zz = np.linspace((s['z_cab_r'] if s['roadster'] else s['z_rb']) - 0.01, s['z_rr'], 8)
    P = top_point(s, zz, np.full_like(zz, xc)); N = top_normal(s, zz, np.full_like(zz, xc))
    segs.append((P + N * lift, N))
    yh = float(rp.y_hi(xc))
    P, N = rp.curve([(xc, yh - 0.002), (xc, yh - s.get('stripe_rear', 0.1))], lift, 0.03)
    segs.append((P, N))
    for P, N in segs:
        V, F = surf_strip(P, N, w, 0.0)
        st.add('Body', 'stripe_paint', V, F, smooth=60, mirror=True)


def build_interior(st, s, q):
    zwb = s['z_wb']
    xb = float(s['belt_f'](np.array([zwb]))[0])
    yb = float(s['belt_f'](np.array([zwb - 0.3]))[0])
    hw = float(shell_ctrl(s, np.array([zwb - 0.3]))[0, 9, 0]) - 0.1
    # dash
    V, F = rbox((0, yb - 0.08, zwb - 0.25), (2 * hw, 0.16, 0.42), 0.04, 1)
    st.add('Body', 'interior', V, F, smooth=45)
    if q > 1:
        # Dashboard binnacle, recessed console and three-spoke steering wheel
        x, y, z = 0.355, yb - 0.117, zwb - 0.54
        for pos, size, mat in [
            ((x,yb,zwb-0.29),(.36,.085,.21),'interior'),
            ((0,yb-.118,zwb-.47),(.246,.136,.02),'dlo'),
            ((0,yb-.335,zwb-.68),(.194,.162,.69),'interior'),
            ((0,yb-.226,zwb-.59),(.075,.076,.068),'trim')]:
            V,F = rbox(pos,size,.009,2)
            st.add('Body',mat,V,F,smooth=55)
        a,b = np.meshgrid(np.linspace(0,2*np.pi,49),np.linspace(0,2*np.pi,13))
        radius = .151 + .016*np.cos(b)
        P=np.stack([x+radius*np.cos(a),y+radius*np.sin(a),z+.016*np.sin(b)],axis=-1)
        V=P.reshape(-1,3)
        F=np.vstack(grid_faces(*P.shape[:2]))[:,::-1]
        st.add('Body','interior',V,F,smooth=70)
        for angle in (0,np.pi,1.5*np.pi):
            V,F=cyl((x,y,z),(x+.15*np.cos(angle),y+.15*np.sin(angle),z),.028,.014,up=(0,0,1))
            st.add('Body','trim',V,F,smooth=45)
        V,F=cyl((x,y,z-.032),(x,y,zwb-.34),.05,.03,seg=32)
        st.add('Body','interior',V,F,smooth=45)
    # floor tub
    zb = s['z_cab_r'] if s['roadster'] else s['z_rb']
    V, F = rbox((0, s['floor'] + 0.12, (zwb + zb) / 2), (2 * hw, 0.05, zwb - zb), 0.0, 0)
    st.add('Body', 'interior', V, F, smooth=45)
    # rear bulkhead / parcel shelf
    V, F = rbox((0, yb - 0.2, zb + 0.08), (2 * hw, 0.45, 0.06), 0.0, 0)
    st.add('Body', 'interior', V, F, smooth=45)
    # side door cards
    for sg in (1,):
        V, F = rbox((hw - 0.01, yb - 0.25, (zwb + zb) / 2), (0.04, 0.45, zwb - zb - 0.1), 0.0, 0)
        st.add('Body', 'interior', V, F, smooth=45, mirror=True)


def build_roadster_bits(st, s, q):
    if not s['roadster']:
        return
    zb = s['z_cab_r']
    # roll hoops / headrest fairings behind the seats
    for x in (0.36,):
        y = float(s['top_f'](np.array([zb - 0.1]))[0])
        V, F = rbox((x, y + 0.1, zb - 0.12), (0.26, 0.24, 0.32), 0.1, 2)
        st.add('Body', 'paint', V, F, smooth=50, mirror=True)


def build_roof_extras(st, s, q):
    if s.get('roof_rails') and not s['roadster'] and q >= 1:
        zs = np.linspace(s['z_wt'] - 0.05, s['z_rt'] + 0.05, 10)
        x = s['rx_f'](zs) - 0.06
        y = s['roof_f'](zs) - s['roof_crown'] * 0.6 + 0.03
        rings = []
        for k in range(len(zs)):
            c = np.array([x[k], y[k], zs[k]])
            rings.append([c + np.array([-0.012, -0.03, 0]), c + np.array([0.012, -0.03, 0]), c + np.array([0.012, 0.012, 0]), c + np.array([-0.012, 0.012, 0])])
        V, F = loft_rings(np.array(rings), closed=True, cap=True)
        st.add('Body', 'trim', V, F, smooth=40, mirror=True)
    if s.get('roof_wing') and q >= 1:
        pass
    sc = s.get('scoop')
    if sc and q >= 0.5:
        z0, z1, xw, h = sc
        zz = np.linspace(z0, z1, 8)
        rings = []
        for z in zz:
            t = (z - z0) / (z1 - z0)
            hh = h * min(1, t * 3)
            base = top_point(s, np.array([z, z]), np.array([0.0, xw]))
            yc = base[0, 1]
            rings.append([(xw, base[1, 1] - 0.01, z), (xw * 0.92, yc + hh, z), (-xw * 0.92, yc + hh, z), (-xw, base[1, 1] - 0.01, z)])
        rings = np.array(rings)
        V, F = loft_rings(rings, closed=False, cap=False)
        st.add('Body', 'paint', V, F, smooth=40)
        # opening of the scoop (front face)
        r0 = rings[-1]
        V = np.array([r0[0], r0[1], r0[2], r0[3]]); F = orient_out(V, np.array([[0, 1, 2], [0, 2, 3]]), np.array([0, 0, 1.0]))
        st.add('FRONT_GRILLE', 'grille', V, F, smooth=10)


# =============================================================================================== copy original parts
COPY_NODES = ('Driver', 'Driver_Head', 'Wheel_FL', 'Wheel_FR', 'Wheel_RL', 'Wheel_RR',
              'Caliper_FL', 'Caliper_FR', 'Caliper_RL', 'Caliper_RR')

MAT_DEFS = {
    'paint': None, 'glass': None, 'liner': None, 'trim': None, 'carbon': None, 'hl_house': None, 'tl': None,
    'drl': None, 'lens': None, 'grille': None, 'metal': None, 'exh_in': None, 'interior': None, 'gap': None,
    'dlo': None,
}
NEW_MATS = {
    'stripe_paint': {"name": "stripe_paint", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.018, 0.018, 0.02, 1.0], "metallicFactor": 0.3, "roughnessFactor": 0.16},
               "extensions": {"KHR_materials_clearcoat": {"clearcoatFactor": 1.0, "clearcoatRoughnessFactor": 0.03}}},
    'tl_trim': {"name": "tl_trim", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.16, 0.004, 0.008, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.08},
                "emissiveFactor": [0.10, 0.0, 0.004]},
    'grille': {"name": "grille", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.016, 0.016, 0.018, 1.0], "metallicFactor": 0.2, "roughnessFactor": 0.45}},
    'drl': {"name": "drl", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [1, 1, 1, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.2}, "emissiveFactor": [1.0, 0.98, 0.95]},
    'tl': {"name": "tl", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.3, 0.0, 0.01, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.12}, "emissiveFactor": [1.0, 0.04, 0.05]},
    'carbon': None,
}


def copy_mat(src, name):
    m = src.material(name)
    if m is None:
        defaults = {
            'gap': {"name": "gap", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.006, 0.006, 0.007, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.75}},
            'dlo': {"name": "dlo", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.008, 0.008, 0.009, 1.0], "metallicFactor": 0.2, "roughnessFactor": 0.12}, "extensions": {"KHR_materials_clearcoat": {"clearcoatFactor": 1.0, "clearcoatRoughnessFactor": 0.02}}},
            'carbon': {"name": "carbon", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.05, 0.05, 0.055, 1.0], "metallicFactor": 0.35, "roughnessFactor": 0.32}},
            'lens': {"name": "lens", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.75, 0.8, 0.85, 1.0], "metallicFactor": 0.9, "roughnessFactor": 0.05}},
            'hl_house': {"name": "hl_house", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.06, 0.065, 0.07, 1.0], "metallicFactor": 0.9, "roughnessFactor": 0.18}},
            'metal': {"name": "metal", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.62, 0.63, 0.66, 1.0], "metallicFactor": 1.0, "roughnessFactor": 0.22}},
            'exh_in': {"name": "exh_in", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.02, 0.02, 0.02, 1.0], "metallicFactor": 0.2, "roughnessFactor": 0.8}},
            'interior': {"name": "interior", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.012, 0.012, 0.013, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.85}},
            'liner': {"name": "liner", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.018, 0.018, 0.02, 1.0], "metallicFactor": 0.0, "roughnessFactor": 0.9}},
            'trim': {"name": "trim", "doubleSided": True, "pbrMetallicRoughness": {"baseColorFactor": [0.012, 0.012, 0.014, 1.0], "metallicFactor": 0.15, "roughnessFactor": 0.45}},
        }
        return json.loads(json.dumps(defaults[name]))
    return json.loads(json.dumps(m))


def export(s, st, path, lod):
    src = s['src']['g']
    g = GlbOut('LR carforge_isy 1.0')
    matnames = set(m for (_, m) in st.parts)
    # copied nodes' materials
    copy_prims = {}
    for nm in COPY_NODES:
        i, n = src.node(nm)
        if n is None:
            continue
        prims = src.mesh_prims(n['mesh'])
        if lod:
            prims = lod_copy(nm, prims, s)
        if not lod and nm.startswith('Wheel_'):
            prims = fleet_detail.rolling_stock(prims,sys.modules[__name__],sum(map(ord,s['id'])))
        copy_prims[nm] = prims
        for p in prims:
            matnames.add(p[0])
    texmap = {}
    for name in sorted(matnames):
        if name in NEW_MATS and NEW_MATS[name] is not None and src.material(name) is None or name in ('tl_trim', 'stripe_paint'):
            md = json.loads(json.dumps(NEW_MATS[name]))
        elif name == 'grille':
            md = json.loads(json.dumps(NEW_MATS['grille']))
        else:
            md = copy_mat(src, name)
        pbr = md.get('pbrMetallicRoughness', {})
        if 'baseColorTexture' in pbr:
            data, mime, iname = src.image_of_material(name)
            ti = g.image(iname, data, mime)
            pbr['baseColorTexture'] = {"index": ti}
        md.pop('normalTexture', None); md.pop('emissiveTexture', None)
        if name == 'paint':
            if s['id'] in NEW_CARS:
                pbr['baseColorFactor'] = NEW_CARS[s['id']][1]+[1]
            pbr.update(metallicFactor=.61,roughnessFactor=.245)
            md['extensions']={'KHR_materials_clearcoat':dict(clearcoatFactor=.91,clearcoatRoughnessFactor=.075)}
        g.material(md)
    # nodes in the original order
    order = [n for n in s['src']['names'] if not n.startswith(('Plate_', 'Emblem_'))]
    merged = st.merged()
    gl_nodes = {}
    root_children = []
    fx_nodes = [n for n in src.J['nodes'] if n.get('name') == 'FX_ExhaustTip']
    fx_i = 0
    built = set()
    lod_skip = ('PANEL_LINES', 'Door_Handles') if lod else ()
    available = set(order)
    # parts for nodes missing in the source go to Body
    for node in list(merged):
        if node not in available or node in lod_skip:
            tgt = 'Body' if node not in lod_skip else None
            if tgt:
                merged.setdefault(tgt, []).extend(merged[node])
            del merged[node]
    tris = 0
    for name in order:
        if name == 'VEHICLE_ROOT':
            continue
        if name == 'FX_ExhaustTip':
            n = fx_nodes[fx_i]; fx_i += 1
            root_children.append(g.node('FX_ExhaustTip', None, n['translation']))
            continue
        if name == 'Driver_Head':
            continue
        if name in COPY_NODES:
            i, n = src.node(name)
            prims = [(m, P, N, UV, I) for (m, P, N, UV, I) in copy_prims[name]]
            mi = g.mesh(name, [(m, P, N if N is not None else np.tile([0, 1.0, 0], (len(P), 1)), UV, I) for (m, P, N, UV, I) in prims])
            tris += sum(len(p[4]) for p in prims)
            ch = []
            if name == 'Driver':
                hi, hn = src.node('Driver_Head')
                hp = copy_prims['Driver_Head']
                hm = g.mesh('Driver_Head', [(m, P, N, UV, I) for (m, P, N, UV, I) in hp])
                tris += sum(len(p[4]) for p in hp)
                ch = [g.node('Driver_Head', hm, hn.get('translation'))]
            root_children.append(g.node(name, mi, n.get('translation'), ch))
            continue
        if name in ('Exhaust_L', 'Exhaust_R') and name not in merged:
            root_children.append(g.node(name, None))
            continue
        if name not in merged:
            if name in ('Body', 'Glass'):
                pass
            continue
        prims = []
        for mat, V, N, F in merged[name]:
            UV = None
            if mat in ('carbon', 'tire', 'grille', 'plate', 'logo'):
                UV = planar_uv(V, N, 4.0 if mat == 'carbon' else 6.0)
            prims.append((mat, V, N, UV, F))
            tris += len(F)
        mi = g.mesh(name, prims)
        root_children.append(g.node(name, mi))
    root = g.node('VEHICLE_ROOT', None, None, root_children)
    nb = g.write(path, root)
    return tris, nb


def planar_uv(V, N, scale):
    a = np.abs(N)
    ax = np.argmax(a, 1)
    U = np.zeros((len(V), 2))
    U[ax == 0] = V[ax == 0][:, [2, 1]]
    U[ax == 1] = V[ax == 1][:, [0, 2]]
    U[ax == 2] = V[ax == 2][:, [0, 1]]
    return U * scale


# ---------------------------------------------------------------------------------------------- LOD1 copies
def lod_copy(name, prims, s):
    """LOD1 versions of copied parts: wheels/driver rebuilt low-poly at identical size/placement."""
    if name.startswith('Wheel_'):
        sgn = 1.0 if name.endswith('L') else -1.0
        out = []
        r = s['rw']; w = s['tw']
        P = np.vstack([p[1] for p in prims if p[0] == 'tire'])
        xmin, xmax = P[:, 0].min(), P[:, 0].max()
        seg = 14
        ang = np.linspace(0, 2 * np.pi, seg, endpoint=False)
        prof = [(r * 0.78, xmin + 0.01), (r * 0.97, xmin), (r, xmin + 0.03), (r, xmax - 0.03), (r * 0.97, xmax), (r * 0.78, xmax - 0.01)]
        rings = np.array([[(x, rr * math.cos(a), rr * math.sin(a)) for a in ang] for rr, x in prof])
        V, F = loft_rings(rings, closed=True)
        Vt, Ft = V, F
        Nt = autosmooth(Vt, Ft, 50)
        uv = np.stack([np.arctan2(Nt[0][:, 2], Nt[0][:, 1]) / (2 * np.pi) + 0.5, (Nt[0][:, 0] - xmin) / max(xmax - xmin, 1e-6)], 1)
        out.append(('tire', Nt[0], Nt[2], uv, Nt[1]))
        # rim face: disc with 5 spokes
        rim = [p for p in prims if p[0] == 'rim'][0][1]
        rr = float(np.abs(rim[:, 1]).max())
        xf = rim[:, 0].max() if sgn > 0 else rim[:, 0].min()
        xb = rim[:, 0].min() if sgn > 0 else rim[:, 0].max()
        ring = np.array([[(x, rr * math.cos(a), rr * math.sin(a)) for a in ang] for x in (xb, xf - sgn * 0.01)])
        V, F = loft_rings(ring, closed=True)
        V2, F2, N2 = autosmooth(V, F, 50)
        out.append(('rim', V2, N2, None, F2))
        # spokes
        sp = []
        for k in range(5):
            a = k * 2 * np.pi / 5
            d = np.array([0, math.cos(a), math.sin(a)])
            c = np.array([xf - sgn * 0.02, 0, 0]) + d * rr * 0.5
            R = frame(d, up=(1, 0, 0))
            sp.append(rbox(c, (0.03, 0.05, rr * 0.95), 0.0, 0, R=R))
        sp.append(rbox((xf - sgn * 0.025, 0, 0), (0.03, rr * 0.35, rr * 0.35), 0.0, 0))
        V, F = merge(sp)
        V2, F2, N2 = autosmooth(V, F, 40)
        out.append(('rim', V2, N2, None, F2))
        # dark disc behind (rotor stand-in)
        rot = [p for p in prims if p[0] == 'rotor']
        if rot:
            Pr = rot[0][1]
            rr2 = float(np.abs(Pr[:, 1]).max()); xr = float(Pr[:, 0].mean())
            V, F = cyl((xr - 0.01, 0, 0), (xr + 0.01, 0, 0), rr2, seg=12, up=(0, 1, 0))
            V2, F2, N2 = autosmooth(V, F, 50)
            out.append(('rotor', V2, N2, None, F2))
        return out
    if name == 'Driver':
        out = []
        seat = np.vstack([p[1] for p in prims if p[0] == 'seat'])
        suit = np.vstack([p[1] for p in prims if p[0] == 'suit'])
        for sg in (1, -1):
            x = 0.36 * sg
            sel = (seat[:, 0] * sg > 0.05)
            S = seat[sel]
            lo, hi = S.min(0), S.max(0)
            V, F = rbox(((lo[0] + hi[0]) / 2, lo[1] + 0.06, (lo[2] + hi[2]) / 2 + 0.05), (hi[0] - lo[0], 0.12, hi[2] - lo[2] - 0.1), 0.0, 0)
            V2, F2, N2 = autosmooth(V, F, 40); out.append(('seat', V2, N2, None, F2))
            V, F = rbox(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2 + 0.05, lo[2] + 0.06), (hi[0] - lo[0], hi[1] - lo[1] - 0.1, 0.12), 0.0, 0)
            V2, F2, N2 = autosmooth(V, F, 40); out.append(('seat', V2, N2, None, F2))
        lo, hi = suit.min(0), suit.max(0)
        V, F = rbox(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, (lo[2] + hi[2]) / 2), (hi[0] - lo[0] - 0.05, hi[1] - lo[1], hi[2] - lo[2]), 0.05, 1)
        V2, F2, N2 = autosmooth(V, F, 50); out.append(('suit', V2, N2, None, F2))
        return out
    if name == 'Driver_Head':
        out = []
        hel = np.vstack([p[1] for p in prims if p[0] == 'helmet'])
        lo, hi = hel.min(0), hel.max(0)
        c = (lo + hi) / 2; r = (hi - lo) / 2
        nu, nv = 10, 7
        th = np.linspace(0, np.pi, nv); ph = np.linspace(0, 2 * np.pi, nu, endpoint=False)
        rings = np.array([[(c[0] + r[0] * math.sin(t) * math.cos(p), c[1] + r[1] * math.cos(t), c[2] + r[2] * math.sin(t) * math.sin(p)) for p in ph] for t in th[1:-1]])
        V, F = loft_rings(rings, closed=True, cap=True)
        V2, F2, N2 = autosmooth(V, F, 80); out.append(('helmet', V2, N2, None, F2))
        vis = [p for p in prims if p[0] == 'visor']
        if vis:
            Pv = vis[0][1]; lo, hi = Pv.min(0), Pv.max(0)
            V, F = rbox(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] - 0.02), (hi[0] - lo[0], hi[1] - lo[1], 0.04), 0.0, 0)
            V2, F2, N2 = autosmooth(V, F, 40); out.append(('visor', V2, N2, None, F2))
        return out
    return prims


# =============================================================================================== build
LAT = 1.3


def copied_tris(s, lod):
    if lod:
        return 4 * 300 + 4 * 84 + 400
    g = s['src']['g']; t = 0
    for nm in COPY_NODES:
        i, n = g.node(nm)
        if n is not None:
            t += sum(len(p[4]) for p in g.mesh_prims(n['mesh']))
    return t


def head_clearance(s):
    hn = s['src']['g'].node('Driver_Head')[1]
    hp = s['src']['g'].mesh_prims(hn['mesh'])
    import numpy as _n
    Ph = _n.vstack([p[1] for p in hp]) + _n.array(hn['translation'])
    # Driver node has no translation in the originals; head top in car space
    top = Ph[:, 1].max(); zc = Ph[:, 2].mean(); xs = (Ph[:, 0].min(), Ph[:, 0].max())
    zz = _n.array([Ph[:, 2].min(), zc, Ph[:, 2].max()])
    worst = 9.0
    for x in (abs(xs[0]), abs(xs[1]), abs(Ph[:, 0].mean())):
        y = roof_point(s, zz, _n.full(3, x))[:, 1] - 0.012      # headliner is 12 mm inside
        worst = min(worst, float((y - top).min()))
    return worst


def build_car(cid, lod=False):
    s = make_spec(cid)
    if not s['roadster']:
        for _ in range(4):
            c = head_clearance(s)
            if c >= 0.025:
                break
            lift = 0.025 - c + 0.003
            zwb, zwt, zrt, zrb = s['z_wb'], s['z_wt'], s['z_rt'], s['z_rb']
            def w(z):
                return float(np.clip((zwb - z) / max(zwb - zwt, 1e-6), 0, 1) * np.clip((z - zrb) / max(zrt - zrb, 1e-6), 0, 1))
            s['roof'] = [(z, y + lift * w(z)) for z, y in s['roof']]
            s['roof_f'] = kf(s['roof'])
        s['_clear'] = head_clearance(s)
    q = .50 if lod else 2.04
    st = Store()
    build_shell(st, s, q)
    build_greenhouse(st, s, q)
    build_front(st, s, q)
    build_rear(st, s, q)
    lights(st, s, q)
    build_splitter(st, s, q)
    build_skirts(st, s, q)
    build_diffuser(st, s, q)
    build_exhaust(st, s, q)
    build_mirrors(st, s, q)
    build_handles(st, s, q)
    build_panel_lines(st, s, q)
    if q >= 1:
        build_vents(st, s, q)
    build_overfenders(st, s, q)
    build_wing(st, s, q)
    build_ducktail(st, s, q)
    build_interior(st, s, q)
    if not lod: fleet_detail.chassis(st,s,sys.modules[__name__])
    build_roadster_bits(st, s, q)
    build_roof_extras(st, s, q)
    build_stripes(st, s, q)
    return s, st


LIMIT = {False: 99000, True: 15000}


def write_car(cid):
    res = {}
    global LAT
    for lod in (False, True):
        LAT = 1.3 if lod else 0.94
        for attempt in range(6):
            s, st = build_car(cid, lod)
            est = st.tris() + copied_tris(s, lod)
            if est <= LIMIT[lod]:
                break
            LAT *= 1.15
        path = os.path.join(CARS, cid + ('_v2_lod1' if lod else '_v2') + '.bytes')
        s, st = s, st
        path = os.path.join(CARS, cid + ('_v2_lod1' if lod else '_v2') + '.bytes')
        tris, nb = export(s, st, path, lod)
        res['lod1' if lod else 'lod0'] = (tris, nb, path)
        print('  clearance %.3f m' % s.get('_clear', 9)) if not lod else None
        print('  %-12s %s %6d tris  %7.1f KB  -> %s' % (cid, 'LOD1' if lod else 'LOD0', tris, nb / 1024, os.path.basename(path)))
    return res


# =============================================================================================== car parameter sets
from carforge_isy_specs import CARSPEC  # noqa: E402


def main():
    args = sys.argv[1:]
    cmd = args[0] if args else 'all'
    ids = args[1:] or (ORDER+list(NEW_CARS))
    os.makedirs(OUT_IMG, exist_ok=True)
    if cmd in ('build', 'all'):
        for cid in ids:
            t = time.time()
            write_car(cid)
            print('  built %s in %.1fs' % (cid, time.time() - t))
    if cmd in ('render', 'all', 'rnew', 'rold'):
        import isy_render as R
        for cid in ids:
            if cmd != 'rold':
                R.render_sheet(os.path.join(CARS, cid + ('_v2.bytes' if os.path.exists(os.path.join(CARS, cid + '_v2.bytes')) else '.bytes')), os.path.join(OUT_IMG, cid + '_yeni.png'), cid + '  (yeni)')
            if cmd in ('render', 'all', 'rold'):
                R.render_sheet(os.path.join(CARS, cid + '.bytes'), os.path.join(OUT_IMG, cid + '_mevcut.png'), cid + '  (mevcut)')
            print('  rendered', cid)
    if cmd in ('sheet', 'all'):
        contact_sheet()


def contact_sheet():
    from PIL import ImageDraw
    ims = []
    for cid in ORDER:
        a = os.path.join(OUT_IMG, cid + '_mevcut.png'); b = os.path.join(OUT_IMG, cid + '_yeni.png')
        if os.path.exists(a) and os.path.exists(b):
            ims.append((cid, Image.open(a).crop((0, 0, 1600, 540)).resize((560, 189), Image.LANCZOS),
                        Image.open(b).crop((0, 0, 1600, 540)).resize((560, 189), Image.LANCZOS)))
    cols = 2
    rows = int(math.ceil(len(ims) / cols))
    W = cols * 1140 + 20; H = rows * 215 + 50
    o = Image.new('RGB', (W, H), (12, 12, 14))
    d = ImageDraw.Draw(o)
    d.text((14, 14), 'LR carforge_isy  -  sol: mevcut   sag: yeni (v2)', fill=(220, 220, 225))
    for k, (cid, a, b) in enumerate(ims):
        r, c = divmod(k, cols)
        x = 10 + c * 1140; y = 44 + r * 215
        o.paste(a, (x, y + 18)); o.paste(b, (x + 570, y + 18))
        d.text((x + 2, y + 2), cid, fill=(235, 235, 240))
    o.save(os.path.join(OUT_IMG, 'tumu.png'))


if __name__ == '__main__':
    main()
