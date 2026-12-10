#!/usr/bin/env python3
"""Bake Plate_Front / Plate_Rear / Emblem_Front / Emblem_Rear back into the new car GLBs.

Meshes, `plate` / `logo` materials and textures come from the ORIGINAL model (backup); each part is moved onto
the new body surface at the CarBranding.Measure() heights, tilted to the local surface slope, 2.5 mm proud.
Works on LOD0 and LOD1. Idempotent: existing Plate_/Emblem_ nodes in the target are replaced.
Usage: python3 brandbake_isy.py [ids...]
"""
import json, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from isy_glb import GlbIn, GlbOut

CARS = os.path.join(HERE, '..', 'unity-game', 'Assets', '_Project', 'Resources', 'Cars')
BACK = '/home/claude/work/carbackup'
IDS = ['yildirim_hb', 'koray_v8', 'poyraz_zr', 'kivilcim_88', 'doruk_20t', 'zumrut_r', 'yanki_q', 'bozkurt_x',
       'tufan_k8', 'pars_400', 'ayaz_gt', 'ruzgar_s', 'safak_v10', 'alaz_x1', 'kuzgun_s9']
BRAND = ('Plate_Front', 'Plate_Rear', 'Emblem_Front', 'Emblem_Rear')


def body_points(g):
    pts = []
    for nname, mname, W, N, UV, I in g.world_prims():
        n = nname or ''; l = n.lower()
        if n.startswith(('Wheel_', 'Caliper_', 'Driver', 'FX_', 'Brand_', 'Plate_', 'Emblem_')):
            continue
        if any(k in l for k in ('glass', 'window', 'cam_', 'light', 'lamp', 'tire', 'wheel')):
            continue
        m = g.material(mname)
        if m and m.get('alphaMode') == 'BLEND':
            continue
        T = W[I]
        pts.append(W)
        for a, b in ((1/3, 1/3), (0.6, 0.2), (0.2, 0.6), (0.2, 0.2), (0.5, 0.5), (0.5, 0.0), (0.0, 0.5)):
            pts.append(T[:, 0] * (1 - a - b) + T[:, 1] * a + T[:, 2] * b)
    return np.vstack(pts)


def fits(P):
    minY, maxY = P[:, 1].min(), P[:, 1].max(); hgt = maxY - minY

    def ext(x, y, rx, ry, front):
        s = (np.abs(P[:, 0] - x) <= rx) & (np.abs(P[:, 1] - y) <= ry) & ((P[:, 2] > 0.8) if front else (P[:, 2] < -0.8))
        if not s.any():
            return np.nan
        return P[s, 2].max() if front else P[s, 2].min()

    def surf(y, front, hw):
        zs = [ext(x, y, 0.05, 0.04, front) for x in (0.0, -hw, hw)]
        zs = [z for z in zs if not np.isnan(z)]
        z = max(zs) if front else min(zs)
        zu, zd = ext(0, y + 0.06, 0.06, 0.03, front), ext(0, y - 0.06, 0.06, 0.03, front)
        dz = 0.0 if (np.isnan(zu) or np.isnan(zd)) else float(np.clip(zu - zd, -0.06, 0.06))
        return np.array([0.0, y, z + (0.0025 if front else -0.0025)]), dz
    yp = minY + np.clip(hgt * 0.30, 0.30, 0.48)
    ye = minY + np.clip(hgt * 0.50, 0.52, 0.78)
    if ye - yp < 0.17:
        ye = yp + 0.17
    yrp = minY + np.clip(hgt * 0.46, 0.48, 0.72)
    return {'Plate_Front': surf(yp, True, 0.26), 'Emblem_Front': surf(ye, True, 0.06),
            'Plate_Rear': surf(yrp, False, 0.26), 'Emblem_Rear': surf(yrp + 0.19, False, 0.06)}


def place(prims, fit, front):
    """Move original part (vertical, constant-z face) to the fit point, tilted to the slope."""
    face = [p for p in prims if p[0] in ('plate', 'logo')][0][1]
    c0 = np.array([0.0, (face[:, 1].min() + face[:, 1].max()) / 2, face[:, 2].mean()])
    p, dz = fit
    up = np.array([0, 0.12, dz]); up /= np.linalg.norm(up)
    R = np.array([[1, 0, 0], [0, up[1], -up[2]], [0, up[2], up[1]]])
    out = []
    for m, P, N, UV, I in prims:
        P2 = (P - c0) @ R.T + p
        N2 = N @ R.T if N is not None else None
        out.append((m, P2, N2, UV, I))
    return out


def rewrite(target, src_orig):
    g = GlbIn(target); o = GlbIn(src_orig)
    pts = body_points(g)
    F = fits(pts)
    out = GlbOut(g.J['asset'].get('generator', 'LR carforge_isy'))
    # materials of the target (+ textures)
    def addmat(gl, name):
        m = json.loads(json.dumps(gl.material(name)))
        pbr = m.get('pbrMetallicRoughness', {})
        if 'baseColorTexture' in pbr:
            data, mime, iname = gl.image_of_material(name)
            pbr['baseColorTexture'] = {'index': out.image(iname, data, mime)}
        out.material(m)
    for m in g.J['materials']:
        addmat(g, m['name'])
    for nm in ('plate', 'logo', 'trim', 'metal'):
        if nm not in out.matindex and o.material(nm) is not None:
            addmat(o, nm)
    nodes = g.J['nodes']
    roots = g.J['scenes'][0]['nodes']
    root = nodes[roots[0]]
    kids = [c for c in root.get('children', []) if nodes[c].get('name') not in BRAND]

    def copy_node(i):
        n = nodes[i]
        mi = None
        if 'mesh' in n:
            mi = out.mesh(g.J['meshes'][n['mesh']].get('name', n['name']), g.mesh_prims(n['mesh']))
        ch = [copy_node(c) for c in n.get('children', [])]
        return out.node(n['name'], mi, n.get('translation'), ch)
    new_children = []
    inserted = False
    for c in kids:
        new_children.append(copy_node(c))
        if nodes[c].get('name') == 'Headlights' and not inserted:
            for nm in BRAND:
                i, on = o.node(nm)
                if on is None:
                    continue
                prims = place(o.mesh_prims(on['mesh']), F[nm], nm.endswith('Front'))
                new_children.append(out.node(nm, out.mesh(nm, prims)))
            inserted = True
    rn = out.node(root.get('name', 'VEHICLE_ROOT'), None, None, new_children)
    out.write(target, rn)
    return F


if __name__ == '__main__':
    for cid in (sys.argv[1:] or IDS):
        for suf in ('', '_lod1'):
            F = rewrite(os.path.join(CARS, cid + suf + '.bytes'), os.path.join(BACK, cid + suf + '.bytes'))
        print(cid, {k: (round(float(v[0][1]), 3), round(float(v[0][2]), 3)) for k, v in F.items()})
