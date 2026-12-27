"""Arac kartlari: python3 scripts/kart21.py  -> Resources/UI/Cars/k_<id>.png (640x360, uretim cizimi)."""
import sys
from pathlib import Path
sys.path[:0]=[str(Path(__file__).parent/'isin')]
from isin import Sahne
from PIL import Image
R=Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources'
for y in sorted((R/'Cars').glob('*.bytes')):
    c=y.stem
    if c.endswith('_lod1') or (sys.argv[1:] and c not in sys.argv[1:]): continue
    Sahne.glb(y).ciz((.78,.28,1.),W=1280,H=720,spp=16).resize((640,360),Image.LANCZOS).save(R/'UI/Cars'/('k_%s.png'%c)); print(c,flush=True)
