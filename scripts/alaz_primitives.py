import math
import numpy as np

def unit(v, eps=1e-12):
    n = np.linalg.norm(v, axis=-1, keepdims=True)
    return v / np.maximum(n, eps)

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
