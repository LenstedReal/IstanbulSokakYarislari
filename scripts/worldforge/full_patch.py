#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - environment pass on the shipped track GLBs (reads /home/claude/work/worldbackup).

Per track:
 1) the props on the camera side of the road (Unity x 2.7..8.8: cones, fences, barriers, bins, tyres) are removed
    from StartArea/Props, so the 2.5D race camera (Stage.UpdateRace, x = 8.4) sees the cars unobstructed,
 2) 'Skyline' (child of Backdrop, parallax with it): lit city blocks, mosques with domes and minarets; bogaz also gets
    the red-lit bridge; kadikoy has its own peninsula layout with a Galata-style tower and ferries (skyline_patch.build),
 3) 'Extras' (root child, so it is copied with every tile; all inside one tile period): tram rails in the road
    (taksim, beyoglu, kadikoy), parked cars on the far kerb lane (x = -4.3, clear of the race lanes at +-1.75), trees
    (plane trees; palms on kadikoy), kadikoy ferry pier with lamps. Extra lamps are appended to <track>_lights.json.
Nothing is placed on the camera side (Unity x > 2.7) except below 0.05 m.

Usage: python3 full_patch.py
"""
import json, math, os, struct, sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from geo import MeshBuilder
import skyline_patch as SP

BACKUP = SP.BACKUP
OUT = SP.OUT
PERIOD = {'bogaz': (-120.0, 280.0), 'kadikoy': (-120.0, 280.0), 'taksim': (-120.0, 280.0), 'beyoglu': (-90.0, 230.0)}
BLOCK_MATS = {'koni', 'koni_band', 'bariyer_k', 'bariyer_m', 'bariyer_r', 'bariyer_s', 'cop_ahsap', 'kutu_e', 'lastik',
              'sari_siyah', 'uyari', 'yangin', 'durak_cam', 'reklam', 'celik', 'ahsap2', 'sm_beyaz', 'sm_cam', 'sm_kirmizi', 'pirinc'}

EXTRA_MATS = {
    'pk_boya_k': ((0.35, 0.03, 0.03), (0, 0, 0), 0.4, 0.3),
    'pk_boya_b': ((0.75, 0.75, 0.76), (0, 0, 0), 0.4, 0.3),
    'pk_boya_s': ((0.02, 0.02, 0.025), (0, 0, 0), 0.4, 0.3),
    'pk_boya_l': ((0.04, 0.09, 0.25), (0, 0, 0), 0.4, 0.3),
    'pk_boya_g': ((0.25, 0.26, 0.27), (0, 0, 0), 0.6, 0.3),
    'pk_lastik': ((0.03, 0.03, 0.03), (0, 0, 0), 0.0, 0.85),
    'pk_cam': ((0.02, 0.025, 0.03), (0, 0, 0), 0.0, 0.05),
    'pk_stop': ((0.4, 0.0, 0.0), (0.7, 0.02, 0.02), 0.0, 0.4),
    'agac_kabuk': ((0.05, 0.04, 0.03), (0, 0, 0), 0.0, 0.9),
    'agac_yaprak': ((0.014, 0.023, 0.012), (0, 0, 0), 0.0, 0.7),
    'palmiye_yaprak': ((0.016, 0.026, 0.013), (0, 0, 0), 0.0, 0.6),
    'iskele_ahsap': ((0.18, 0.12, 0.08), (0, 0, 0), 0.0, 0.7),
    'iskele_cati': ((0.12, 0.13, 0.14), (0, 0, 0), 0.3, 0.5),
    'iskele_isik': ((0.5, 0.42, 0.3), (0.85, 0.65, 0.4), 0.0, 0.4),
    'yol_kedigozu_a': ((0.5, 0.3, 0.05), (0.9, 0.5, 0.08), 0.0, 0.3),
    'yol_kedigozu_b': ((0.6, 0.6, 0.6), (0.6, 0.62, 0.6), 0.0, 0.3),
    'tabela_kasa': ((0.04, 0.04, 0.045), (0, 0, 0), 0.5, 0.5),
}


def car(B, x, z, paint, flip=False):
    d = -1 if flip else 1
    B.box(paint, (x, 0.62, z), (1.78, 0.62, 4.3))
    B.box(paint, (x, 1.13, z - 0.2 * d), (1.6, 0.42, 2.2), faces='xXY')
    B.box('pk_cam', (x, 1.13, z - 0.2 * d), (1.56, 0.4, 2.24), faces='zZ')
    B.box('pk_cam', (x, 1.13, z - 0.2 * d), (1.62, 0.3, 1.9), faces='xX')
    for sx in (-1, 1):
        for sz in (-1.35, 1.35):
            B.cyl('pk_lastik', (x + sx * 0.82, 0.34, z + sz), 0.34, 0.34, 0.24, seg=8, axis='x' if sx > 0 else '-x', cap=True)
    B.box('pk_stop', (x, 0.72, z - 2.16 * d), (1.5, 0.12, 0.03))


def plane_tree(B, x, z, rng, h=6.5):
    B.cyl('agac_kabuk', (x, 0.15, z), 0.22, 0.14, h * 0.55, seg=6, cap=False)
    # irregular canopy: several merged blobs of different size and height
    for k in range(6):
        ox, oz = rng.uniform(-1.3, 1.3), rng.uniform(-1.3, 1.3)
        r = rng.uniform(0.9, 1.6)
        B.sphere('agac_yaprak', (x + ox, h * 0.6 + rng.uniform(-0.3, 1.4), z + oz), r, seg=7, rings=4, squash=rng.uniform(0.65, 0.9))


def palm(B, x, z, rng, h=7.5):
    B.cyl('agac_kabuk', (x, 0.15, z), 0.2, 0.15, h, seg=6, cap=False)
    for i in range(7):
        a = 2 * math.pi * i / 7 + rng.uniform(-0.2, 0.2)
        ca, sa = math.cos(a), math.sin(a)
        L = rng.uniform(2.4, 3.0)
        top = np.array([x, h + 0.1, z])
        tip = top + np.array([ca * L, -1.1, sa * L])
        side = np.array([-sa, 0, ca]) * 0.35
        P = [top - side * 0.3, top + side * 0.3, (top + tip) / 2 + side + [0, 0.35, 0], tip, (top + tip) / 2 - side + [0, 0.35, 0]]
        B.add('palmiye_yaprak', P, [(0, 1, 0)] * 5, [(0, 0)] * 5, [[0, 1, 2], [0, 2, 3], [0, 3, 4]])


def rails(B, z0, z1):
    for rx in (-0.72, 0.72):
        B.box('ray', (rx, 0.012, (z0 + z1) / 2), (0.08, 0.024, z1 - z0), faces='xXY')


def pier(B, z0, lamps):
    """Kadikoy ferry pier off the promenade (Unity -x): deck, pavilion with lit band, lamps."""
    zc = z0 + 14
    B.box('iskele_ahsap', (-24.0, 0.05, zc), (26.0, 0.3, 12.0), faces='xXzZY')
    for px in (-14, -20, -26, -32):
        for pz in (zc - 5.5, zc + 5.5):
            B.cyl('iskele_ahsap', (px, -2.2, pz), 0.25, 0.25, 2.2, seg=6, cap=False)
    B.box('iskele_cati', (-30.0, 2.2, zc), (9.0, 4.0, 10.0), faces='xXzZ')
    B.box('iskele_isik', (-25.45, 2.9, zc), (0.1, 0.8, 9.0), faces='X')
    B.box('iskele_cati', (-30.0, 4.5, zc), (11.0, 0.5, 12.0))
    for pz in (zc - 5.6, zc + 5.6):
        for px in (-14.0, -22.0):
            B.cyl('iskele_cati', (px, 0.2, pz), 0.06, 0.05, 3.6, seg=6, cap=False)
            B.box('iskele_isik', (px, 3.9, pz), (0.3, 0.35, 0.3))
            lamps.append([px, 3.7, pz])


SIGN_NAMES = ['ÇINAR BÜFE', 'GALATA KAHVESİ', 'LODOS ECZANE', 'KUZEY LOKANTA', 'PERA FIRIN', 'GECE DÖNER', 'MAVİ BERBER',
              'POYRAZ KİTABEVİ', 'YILDIZ TUHAFİYE', 'KORDON BALIK', 'LALE ÇİÇEKÇİ', 'MODA PASTANESİ', 'AYIŞIĞI MEYHANE',
              'HAMSİ KEBAP', 'RIHTIM ÇAY EVİ', 'SOKAK OPTİK']
SIGN_STYLE = [0, 1, 2, 7, 3, 0, 4, 1, 5, 4, 5, 6, 1, 0, 2, 7]


def sign_atlas():
    """1024x512: 16 lightbox faces (256x64, 4 x 8 grid with spare rows). Returns PNG bytes and uv rects."""
    import io
    import tex as TX
    from PIL import Image
    rng = np.random.default_rng(7)
    W, H, cw, ch = 1024, 512, 256, 64
    alb = np.zeros((H, W, 3), np.float32); emi = np.zeros((H, W, 3), np.float32)
    uvs = []
    for i, name in enumerate(SIGN_NAMES):
        c = TX.sign(rng, cw, ch, name, style=SIGN_STYLE[i])
        x, y = (i % 4) * cw, (i // 4) * ch
        alb[y:y + ch, x:x + cw] = c.a
        emi[y:y + ch, x:x + cw] = np.maximum(c.e, c.a * 0.25)
        uvs.append(((x + 1) / W, (y + 1) / H, (x + cw - 1) / W, (y + ch - 1) / H))
    # the lightbox texture is used for both albedo and emission: store emission (signs are self-lit)
    im = Image.fromarray((np.clip(emi, 0, 1) * 255 + 0.5).astype(np.uint8))
    b = io.BytesIO(); im.save(b, 'PNG', optimize=True)
    return b.getvalue(), uvs


SIGN_UV = None


def lightbox(B, x, y, z, w, idx, face=1.0):
    """Sign box on the far side facing the road (+x). Text reads left to right from the race camera."""
    u = SIGN_UV[idx % len(SIGN_UV)]
    h = w * 0.25
    B.box('tabela_kasa', (x - 0.1, y + h / 2, z + w / 2), (0.2, h + 0.08, w + 0.08), faces='zZYy')
    B.quad('tabela', (x + 0.005, y, z), (0, 0, w), (0, h, 0), u, n=(1, 0, 0))


def kiosk(B, x, z, idx):
    B.box('iskele_cati', (x - 1.2, 1.25, z + 1.3), (2.4, 2.2, 2.6), faces='xXzZY')
    B.box('iskele_isik', (x + 0.01, 1.2, z + 1.3), (0.02, 1.0, 1.9), faces='X')
    B.box('iskele_cati', (x - 1.1, 2.42, z + 1.3), (2.9, 0.14, 3.0))
    lightbox(B, x + 0.05, 2.5, z, 2.6, idx)


def extras(tid, lamps):
    z0, L = PERIOD[tid]
    rng = np.random.default_rng(100 + len(tid))
    B = MeshBuilder()
    if tid in ('taksim', 'beyoglu', 'kadikoy'):
        rails(B, z0, z0 + L)
    # drag strip: solid lane edge lines (+5 mm, existing 'serit' wet paint) and road studs every 6 m
    zz = z0
    while zz < z0 + L - 1e-3:
        ze = min(zz + 10.0, z0 + L)
        for ex in (-3.55, 3.55):
            B.quad('serit', (ex - 0.06, 0.005, zz), (0.12, 0, 0), (0, 0, ze - zz), n=(0, 1, 0))
        zz = ze
    zz = z0 + 1.5
    while zz < z0 + L - 1:
        for ex in (-3.72, 3.72):
            B.box('yol_kedigozu_a', (ex, 0.012, zz), (0.12, 0.024, 0.09), faces='xXzZY')
        B.box('yol_kedigozu_b', (0.0, 0.012, zz + 3.0), (0.12, 0.024, 0.09), faces='xXzZY')
        zz += 6.0
    paints = ['pk_boya_k', 'pk_boya_b', 'pk_boya_s', 'pk_boya_l', 'pk_boya_g']
    # parked cars on the far kerb lane, away from the start/finish zone of the base tile (|z| < 45)
    z = z0 + 6
    while z < z0 + L - 6:
        if abs(z) > 45 and rng.random() < 0.55:
            car(B, -4.35, z, paints[rng.integers(len(paints))], flip=rng.random() < 0.3)
            z += rng.uniform(5.2, 6.5)
        else:
            z += rng.uniform(8, 18)
    # trees on the far side
    tx = {'bogaz': -7.6, 'kadikoy': -7.4, 'taksim': -12.0, 'beyoglu': None}[tid]
    if tx is not None:
        z = z0 + 9
        while z < z0 + L - 4:
            if tid == 'kadikoy':
                palm(B, tx, z, rng)
            else:
                plane_tree(B, tx + rng.uniform(-0.3, 0.3), z, rng)
            z += rng.uniform(13, 17)
    if tid == 'kadikoy':
        pier(B, 70.0, lamps)
    # shop signs / kiosks on the far side
    k = {'bogaz': 0, 'kadikoy': 5, 'taksim': 2, 'beyoglu': 9}[tid]
    if tid == 'beyoglu':
        z = z0 + 4
        while z < z0 + L - 4:
            lightbox(B, -8.6, rng.uniform(3.0, 3.4), z, rng.uniform(2.4, 3.2), k); k += 1
            z += rng.uniform(7.5, 10.0)
        # plane trees between the lamps and warm balcony lights on the upper floors
        lz = [a[2] for a in json.load(open(os.path.join(BACKUP, 'beyoglu_lights.json'))) if a[0] > 0]
        z = z0 + 7
        while z < z0 + L - 4:
            if all(abs(z - q) > 4 for q in lz):
                plane_tree(B, -7.5, z, rng, h=5.5)
            z += rng.uniform(16, 22)
        for i in range(40):
            bz = rng.uniform(z0 + 2, z0 + L - 2)
            B.box('iskele_isik', (-8.62, rng.choice([6.6, 9.9, 13.2]) + 0.4, bz), (0.12, 0.18, 0.22))
    else:
        sx = {'bogaz': -9.6, 'kadikoy': -9.4, 'taksim': -15.0}[tid]
        step = 26.0 if tid == 'taksim' else 40.0
        z = z0 + 12
        while z < z0 + L - 6:
            if abs(z) > 12:
                kiosk(B, sx, z, k); k += 1
                if tid == 'taksim':
                    lightbox(B, sx - 0.3, 3.4, z + 9.0, 3.4, k); k += 1
                    B.cyl('iskele_cati', (sx - 0.4, 0.15, z + 10.7), 0.08, 0.08, 3.3, seg=6, cap=False)
            z += step + rng.uniform(-4, 6)
    return B


def main():
    for tid in ('bogaz', 'kadikoy', 'taksim', 'beyoglu'):
        d = open(os.path.join(BACKUP, tid + '.bytes'), 'rb').read()
        jl = struct.unpack('<I', d[12:16])[0]
        J = json.loads(d[20:20 + jl])
        bs = 20 + jl
        bl = struct.unpack('<I', d[bs:bs + 4])[0]
        binb = bytearray(d[bs + 8:bs + 8 + bl])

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

        def read(ai, nc, dt):
            a = J['accessors'][ai]; bv = J['bufferViews'][a['bufferView']]
            off = bv.get('byteOffset', 0) + a.get('byteOffset', 0)
            return np.frombuffer(bytes(binb[off:off + a['count'] * nc * np.dtype(dt).itemsize]), dt).reshape(a['count'], nc) if nc > 1 else \
                np.frombuffer(bytes(binb[off:off + a['count'] * np.dtype(dt).itemsize]), dt)

        matnames = [m.get('name') for m in J['materials']]
        # ---- 1) camera-side blockers
        removed = 0
        for n in J['nodes']:
            if n.get('name') not in ('StartArea', 'Props') or 'mesh' not in n:
                continue
            tr = n.get('translation', [0, 0, 0])
            for p in J['meshes'][n['mesh']]['primitives']:
                if matnames[p['material']] not in BLOCK_MATS:
                    continue
                P = read(p['attributes']['POSITION'], 3, np.float32) + np.array(tr, np.float32)
                ct = J['accessors'][p['indices']]['componentType']
                I = read(p['indices'], 1, {5125: np.uint32, 5123: np.uint16}[ct]).astype(np.uint32).reshape(-1, 3)
                c = P[I].mean(1)
                ux = -c[:, 0]
                bad = (ux > 2.7) & (ux < 8.8)
                if bad.any():
                    keep = I[~bad]
                    removed += int(bad.sum())
                    if len(keep) == 0:
                        keep = np.zeros((1, 3), np.uint32)
                    p['indices'] = acc(keep.reshape(-1), 5125, 'SCALAR', 34963)

        def mat(name, base, em, metal=0.0, rough=0.8):
            if name in matnames:
                return matnames.index(name)
            J['materials'].append(dict(name=name, pbrMetallicRoughness=dict(baseColorFactor=list(base) + [1.0], metallicFactor=metal,
                                                                           roughnessFactor=rough), emissiveFactor=list(em)))
            matnames.append(name)
            return len(matnames) - 1

        def add_mesh(name, B, mats, parent):
            prims = []; tris = 0
            for mname, (P, N, U, T) in B.arrays().items():
                if mname in mats:
                    v = mats[mname]
                    mi = mat(mname, v[0], v[1], *(v[2:] if len(v) > 2 else ()))
                else:
                    mi = matnames.index(mname)
                P = P.astype(np.float32).copy(); P[:, 0] *= -1
                N = N.astype(np.float32).copy(); N[:, 0] *= -1
                N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-9
                T = T[:, [0, 2, 1]].astype(np.uint32)
                prims.append(dict(attributes=dict(POSITION=acc(P, 5126, 'VEC3', 34962, True), NORMAL=acc(N, 5126, 'VEC3', 34962),
                                                  TEXCOORD_0=acc(U.astype(np.float32), 5126, 'VEC2', 34962)),
                                  indices=acc(T.reshape(-1), 5125, 'SCALAR', 34963), material=mi, mode=4))
                tris += len(T)
            J['meshes'].append(dict(name=name, primitives=prims))
            J['nodes'].append(dict(name=name, mesh=len(J['meshes']) - 1))
            J['nodes'][parent].setdefault('children', []).append(len(J['nodes']) - 1)
            return tris

        global SIGN_UV
        png, SIGN_UV = sign_atlas()
        J.setdefault('images', []).append(dict(bufferView=view(np.frombuffer(png, np.uint8), None), mimeType='image/png', name='tabela'))
        J['bufferViews'][-1].pop('target', None)
        if 'samplers' not in J:
            J['samplers'] = [dict(wrapS=10497, wrapT=10497, minFilter=9987, magFilter=9729)]
        J.setdefault('textures', []).append(dict(source=len(J['images']) - 1, sampler=0))
        ti = len(J['textures']) - 1
        J['materials'].append(dict(name='tabela', pbrMetallicRoughness=dict(baseColorTexture=dict(index=ti), baseColorFactor=[1, 1, 1, 1],
                                   metallicFactor=0.0, roughnessFactor=0.4), emissiveTexture=dict(index=ti), emissiveFactor=[1.0, 1.0, 1.0]))
        matnames.append('tabela')
        bd = [i for i, n in enumerate(J['nodes']) if n.get('name') == 'Backdrop'][0]
        root = J['scenes'][J.get('scene', 0)]['nodes'][0] if 'scenes' in J else 0
        skyB = SP.build(tid)
        sky_tris = add_mesh('Skyline', skyB, {k: v for k, v in SP.MATS.items()}, bd) if skyB is not None else 0
        lamps = []
        ex_tris = add_mesh('Extras', extras(tid, lamps), EXTRA_MATS, root)
        while len(binb) % 4:
            binb.append(0)
        J['buffers'] = [dict(byteLength=len(binb))]
        js = json.dumps(J, separators=(',', ':')).encode()
        while len(js) % 4:
            js += b' '
        out = struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(js) + 8 + len(binb))
        out += struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(binb), 0x004E4942) + bytes(binb)
        open(os.path.join(OUT, tid + '.bytes'), 'wb').write(out)
        # lights: json is glTF space (WorldManager negates x)
        lj = json.load(open(os.path.join(BACKUP, tid + '_lights.json')))
        for (x, y, z) in lamps:
            lj.append([-x, y, z, 1.0, 0.78, 0.5, 4.0])
        open(os.path.join(OUT, tid + '_lights.json'), 'w').write(json.dumps(lj))
        print('%-8s removed %d blocker tris | skyline %d tris | extras %d tris/tile | +%d lights | %.1f MB' %
              (tid, removed, sky_tris, ex_tris, len(lamps), len(out) / 1e6))


if __name__ == '__main__':
    main()
