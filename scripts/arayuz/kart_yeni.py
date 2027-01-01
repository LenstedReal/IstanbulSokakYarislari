"""21 arac karti: dogrudan oyundaki modelden, koyu studyo. python3 kart21.py [id..]"""
import sys,math,io,glob,os
sys.path[:0]=[os.path.join(os.path.dirname(os.path.abspath(__file__)),d) for d in('.','..','../worldforge','../isin')]
import numpy as np,cv2
from PIL import Image
from geo import MeshBuilder
from isy_glb import GlbIn
import isy_render as IR
from isin import Sahne,seviye,son
C=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../../unity-game/Assets/_Project/Resources/Cars/')
def yukle(yol):
    P=[];N=[];U=[];T=[];MI=[];mats=[];ad=[];mid={};k=0;g=GlbIn(yol)
    for nn,mn,V,Nw,UV,I in g.world_prims():
        if mn not in mid:
            ti=g.image_of_material(mn);tx=np.asarray(Image.open(io.BytesIO(ti[0])).convert('RGB')) if ti else None;q=IR.mat_props(mn,g.material(mn),None);q['tex']=tx;mid[mn]=len(mats);mats.append(q);ad.append(mn)
        P.append(V);N.append(Nw);U.append(UV if UV is not None else np.zeros((len(V),2)));T.append(I+k);MI.append(np.full(len(I),mid[mn]));k+=len(V)
    return P,N,U,T,MI,mats,ad,k
def ortam():
    H,W=256,512;v=(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;U,V=np.meshgrid(u,v);E=np.zeros((H,W,3),'f4')+np.array([.030,.032,.040]);E[V>.5]*=.5
    def soft(u0,v0,wu,wv,c):
        d=np.minimum(abs(U-u0),1-abs(U-u0));m=1/(1+np.exp((d-wu)/.004))*1/(1+np.exp((abs(V-v0)-wv)/.006));E[:]+=m[...,None]*np.array(c)
    for i in range(4):soft(.125+i*.25,.12,.10,.05,(3.0,3.1,3.3))
    for i in range(4):soft(i*.25,.36,.045,.055,(2.6,2.7,2.9) if i%2 else (2.8,1.0,.25))
    return seviye(E)
def kart(c,W=1280,H=720,spp=16):
    P,N,U,T,MI,mats,ad,k=yukle(C+c+'.bytes');V=np.concatenate(P);S0=Sahne(V,np.concatenate(N),np.concatenate(U),np.concatenate(T),np.concatenate(MI),mats,ad)
    kam,fl=S0.kamera((.78,.26,1.),(0,.5,0),24.,W,H,None,.90)
    B=MeshBuilder();B.quad('zemin',(-14,0,14),(28,0,0),(0,0,-28),(0,0,9,9));zb=V[:,2].min()-1.5
    pos=kam[:3];f=kam[9:12] if len(kam)>=12 else None;r=np.array([1,0,-.78]);r/=np.linalg.norm(r);b=-np.array([.78,0,1.]);b/=np.linalg.norm(b)
    o=b*7.5-r*14;B.quad('duvar',o,r*28,(0,9,0),(0,0,1,1))
    for y,h,m in((.62,.022,'turuncu'),(.70,.010,'beyaz')):B.quad(m,b*7.44-r*14+(0,y,0),r*28,(0,h,0),(0,0,1,1))
    ek=dict(zemin=dict(base=(.030,.031,.036),metal=0,rough=.20,cc=.4),duvar=dict(base=(.022,.023,.028),metal=0,rough=.7),turuncu=dict(base=(1,.3,.03),metal=0,rough=.5,emis=(2.2,.55,.05)),beyaz=dict(base=(1,1,1),metal=0,rough=.5,emis=(1.2,1.25,1.35)))
    for m,(p_,n_,u_,t_) in B.arrays().items():
        P.append(p_);N.append(n_);U.append(u_);T.append(np.asarray(t_).reshape(-1,3)+k);MI.append(np.full(len(np.asarray(t_).reshape(-1,3)),len(mats)));k+=len(p_);mats.append(ek[m]);ad.append(m)
    S=Sahne(np.concatenate(P),np.concatenate(N),np.concatenate(U),np.concatenate(T),np.concatenate(MI),mats,ad,env=ortam())
    o,e,_=S.ham(kam,fl,W,H,spp,3,L=(.35,1,.6),key=(1.5,1.5,1.55),yumusak=.12,zemin=0,gece=1);return son(o*1.25,e*.5)
if __name__=='__main__':os.makedirs('kart',exist_ok=True)
if __name__=='__main__':
    for y in sorted(glob.glob(C+'*.bytes')):
        c=os.path.basename(y)[:-6]
        if c.endswith('_lod1') or (sys.argv[1:] and c not in sys.argv[1:]):continue
        im=kart(c);im.save('/tmp/kham.png');q=cv2.fastNlMeansDenoisingColored(np.asarray(im)[...,::-1].copy(),None,3,3,5,13);cv2.imwrite(f'kart/k_{c}.png',cv2.resize(q,(960,540),interpolation=cv2.INTER_AREA));print(c,flush=True)
