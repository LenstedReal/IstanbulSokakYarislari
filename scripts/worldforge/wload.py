#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - load GLB tracks/cars into a wrender.Scene (glTF -> Unity: x mirrored)."""
import io, json, os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, '..'))
from wrender import Scene, Tex, s2l
from isy_glb import GlbIn

ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
RES = os.path.join(ROOT, 'unity-game', 'Assets', '_Project', 'Resources')
ROAD_MATS = {"asfalt", "kaldirim", "kaldirim2", "parke", "serit", "su", "bordur"}

# Tracks.All (WorldManager.cs)
OLD_TRACKS = {
    'bogaz': dict(tile=280, wet=0.62, rain=True, amb=(0.140, 0.155, 0.210), fog=(0.040, 0.050, 0.080), fogd=0.0035),
    'taksim': dict(tile=280, wet=0.45, rain=False, amb=(0.165, 0.165, 0.185), fog=(0.048, 0.052, 0.068), fogd=0.0030),
    'beyoglu': dict(tile=230, wet=0.55, rain=True, amb=(0.160, 0.155, 0.170), fog=(0.050, 0.050, 0.064), fogd=0.0045),
    'kadikoy': dict(tile=280, wet=0.30, rain=False, amb=(0.140, 0.150, 0.200), fog=(0.042, 0.050, 0.075), fogd=0.0030),
}


def _img(g, cache, info, alpha=False):
    if not info:
        return None
    src = g.J['textures'][info['index']]['source']
    key = (id(g), src, alpha)
    if key not in cache:
        im = g.J['images'][src]
        pil = Image.open(io.BytesIO(g.image_bytes(im)))
        if max(pil.size) > 1024:
            pil = pil.resize((max(1, pil.size[0] // 2), max(1, pil.size[1] // 2)), Image.BOX)
        a = np.asarray(pil.convert('RGBA'), np.float32) / 255.0
        arr = np.concatenate([s2l(a[..., :3]), a[..., 3:]], -1)
        cache[key] = Tex(arr)
    return cache[key]


def env_from_track(sc, t):
    amb = np.array(t['amb'])
    sc.env.update(amb_sky=(.34, .40, .56), amb_eq=(.22, .25, .34), amb_gnd=tuple(amb * 0.38), fog=t['fog'], fog_density=t['fogd'],
                  wet=t['wet'], rain=t['rain'], bg=tuple(s2l(np.array(t['fog']))),
                  moon=tuple(s2l(np.array([0.76, 0.86, 1.0])) * 0.72 ** 2.2),
                  moon_dir=(np.sin(np.radians(-35)) * np.cos(np.radians(48)), -np.sin(np.radians(48)),
                            np.cos(np.radians(-35)) * np.cos(np.radians(48))))


def gl_material_old(sc, g, name, cache, world=True):
    """GlbLoader + LRMaterials.Create semantics for the shipped (v1) tracks and cars."""
    m = g.material(name) or {}
    pbr = m.get('pbrMetallicRoughness', {})
    bc = np.array(pbr.get('baseColorFactor', [1, 1, 1, 1]), np.float32)
    tex = _img(g, cache, pbr.get('baseColorTexture'))
    if world and name in ('asfalt','kaldirim','kaldirim2','parke','serit'):
        path = os.path.join(RES, 'World', 'LR34_' + ('kaldirim' if name == 'kaldirim2' else name) + '.jpg')
        if os.path.isfile(path):
            if path not in cache:
                with Image.open(path) as im:
                    cache[path] = Tex(s2l(np.asarray(im.convert('RGB'), np.float32) / 255.0))
            tex = cache[path]
    etex = _img(g, cache, m.get('emissiveTexture'))
    ef = np.array(m.get('emissiveFactor', [0, 0, 0]), np.float32)
    rough = pbr.get('roughnessFactor', 1.0); metal = pbr.get('metallicFactor', 1.0)
    kind = 'lit'
    if m.get('alphaMode') == 'BLEND':
        kind = 'lit'
    elif name == 'arka':
        kind = 'unlit'
    elif world and name in ROAD_MATS:
        kind = 'water' if name == 'su' else 'road'
    if etex is not None:
        ecol = s2l(ef) if ef.max() > 0 else np.ones(3, np.float32)
    else:
        ecol = s2l(np.clip(ef * 2.2, 0, 1)) * (max(1.0, float((ef * 2.2).max())) ** 2.2)
    nm = name.lower()
    sm = 1 - rough
    if 'paint' in nm or 'body' in nm or 'boya' in nm:
        sm = 0.9; metal = min(metal, 0.75)
    elif 'glass' in nm or nm == 'cam' or 'window' in nm:
        sm = 0.97; metal = 0
    elif 'tire' in nm or 'lastik' in nm:
        sm = 0.16; metal = 0
    if kind == 'unlit':
        # LR/Unlit draws _EmissionMap * _EmissionColor only
        return sc.mat('old_' + str(id(g)) + ('world_' if world else 'car_') + name, kind='unlit', col=np.zeros(3), etex=etex or tex, ecol=ecol)
    return sc.mat('old_' + str(id(g)) + ('world_' if world else 'car_') + name, kind=kind, col=bc[:3], tex=tex, etex=etex, ecol=ecol, smooth=sm,
                  metal=metal, wetboost=1.6 if name == 'su' else 1.0)


def add_glb(sc, path, offsets=((0, 0, 0),), cache=None, world=True, skip=(), only=None, rot180=False):
    g = GlbIn(path)
    cache = cache if cache is not None else {}
    tris = 0
    prims = g.world_prims()
    for nname, mname, Pw, Nw, UV, I in prims:
        if nname in skip:
            continue
        if only is not None and nname not in only:
            continue
        mi = gl_material_old(sc, g, mname, cache, world)
        P = Pw.copy(); P[:, 0] *= -1
        N = Nw.copy() if Nw is not None else np.tile([0, 1.0, 0], (len(P), 1))
        N[:, 0] *= -1
        if rot180:
            P[:, 0] *= -1; P[:, 2] *= -1; N[:, 0] *= -1; N[:, 2] *= -1
        for off in offsets:
            sc.add(P + np.asarray(off, np.float32), N, UV, I, mi)
            tris += len(I)
    return tris


def add_car(sc, carfile, pos, cache=None, rot180=False):
    path = os.path.join(RES, 'Cars', carfile)
    return add_glb(sc, path, offsets=(pos,), cache=cache, world=False, rot180=rot180)


def old_track_scene(tid, z0=-300, z1=600, cars=True):
    t = OLD_TRACKS[tid]
    sc = Scene(); env_from_track(sc, t)
    path = os.path.join(RES, 'World', tid + '.bytes')
    L = t['tile']
    ks = [k for k in range(-1, 8) if k * L + L > z0 and k * L - L < z1]
    cache = {}
    add_glb(sc, path, offsets=[(0, 0, k * L) for k in ks], cache=cache, skip=('Backdrop',))
    add_glb(sc, path, offsets=[(0, 0, 0)], cache=cache, only=('Backdrop',))
    lj = json.load(open(os.path.join(RES, 'World', tid + '_lights.json')))
    for k in ks:
        for a in lj:
            col = np.array(a[3:6]) * 0.3 + np.array([1, 0.90, 0.78]) * 0.7     # WorldManager.AddLights ile ayni
            inten = np.clip(a[6] * 0.42, 0.6, 5) * 0.72; rng = np.clip(np.sqrt(a[6]) * 5.2, 6, 22)
            sc.lights.append(((-a[0], a[1], a[2] + k * L), s2l(np.clip(col * inten, 0, 50) / max(1, inten)) * inten ** 2.2, rng))
    # WorldManager.BuildLightPools: additive radial quads under every lamp (one mesh per tile)
    yy, xx = np.mgrid[0:64, 0:64]
    d = np.sqrt(((xx + 0.5) / 64 - 0.5) ** 2 + ((yy + 0.5) / 64 - 0.5) ** 2) * 2
    a = np.clip(1 - d, 0, 1); a = a * a * (3 - 2 * a)
    rad = Tex(np.dstack([np.ones((64, 64, 3)), a]).astype(np.float32))
    gm = sc.mat('pool', kind='glow', tex=rad, tint=s2l(np.array([1.0, 0.74, 0.48])) * 0.16)
    for k in ks:
        for a_ in lj:
            if a_[1] < 1.5:
                continue
            r = np.clip(np.sqrt(a_[6]) * 2.4, 3, 6.5); x = -a_[0]; z = a_[2] + k * L
            y = 0.165 if abs(x) > 5.3 else 0.012
            P = [(x - r, y, z - r), (x + r, y, z - r), (x + r, y, z + r), (x - r, y, z + r)]
            sc.add(P, [(0, 1, 0)] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [[0, 2, 1], [0, 3, 2]], gm)
    if cars:
        add_car(sc, 'ayaz_gt_lod1.bytes', (1.75, 0, -2.4), cache)
        add_car(sc, 'doruk_20t_lod1.bytes', (-1.75, 0, -1.2), cache)
    return sc.finalize()
