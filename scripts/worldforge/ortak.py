#!/usr/bin/env python3
"""Harita dokularini tek kopyaya indirir.

Haritalara gomulu ortak ya da buyuk dokular Resources/World/Ortak altina bir kez yazilir, GLB icinde
images[i].uri = "World/Ortak/<ad>_<ozet>" kalir (Resources yolu, uzantisiz). GlbLoader ve GlbIn bunu okur.
Buyuk PNG'ler (saydam degil) JPG 95, 4:4:4 olur. Tekrar calistirmak zararsizdir.
Kullanim: python3 scripts/worldforge/ortak.py
"""
import glob, hashlib, io, json, os, re, struct, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.abspath(os.path.join(HERE, '..', '..', 'unity-game', 'Assets', '_Project', 'Resources'))
OUT = os.path.join(RES, 'World', 'Ortak')
BIG = 200_000


def read(path):
    d = open(path, 'rb').read()
    n = struct.unpack('<I', d[12:16])[0]
    return json.loads(d[20:20 + n]), d[28 + n:28 + n + struct.unpack('<I', d[20 + n:24 + n])[0]]


def view(j, b, i):
    v = j['bufferViews'][i]
    o = v.get('byteOffset', 0)
    return b[o:o + v['byteLength']]


def write(path, j, b):
    h = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode()
    h += b' ' * (-len(h) % 4)
    with open(path + '.tmp', 'wb') as f:
        f.write(struct.pack('<4sIIII', b'glTF', 2, 28 + len(h) + len(b), len(h), 0x4E4F534A) + h
                + struct.pack('<II', len(b), 0x004E4942) + b)
    os.replace(path + '.tmp', path)


def main():
    os.makedirs(OUT, exist_ok=True)
    tracks = sorted(glob.glob(os.path.join(RES, 'World', '*.bytes')))
    data = {p: read(p) for p in tracks}
    count = {}
    for j, b in data.values():
        for im in j.get('images', []):
            if 'bufferView' in im:
                k = hashlib.md5(view(j, b, im['bufferView'])).hexdigest()
                count[k] = count.get(k, 0) + 1
    names = {}
    for p, (j, b) in data.items():
        moved = False
        for im in j.get('images', []):
            if 'bufferView' not in im:
                continue
            raw = view(j, b, im['bufferView'])
            k = hashlib.md5(raw).hexdigest()
            if count[k] < 2 and len(raw) < BIG:
                continue
            if k not in names:
                out, src = raw, Image.open(io.BytesIO(raw))
                if len(raw) >= BIG and src.mode == 'RGB':
                    buf = io.BytesIO()
                    src.save(buf, 'JPEG', quality=95, subsampling=0, optimize=True)
                    if len(buf.getvalue()) < len(raw) * 0.8:
                        out = buf.getvalue()
                        a, c = np.asarray(src, 'f4'), np.asarray(Image.open(io.BytesIO(out)), 'f4')
                        psnr = 10 * np.log10(255 ** 2 / max(((a - c) ** 2).mean(), 1e-9))
                        print('%-22s %6d KB -> %5d KB  PSNR %.1f' % (im.get('name'), len(raw) // 1024, len(out) // 1024, psnr))
                nm = re.sub(r'\W+', '_', im.get('name', 'doku').replace('.png', '')) + '_' + k[:8]
                q = os.path.join(OUT, nm + '.bytes')
                open(q, 'wb').write(out)
                guid = hashlib.md5(('LR/World/Ortak/' + nm).encode()).hexdigest()
                open(q + '.meta', 'w').write('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n' % guid)
                names[k] = ('World/Ortak/' + nm, 'image/jpeg' if out[:2] == b'\xff\xd8' else 'image/png')
            im['uri'], im['mimeType'] = names[k]
            del im['bufferView']
            moved = True
        if not moved:
            continue
        # kullanilmayan gorunumleri at, ikiliyi sikistir
        refs = j['accessors'] + [i for i in j['images'] if 'bufferView' in i]
        new, views, m = bytearray(), [], {}
        for r in refs:
            o = r['bufferView']
            if o not in m:
                new.extend(bytes(-len(new) % 4))
                m[o] = len(views)
                views.append(dict(j['bufferViews'][o], byteOffset=len(new)))
                new.extend(view(j, b, o))
            r['bufferView'] = m[o]
        new.extend(bytes(-len(new) % 4))
        j['bufferViews'] = views
        j['buffers'][0]['byteLength'] = len(new)
        write(p, j, bytes(new))
    used = {im['uri'].split('/')[-1] for p in tracks for im in read(p)[0].get('images', []) if 'uri' in im}
    have = {os.path.basename(f)[:-6] for f in glob.glob(OUT + '/*.bytes')}
    assert used <= have, used - have
    for extra in have - used:
        print('kullanilmiyor:', extra)
    print('World toplam %.1f MB' % (sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(os.path.join(RES, 'World')) for f in fs) / 1e6))


if __name__ == '__main__':
    main()
