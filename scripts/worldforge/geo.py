#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - worldforge mesh builder (Unity coordinates: x right, y up, z race direction).

MeshBuilder collects triangles per material. Every primitive gets proper UVs: either mapped into an atlas cell
(uv rect in glTF convention, v = 0 at the top of the image) or tiled world UVs for the road materials.
"""
import math
import numpy as np


class MeshBuilder:
    def __init__(self):
        self.parts = {}   # mat -> [P list, N list, U list, T list, count]

    def _p(self, mat):
        if mat not in self.parts:
            self.parts[mat] = [[], [], [], [], 0]
        return self.parts[mat]

    def add(self, mat, P, N, U, T):
        p = self._p(mat)
        P = np.asarray(P, np.float32); N = np.asarray(N, np.float32); U = np.asarray(U, np.float32)
        T = np.asarray(T, np.int64).reshape(-1, 3)
        p[0].append(P); p[1].append(N); p[2].append(U); p[3].append(T + p[4]); p[4] += len(P)

    def merge(self, other, off=(0, 0, 0), rot_y180=False, mirror_x=False):
        for mat, (P, N, U, T, c) in other.parts.items():
            if not P:
                continue
            Pa = np.concatenate(P).copy(); Na = np.concatenate(N).copy(); Ua = np.concatenate(U); Ta = np.concatenate(T).copy()
            if rot_y180:
                Pa[:, 0] *= -1; Pa[:, 2] *= -1; Na[:, 0] *= -1; Na[:, 2] *= -1
            if mirror_x:
                Pa[:, 0] *= -1; Na[:, 0] *= -1; Ta = Ta[:, [0, 2, 1]]
            self.add(mat, Pa + np.asarray(off, np.float32), Na, Ua, Ta)

    def arrays(self):
        out = {}
        for mat, (P, N, U, T, c) in self.parts.items():
            if P:
                out[mat] = (np.concatenate(P), np.concatenate(N), np.concatenate(U), np.concatenate(T))
        return out

    def tris(self):
        return sum(sum(len(t) for t in p[3]) for p in self.parts.values())

    # ------------------------------------------------------------------ primitives
    def quad(self, mat, o, eu, ev, uv=(0, 0, 1, 1), n=None):
        """Parallelogram o, o+eu, o+eu+ev, o+ev. uv rect (u0, v0, u1, v1): (u0,v1) at o, v grows downward in the
        image so the quad's 'up' (ev) maps to v0."""
        o = np.asarray(o, np.float32); eu = np.asarray(eu, np.float32); ev = np.asarray(ev, np.float32)
        if n is None:
            n = np.cross(eu, ev); n = n / (np.linalg.norm(n) + 1e-12)
        P = [o, o + eu, o + eu + ev, o + ev]
        u0, v0, u1, v1 = uv
        U = [(u0, v1), (u1, v1), (u1, v0), (u0, v0)]
        self.add(mat, P, [n] * 4, U, [[0, 1, 2], [0, 2, 3]])

    def box(self, mat, c, s, uv=(0, 0, 1, 1), faces='xyzXYZ', uvs=None):
        """Axis box centre c, size s. Faces: X=+x, x=-x, Y=+y (top), y=-y, Z=+z, z=-z. uvs: dict face->uv rect."""
        c = np.asarray(c, np.float32); h = np.asarray(s, np.float32) / 2
        F = {
            'X': (c + [h[0], -h[1], h[2]], [0, 0, -2 * h[2]], [0, 2 * h[1], 0]),
            'x': (c + [-h[0], -h[1], -h[2]], [0, 0, 2 * h[2]], [0, 2 * h[1], 0]),
            'Z': (c + [-h[0], -h[1], h[2]], [2 * h[0], 0, 0], [0, 2 * h[1], 0]),
            'z': (c + [h[0], -h[1], -h[2]], [-2 * h[0], 0, 0], [0, 2 * h[1], 0]),
            'Y': (c + [-h[0], h[1], h[2]], [2 * h[0], 0, 0], [0, 0, -2 * h[2]]),
            'y': (c + [-h[0], -h[1], -h[2]], [2 * h[0], 0, 0], [0, 0, 2 * h[2]]),
        }
        for f in faces:
            o, eu, ev = F[f]
            r = uvs.get(f, uv) if uvs else uv
            self.quad(mat, o, eu, ev, r)

    def cyl(self, mat, base, r0, r1, h, seg=8, uv=(0, 0, 1, 1), cap=True, axis='y', ang0=0.0):
        """Tapered cylinder along +y (or other axis) from base. UV: u around, v along height."""
        base = np.asarray(base, np.float32)
        a = np.linspace(0, 2 * math.pi, seg + 1) + ang0
        u0, v0, u1, v1 = uv
        P = []; N = []; U = []
        for i, t in enumerate(a):
            ca, sa = math.cos(t), math.sin(t)
            for (r, y, vv) in ((r0, 0.0, v1), (r1, h, v0)):
                P.append([ca * r, y, sa * r]); N.append([ca, (r0 - r1) / max(h, 1e-6), sa]); U.append([u0 + (u1 - u0) * i / seg, vv])
        T = []
        for i in range(seg):
            a0, a1, b0, b1 = 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 3
            T += [[a0, b0, b1], [a0, b1, a1]]
        P = np.array(P, np.float32); N = np.array(N, np.float32)
        if cap and r1 > 0:
            k = len(P)
            P = np.vstack([P, [[0, h, 0]]]); N = np.vstack([N, [[0, 1, 0]]]); U.append([(u0 + u1) / 2, v0])
            for i in range(seg):
                T.append([k, 2 * i + 3, 2 * i + 1])
        P, N = _axis(P, N, axis)
        self.add(mat, P + base, N, U, T)

    def sphere(self, mat, c, r, seg=8, rings=5, uv=(0, 0, 1, 1), squash=1.0, hemi=False):
        c = np.asarray(c, np.float32)
        u0, v0, u1, v1 = uv
        P = []; N = []; U = []
        rr = rings
        th_max = math.pi / 2 if hemi else math.pi
        for j in range(rr + 1):
            th = th_max * j / rr
            for i in range(seg + 1):
                ph = 2 * math.pi * i / seg
                n = [math.sin(th) * math.cos(ph), math.cos(th), math.sin(th) * math.sin(ph)]
                P.append([n[0] * r, n[1] * r * squash, n[2] * r]); N.append(n)
                U.append([u0 + (u1 - u0) * i / seg, v0 + (v1 - v0) * j / rr])
        T = []
        for j in range(rr):
            for i in range(seg):
                a = j * (seg + 1) + i; b = a + seg + 1
                T += [[a, b, b + 1], [a, b + 1, a + 1]]
        self.add(mat, np.array(P) + c, N, U, T)

    def extrude(self, mat, profile, z0, z1, uv=(0, 0, 1, 1), x_sign=1.0):
        """Extrude a 2D (x, y) polyline profile along z (cornices, barriers, curbs). UV u along z (per metre / 4),
        v along the profile."""
        prof = np.asarray(profile, np.float32)
        prof = prof * [x_sign, 1]
        L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(prof, axis=0), axis=1))])
        L = L / max(L[-1], 1e-6)
        u0, v0, u1, v1 = uv
        P = []; N = []; U = []
        for i in range(len(prof) - 1):
            a, b = prof[i], prof[i + 1]
            d = b - a; n = np.array([d[1], -d[0], 0.0]) * x_sign
            n /= np.linalg.norm(n) + 1e-9
            k = len(P)
            for (p, l) in ((a, L[i]), (b, L[i + 1])):
                for z, uu in ((z0, u0), (z1, u1)):
                    P.append([p[0], p[1], z]); N.append(n); U.append([uu, v1 - (v1 - v0) * l])
        T = []
        for i in range(len(prof) - 1):
            k = 4 * i
            T += [[k, k + 1, k + 3], [k, k + 3, k + 2]]
        self.add(mat, P, N, U, T)

    def grid_rect(self, mat, o, eu_dir, ev_dir, s0, s1, t0, t1, cell, cell_w, cell_h, n=None, phase=(0.0, 0.0)):
        """Rectangle [s0,s1] x [t0,t1] on a plane (origin o, unit axes eu_dir, ev_dir) textured with a tiling atlas
        cell of physical size cell_w x cell_h metres: split on the cell grid so every piece maps inside the cell."""
        if s1 - s0 < 1e-4 or t1 - t0 < 1e-4:
            return
        o = np.asarray(o, np.float32); eu = np.asarray(eu_dir, np.float32); ev = np.asarray(ev_dir, np.float32)
        u0, v0, u1, v1 = cell
        ps, pt = phase
        sb = [s0] + [k * cell_w - ps for k in range(int(math.floor((s0 + ps) / cell_w)) + 1, int(math.ceil((s1 + ps) / cell_w)))] + [s1]
        tb = [t0] + [k * cell_h - pt for k in range(int(math.floor((t0 + pt) / cell_h)) + 1, int(math.ceil((t1 + pt) / cell_h)))] + [t1]
        for i in range(len(sb) - 1):
            a, b = sb[i], sb[i + 1]
            if b - a < 1e-4:
                continue
            ka = math.floor((a + ps) / cell_w + 1e-6)
            fa = (a + ps) / cell_w - ka; fb = (b + ps) / cell_w - ka
            for j in range(len(tb) - 1):
                c, d = tb[j], tb[j + 1]
                if d - c < 1e-4:
                    continue
                kc = math.floor((c + pt) / cell_h + 1e-6)
                fc = (c + pt) / cell_h - kc; fd = (d + pt) / cell_h - kc
                r = (u0 + (u1 - u0) * fa, v1 - (v1 - v0) * fd, u0 + (u1 - u0) * fb, v1 - (v1 - v0) * fc)
                self.quad(mat, o + eu * a + ev * c, eu * (b - a), ev * (d - c), r, n)


def _axis(P, N, axis):
    if axis == 'y':
        return P, N
    if axis == 'x':
        R = np.array([[0, 1, 0], [-1, 0, 0], [0, 0, 1]], np.float32)   # y -> x
    elif axis == '-x':
        R = np.array([[0, -1, 0], [1, 0, 0], [0, 0, 1]], np.float32)
    elif axis == 'z':
        R = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], np.float32).T
    else:
        R = np.eye(3, dtype=np.float32)
    return P @ R.T, N @ R.T


def rot_y(B, ang, pivot=(0, 0, 0)):
    """Rotate a MeshBuilder's content about the y axis (radians) - returns new builder."""
    out = MeshBuilder()
    c, s = math.cos(ang), math.sin(ang)
    R = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]], np.float32)
    pv = np.asarray(pivot, np.float32)
    for mat, (P, N, U, T) in B.arrays().items():
        out.add(mat, (P - pv) @ R.T + pv, N @ R.T, U, T)
    return out
