#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - adds a lit skyline layer (mosque domes + minarets, city blocks with glowing
window bands) and, for bogaz, a red-lit Bosphorus bridge silhouette to the shipped track GLBs.
The new mesh is a child of the existing 'Backdrop' node, so WorldManager moves it with the parallax and
hides it on tile copies exactly like the original backdrop. Reads originals from /home/claude/work/worldbackup.

Usage: python3 skyline_patch.py
"""
import json, math, os, struct, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from geo import MeshBuilder

BACKUP = '/home/claude/work/worldbackup'
OUT = os.path.abspath(os.path.join(HERE, '..', '..', 'unity-game', 'Assets', '_Project', 'Resources', 'World'))

MATS = {
    # name: (base rgb, emissive rgb)   LRMaterials: _EmissionColor = emissive * 2.2 (HDR). Dark silhouettes (#0b0f18),
    # only the mosques get a modest warm floodlight: brighter walls at the base, dimmer domes, warm balcony rings.
    'sk_stone': ((0.010, 0.010, 0.012), (0.085, 0.066, 0.040)),    # floodlit lower walls
    'sk_dome': ((0.006, 0.007, 0.010), (0.045, 0.037, 0.024)),     # domes / drums, dimmer (max ~#6b5a3a after bloom)
    'sk_block': ((0.004, 0.006, 0.010), (0.0, 0.0, 0.0)),          # near black navy silhouettes, minaret shafts
    'sk_win': ((0.05, 0.04, 0.03), (0.26, 0.18, 0.09)),           # sparse warm windows
    'sk_winc': ((0.03, 0.04, 0.05), (0.13, 0.16, 0.22)),          # sparse cool windows
    'sk_red': ((0.3, 0.02, 0.02), (0.8, 0.03, 0.03)),             # bridge lights
    'sk_white': ((0.4, 0.4, 0.35), (0.6, 0.55, 0.45)),            # bridge deck lamps
    'sk_ring': ((0.05, 0.04, 0.03), (0.30, 0.21, 0.10)),          # minaret balcony rings
}


def mosque(B, x, z, s=1.0, minarets=4):
    w = 40 * s
    B.box('sk_stone', (x, 8 * s, z), (w, 16 * s, w), faces='xXzZ')
    B.cyl('sk_dome', (x, 16 * s, z), w * 0.36, w * 0.36, 6 * s, seg=16, cap=False)
    B.sphere('sk_dome', (x, 22 * s, z), w * 0.36, seg=16, rings=5, hemi=True, squash=0.9)
    for k in (-1, 1):
        B.sphere('sk_dome', (x + k * w * 0.42, 15 * s, z), w * 0.2, seg=10, rings=4, hemi=True)
        B.sphere('sk_dome', (x, 15 * s, z + k * w * 0.42), w * 0.2, seg=10, rings=4, hemi=True)
    for (a, b) in [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1.5, 0), (1.5, 0)][:minarets]:
        mx, mz = x + a * w * 0.62, z + b * w * 0.62
        mh = 58 * s
        B.cyl('sk_block', (mx, 0, mz), 1.6 * s, 1.2 * s, mh, seg=8, cap=False)
        B.cyl('sk_ring', (mx, mh * 0.72, mz), 2.1 * s, 2.1 * s, 0.7 * s, seg=8, cap=False)
        B.cyl('sk_block', (mx, mh, mz), 1.3 * s, 0.05, 8 * s, seg=8, cap=False)


def blocks(B, rng, x0, z0, z1, depth=60, hmin=8, hmax=34):
    z = z0
    while z < z1:
        w = rng.uniform(10, 26); h = rng.uniform(hmin, hmax); d = rng.uniform(12, depth)
        x = x0 - rng.uniform(0, depth - d)
        B.box('sk_block', (x - d / 2, h / 2, z + w / 2), (d, h, w), faces='XzZY')
        # sparse small windows (~15 % lit) on the road-facing side (+x)
        for fy in np.arange(3.0, h - 1.5, 3.2):
            for fz in np.arange(z + 1.5, z + w - 1.5, 3.0):
                if rng.random() < 0.15:
                    m = 'sk_win' if rng.random() < 0.7 else 'sk_winc'
                    B.quad(m, (x + 0.05, fy, fz), (0, 0, 1.3), (0, 1.5, 0), n=(1, 0, 0))
        z += w + rng.uniform(0, 3)


def bridge(B, x, z0, z1, deck=40.0, th=100.0):
    ta, tb = z0 + (z1 - z0) * 0.18, z0 + (z1 - z0) * 0.82
    B.quad('sk_block', (x, deck - 3, z0), (0, 0, z1 - z0), (0, 3, 0), n=(1, 0, 0))
    B.quad('sk_white', (x + 0.1, deck, z0), (0, 0, z1 - z0), (0, 0.8, 0), n=(1, 0, 0))
    for tz in (ta, tb):
        B.box('sk_red', (x, th / 2, tz), (4, th, 5), faces='xXzZ')
        B.box('sk_red', (x, th - 4, tz), (4, 3, 5), faces='xXzZ')
    n = 30
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        def y(t):
            return th - 3 - (th - deck - 6) * 4 * t * (1 - t)
        za, zb = ta + (tb - ta) * t0, ta + (tb - ta) * t1
        P = [(x + 1, y(t0) - 0.7, za), (x + 1, y(t1) - 0.7, zb), (x + 1, y(t1) + 0.7, zb), (x + 1, y(t0) + 0.7, za)]
        B.add('sk_red', P, [(1, 0, 0)] * 4, [(0, 0)] * 4, [[0, 1, 2], [0, 2, 3]])
    for (za, zb, ya, yb) in ((z0, ta, deck, th - 3), (tb, z1, th - 3, deck)):
        P = [(x + 1, ya - 0.7, za), (x + 1, yb - 0.7, zb), (x + 1, yb + 0.7, zb), (x + 1, ya + 0.7, za)]
        B.add('sk_red', P, [(1, 0, 0)] * 4, [(0, 0)] * 4, [[0, 1, 2], [0, 2, 3]])


def tower(B, x, z, s=1.3):
    B.cyl('sk_stone', (x, 0, z), 9 * s, 8.5 * s, 46 * s, seg=12, cap=False)
    B.cyl('sk_ring', (x, 46 * s, z), 9.6 * s, 9.6 * s, 6 * s, seg=12, cap=False)
    B.cyl('sk_block', (x, 52 * s, z), 9 * s, 0.3, 17 * s, seg=12, cap=False)


def ferry(B, x, z, L=60.0):
    B.box('sk_dome', (x, 2.5, z), (11, 5, L), faces='xXzZY')
    B.box('sk_win', (x + 5.6, 4.2, z), (0.2, 1.2, L * 0.85), faces='X')
    B.box('sk_dome', (x, 7, z - 6), (8, 4, L * 0.45), faces='xXzZY')


def build(tid):
    rng = np.random.default_rng({'bogaz': 1, 'kadikoy': 2, 'taksim': 3, 'beyoglu': 4}[tid])
    B = MeshBuilder()
    if tid == 'kadikoy':
        X = -340.0
        blocks(B, rng, X - 10, -700, 900, hmin=6, hmax=20)
        for (z, s, m) in ((-520, 0.75, 2), (-160, 1.0, 4), (260, 0.95, 6), (640, 0.7, 4)):
            mosque(B, X - 5, z, s, m)
        tower(B, X + 10, 880, 0.95)
        ferry(B, -120.0, -60.0)
        ferry(B, -170.0, 380.0)
        return B
    if tid == 'bogaz':
        X = -330.0          # far shore across the water (Unity -x side, what the race camera faces)
        blocks(B, rng, X - 10, -700, 900, hmin=5, hmax=18)
        for (z, s, m) in ((-380, 0.85, 4), (40, 0.7, 2), (420, 0.95, 6)):
            mosque(B, X + 5, z, s, m)
        bridge(B, -220.0, 150, 1100)        # unchanged position: x = -220, far from the road (|x| < 6)
    elif tid == 'taksim':
        return None                         # Taksim keeps only its painted Galata backdrop
    else:
        X = -210.0
        blocks(B, rng, X, -700, 900, hmin=12, hmax=30)
        for (z, s, m) in ((-300, 0.75, 4), (260, 0.9, 6), (700, 0.65, 2)):
            mosque(B, X - 30, z, s, m)
    return B


def patch(tid):
    src = os.path.join(BACKUP, tid + '.bytes')
    d = open(src, 'rb').read()
    jl = struct.unpack('<I', d[12:16])[0]
    J = json.loads(d[20:20 + jl])
    bs = 20 + jl
    bl = struct.unpack('<I', d[bs:bs + 4])[0]
    binb = bytearray(d[bs + 8:bs + 8 + bl])
    B = build(tid)

    def view(arr, target):
        while len(binb) % 4:
            binb.append(0)
        off = len(binb); raw = np.ascontiguousarray(arr).tobytes(); binb.extend(raw)
        J['bufferViews'].append(dict(buffer=0, byteOffset=off, byteLength=len(raw), target=target))
        return len(J['bufferViews']) - 1

    def acc(arr, ct, typ, target, mm=False):
        a = dict(bufferView=view(arr, target), componentType=ct, count=int(len(arr)), type=typ)
        if mm:
            a['min'] = [float(v) for v in arr.min(0)]; a['max'] = [float(v) for v in arr.max(0)]
        J['accessors'].append(a)
        return len(J['accessors']) - 1
    prims = []
    tris = 0
    for mname, (P, N, U, T) in B.arrays().items():
        base, em = MATS[mname]
        J['materials'].append(dict(name=mname, pbrMetallicRoughness=dict(baseColorFactor=list(base) + [1.0], metallicFactor=0.0, roughnessFactor=0.8),
                                   emissiveFactor=list(em)))
        mi = len(J['materials']) - 1
        P = P.astype(np.float32).copy(); P[:, 0] *= -1          # Unity -> glTF
        N = N.astype(np.float32).copy(); N[:, 0] *= -1
        N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
        T = T[:, [0, 2, 1]].astype(np.uint32)
        prims.append(dict(attributes=dict(POSITION=acc(P, 5126, 'VEC3', 34962, True), NORMAL=acc(N, 5126, 'VEC3', 34962),
                                          TEXCOORD_0=acc(U.astype(np.float32), 5126, 'VEC2', 34962)),
                          indices=acc(T.reshape(-1), 5125, 'SCALAR', 34963), material=mi, mode=4))
        tris += len(T)
    J['meshes'].append(dict(name='Skyline', primitives=prims))
    J['nodes'].append(dict(name='Skyline', mesh=len(J['meshes']) - 1))
    bd = [n for n in J['nodes'] if n.get('name') == 'Backdrop'][0]
    bd.setdefault('children', []).append(len(J['nodes']) - 1)
    while len(binb) % 4:
        binb.append(0)
    J['buffers'] = [dict(byteLength=len(binb))]
    js = json.dumps(J, separators=(',', ':')).encode()
    while len(js) % 4:
        js += b' '
    out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(binb))
    out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(binb), 0x004E4942) + bytes(binb)
    dst = os.path.join(OUT, tid + '.bytes')
    open(dst, 'wb').write(out)
    print(tid, 'skyline tris', tris, 'size', len(out))


if __name__ == '__main__':
    for t in ('bogaz', 'kadikoy', 'taksim', 'beyoglu'):
        patch(t)
