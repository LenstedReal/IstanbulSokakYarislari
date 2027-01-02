"""Simge sahnesi: araba, yol ve Bogaz koprusu ayni 3B sahnede, ayni isikta"""
import sys,math
sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__)))
import kart_yeni as K,numpy as np,cv2
from isin import Sahne,seviye,son
import isy_render as IR
MB=K.MeshBuilder
def ortam():
    H,W=256,512;v=(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;U,V=np.meshgrid(u,v);E=np.zeros((H,W,3),'f4')
    t=np.clip(V/.5,0,1)[...,None];E+=(1-t)*np.array([.07,.15,.42])+t*np.array([.26,.34,.62]);E[V>.5]=(.05,.05,.07)
    def soft(u0,v0,wu,wv,c):
        d=np.minimum(abs(U-u0),1-abs(U-u0));m=1/(1+np.exp((d-wu)/.014))*1/(1+np.exp((abs(V-v0)-wv)/.012));E[:]+=m[...,None]*np.array(c)
    soft(.25,.10,.5,.045,(.85,.92,1.1));soft(.0,.37,.05,.07,(1.8,1.8,1.9));soft(.5,.37,.05,.07,(1.8,1.8,1.9))
    for q in(.25,.75):soft(q,.45,.17,.035,(1.5,.66,.22))
    return seviye(E)
def egik(B,m,a,b,r,n=8):          # a->b arasi boru
    a,b=np.array(a,float),np.array(b,float);d=b-a;L=np.linalg.norm(d);d/=L;p=np.cross(d,(0,1,0) if abs(d[1])<.9 else (1,0,0));p/=np.linalg.norm(p);q=np.cross(d,p)
    for i in range(n):
        f=lambda k:r*(math.cos(k*2*math.pi/n)*p+math.sin(k*2*math.pi/n)*q);u,v=f(i),f(i+1);nn=f(i+.5);B.quad(m,a+u,v-u,b-a,n=nn/np.linalg.norm(nn))
def kule(B,z,Y,x0,x1,w,d):       # iki ayak (yukari dogru daralan), iki kusak
    for s in(-1,1):
        n=10
        for i in range(n):
            f=lambda y:(s*(x0+(x1-x0)*y/Y),w*(1-.28*y/Y));ya,yb=Y*i/n,Y*(i+1)/n;(xa,wa),(xb,wb)=f(ya),f(yb)
            B.quad('kule',(xa-wa/2,ya,z+d/2),(wa,0,0),(xb-xa,yb-ya,0),n=(0,0,1));
            for k in(-1,1):B.quad('kule',(xa+k*wa/2,ya,z-d/2),(0,0,d),(xb-xa,yb-ya,0),n=(k,0,0))
            if i:B.box('derz',(xa,ya,z),(wa+.03,.05,d+.03))
        B.box('tepe',(s*x1,Y+.16,z),(w*.95,.34,d*1.1));B.box('kirmizi',(s*x1,Y+.42,z),(.20,.20,.20))
    for f,h in((.955,1.0),(.585,.95)):
        y=Y*f;X=x0+(x1-x0)*f;B.box('kule',(0,y,z),(2*X,h,d*.72));B.box('serit',(0,y-h/2-.03,z+d*.30),(2*X-w,.06,.10))
def sahne(tz=-41.,Y=17.,arabali=True,aci=18.,dx=0.):
    P,N,U,T,MI,ms,ad,o=K.yukle(K.C+'alaz_x1.bytes');nA=len(ms);q=math.radians(aci);R=np.array([[math.cos(q),0,-math.sin(q)],[0,1,0],[math.sin(q),0,math.cos(q)]]);P=[p@R.T+(dx,0,0) for p in P];N=[n@R.T for n in N]
    if not arabali:P,N,U,T,MI,o=[],[],[],[],[],0
    B=MB();yw=6.2
    B.quad('yol',(-yw,0,40),(2*yw,0,0),(0,0,-260),(0,0,3,62))
    for s in(-1,1):
        B.quad('cizgi',(s*5.3-.09,.004,40),(.18,0,0),(0,0,-260))
        for k in range(-60,10):B.quad('cizgi',(s*1.85-.08,.004,k*4+2),(.16,0,0),(0,0,-2.1))
        B.box('bariyer',(s*(yw+.15),.30,-90),(.30,.60,260));B.box('serit',(s*(yw-.02),.52,-90),(.05,.07,260))
        for k in range(-40,16):B.box('metal',(s*(yw+.15),.95,k*2.),(.07,.75,.07))
        B.box('metal',(s*(yw+.15),1.32,-90),(.10,.09,260))
        B.box('bariyer',(s*(yw+1.3),-.15,-90),(2.1,.3,260))
    xt=yw+1.35;kule(B,tz,Y,xt,xt-1.25,1.15,1.5)
    if 1:kule(B,tz-95,Y*1.0,xt,xt-1.25,1.15,1.5)
    for s in(-1,1):
        L=95.;ya=Y+.1;dip=1.9;cab=lambda z:dip+(ya-dip)*(1-2*abs(((z-tz)%L)/L))**2 if False else dip+(ya-dip)*(2*((z-tz)%L)/L-1)**2
        xk=lambda y:s*(xt-1.25*min(1,y/Y));zs=np.r_[np.arange(tz-95,tz+.1,2.5),np.arange(tz+2.,tz+62,2.)]
        pts=[(xk(cab(z)) if z<tz+.01 or True else 0,cab(z) if abs(z-tz)>.01 and abs(z-tz+95)>.01 else ya,z) for z in zs]
        for a,b in zip(pts,pts[1:]):egik(B,'halat',a,b,.15)
        for a in pts:
            if abs(a[2]-tz)>1.2 and abs(a[2]-tz+95)>1.2:egik(B,'aski',(s*(xt-.1),.0,a[2]),a,.028,5)
    g=np.random.default_rng(3).normal(0,1,(512,512));g=cv2.GaussianBlur(g,(0,0),1.1);g/=g.std();l=cv2.GaussianBlur(np.random.default_rng(4).normal(0,1,(512,512)),(0,0),22);l/=l.std()
    dk=(np.clip(66+g*9+l*6,0,255)[...,None]*np.array([.97,1.,1.07])).astype('u1')
    em=dict(metal=0,rough=.5)
    mt=dict(yol=dict(base=(.42,.42,.44),metal=0,rough=.26,tex=dk),cizgi=dict(base=(.86,.84,.78),metal=0,rough=.5),bariyer=dict(base=(.34,.36,.42),metal=0,rough=.6),metal=dict(base=(.42,.45,.52),metal=.6,rough=.4),
      kule=dict(base=(.70,.60,.46),metal=0,rough=.5,emis=(.05,.035,.02)),derz=dict(base=(.50,.46,.40),metal=0,rough=.6),tepe=dict(base=(.62,.57,.5),metal=0,rough=.5),
      halat=dict(base=(1,.16,.03),emis=(1.0,.10,.03),**em),aski=dict(base=(.75,.78,.85),metal=.2,rough=.5),serit=dict(base=(1,.25,.05),emis=(1.5,.30,.05),**em),kirmizi=dict(base=(1,.1,.05),emis=(3,.25,.1),**em))
    for m,(p,n,u,t) in B.arrays().items():
        t=np.asarray(t).reshape(-1,3);P.append(p);N.append(n);U.append(u);T.append(t+o);MI.append(np.full(len(t),len(ms)));ms.append(mt[m]);ad.append(m);o+=len(p)
    return Sahne(*[np.concatenate(q) for q in(P,N,U,T,MI)],ms,ad,env=ortam()),nA
def gok(W,H,hy,fl):
    y=np.mgrid[0:H,0:W][0].astype('f4');x=np.mgrid[0:H,0:W][1].astype('f4');t=((hy-y)/(.56*fl)).clip(0,1)[...,None]
    c=lambda *v:np.array(v,'f4');a=c(255,150,62)*(1-t)**5+c(214,92,88)*(1-t)**2.2*t*1.6+c(24,58,170)*(1-(1-t)**2.2);a=a*(1-.34*t)
    g=np.random.default_rng(8);n=sum(cv2.resize(g.normal(0,1,(4*2**k,2**k)).astype('f4'),(W,H),interpolation=cv2.INTER_CUBIC)/2**(k*.8) for k in range(1,6));n=(n-n.mean())/n.std()
    b=(np.clip(n-.3,0,2)/2)[...,None]*np.clip(1-abs(t-.33)/.33,0,1);return (a+b*c(150,80,70)*.8).clip(0,255)
def cek(e,h,FV,W,H,spp,arabali=True,**kw):
    S,nA=sahne(arabali=arabali,**kw);e,h=np.array(e,float),np.array(h,float);r,u,f=IR.look(e,h);fl=.5*H/math.tan(math.radians(FV)/2)
    # farlarin yola vurusu
    S.isik=[]
    o,em,idm=S.ham(np.concatenate([e,r,u,f]).astype('f4'),fl,W,H,spp,4,L=(-.45,.9,.75),key=(1.25,1.18,1.1),yumusak=.22,zemin=0,gece=0)
    idm=np.asarray(idm).reshape(H,W).astype(int);im=np.asarray(son(o*1.02,em*.45)).copy();im=cv2.fastNlMeansDenoisingColored(im,None,2,2,5,13).astype('f4')
    car=(idm>0)&(idm<=nA);bos=idm==0;uf=np.array([f[0],0,f[2]]);hy=H/2-fl*np.dot(uf,u)/np.dot(uf,f)
    m=cv2.GaussianBlur(bos.astype('f4'),(0,0),.8)[...,None];im=im*(1-m)+gok(W,H,hy,fl)*m
    return im,car,idm,nA
KAM=((0,.80,6.9),(0,1.22,0),41.);ARAC=dict(aci=19.,dx=.0)
def olc(W,**k):
    im,c,i,n=cek(*KAM,W,W,2,**k);ys,xs=np.nonzero(c);return im,c,(xs.min()+xs.max())/2/W-.5,np.hypot(xs-W/2,ys-W/2).max()/(W/2),ys.min()/W,ys.max()/W
if __name__=='__main__':
    for i in range(3):
        im,c,m,r,a,b=olc(400,**ARAC);print(ARAC,round(m,3),'r',round(r,3),round(a,3),round(b,3));ARAC['dx']-=m*5.0
    im,c,_,_=cek(*KAM,900,900,6,**ARAC);im=im.clip(0,255).astype('u1')[...,::-1].copy();cv2.circle(im,(450,450),450,(255,255,255),1);cv2.imwrite('/tmp/k3.jpg',im)
