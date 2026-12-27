"""Rebuild the four periodic road albedos for Built-in and offline previews."""
from pathlib import Path
import hashlib
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image

OUT = Path(__file__).resolve().parents[2]/'unity-game/Assets/_Project/Resources/World'
N = 1024
rng = np.random.default_rng(34017)
y, x = np.mgrid[:N,:N].astype('f')

def noise(sigma):
    a = gaussian_filter(rng.standard_normal(x.shape, dtype=np.float32), sigma, mode='wrap')
    return a / a.std()

def emit(name, base, relief):
    pixels = np.clip(np.asarray(base) + relief[...,None], 0, 255).astype('uint8')
    p = OUT / ('LR34_' + name + '.jpg')
    Image.fromarray(pixels).save(p, quality=96, subsampling=0)
    meta = Path(str(p)+'.meta')
    if not meta.exists():
        guid = hashlib.sha256(('lr34/'+name).encode()).hexdigest()[:32]
        meta.write_text(f"""fileFormatVersion: 2
guid: {guid}
TextureImporter:
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
  isReadable: 0
  textureType: 0
  textureShape: 1
  maxTextureSize: 1024
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    mipBias: 0
    wrapU: 0
    wrapV: 0
    wrapW: 0
""")
    print(name, pixels.mean(axis=(0,1)))

grit = noise(.46)
emit('asfalt', [51,55,61], 12*grit + 6*noise(1.2) + 3*noise(6) + 4*noise(27)
     + 20*np.maximum(grit-1.45,0) - 12*(noise(1.5)>2.0))

for name, cols, base in [('kaldirim',4,[143,137,131]), ('parke',6,[118,112,106])]:
    w = N/cols
    h = w/2
    b = y + noise(3)*1.3 + noise(.6)*.48
    row = np.floor(b/h).astype(int)
    a = x + row*w/2 + noise(2)*1.15 + noise(.6)*.47
    col = np.floor(a/w).astype(int)
    shade = rng.normal(0,10,(cols*2,cols))[row%(2*cols),col%cols]
    edge = np.minimum(w/2-abs(a%w-w/2), h/2-abs(b%h-h/2))
    chip = edge + noise(1.5)*.82
    face = shade + 6*noise(18) + 5*noise(4) + 8*noise(.48)
    seam = np.clip((chip-1.8)/1.7,0,1)
    relief = face*seam + (-94+9*grit)*(1-seam) + 13*np.exp(-((chip-5)/1.4)**2)
    emit(name, base, relief)

wear = .7*noise(10) + .52*noise(3) + .37*noise(.55)
emit('serit', [226,222,207], 8*grit + 5*noise(7) - 153*np.clip((wear-1.14)*1.25,0,1))
