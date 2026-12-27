#!/usr/bin/env python3
"""Dort haritadaki duz fotograf cepheleri gercek 3B kabartmaya cevirir; agac ve park halindeki araclari yeniler.

Ayni foto doku kullanilir (boyut artmaz): pencere, vitrin ve kapilar iceri; cumba, silme, tente disari.
Tekrar calistirmak zararsizdir (asset.extras.kabartma isareti). Kullanim: python3 scripts/worldforge/kabartma.py [harita ...]
"""
import json, math, os, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, '..')]
from geo import MeshBuilder
from ortak import read, write, RES

W, S, D = -.24, -.95, -.42          # pencere, vitrin, kapi derinligi (m)
def rows(us, v0, v1, d=W): return [(a, v0, b, v1, d) for a, b in us]
CB = [(.06, .115), (.15, .2), (.28, .345), (.41, .475), (.8, .855), (.89, .94)]
# (u0, v0, u1, v1, derinlik) sirayla boyanir; B: balkon (u0, v ust, v doseme, u1); T: tente
F = {
 'cb': dict(R=[(0, .655, 1, .685, .28), (0, .435, 1, .452, .12), (0, .215, 1, .232, .12), (0, 0, .035, 1, .16), (.965, 0, 1, 1, .16)]
      + rows(CB, .078, .185) + rows(CB, .285, .395) + rows(CB + [(.57, .625), (.67, .735)], .5, .612)
      + [(.55, .03, .745, .45, .9), (.56, .07, .74, .165, .78), (.56, .265, .74, .385, .78),
         (.05, .8, .385, .975, S), (.46, .73, .56, .975, D), (.64, .725, .735, .95, -.7), (.775, .725, .95, .95, -.7)],
      B=[(a, t, s, b) for t, s in ((.16, .21), (.375, .425), (.605, .655)) for a, b in ((.05, .22), (.79, .975))], T=[(.03, .725, .39, .8)]),
 'ca': dict(R=[(0, .455, 1, .485, .15), (0, 0, 1, .055, .55)] + rows([(.105, .175), (.215, .285), (.705, .78), (.82, .89)], .155, .36)
      + rows([(.105, .185), (.25, .33), (.675, .76), (.815, .905)], .57, .78)
      + [(.36, .07, .645, .46, 1.), (.455, .145, .545, .33, .86), (.37, .15, .42, .34, .86), (.585, .15, .635, .34, .86),
         (.42, .605, .58, .89, D), (.395, .9, .615, .93, .25), (.395, .93, .615, .96, .5), (.395, .96, .615, 1, .75)], B=[], T=[]),
 'dk': dict(R=[(0, .14, 1, .17, .25)] + rows([(.06, .2), (.31, .45), (.56, .7), (.8, .95)], 0, .13)
      + [(a, .25, a + .235, .355, .4) for a in (.01, .262, .525, .768)]
      + rows([(.03, .24), (.275, .495), (.53, .74), (.775, .98)], .45, .79, S)
      + [(.03, .705, .165, .79, -.2), (.275, .705, .43, .79, -.2), (.845, .715, .98, .79, -.2)], B=[], T=[]),
 'f_kafe': dict(R=[(.155, .02, .24, .5, .28), (.54, .02, .6, .45, .2), (.77, 0, .81, .5, .2), (0, .5, 1, .56, .55)]
      + rows([(.11, .152), (.255, .305), (.44, .51), (.61, .67)], .15, .41) + [(.7, .2, .74, .4, W), (.82, .22, .88, .46, W)]
      + rows([(.1, .152), (.255, .305)], .63, .9) + [(.45, .8, .98, 1, S)], B=[], T=[(.42, .645, 1, .8)]),
 'f_grafiti': dict(R=[(.41, .02, .53, .14, W), (.67, .04, .78, .15, W), (.41, .35, .53, .49, W), (.67, .35, .78, .49, W),
      (.45, .7, .74, 1, D), (.855, .038, .95, .093, .35), (.1, .912, .44, 1, .1)], B=[(.35, .135, .25, .91), (.35, .485, .595, .91)], T=[]),
 'f_kirmizi': dict(R=[(0, .405, 1, .44, .15), (.12, .47, .32, .55, .14), (.72, .5, .9, .54, .14), (0, .885, .42, 1, .14), (.64, .885, 1, 1, .14)]
      + [(.155, .06, .275, .3, W), (.755, .1, .865, .32, W), (.145, .56, .285, .83, W), (.745, .58, .855, .83, W),
         (.42, 0, .735, .44, .9), (.47, .03, .56, .275, .78), (.6, .04, .69, .28, .78), (.445, .56, .62, .96, D)], B=[], T=[]),
 'f_gri': dict(R=[(.1, .03, 1, .08, .32), (.1, .68, 1, .7, .2)] + [(.285, .1, .405, .22, W), (.55, .11, .66, .23, W), (.8, .13, .915, .27, W),
      (.285, .42, .405, .56, W), (.55, .42, .66, .57, W), (.8, .44, .915, .6, W), (.275, .78, .4, .94, W), (.555, .78, .68, .94, W),
      (.81, .78, .94, 1, D), (.8, .3, .91, .355, .35)], B=[(.23, .21, .345, .74), (.23, .565, .69, .74)], T=[]),
}


def facade(B, mat, spec, O, eu, ev, n, k_=1.):
    """O: foto sol ust (u=0, v=0); eu, ev: tam genislik/yukseklik vektorleri; n: yola bakan yon."""
    Lu, Lv = np.linalg.norm(eu), np.linalg.norm(ev)
    pt = lambda u, v, d: O + eu * u + ev * v + n * d
    us = sorted({0., 1.} | {x for r in spec['R'] for x in (r[0], r[2])}); vs = sorted({0., 1.} | {x for r in spec['R'] for x in (r[1], r[3])})
    dep = np.zeros((len(vs) + 1, len(us) + 1))
    for a, b, c, e, d in spec['R']:
        for i in range(len(vs) - 1):
            for j in range(len(us) - 1):
                if a <= (us[j] + us[j + 1]) / 2 <= c and b <= (vs[i] + vs[i + 1]) / 2 <= e: dep[i + 1, j + 1] = d
    def q(P, N, U): B.add(mat, P, [N] * 4, U, [[0, 1, 2], [0, 2, 3]])
    for i in range(len(vs) - 1):
        j = 0
        while j < len(us) - 1:                       # ayni derinlikteki komsu hucreler tek dortgen
            k = j + 1
            while k < len(us) - 1 and dep[i + 1, k + 1] == dep[i + 1, j + 1]: k += 1
            d, a, b, c, e = dep[i + 1, j + 1], us[j], us[k], vs[i], vs[i + 1]
            q([pt(a, c, d), pt(b, c, d), pt(b, e, d), pt(a, e, d)], n, [(a, c), (b, c), (b, e), (a, e)])
            j = k
    hu, hv = eu / Lu, ev / Lv
    for i in range(1, len(vs)):                      # dusey yan yuzler
        for j in range(len(us)):
            l, r = dep[i, j], dep[i, j + 1] if j < len(us) - 1 else 0.
            if l == r: continue
            u, c, e = us[j], vs[i - 1], vs[i]; s = -1 if l > r else 1
            t = min(max(u + s * min(abs(l - r) * .3 / Lu, .02), 0), 1); hi, lo = max(l, r), min(l, r)
            q([pt(u, c, hi), pt(u, c, lo), pt(u, e, lo), pt(u, e, hi)], hu * -s, [(u, c), (t, c), (t, e), (u, e)])
    for j in range(1, len(us)):                      # yatay yan yuzler
        for i in range(len(vs)):
            l, r = dep[i, j], dep[i + 1, j] if i < len(vs) - 1 else 0.
            if l == r: continue
            v, a, b = vs[i], us[j - 1], us[j]; s = -1 if l > r else 1
            t = min(max(v + s * min(abs(l - r) * .3 / Lv, .02), 0), 1); hi, lo = max(l, r), min(l, r)
            q([pt(a, v, hi), pt(b, v, hi), pt(b, v, lo), pt(a, v, lo)], hv * -s, [(a, v), (b, v), (b, t), (a, t)])
    for a, t, s, b in spec['B']:                     # balkon: doseme, korkuluk
        w = (b - a) * Lu; c = pt((a + b) / 2, s, .42); bx = lambda m, p, sz: B.box(m, p, sz)
        bx('kurs', c + [0, .02, 0], (.84, .14, w)); top = pt((a + b) / 2, s, .8) + [0, .98, 0]
        bx('demir', top, (.06, .06, w))
        for z in np.linspace(-w / 2 + .03, w / 2 - .03, max(6, int(w / .17))): bx('demir', top + [0, -.48, z], (.024, .94, .024))
        for z in (-w / 2, w / 2): bx('demir', pt((a + b) / 2, s, .42) + [0, .98, z], (.8, .05, .05))
    for a, b, c, e in spec['T']:                     # tente
        p0, p1, p2, p3 = pt(a, b, .1), pt(c, b, .1), pt(c, e, 1.35 * k_), pt(a, e, 1.35 * k_)
        N = np.cross(p1 - p0, p3 - p0); N /= np.linalg.norm(N); N *= np.sign(N[1]) or 1
        m = b + (e - b) * .8
        q([p0, p1, p2, p3], N, [(a, b), (c, b), (c, m), (a, m)])
        dn = ev * .022
        q([p3, p2, p2 + dn, p3 + dn], n, [(a, m), (c, m), (c, e), (a, e)])


def tree(B, rng, x, z, h):
    B.cyl('agac_kabuk', (x, .1, z), .15, .09, h * .45, 8)
    cs = []
    for k in range(7):
        a = k * 2.4 + rng.uniform(0, .6); r = h * rng.uniform(.08, .2) * (k > 0); c = np.array([x + r * math.cos(a), h * rng.uniform(.58, .86), z + r * math.sin(a)]); cs.append(c)
        o = np.array([x, h * .42, z]); s = np.array([.045, 0, .0]); t = np.array([0, 0, .045])
        for e in (s, t): B.quad('agac_kabuk', o - e, 2 * e, c - o)
    P, N, U, T = [], [], [], []
    ctr = np.array([x, h * .68, z])
    for c in cs:
        for _ in range(125):
            d = rng.normal(size=3); d /= np.linalg.norm(d); p = c + d * h * .165 * rng.uniform(.55, 1.05) ** .5
            a = rng.normal(size=3); a /= np.linalg.norm(a); b = np.cross(a, d); b /= np.linalg.norm(b) + 1e-6
            s = rng.uniform(.08, .15); nn = (p - ctr); nn /= np.linalg.norm(nn) + 1e-6; k = len(P)
            P += [p - a * s, p + b * s * .6, p + a * s, p - b * s * .6]; N += [nn] * 4; U += [(0, 0)] * 4; T += [[k, k + 1, k + 2], [k, k + 2, k + 3]]
    B.add('agac_yaprak', P, N, U, T)


def palmiye(B, rng, x, z, h):
    B.cyl('agac_kabuk', (x, .1, z), .2, .13, h, 9)
    for k in range(int(h / .45)): B.cyl('agac_kabuk', (x, .3 + k * .45, z), .2 - .07 * k * .45 / h + .025, .2 - .07 * k * .45 / h, .1, 9, cap=False)
    P, N, T = [], [], []
    for k in range(17):
        a = k * 2.4; L = rng.uniform(2., 2.6); up = rng.uniform(.1, .95); d = np.array([math.cos(a), 0, math.sin(a)]); sd = np.array([-d[2], 0, d[0]])
        pos = lambda t: np.array([x, h + .1, z]) + d * L * t * (1 - .12 * t) + np.array([0, L * (up * t - 1.05 * t * t), 0])
        for i in range(15):
            t = (i + 1) / 15; c = pos(t); f = pos(t + .01) - c; f /= np.linalg.norm(f); w = .62 * math.sin(math.pi * min(t * .85 + .12, 1)) ** .7
            for s in (-1, 1):
                q = len(P); tip = c + sd * s * w + f * .28 - np.array([0, .16 * w, 0]); P += [c - f * .05, c + f * .06, tip]; n = np.cross(f, sd); n *= np.sign(n[1]) or 1; N += [n] * 3; T.append([q, q + 1, q + 2])
    B.add('palmiye_yaprak', P, N, np.zeros((len(P), 2)), T)


def parked(B, x, z, L, paint, rng):
    """Dusuk ucgenli ama yuvarlak hatli sokak araci (yaklasik 700 ucgen)."""
    wd = .86; st = np.linspace(-1, 1, 25); zz = z + st * L / 2
    hood = .80 - .16 * np.abs(st) ** 4 - .05 * np.maximum(st, 0); w = wd * (1 - .16 * np.abs(st) ** 5)
    def loft(mat, rings, cap=True):
        R = np.array(rings); k, m = R.shape[:2]; P = R.reshape(-1, 3); T = []
        for i in range(k - 1):
            for j in range(m - 1): a = i * m + j; T += [[a, a + 1, a + m + 1], [a, a + m + 1, a + m]]
        if cap:
            for i in (0, (k - 1) * m): T += [[i, i + j, i + j + 1] for j in range(1, m - 1)]
        T = np.array(T); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); c = P.mean(0)
        f *= np.sign(((P[T].mean(1) - c) * f).sum(1))[:, None] + 1e-9; N = np.zeros_like(P)
        for q in range(3): np.add.at(N, T[:, q], f)
        N /= np.linalg.norm(N, axis=1)[:, None] + 1e-9; B.add(mat, P, N, np.zeros((len(P), 2)), T)
    prof = [(-1, .30), (-1.0, .52), (-.97, .74), (-.80, 1.), (0, 1.04), (.80, 1.), (.97, .74), (1., .52), (1, .30)]
    loft(paint, [[(x + a * w[i], .30 + (hood[i] - .30) * max(0, (b - .3) / .74), zz[i]) for a, b in prof] for i in range(25)])
    cab = np.array([(-.62, 0), (-.40, .86), (-.12, 1), (.16, .95), (.42, 0)])      # govde z, tavan
    ring = lambda zf, t, g=0.: [(x + a * (wd * .92 - .17 * b * t) , .78 + .56 * b * t + g, z + zf * L / 2) for a, b in ((-1, 0), (-1, .55), (-.96, .9), (-.8, 1), (.8, 1), (.96, .9), (1, .55), (1, 0))]
    loft('pk_cam', [ring(a, b) for a, b in cab])
    loft(paint, [[(x + a * .66, 1.335 + c, z + q * L / 2) for a, c in ((-1, 0), (-.6, .022), (.6, .022), (1, 0))] for q in (-.36, -.12, .13)], cap=False)
    for sx in (-1, 1):
        for q in (-.62, .6):
            c = (x + sx * (wd - .10) - .1, .31, z + q * L / 2)
            B.cyl('pk_lastik', (c[0], c[1], c[2]), .31, .31, .2, 14, axis='x'); B.cyl('celik' if 'celik' in B.have else 'demir', (x + sx * (wd + .005) - (0 if sx > 0 else .012), .31, c[2]), .19, .19, .012, 10, axis='x')
        B.box('pk_stop', (x + sx * .62, .66, z - L / 2 * .985), (.3, .1, .04))
        B.box('iskele_isik' if 'iskele_isik' in B.have else 'pk_cam', (x + sx * .62, .62, z + L / 2 * .985), (.3, .09, .04))


def islands(P, T):
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    _, i = np.unique(P.round(3), axis=0, return_inverse=True); i = i.reshape(-1); t = i[T]
    n = i.max() + 1; g = coo_matrix((np.ones(t.size), (t.ravel(), np.roll(t, 1, 1).ravel())), shape=(n, n))
    return connected_components(g, directed=False)[1][t[:, 0]]


def cluster(C, r):
    out = []
    for c in C:
        for o in out:
            if np.hypot(*(o[0] - c)) < r: o.append(c); break
        else: out.append([c])
    return [np.mean(o, 0) for o in out]


def run(track):
    from isy_glb import GlbIn
    path = os.path.join(RES, 'World', track + '.bytes'); j, b = read(path)
    if j['asset'].get('extras', {}).get('kabartma'): print(track, 'zaten kabartma'); return False
    g = GlbIn(path); names = [m['name'] for m in j['materials']]; rng = np.random.default_rng(34)
    B = MeshBuilder(); B.have = set(names); Tr = MeshBuilder(); Pk = MeshBuilder(); Tr.have = Pk.have = B.have; b = bytearray(b); stats = dict(cephe=0, atlanan=0)
    def acc(a, ct, ty, tg):
        a = np.ascontiguousarray(a); b.extend(bytes(-len(b) % 4)); v = dict(buffer=0, byteOffset=len(b), byteLength=a.nbytes, target=tg); b.extend(a.tobytes()); j['bufferViews'].append(v)
        d = dict(bufferView=len(j['bufferViews']) - 1, componentType=ct, count=a.size if ty == 'SCALAR' else len(a), type=ty)
        if ty == 'VEC3': d.update(min=a.min(0).tolist(), max=a.max(0).tolist())
        j['accessors'].append(d); return len(j['accessors']) - 1
    trunks, cars = [], []
    for nd in j['nodes']:
        if 'mesh' not in nd: continue
        me = j['meshes'][nd['mesh']]; keep = []
        off = np.array(nd.get('translation', [0, 0, 0]))
        for p in me['primitives']:
            m = names[p['material']]; P = g.acc(p['attributes']['POSITION']).astype('f8') + off; T = g.acc(p['indices']).reshape(-1, 3).astype(int)
            if m in F and nd['name'] == 'Buildings':
                U = g.acc(p['attributes']['TEXCOORD_0']).astype('f8'); left = []
                for lab in np.unique(L := islands(P, T)):
                    f = T[L == lab]; i = np.unique(f); q, u = P[i], U[i]
                    if track == 'beyoglu' and q[0, 0] > 5: continue
                    A = np.c_[u, np.ones(len(u))]; X, *_ = np.linalg.lstsq(A, q, rcond=None); err = abs(A @ X - q).max()
                    if len(f) != 2 or np.ptp(q[:, 0]) > .05 or err > .02 or np.ptp(u[:, 0]) > 1.001 or abs(q[0, 0]) < 5: left.append(f); stats['atlanan'] += 1; continue
                    v0, v1 = u[:, 1].min(), u[:, 1].max(); eu, ev, O = X
                    if m == 'dk': ev = ev * (v1 - v0) / (.8 - v0); O = O + (X[1] - ev) * v0; 
                    sp = F[m]; bot = .8 if m == 'dk' else v1
                    # gorunen araligi [v0, bot] icin yeniden olcekle
                    fix = lambda v: min(max(v, v0), bot)
                    kk = .55 if q[0, 0] < 0 else 1.      # kamera tarafinda cikintilar kisa: kamera icine girmesin
                    R = [(a, fix(c), e, fix(h), d * kk if d > .3 else d) for a, c, e, h, d in sp['R'] if fix(h) - fix(c) > 1e-4]
                    O2 = O + ev * v0; e2 = ev * (bot - v0); s = lambda v: (v - v0) / (bot - v0)
                    sub = MeshBuilder(); facade(sub, m, dict(R=[(a, s(c), e, s(h), d) for a, c, e, h, d in R], B=[(a, s(fix(t)), s(fix(q_)), e) for a, t, q_, e in sp['B']],
                           T=[(a, s(fix(c)), e, s(fix(h))) for a, c, e, h in sp['T']]), O2, eu, e2, np.array([-np.sign(q[0, 0]), 0, 0.]), kk)
                    PP, NN, UU, TT, _ = sub.parts[m]
                    for w_ in UU: w_[:, 1] = v0 + w_[:, 1] * (bot - v0)
                    B.merge(sub); stats['cephe'] += 1
                if left:
                    p['indices'] = acc(np.concatenate(left).astype('<u4').ravel(), 5125, 'SCALAR', 34963); keep.append(p)
                continue
            if nd['name'] == 'Buildings' and m in ('klima', 'ahsap', 'rogar'): continue        # duvara yapisik eski kutular
            if m == 'iskele_isik' and 'Buildings' in [n['name'] for n in j['nodes']] and np.abs(P[:, 0]).max() < 9.3: continue
            if (m in ('masa', 'semsiye') or m == 'ahsap2' and nd['name'] == 'Buildings') and track != 'beyoglu' and P[:, 0].min() < -5:      # kamerayla arac arasindaki masalar
                f = T[P[T].mean(1)[:, 0] > -5]
                if len(f): p['indices'] = acc(f.astype('<u4').ravel(), 5125, 'SCALAR', 34963); keep.append(p)
                continue
            if track == 'beyoglu' and m in ('tabela', 'tabela_kasa', 'semsiye', 'masa') or m == 'palmiye_yaprak':
                c = P[T].mean(1)[:, 0]; f = T[(c < (5 if track == 'beyoglu' else -99)) & ((c > -5) | (m not in ('masa', 'semsiye')))]
                if len(f): p['indices'] = acc(f.astype('<u4').ravel(), 5125, 'SCALAR', 34963); keep.append(p)
                continue
            if nd['name'] in ('StreetLamps', 'Square', 'Waterfront') and P[:, 0].min() < -5:
                L = islands(P, T); Q = P.copy()                     # kamera tarafindaki direkler kameranin arkasina
                for lab in np.unique(L):
                    i = np.unique(T[L == lab]); c = Q[i, 0]
                    if -8 < (c.min() + c.max()) / 2 < -5: P[i, 0] -= 2.7
                p['attributes']['POSITION'] = acc((P - off).astype('<f4'), 5126, 'VEC3', 34962)
            if m == 'agac_kabuk':
                for lab in np.unique(L := islands(P, T)): q = P[np.unique(T[L == lab])]; trunks.append((q[:, [0, 2]].mean(0), q[:, 1].max()))
                continue
            if m == 'agac_yaprak': continue
            if m.startswith('pk_'):
                if m == 'pk_lastik': 
                    for lab in np.unique(L := islands(P, T)): cars.append(P[np.unique(T[L == lab])][:, [0, 2]].mean(0))
                continue
            keep.append(p)
        me['primitives'] = keep
    palm = [t[0] for t in trunks if t[1] > 5.8] if 'palmiye_yaprak' in names else []
    for c in cluster(palm, 1.6): palmiye(Tr, rng, c[0], c[1], rng.uniform(7., 8.2)); stats['palmiye'] = stats.get('palmiye', 0) + 1
    for c in cluster([t[0] for t in trunks if not any(np.hypot(*(t[0] - q)) < 1.6 for q in palm)], 1.6):
        tree(Tr, rng, c[0], c[1], rng.uniform(5.2, 6.4)); stats['agac'] = stats.get('agac', 0) + 1
    paints = [n for n in names if n.startswith('pk_boya')]
    for c in cluster(sorted(cars, key=lambda c: (c[0] > 0, c[1])), 3.6):
        parked(Pk, c[0], c[1], rng.uniform(4.1, 4.5), paints[rng.integers(len(paints))], rng); stats['arac'] = stats.get('arac', 0) + 1
    for m in j['materials']:
        if m['name'] == 'agac_yaprak': m['pbrMetallicRoughness']['baseColorFactor'] = [.055, .105, .035, 1]
        if m['name'] == 'palmiye_yaprak': m['pbrMetallicRoughness']['baseColorFactor'] = [.05, .1, .035, 1]
        if m['name'] in F: m['emissiveFactor'] = [.72, .72, .72]            # onizlemedeki sakin gece: turuncu parlama az
        if m['name'] in ('asfalt', 'kaldirim', 'kaldirim2', 'parke', 'serit'): m['pbrMetallicRoughness'].pop('baseColorTexture', None)   # LR34_* yukleyicide
        if m['name'] == 'pk_cam': m['pbrMetallicRoughness'].update(baseColorFactor=[.02, .025, .03, 1], roughnessFactor=.12)
    def put(bld, name):
        pr = []
        for m, (P, N, U, T) in bld.arrays().items():
            if m not in names: j['materials'].append(dict(name=m, doubleSided=True, pbrMetallicRoughness=dict(baseColorFactor=[.06, .06, .06, 1] if m == 'demir' else [.3, .26, .21, 1], metallicFactor=0, roughnessFactor=.6))); names.append(m)
            pr.append(dict(attributes=dict(POSITION=acc(P.astype('<f4'), 5126, 'VEC3', 34962), NORMAL=acc(N.astype('<f4'), 5126, 'VEC3', 34962), TEXCOORD_0=acc(U.astype('<f4'), 5126, 'VEC2', 34962)), indices=acc(T.astype('<u4').ravel(), 5125, 'SCALAR', 34963), material=names.index(m)))
        if not pr: return
        j['meshes'].append(dict(name=name, primitives=pr)); j['nodes'].append(dict(name=name, mesh=len(j['meshes']) - 1)); j['nodes'][root]['children'].append(len(j['nodes']) - 1)
    root = next(i for i, n in enumerate(j['nodes']) if n.get('children') and 'mesh' not in n)
    put(B, 'Kabartma'); put(Tr, 'ExtrasYeni'); put(Pk, 'ExtrasPark')     # dort aracli yarista gizlenir
    # bos mesh dugumlerini mesh'siz birak
    for nd in j['nodes']:
        if 'mesh' in nd and not j['meshes'][nd['mesh']]['primitives']: del nd['mesh']
    used = [i for i, m in enumerate(j['meshes']) if m['primitives']]; mm = {o: i for i, o in enumerate(used)}
    j['meshes'] = [j['meshes'][i] for i in used]
    for nd in j['nodes']:
        if 'mesh' in nd: nd['mesh'] = mm[nd['mesh']]
    tx = [m[k] if k == 'emissiveTexture' else m['pbrMetallicRoughness'][k] for m in j['materials'] for k in ('emissiveTexture', 'baseColorTexture') if k in m or k in m['pbrMetallicRoughness']]
    ui = sorted({j['textures'][t['index']]['source'] for t in tx}); im = {o: i for i, o in enumerate(ui)}
    for t in tx: t['index'] = im[j['textures'][t['index']]['source']]
    j['images'] = [j['images'][i] for i in ui]; j['textures'] = [dict(source=i, sampler=0) for i in range(len(ui))]
    pr = [p for m in j['meshes'] for p in m['primitives']]; ua = sorted({p['indices'] for p in pr} | {a for p in pr for a in p['attributes'].values()}); am = {o: i for i, o in enumerate(ua)}
    j['accessors'] = [j['accessors'][i] for i in ua]
    for p in pr: p['indices'] = am[p['indices']]; p['attributes'] = {k: am[v] for k, v in p['attributes'].items()}
    new, views, vm = bytearray(), [], {}
    for r in j['accessors'] + [i for i in j.get('images', []) if 'bufferView' in i]:
        o = r['bufferView']
        if o not in vm:
            v = j['bufferViews'][o]; new.extend(bytes(-len(new) % 4)); vm[o] = len(views); s = v.get('byteOffset', 0); views.append(dict(v, byteOffset=len(new))); new.extend(b[s:s + v['byteLength']])
        r['bufferView'] = vm[o]
    new.extend(bytes(-len(new) % 4)); j['bufferViews'] = views; j['buffers'][0]['byteLength'] = len(new); j['asset'].setdefault('extras', {})['kabartma'] = 1
    write(path, j, bytes(new)); t = GlbIn(path)
    n = 0
    for node, m, v, nn, u, f in t.world_prims(): assert np.isfinite(v).all() and f.max() < len(v); n += len(f)
    print(track, stats, 'kabartma', B.tris(), 'ek', Tr.tris(), 'toplam', n, '%.1f MB' % (os.path.getsize(path) / 1e6), flush=True)


if __name__ == '__main__':
    isik = lambda t: os.path.join(RES, 'World', t + '_lights.json')
    for t in sys.argv[1:] or ('beyoglu', 'taksim', 'kadikoy', 'bogaz'):
        if run(t) is False: continue
        a = json.load(open(isik(t)))
        for q in a:
            if -8 < q[0] < -5: q[0] = round(q[0] - 2.7, 2)
        json.dump(a, open(isik(t), 'w'))
