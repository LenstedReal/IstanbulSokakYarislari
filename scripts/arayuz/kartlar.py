"""21 arac karti (640x360): oyundaki modelden, koyu studyo. python3 kartlar.py"""
import sys,os,glob;sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import kart_yeni as K,cv2,numpy as np
for y in sorted(glob.glob(K.C+'*.bytes')):
    c=os.path.basename(y)[:-6]
    if c.endswith('_lod1') or os.path.exists(f'kart/k_{c}.png'):continue
    im=np.asarray(K.kart(c,1088,612,9))[...,::-1].copy();q=cv2.fastNlMeansDenoisingColored(im,None,3,3,5,11);cv2.imwrite(f'kart/k_{c}.png',cv2.resize(q,(640,360),interpolation=cv2.INTER_AREA));print(c,flush=True)
