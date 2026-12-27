"""Hizli onizleme cizici (isin.c sarmalayicisi). Malzeme kurallari isy_render.mat_props ile ayni: LRMaterials.Tune.

    s=Sahne.glb('arac.bytes'); im=s.ciz((.62,.24,1.),W=1000,H=560)
Cikti studyo cizimidir, oyun ekrani degildir.
"""
import ctypes as C,hashlib,io,math,os,subprocess,sys
from pathlib import Path
import numpy as np,cv2
from PIL import Image
H_=Path(__file__).parent;sys.path[:0]=[str(H_.parent)]
from isy_glb import GlbIn
import isy_render as IR
def _lib():
    src=(H_/'isin.c').read_bytes();so=Path('/tmp/isin_%s.so'%hashlib.md5(src).hexdigest()[:10])
    if not so.exists():
        t=so.with_suffix('.%d'%os.getpid());subprocess.run(['gcc','-O3','-march=native','-ffast-math','-fno-finite-math-only','-shared','-fPIC','-o',str(t),str(H_/'isin.c'),'-lm','-lpthread'],check=True);os.replace(t,so)
    L=C.CDLL(str(so));L.sahne_kur.restype=C.c_void_p;return L
LIB=_lib()
MAT=np.dtype([('base','f4',3),('metal','f4'),('rough','f4'),('cc','f4'),('emis','f4',3),('alpha','f4'),('tex','i4'),('etex','i4'),('ntex','i4'),('tur','i4'),('bump','f4'),('pad','f4',3)])
p=lambda a:a.ctypes.data_as(C.c_void_p)
def seviye(E):
    """puruzluluk icin bulanik ortam seviyeleri"""
    h,w=E.shape[:2];o=[E];k=w/512
    for s in(3,8,18,40):
        q=np.concatenate([E[:,-w//2:],E,E[:,:w//2]],1);o.append(cv2.GaussianBlur(q,(0,0),s*k,sigmaY=s*k*.5)[:,w//2:w//2+w])
    return np.ascontiguousarray(np.stack(o),np.float32)
def studyo(W=1024,H=512):
    """Otomobil studyosu: tavanda yumusak kenarli genis panel, yanlarda uzun serit, arkada kontur isigi."""
    u=(np.arange(W)+.5)/W;v=(np.arange(H)+.5)/H;th,ph=np.meshgrid(v*np.pi,(u-.5)*2*np.pi,indexing='ij');x,y,z=np.sin(th)*np.sin(ph),np.cos(th),np.sin(th)*np.cos(ph)
    E=np.zeros((H,W,3));sk=np.clip(y,0,1)[...,None];E+=(np.array([.030,.032,.038])+np.array([.05,.055,.065])*sk)*(y>=0)[...,None]+np.array([.012,.012,.013])*(y<0)[...,None]
    E+=.10*np.exp(-(y/.05)**2)[...,None]*np.array([.9,.95,1.])
    sf=lambda v,a,b,w:np.clip((v-a)/w+.5,0,1)*np.clip((b-v)/w+.5,0,1);ss=lambda t:t*t*(3-2*t)
    yy=np.maximum(y,1e-3);px,pz=x/yy,z/yy
    pan=ss(sf(px,-.50,.50,.22))*ss(sf(pz,-1.25,1.25,.40))*(y>.2);E+=(1.75*pan*(1-.35*np.abs(pz)/1.25))[...,None]*np.array([1.,.99,.97])
    el=np.degrees(np.arcsin(np.clip(y,-1,1)))
    for sg in(-1,1):
        az=np.degrees(np.arctan2(z,sg*x));E+=(2.0*ss(sf(el,13,21,2.4))*ss(sf(az,-68,68,12)))[...,None]*np.array([1.,1.,1.02]);E+=(1.1*ss(sf(el,34,37.5,1.6))*ss(sf(az,-42,42,9)))[...,None]
    a0=np.degrees(np.arctan2(x,z))
    for a,i,c in((35,1.9,(1.,.97,.92)),(-150,1.9,(.85,.92,1.)),(150,1.5,(1,1,1))): d=(a0-a+180)%360-180;E+=(i*ss(sf(d,-6,6,3))*ss(sf(el,2,50,6)))[...,None]*np.array(c)
    return seviye(E.astype(np.float32))
_ENV=None
class Sahne:
    def __init__(s,P,N,UV,T,M,mats,names,dugum=(),env=None):
        """mats: dict listesi (base,metal,rough,cc,emis,alpha,[tex,etex,ntex: uint8 dizi],bump)"""
        global _ENV
        if env is None:
            if _ENV is None:_ENV=studyo()
            env=_ENV
        s.P=np.ascontiguousarray(P,np.float32);N=np.asarray(N,np.float32);s.N=np.ascontiguousarray(N/(np.linalg.norm(N,axis=1)[:,None]+1e-12),np.float32);s.UV=np.ascontiguousarray(UV,np.float32);s.T=np.ascontiguousarray(T,np.int32);s.M=np.ascontiguousarray(M,np.int32);s.names=list(names);s.dugum=list(dugum);s.env=env
        A=np.zeros(len(mats),MAT);ti=[];buf=[];o=0;gor={}
        def koy(a):
            nonlocal o
            if a is None: return -1
            if id(a) in gor: return gor[id(a)]
            b=np.ascontiguousarray(a,np.uint8);h,w=b.shape[:2];c=b.shape[2];ti.append((w,h,o,c));buf.append(b.ravel());o+=b.size;gor[id(a)]=len(ti)-1;return len(ti)-1
        for i,m in enumerate(mats):
            A[i]['base']=m['base'];A[i]['metal']=m['metal'];A[i]['rough']=m['rough'];A[i]['cc']=m.get('cc',0);A[i]['emis']=m.get('emis',(0,0,0));A[i]['alpha']=m.get('alpha',1.);A[i]['tex']=koy(m.get('tex'));A[i]['etex']=koy(m.get('etex'));A[i]['ntex']=koy(m.get('ntex'));A[i]['bump']=m.get('bump',1.);A[i]['tur']=m.get('tur',0);A[i]['pad']=(m.get('puruz',0.),0,0)
        s.mats=A;s.ti=np.array(ti or [(1,1,0,3)],np.uint32).astype(np.int32) if o<2**31 else np.array(ti,np.uint32).view(np.int32);s.tx=np.concatenate(buf) if buf else np.zeros(3,np.uint8);s._h=None;s.isik=[]
    def _kur(s):
        if s._h is None:
            e=s.env;s._h=LIB.sahne_kur(len(s.P),p(s.P),p(s.N),p(s.UV),len(s.T),p(s.T),p(s.M),len(s.mats),p(s.mats),len(s.ti),p(s.ti),p(s.tx),e.shape[2],e.shape[1],e.shape[0],p(e))
            if len(s.isik): a=np.zeros((len(s.isik),8),np.float32);a[:,:7]=np.array([[*q[0],*q[1],q[2]] for q in s.isik]);LIB.sahne_isik(C.c_void_p(s._h),len(a),p(a))
        return C.c_void_p(s._h)
    def __del__(s):
        if getattr(s,'_h',None): LIB.sahne_sil(C.c_void_p(s._h));s._h=None
    @staticmethod
    def glb(yol,env=None):
        g=GlbIn(str(yol));P,N,U,T,M,D=[],[],[],[],[],[];mid={};mats=[];k=0
        for nn,mn,V,Nw,UV,I in g.world_prims():
            if mn not in mid:
                ti=g.image_of_material(mn);tx=np.asarray(Image.open(io.BytesIO(ti[0])).convert('RGB')) if ti else None;q=IR.mat_props(mn,g.material(mn),None);q['tex']=tx;mid[mn]=len(mats);mats.append(q)
            P.append(V);N.append(Nw if Nw is not None else np.tile([0,1.,0],(len(V),1)));U.append(UV if UV is not None else np.zeros((len(V),2)));T.append(I+k);M.append(np.full(len(I),mid[mn]));D.append((nn,mn,len(I)));k+=len(V)
        return Sahne(np.concatenate(P),np.concatenate(N),np.concatenate(U),np.concatenate(T),np.concatenate(M),mats,list(mid),D,env)
    def kutu(s,ad):
        """dugum adina gore dunya kutusu"""
        o=0;B=[]
        for n,m,c in s.dugum:
            if n==ad: v=s.P[s.T[o:o+c].ravel()];B.append((v.min(0),v.max(0)))
            o+=c
        return (np.min([b[0] for b in B],0),np.max([b[1] for b in B],0)) if B else None
    def kamera(s,yon,hedef=(0,.5,0),fov=24.,W=1000,H=560,uzak=None,fill=.86):
        if uzak is None: eye,t,fl=IR.fit_camera(s.P.astype(float),np.array(yon,float),np.array(hedef,float),fov,W,H,fill)
        else: d=np.array(yon,float);d/=np.linalg.norm(d);t=np.array(hedef,float);eye=t+d*uzak;fl=.5*H/math.tan(math.radians(fov)/2)
        r,u,f=IR.look(np.array(eye,float),np.array(t,float));return np.concatenate([eye,r,u,f]).astype(np.float32),float(fl)
    def ham(s,kam,fl,W,H,spp=9,nao=2,L=(.35,1,.45),key=(2.2,2.15,2.05),yumusak=.05,zemin=1,sis=(0,0,0,0),gece=0.,nth=2):
        o=np.zeros((H,W,3),np.float32);e=np.zeros((H,W,3),np.float32);k=np.zeros((H,W),np.uint8);L=np.array(L,np.float32);L/=np.linalg.norm(L);key=np.array(key,np.float32);sis=np.array(sis,np.float32)
        LIB.ciz(s._kur(),p(kam),C.c_float(fl),W,H,spp,nao,p(L),p(key),C.c_float(yumusak),zemin,p(sis),C.c_float(gece),p(o),p(e),p(k),nth);return o,e,k
    def ciz(s,yon,hedef=(0,.5,0),fov=24.,W=1000,H=560,uzak=None,spp=9,nao=2,poz=1.,**q):
        kam,fl=s.kamera(yon,hedef,fov,W,H,uzak);q.setdefault('L',(.35,1,.45*(1 if yon[2]>-.05 else -1)));o,e,k=s.ham(kam,fl,W,H,spp,nao,**q);s.son=k;return son(o*poz,e*poz)
    def delik(s,yon,hedef=(0,.5,0),fov=24.,W=1000,H=560,uzak=None):
        kam,fl=s.kamera(yon,hedef,fov,W,H,uzak);o=np.zeros((H,W),np.uint8);n=LIB.delik(s._kur(),p(kam),C.c_float(fl),W,H,p(o));return n,o
def son(img,emi,parilti=1.):
    W=img.shape[1]
    if emi.max()>0: img=img+parilti*(cv2.GaussianBlur(emi,(0,0),max(1,W/500))*.5+cv2.GaussianBlur(emi,(0,0),max(1,W/150))*.25)
    x=img*1.15;x=np.clip(x*(2.51*x+.03)/(x*(2.43*x+.59)+.14),0,1)**(1/2.2);return Image.fromarray((x*255+.5).astype(np.uint8))
class Olcer:
    """Yalniz geometri: toplu isin atma. v: konum, n: normal, f: ucgen no (-1 bos)."""
    def __init__(s,P,N,F):
        s.F=np.ascontiguousarray(F,np.int32);m=dict(base=(1,1,1),metal=0,rough=1);s.s=Sahne(P,N,np.zeros((len(P),2)),s.F,np.zeros(len(F),np.int32),[m],['x'],env=np.zeros((1,2,2,3),np.float32));s.h=s.s._kur();s.P=np.asarray(P,float);s.N=np.asarray(N,float)
    def at(s,o,d):
        o=np.ascontiguousarray(np.atleast_2d(o),np.float32);d=np.ascontiguousarray(np.broadcast_to(np.atleast_2d(d),o.shape),np.float32);n=len(o);t=np.zeros((n,3),np.float32);i=np.zeros(n,np.int32);LIB.isin_toplu(s.h,n,p(o),p(d),p(t),p(i))
        k=i>=0;v=np.full((n,3),np.nan);nn=np.full((n,3),np.nan)
        if k.any():
            f=s.F[i[k]];b,c=t[k,1:2].astype(float),t[k,2:3].astype(float);a=1-b-c;v[k]=a*s.P[f[:,0]]+b*s.P[f[:,1]]+c*s.P[f[:,2]];q=a*s.N[f[:,0]]+b*s.N[f[:,1]]+c*s.N[f[:,2]];nn[k]=q/(np.linalg.norm(q,axis=1)[:,None]+1e-12)
        return v,nn,i
