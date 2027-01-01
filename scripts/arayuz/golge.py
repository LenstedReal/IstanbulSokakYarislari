"""arac kartlarina temas golgesi: tekerlek izi (dar, koyu) + govde alti (genis, yumusak). Kart ayni kalir, yalniz zemin pikselleri koyulasir."""
import sys,os,glob;K=os.path.dirname(os.path.abspath(__file__));sys.path[:0]=[K,os.path.join(K,'..')]
import kart_yeni as Y,numpy as np,cv2
from geo import MeshBuilder
from isin import Sahne
def golge(c,giris,cikis):
    P,N,U,T,MI,mats,ad,k=Y.yukle(Y.C+c+'.bytes');V=np.concatenate(P);F=np.concatenate(T);W,H=640,360
    S0=Sahne(V,np.concatenate(N),np.concatenate(U),F,np.concatenate(MI),mats,ad);kam,fl=S0.kamera((.78,.26,1.),(0,.5,0),24.,1088,612,None,.90)
    B=MeshBuilder();B.quad('zemin',(-14,0,14),(28,0,0),(0,0,-28),(0,0,9,9));p,n,u,t=B.arrays()['zemin'];zi=len(mats)
    S=Sahne(np.concatenate([V,p]),np.concatenate(N+[n]),np.concatenate(U+[u]),np.concatenate([F,np.asarray(t).reshape(-1,3)+k]),np.concatenate(MI+[np.full(2,zi)]),[dict(base=(0,0,0),metal=0,rough=1) for _ in mats]+[dict(base=(0,0,0),metal=0,rough=1,emis=(1,1,1))],ad+['zemin'])
    q=2;_,m,_=S.ham(kam,fl*(W*q)/1088,W*q,H*q,4,0,zemin=0);m=cv2.resize(np.clip(m[...,0]/m.max(),0,1).astype('f4'),(W,H),interpolation=cv2.INTER_AREA)
    # zemin izi: 2 cm'lik harita, x -2..2, z -3.5..3.5
    G=50;gw,gh=400,500;t3=V[F];ym=t3[...,1].min(1);px=np.round((t3[...,[0,2]]+(4,5))*G*8).astype('i4')
    def iz(y0):
        a=np.zeros((gh,gw),'u1')
        for tr in px[ym<y0]:cv2.fillConvexPoly(a,tr,255,shift=3)
        return a.astype('f4')/255
    tek,gov=iz(.05),iz(.42);gov=cv2.morphologyEx(gov,cv2.MORPH_CLOSE,np.ones((25,25)));b=lambda a,s:cv2.GaussianBlur(a,(0,0),s*G)
    g=(1-.92*np.clip(b(cv2.dilate(tek,np.ones((5,5))),.035)*1.25,0,1))*(1-.40*np.clip(b(tek,.12)*1.8,0,1))*(1-.72*np.clip(b(gov,.10),0,1))*(1-.30*b(gov,.32))
    e,r,u_,f=[np.array(kam[i:i+3],float) for i in(0,3,6,9)];fk=fl*W/1088;yy,xx=np.mgrid[0:H,0:W]
    d=f+((xx+.5-W/2)/fk)[...,None]*r-((yy+.5-H/2)/fk)[...,None]*u_;s=np.where(d[...,1]<-1e-4,-e[1]/np.minimum(d[...,1],-1e-4),1e3);w=e+d*s[...,None]
    k_=cv2.remap(g.astype('f4'),((w[...,0]+4)*G).astype('f4'),((w[...,2]+5)*G).astype('f4'),cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=1.)
    k_=1-(1-k_)*m;im=cv2.imread(giris).astype('f4');cv2.imwrite(cikis,(im*(k_[...,None]**.8)+.5).clip(0,255).astype('u1'))
if __name__=='__main__':
    a,b=sys.argv[1:3];os.makedirs(b,exist_ok=True)
    for y in sorted(glob.glob(a+'/k_*.png')):
        c=os.path.basename(y)[2:-4]
        if sys.argv[3:] and c not in sys.argv[3:]:continue
        golge(c,y,f'{b}/k_{c}.png');print(c,flush=True)
