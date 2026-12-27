"""LR arac ureticisi v5. Y yukari, Z ileri, metre.

python3 scripts/govde.py cikti.bytes --id koray_v8 [--low]
Tasarim tablosu: tasarim21.py. Kabuk: kabuk.py (bolme yuzeyi). Far, izgara, cam ve teker agzi: oyma.py (yuzeyden tam sinirla kesilir).
Dugum ve malzeme adlari CarRig, LRMaterials ve GlbLoader ile aynidir. Olcum ve kesim sag yarida yapilir, sol taraf aynadir.
"""
import sys
from pathlib import Path
import numpy as np
from numpy import pi,sin,cos
from scipy.interpolate import PchipInterpolator as spline
from alaz_primitives import Store,rbox,cyl,grid_faces,orient_out
from isy_glb import GlbOut
from kabuk import Kabuk,Yuzler
from oyma import Ag,Cephe,yuvar,genislet,yan_uzay,ust_uzay,icinde,birim,daire
from tasarim21 import CARS
out=Path(sys.argv[1]); low='--low' in sys.argv
cid=sys.argv[sys.argv.index('--id')+1]
S=dict(wR=.36,W=.97,sill=.135,waist=.05,nosew=.84,tailw=.90,flare=.02,fend=0.,drop=.02,box=0.,sweepF=.34,sweepR=.40,
       rw=.60,crown=.045,nose=(.07,.0),tail=(.05,.0),pillars=(),open=False,roofmat='paint',quarter=(.12,.90),
       front='slim',rear='bar',rim=('split',5),extras=(),dy=0.,dz=None,exh=2,plate=(.24,.45),eq=(.74,.80),char=0.,style=0,dish=0.,
       flat=0.,corner=None,cl=.40,tuck=(.03,.075),direk=.050,dlo=((.085,0.),(.022,.5),(0.,1.)))
S.update(CARS[cid])
color=S['color']; style=S['style']; box01=S['box']; R=S['wR']; ar,af=S['ax']; axles=[ar,af]; zr,zf=S['z']; W=S['W']
rnd=lambda a:np.array(a,float)
def ex(nm):
    for e in S['extras']:
        if e==nm: return True
        if isinstance(e,tuple) and e[0]==nm: return e[1:] or True
    return None
st=Store(); node='Body'
def add(m,vf,mirror=False,smooth=44): st.add(node,m,*vf,mirror=mirror,smooth=smooth)
def box(m,c,size,b=.008,R=None): add(m,rbox(c,size,b,0 if low or not b else 1,R))
def rod(m,c,d,r,n=12,ayna=False):
    c,d=rnd(c),rnd(d); up=[1,0,0] if abs((c-d)[1])>.85*np.linalg.norm(c-d) else [0,1,0]
    add(m,cyl(c,d,r,seg=max(6,n//2) if low else n,up=up),ayna)
def patch(m,P,normal,ayna=False,smooth=78):
    P=rnd(P);v=P.reshape(-1,3);f=np.vstack(grid_faces(*P.shape[:2]));add(m,(v,orient_out(v,f,rnd(normal))),ayna,smooth)
def path(m,pts,r,n=8,ayna=False):
    P=rnd(pts)
    if low and len(P)>12: P=P[np.unique(np.r_[0:len(P):2,len(P)-1])]
    t=birim(np.gradient(P,axis=0));ref=np.eye(3)[np.argmin(np.max(abs(t),axis=0))];u=birim(np.cross(t,ref));v=np.cross(t,u)
    a=np.linspace(0,2*pi,(5 if low else n)+1)[None,:,None];g_=P[:,None,:]+r*(u[:,None,:]*cos(a)+v[:,None,:]*sin(a))
    add(m,(g_.reshape(-1,3),np.vstack(grid_faces(*g_.shape[:2]))[:,::-1]),ayna,80)
def ham(m,X_,F_,ayna=True):
    """hazir normalli parca; sag yarim ise solu aynalar"""
    st.parts.setdefault((node,m),[]).append((X_[:,:3].copy(),X_[:,3:6].copy(),F_))
    if ayna: st.parts[(node,m)].append((X_[:,:3]*[-1,1,1],X_[:,3:6]*[-1,1,1],F_[:,[0,2,1]]))
def serit(V_,N_,w=.0048,m='gap',yuk=.0007):
    """yuzeye yatan ince serit: kaput, kapi, tampon derzi"""
    if low or len(V_)<2: return
    k=np.isfinite(V_).all(1)&np.isfinite(N_).all(1);V_,N_=V_[k],N_[k];n=len(V_)
    if n<2: return
    t=birim(np.gradient(V_,axis=0));b=birim(np.cross(N_,t));P=np.stack([V_-b*w/2+N_*yuk,V_+b*w/2+N_*yuk],1).reshape(-1,3);i=np.arange(n-1);f=np.vstack([np.c_[2*i,2*i+2,2*i+3],np.c_[2*i,2*i+3,2*i+1]]);q=np.repeat(N_,2,0)
    c=np.cross(P[f[:,1]]-P[f[:,0]],P[f[:,2]]-P[f[:,0]]);t_=(c*q[f[:,0]]).sum(1)<0;f[t_]=f[t_][:,::-1];ham(m,np.c_[P,q],f)
def sik(p,ad=.03):
    p=rnd(p);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))];q=np.linspace(0,d[-1],max(2,int(d[-1]/ad)+1));return np.stack([np.interp(q,d,p[:,i]) for i in range(p.shape[1])],1)
def egri(p,n=40):
    """noktalardan gecen yumusak egri"""
    p=rnd(p);d=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))];q=np.linspace(0,d[-1],n);return np.stack([spline(d,p[:,i])(q) for i in range(p.shape[1])],1)
# ------------------------------------------------------------------ kabuk
deck=spline(*zip(*S['deck'])); ra=R+.036; Lm=zf-zr
KB=Kabuk(S,low); YZ=Yuzler(KB); width,shoulder,surf=YZ.width,YZ.shoulder,YZ.surf; OL=KB.o
kb=Ag(*KB.yarim(),'paint')
ust_n=lambda x,z:OL.at(np.c_[x,np.full(len(x),5.),z],[0,-1,0])[:2]
yan_n=lambda z,y:OL.at(np.c_[np.full(len(z),5.),y,z],[-1,0,0])[:2]
# teker agizlari: tam daire
agiz={}
for a in axles:
    t=np.linspace(0,pi,20 if low else 46);kb.sil(kb.kes(np.vstack([np.c_[a+ra*cos(t),R+ra*sin(t)],[[a-ra,-1],[a+ra,-1]]]),yan_uzay))
    t=np.linspace(0,pi,24 if low else 60);z,y=a+ra*cos(t),R+ra*sin(t);x=KB.X(z,y);q_=np.linspace(.45,pi-.45,60);agiz[a]=float(KB.X(a+ra*cos(q_),R+ra*sin(q_)).min())
    k=y>S['sill']+.012;L=np.c_[x,y,z][k];tk=t[k]
    patch('paint',np.stack([L,L-np.c_[.018+0*tk,.003*sin(tk),.003*cos(tk)]],1),(0,-1,0),True)
    q=np.c_[x,R+(ra+.004)*sin(t),a+(ra+.004)*cos(t)][k];patch('liner',np.stack([q-[.016,0,0],q*[0,1,1]+[agiz[a]-.32,0,0]],1),(0,-1,0),True)
    if not ex('overfender'): path('paint',L-[.0035,0,0],.0055,8,True)
# ------------------------------------------------------------------ kabin
zt=[p[0] for p in S['roof']]; z0,z4=zt[0],zt[4]
yr=[float(deck(z0))-.004]+[p[1] for p in S['roof'][1:4]]+[float(deck(z4))-.004]
ch=np.r_[0,np.cumsum(np.hypot(np.diff(zt),np.diff(yr)))]; ts=ch/ch[-1]; Lc=float(ch[-1])
cz,cy=spline(ts,zt),spline(ts,yr); ymax=max(yr); U=.80; t1,t3=ts[1],ts[3]
bt=np.linspace(zr,zf,400); bw_=width(np.clip(bt,zr+.02,zf-.02))*(.885+.03*box01)
def belt(z): return np.interp(z,bt,bw_)
def _kan(t,v):
    z=cz(t)+v**3*(S['sweepR']*(1-t)-S['sweepF']*t); h=cy(t); e=yr[0]*(1-t)+yr[4]*t
    f=np.clip((h-e)/np.maximum(.05,ymax-e),0,1)**.8; bw=belt(z); xe=bw*.80*(1-f)+S['rw']*f; ye=h-S['crown']*(.35+.65*f)
    k=np.minimum(v/U,1); k2=np.clip((v-U)/(1-U),0,1); yb=KB.Y(np.clip(z,zr+.02,zf-.02),bw)-.010
    x=np.where(v<=U,xe*k,xe*(1-k2)+bw*k2+.030*4*k2*(1-k2)*(1-.7*box01)*f); y=np.where(v<=U,h-(h-ye)*k**2.6,ye*(1-k2)+yb*k2)
    return np.stack([x,y,z],-1)
yrs=.085*(1-.60*box01)                           # tavan kenari yuvarlagi
def kan(t,v):
    """kanopi yuzeyi: t arka cam dibi 0 .. on cam dibi 1, v orta 0 .. tavan kenari .8 .. kapi ustu 1"""
    t,v=np.broadcast_arrays(np.clip(rnd(t),0,1),rnd(v)); r=0.
    for d,w in zip((-1,-.6,-.25,.25,.6,1),(.10,.18,.22,.22,.18,.10)):
        q=v+d*yrs*np.clip((1-np.abs(v-U)/(1-U+1e-9))*1.6,0,1); r=r+w*_kan(t,np.clip(np.abs(q),0,1))
    return r
def canopy(t,u):
    p=kan(np.array([t]),np.array([abs(u)]))[0]; return p*[np.sign(u) if u else 1.,1,1]
_q=np.linspace(0,1,400); tz=lambda z:float(np.interp(z,cz(_q),_q))
tzy=lambda z,v=.90:float(np.interp(z,cz(_q)+v**3*(S['sweepR']*(1-_q)-S['sweepF']*_q),_q))
nt,nv=(20,12) if low else (50,30)
T_,V_=np.meshgrid(np.linspace(0,1,nt),np.linspace(0,1,nv),indexing='ij'); Pk=kan(T_,V_); Pk[:,0,0]=0
tm=.5*(t1+t3); Wc=float(np.linalg.norm(np.diff(kan(np.full(200,tm),np.linspace(0,1,200)),axis=0),axis=1).sum())
i=np.arange(nt*nv).reshape(nt,nv); Fk=np.vstack([np.c_[i[:-1,:-1].ravel(),i[1:,:-1].ravel(),i[1:,1:].ravel()],np.c_[i[:-1,:-1].ravel(),i[1:,1:].ravel(),i[:-1,1:].ravel()]])
Pf=Pk.reshape(-1,3); fn=np.cross(Pf[Fk[:,1]]-Pf[Fk[:,0]],Pf[Fk[:,2]]-Pf[Fk[:,0]])
if fn[:,1].sum()<0: Fk,fn=Fk[:,::-1],-fn
Nk=np.zeros_like(Pf)
for k in range(3): np.add.at(Nk,Fk[:,k],fn)
Nk[i[:,0],0]=0; Nk=birim(Nk)
kp=Ag(Pf,Nk,Fk,'paint',np.c_[T_.ravel()*Lc,V_.ravel()*Wc])
def cam(G,m,r=.035,cer=.014,cm='trim',sec=None):
    """kanopide cam: once siyah (ya da krom) cerceve, sonra cam"""
    G=yuvar(G,r,2 if low else 5)
    if cer: q=kp.kes(genislet(G,cer),secim=sec);kp.boya(q,cm)
    q=kp.kes(G,secim=sec);kp.boya(q,m)
vr,dk=U*Wc,S['direk']; koyu='glass_koyu'
cam([(t3*Lc+.022,-.4),(t3*Lc+.022,vr-dk),(Lc-.034,vr-dk*.6),(Lc-.034,-.4)],'glass',.045,.020)
if S['open']:
    kp.sil(kp.kes([(-1,-1),(t3*Lc-.004,-1),(t3*Lc-.004,9),(-1,9)])); kp.sil(kp.kes([(-1,vr+dk*.55),(9,vr+dk*.55),(9,9),(-1,9)]))
else:
    rm=S.get('rearmat','glass'); tR=S.get('hatchline',0.)*Lc+.030
    cam([(tR,-.4),(tR,vr-dk*1.0),(t1*Lc-.022,vr-dk),(t1*Lc-.022,-.4)],koyu if rm=='glass' else rm,.045,.020)
    if S['roofmat']=='glass': cam([(t1*Lc+.040,-.4),(t1*Lc+.040,vr-dk*1.2),(t3*Lc-.040,vr-dk*1.2),(t3*Lc-.040,-.4)],koyu,.05,.016)
    elif S['roofmat']!='paint': cam([(t1*Lc+.003,-.4),(t1*Lc+.003,vr-.012),(t3*Lc-.003,vr-.012),(t3*Lc-.003,-.4)],S['roofmat'],.02,0)
    # yan cam: tek siyah grafik, icinde camlar
    va,vb=vr+dk*.62,Wc-.028; q0=S['quarter'][0]*Lc; q1=min(S['quarter'][1]+.045,.985)*Lc
    G=[(q1,va),(q1,vb)]+[(q0+d*Lc,va+(vb-va)*f) for d,f in S['dlo'][::-1]]
    cam(G,'dlo',.030,.013,'metal' if S.get('beltmat')=='metal' else 'trim')
    Pz=sorted(tzy(z)*Lc for z in S['pillars']); sn=[-1]+Pz+[q1-.085]
    for j in range(len(sn)-1):
        q=kp.kes([(sn[j]+.026,-1),(sn[j+1]-(.026 if j<len(Pz) else 0),-1),(sn[j+1]-(.026 if j<len(Pz) else 0),9),(sn[j]+.026,9)])&(kp.M==kp.no('dlo')); kp.boya(q,'glass' if j==len(sn)-2 else koyu)
    kp.boya(kp.M==kp.no('dlo'),'trim')
# govdede kabin yeri: kanopi tabaninin 11 mm icinden kesilir
v_=np.linspace(0,1,30); K0=np.vstack([kan(np.linspace(0,1,70),np.ones(70))[:,[0,2]],kan(np.ones(30),v_[::-1])[:,[0,2]],[[-.3,cz(1)],[-.3,cz(0)]],kan(np.zeros(30),v_)[:-1,[0,2]]])
zcut0,zcut1=z0+S['sweepR']+.16,z4-S['sweepF']-.05
if S['open']:
    k=np.linspace(zcut0,zcut1+.02,24); K0=np.vstack([np.c_[belt(k)-.075,k],kan(np.linspace(tzy(zcut1,1.),1,20),np.ones(20))[:,[0,2]],kan(np.ones(30),v_[::-1])[:,[0,2]],[[-.3,cz(1)],[-.3,zcut0]]])
kb.boya(kb.kes(genislet(K0,-.011),ust_uzay),'interior')
k=np.linspace(zcut0,zcut1,16); m=kb.kes(np.vstack([np.c_[belt(k)-.15,k],[[-.3,zcut1],[-.3,zcut0]]]),ust_uzay); kb.sil(m&(kb.M==kb.no('interior'))); m=kb.M==kb.no('interior')
kb.oy(m,lambda X_:np.tile([0,1.,0],(len(X_),1)),.018,'interior','liner')
# kabin teknesi
cl=zcut1-zcut0; cm=(zcut0+zcut1)/2; floor=S['sill']+.10
for sg in [-1,1]:
    top=min(surf(cm,belt(cm)-.1),1.2)-.03
    box('interior',(sg*(belt(cm)-.165),(floor+top)/2,cm),(.05,top-floor,cl+.10),.02)
    box('seat',(sg*(belt(cm)-.20),floor+.32,cm),(.06,.10,cl*.5),.03)
bw=belt(cm)
box('interior',(0,(floor+float(deck(zcut0)))/2-.02,zcut0-.05),(2*bw-.32,float(deck(zcut0))-floor,.14),.03)
box('interior',(0,(floor+float(deck(zcut1)))/2-.02,zcut1+.05),(2*bw-.32,float(deck(zcut1))-floor,.14),.03)
box('liner',(0,floor,cm),(2*bw-.30,.07,cl+.1))
box('liner',(0,S['sill']+.01,(zr+zf)/2),(1.30,.05,Lm*.9))
# ------------------------------------------------------------------ kanopi cizgileri
lo=t3 if S['open'] else 0.
path(S.get('beltmat','trim'),kan(np.linspace(lo,1,60),np.full(60,.997)),.0085,8,True)
if S['open']: path('metal',[canopy(t3,u) for u in np.linspace(-U,U,43)],.013); path('trim',kan(np.linspace(t3,1,30),np.full(30,(vr+dk*.55)/Wc)),.011,8,True)
else:
    for t in (t1,t3): V__=kan(np.full(24,t),np.linspace(0,U*.97,24)); serit(V__,birim(V__-[0,.2,V__[0,2]]),.006,'gap')
for sg,u0 in ((1,-.05),(1,.42)):                 # silecekler
    if not low: path('trim',[canopy(1-.030-.0*i,u0+.40*i)+birim(rnd([0,.8,.6]))*.012+[0,0,-.02*sin(i*pi)] for i in np.linspace(0,1,10)],.0065,6)
mz=z4-S['sweepF']-.16; mx=float(belt(mz)); my=surf(mz,mx)+.10; ms=S.get('mirror',(.17,.10,.10))
for side in (-1,1):
    rod('carbon',(side*(mx-.02),my-.07,mz),(side*(mx+.10),my,mz-.03),.016)
    box('carbon',(side*(mx+.13),my,mz-.03),(ms[0],ms[1]*.8,ms[2]),.03)
    box('paint',(side*(mx+.133),my+.02,mz-.02),(ms[0]+.006,ms[1]*.6,ms[2]+.008),.022)
    box('metal',(side*(mx+.13),my,mz-.03-ms[2]/2-.002),(ms[0]*.85,ms[1]*.6,.006))
# ------------------------------------------------------------------ yanlar: kapi, marspiyel, depo kapagi
m0,m1=ar+ra+.06,af-ra-.06; mm=(m0+m1)/2; zs=list(S['doors'])
def kapi(z):
    x=np.linspace(float(belt(z))+.004,float(width(z))*.975,7); A,An=ust_n(x,np.full(7,z)); y=np.linspace(A[-1,1]-.022,S['sill']+.040,26); zz=np.full(26,z)
    for a in axles:
        d=(ra+.030)**2-(y-R)**2; k=d>0; e=np.sqrt(np.maximum(d,0)); zz=np.where(k&(np.abs(zz-a)<e),a+np.sign(z-a)*e,zz)
    B,Bn=yan_n(zz,y); serit(np.vstack([A,B]),np.vstack([An,Bn]))
for z in zs: kapi(z)
k=np.linspace(zs[0],zs[-1],40)
for a in axles: k=k[np.abs(k-a)>ra+.02]
if len(k)>2: serit(*yan_n(k,np.full(len(k),S['sill']+.040)))
for side in (-1,1):
    box('carbon',(side*(float(width(mm))-.09),S['sill']-.008,mm),(.20,.06,m1-m0),.019)
    for z in zs[:-1]:
        zz1=z+.17; yy1=float(shoulder(zz1))-.115; box('metal' if style%2 else 'paint',(side*(KB.X(zz1,yy1)+.002),yy1,zz1),(.018,.024,.165),.006)
if not S['open'] and float(shoulder(ar))-(R+ra)>.20:
    t=np.linspace(0,2*pi,25); serit(*yan_n(ar+.02+.070*cos(t),R+ra+.105+.070*sin(t)),.004)
# kaput ve bagaj derzleri
xb=float(belt(z4-S['sweepF'])); hx=S.get('kaputx',.72)
G=egri([(xb*.94,z4-S['sweepF']+.03),(float(width(zf-.75))*hx*1.03,zf-.75),(float(width(zf-.34))*hx,zf-.34),(float(width(zf-.20))*hx*.78,zf-.17),(.0,zf-.115)],60)
serit(*ust_n(G[:,0],G[:,1]))
if z0-zr>.24 and not S['open']:
    G=egri([(float(belt(z0+S['sweepR']))*.90,z0+S['sweepR']*.75),(float(width(zr+.30))*.70,zr+.30),(float(width(zr+.12))*.68,zr+.06)],36); serit(*ust_n(G[:,0],G[:,1]))
# ------------------------------------------------------------------ burun ve kuyruk: yuzeye oyulan grafikler
GLS=('glass','glass_koyu')
class Ressam:
    """polyler (s,q) uzayinda: s 0 orta .. 1 kose .. >1 yan yuz, q 0 alt .. 1 ust. Yalniz sag yari cizilir, sol aynadir."""
    def __init__(r,sign):
        r.g=sign; e=zf if sign>0 else zr; r.c=Cephe(OL,sign,float(width(e-sign*.28))*.95,e,(af+ra*.5) if sign>0 else (ar-ra*.5),S['sill']+S['tuck'][0 if sign>0 else 1]*.8)
        r.H=float(np.mean(r.c.yt[:30]-r.c.yb[:30])); r.ok=(r.c.W,r.H); r.oyuk=[]
    def _g(r,poly,rad=.016):
        P=rnd(poly); P[P[:,0]<=1e-6,0]=-.25; return yuvar(P,rad,1 if low else 3,r.ok)
    def _ic(r,p):
        p=np.atleast_2d(rnd(p)).mean(0)[None]
        for G,d,t in r.oyuk[::-1]:
            if icinde(p,G)[0]: return d,t,G
        return None
    def _kes(r,G): return kb.kes(G,r.c.uzay)&~np.isin(kb.M,[kb.no(x) for x in GLS])
    def yon(r,X_): q=r.c.uzay(np.c_[X_[:,:3],np.tile([0,0,r.g],(len(X_),1))+np.c_[X_[:,0]*0+1,X_[:,0]*0,X_[:,0]*0]]); return r.c.yon(np.nan_to_num(q[:,0],nan=0.))
    def f(r,poly,m,d=.008,dp=.02,derin=None,rad=.016):
        """bolge: izgara ve far oyulur, siyah bant yuzeyde boyanir, tampon cubugu disari cikar"""
        ic=r._ic(poly)
        if d>=.03: return r.cikinti(poly,m,d,dp)
        if ic: return r.cikinti(poly,m,-ic[0]+.007,.006)
        G=r._g(poly,rad); t={'grille':(S.get('oyuk',.050),'grille','trim',None),'hl_house':(.060,'hl_house','hl_house','glass'),'tl':(.016,'tl','trim','glass'),'lens':(.012,'lens','trim',None)}.get(m)
        k=r._kes(G)
        if low or t is None: kb.boya(k,m if m!='metal' else 'metal'); return
        der=derin or t[0]; kb.oy(k,r.yon,der,t[1],t[2],t[3]); r.oyuk.append((G,der,m))
        c=r.c; q=sik(np.vstack([G,G[:1]])*r.ok,.02)/r.ok; q=q[q[:,0]>-.02]
        if len(q)>3: v,_=c.nokta(q[:,0],q[:,1],.0); serit_(v,r.c.yon(q[:,0]))
    def cikinti(r,poly,m,d,dp):
        P=rnd(poly); s0,s1=P[:,0].min(),P[:,0].max(); n=7 if low else 17; ss=np.linspace(s0+1e-4,s1-1e-4,n); E_=[(P[i],P[(i+1)%len(P)]) for i in range(len(P))]; R_=[]
        for s in ss:
            q=[a[1]+(b[1]-a[1])*(s-a[0])/(b[0]-a[0]) for a,b in E_ if min(a[0],b[0])<=s<=max(a[0],b[0]) and abs(b[0]-a[0])>1e-9]
            if len(q)<2: continue
            lo_,hi_=min(q),max(q); u=np.r_[lo_,np.linspace(lo_,hi_,5),hi_]; dd=np.r_[d-dp,np.full(5,d),d-dp]; v,_=r.c.nokta(np.full(7,s),u,0.); R_.append(v+r.c.yon(np.full(7,s))*dd[:,None])
        if len(R_)>1: a,b=R_[0].copy(),R_[-1].copy(); a-=r.c.yon(ss[0])*dp; b-=r.c.yon(ss[-1])*dp; patch(m,[a]+R_+[b],r.c.yon(.5*(s0+s1)),True,50)
    def _d(r,p,d):
        ic=r._ic(p)
        if not ic or low: return .0010
        return {'hl_house':-.020,'tl':-.006,'lens':-.004}.get(ic[1],-.007)
    def l(r,poly,m,d=.02,rr=.006):
        P=sik(rnd(poly)*r.ok,.05 if low else .022)/r.ok; dd=r._d(P,d)
        if m=='metal' and not r._ic(P): dd=.002
        v,_=r.c.nokta(P[:,0],P[:,1]); path(m,v+r.c.yon(P[:,0])*dd,rr,8,True)
    def bars(r,s0,s1,q0,q1,n,m='metal',rr=.005,vert=False,d=.016):
        """cubuklar yalniz izgaranin icinde kalir"""
        n=max(1,n//2) if low else n
        for i in range(n):
            u=(i+.5)/n; P=np.array([(s0+(s1-s0)*u,q0),(s0+(s1-s0)*u,q1)] if vert else [(s0,q0+(q1-q0)*u),(s1,q0+(q1-q0)*u)]); ic=r._ic([(s0+s1)/2,(q0+q1)/2]); Q=sik(P*r.ok,.02)/r.ok
            if ic: G=genislet(ic[2],-.004,r.ok); Q=Q[icinde(Q,G)]
            if len(Q)>2: v,_=r.c.nokta(Q[:,0],Q[:,1]); path(m,v+r.c.yon(Q[:,0])*(-.012 if ic and not low else .001),rr,6,True)
    def o(r,s,q,rr,m='lens',ring='metal',d=.012):
        """yuvarlak lamba: farin icindeyse projektor, degilse kendi yuvasi"""
        c=r.c; D=c.yon(np.array([s]))[0]; v=c.nokta(s,q)[0][0]; ic=r._ic([s,q]); em='drl' if m=='lens' else m
        if d>.04:                                # one takilan ek far: ayagi govdede
            rod('trim',v-D*.03,v+D*(d-.03),rr*.35,12,True); rod(ring,v+D*(d-.045),v+D*d,rr,30,True); rod(m,v+D*d,v+D*(d+.006),rr*.86,28,True); rod(em,v+D*(d+.006),v+D*(d+.010),rr*.36,18,True); return
        if ic and ic[1] in('hl_house','grille','lens') and not low:
            b,a=-ic[0]+.004,-.016 if ic[1]=='hl_house' else -.004; rod(ring,v+D*b,v+D*a,rr,28,True); rod(m,v+D*a,v+D*(a+.004),rr*.84,26,True); rod(em,v+D*(a+.004),v+D*(a+.007),rr*.46,18,True); return
        G=daire(c,s,q,rr,12 if low else 30); k=r._kes(G)
        if low: kb.boya(k,m); rod(em,v-D*.002,v+D*.002,rr*.45,14,True); return
        kb.oy(k,r.yon,.036,'hl_house' if m=='lens' else m,ring,'glass'); w,_=c.nokta(np.r_[G[:,0],G[0,0]],np.r_[G[:,1],G[0,1]]); path(ring,w+c.yon(np.r_[G[:,0],G[0,0]])*.002,.0065,8,True)
        if m=='lens': rod('metal',v-D*.034,v-D*.018,rr*.72,26,True); rod(m,v-D*.018,v-D*.014,rr*.62,26,True); rod(em,v-D*.014,v-D*.011,rr*.34,18,True)
        else: path('drl' if False else em,[v-D*.006+birim(np.cross(D,[0,1,0]))*rr*.62*cos(a)+rnd([0,1,0])*rr*.62*sin(a) for a in np.linspace(0,2*pi,24)],.006,6,True)
    def derz(r,P): 
        if not low: P=sik(rnd(P)*r.ok,.025)/r.ok; v,n=r.c.nokta(P[:,0],P[:,1]); serit(v,n)
def serit_(v,D,w=.007):
    """oyuk kenarinda ince siyah fitil"""
    t=birim(np.gradient(v,axis=0)); b=birim(np.cross(D,t)); serit(v,D,w,'gap',.0009)
RF,RR=Ressam(1),Ressam(-1)
def front():
    r=RF; k=S['front']; f,l,o,bars=r.f,r.l,r.o,r.bars
    if k=='slim':
        f([(0,.05),(.40,.05),(.52,.40),(0,.36)],'grille'); f([(.58,.08),(.95,.10),(.98,.50),(.72,.46)],'grille')
        f([(.50,.66),(.98,.72),(1.22,.80),(1.20,.90),(.95,.86),(.60,.78)],'hl_house'); l([(.54,.695),(.74,.745),(.98,.775),(1.18,.85)],'drl',.022,.007)
        bars(0,.50,.08,.38,5,'carbon',.006); l([(.61,.12),(.73,.44),(.96,.48)],'drl',.02,.005); o(.70,.755,.026); o(.84,.785,.026)
    elif k=='wedge80':
        f([(0,.10),(.92,.10),(.94,.40),(0,.40)],'grille'); bars(.0,.90,.13,.38,4,'trim',.006)
        f([(.0,.50),(.99,.50),(1.10,.50),(1.10,.80),(.97,.80),(0,.80)],'trim'); f([(.50,.55),(.94,.55),(.94,.76),(.50,.76)],'hl_house'); o(.62,.655,.040); o(.82,.655,.040)
        l([(.51,.565),(.93,.565),(.93,.745),(.51,.745),(.51,.565)],'drl',.022,.004); f([(.99,.55),(1.09,.55),(1.09,.76),(.99,.76)],'caliper'); f([(.60,.14),(.84,.14),(.84,.34),(.60,.34)],'caliper')
    elif k=='classic4':
        f([(0,.40),(.95,.40),(.95,.86),(0,.86)],'grille',derin=.040); bars(0,.48,.43,.83,8,'metal',.004); o(.62,.63,.074); o(.84,.63,.074)
        l([(0,.875),(.965,.875),(.965,.385),(0,.385)],'metal',.016,.008); f([(0,.03),(1.0,.03),(1.0,.25),(0,.25)],'metal',.050,.055)
    elif k=='sixties':
        o(.76,.70,.092); f([(0,.24),(.34,.24),(.46,.38),(.34,.54),(0,.54)],'grille'); l([(0,.23),(.34,.23),(.47,.38),(.34,.55),(0,.55)],'metal',.018,.007)
        bars(0,.44,.27,.51,5,'metal',.0035); o(.76,.32,.048)
    elif k=='block':
        f([(0,.40),(.97,.40),(.97,.84),(0,.84)],'grille'); bars(.0,.58,.42,.82,9,'trim',.010,True)
        f([(.62,.43),(.94,.43),(.94,.81),(.62,.81)],'hl_house'); l([(.635,.45),(.925,.45),(.925,.79),(.635,.79),(.635,.45)],'drl',.026,.008); o(.78,.62,.070)
        f([(0,.02),(.80,.02),(.96,.28),(0,.28)],'trim',.050,.06); o(.60,.15,.040,d=.055)
    elif k=='grandgrille':
        f([(0,.14),(.36,.14),(.44,.90),(0,.92)],'grille'); bars(.0,.42,.10,.94,9,'metal',.0055,True); l([(0,.125),(.365,.125),(.452,.91),(0,.935)],'metal',.022,.009)
        f([(.52,.66),(.97,.70),(1.18,.74),(1.18,.84),(.97,.83),(.56,.82)],'hl_house'); l([(.55,.685),(.96,.72),(1.16,.765)],'drl',.022,.006); o(.68,.755,.028); o(.84,.768,.028)
        f([(.56,.08),(.95,.10),(.92,.34),(.62,.30)],'grille'); l([(.60,.335),(.92,.365)],'metal',.02,.005)
    elif k=='hatch':
        f([(0,.58),(1.0,.60),(1.0,.80),(0,.82)],'trim'); f([(.50,.60),(.98,.62),(1.24,.70),(1.22,.86),(.98,.86),(.56,.82)],'hl_house')
        l([(.52,.625),(.74,.63),(.76,.72),(.98,.735),(1.20,.80)],'drl',.026,.007); o(.67,.72,.032); o(.88,.79,.030)
        f([(0,.06),(.56,.06),(.66,.44),(0,.44)],'grille'); bars(0,.64,.08,.43,5,'trim',.007); f([(.76,.10),(.98,.12),(1.02,.46),(.82,.42)],'grille'); l([(0,.565),(1.0,.585)],'caliper',.016,.004)
    elif k=='muscle':
        f([(0,.48),(.96,.48),(.98,.84),(0,.84)],'grille'); o(.58,.66,.068); o(.82,.66,.068); bars(0,.45,.51,.82,5,'trim',.007)
        l([(0,.468),(.97,.468),(.99,.852),(0,.852)],'metal',.014,.006); f([(0,.08),(.62,.08),(.70,.34),(0,.34)],'grille'); f([(.78,.10),(.96,.10),(.96,.36),(.82,.34)],'grille')
    elif k=='rally':
        f([(0,.50),(.97,.50),(.97,.88),(0,.88)],'grille'); f([(.58,.53),(.95,.53),(.95,.85),(.58,.85)],'hl_house'); l([(.60,.83),(.60,.56),(.93,.56)],'drl',.026,.008); o(.79,.71,.050)
        o(.27,.69,.080,d=.075); o(.49,.69,.080,d=.075); f([(0,.04),(.90,.04),(.92,.40),(0,.40)],'grille'); bars(0,.90,.06,.39,4,'trim',.008)
    elif k=='proto':
        f([(0,.02),(.60,.02),(.66,.24),(0,.28)],'grille'); f([(.72,.12),(.98,.12),(1.20,.40),(1.22,.92),(1.0,.96),(.80,.88)],'hl_house')
        for q in (.26,.42,.58,.74): l([(.79+.05*q,q),(1.0,q+.03),(1.14,q+.10)],'drl',.022,.007)
    elif k=='barlight':
        f([(0,.70),(.70,.70),(1.0,.68),(1.26,.74),(1.24,.84),(1.0,.82),(.70,.82),(0,.82)],'hl_house'); l([(0,.76),(.70,.76),(1.0,.75),(1.22,.79)],'drl',.016,.008); o(.80,.755,.022); o(.92,.755,.022)
        f([(0,.05),(.52,.05),(.60,.26),(0,.26)],'grille'); f([(.76,.10),(.97,.14),(.99,.50),(.86,.44)],'grille'); bars(0,.58,.07,.25,3,'trim',.006)
    elif k=='claw':
        f([(0,.10),(.26,.10),(.40,.46),(0,.58)],'grille'); f([(.44,.08),(.97,.12),(1.0,.54),(.62,.42)],'grille')
        f([(.46,.62),(.98,.76),(1.30,.90),(1.24,1.0),(.98,.94),(.70,.82)],'hl_house'); l([(.49,.645),(.72,.765),(.98,.855),(1.25,.95)],'drl',.022,.007); l([(.70,.42),(.80,.52),(.98,.52)],'drl',.02,.005); bars(.46,.98,.14,.50,4,'carbon',.007); bars(0,.38,.14,.54,4,'carbon',.006)
    elif k=='ygrille':
        f([(0,.06),(.20,.06),(.34,.34),(.62,.44),(.60,.58),(.26,.54),(0,.46)],'grille'); l([(0,.475),(.26,.555),(.61,.595),(.635,.43),(.35,.325),(.21,.045)],'metal',.018,.005)
        bars(0,.60,.09,.54,6,'carbon',.005); f([(.50,.66),(.97,.62),(1.24,.70),(1.22,.84),(.97,.84),(.60,.80)],'hl_house'); o(.70,.725,.036); o(.88,.735,.036); l([(.515,.67),(.74,.79),(.98,.815),(1.20,.815)],'drl',.022,.006)
        f([(.72,.06),(.96,.10),(.98,.38),(.80,.32)],'grille')
    elif k=='diamond':
        f([(0,.10),(.30,.10),(.52,.35),(.30,.60),(0,.60)],'grille'); bars(0,.50,.12,.58,7,'metal',.0035)
        l([(0,.09),(.31,.09),(.53,.35),(.31,.61),(0,.61)],'metal',.020,.008); f([(.58,.58),(.98,.66),(1.28,.76),(1.26,.86),(.98,.80),(.62,.74)],'hl_house'); l([(.60,.60),(.98,.685),(1.25,.785)],'drl',.022,.006); o(.74,.690,.026); o(.88,.725,.026)
        f([(.62,.08),(.97,.12),(.99,.44),(.74,.34)],'grille')
    elif k=='oval':
        f([(0,.10),(.42,.10),(.56,.30),(.44,.52),(0,.56)],'grille'); bars(0,.54,.12,.54,7,'carbon',.005); o(.80,.68,.078); f([(.70,.10),(.96,.12),(.98,.38),(.78,.34)],'grille'); l([(.72,.42),(.99,.46)],'drl',.02,.005)
    if k not in('block','classic4','sixties'):
        s_=np.linspace(0,1.12,26); v,_=r.c.nokta(s_,np.full(26,.012)); path('carbon',v+r.c.yon(s_)*.020-[0,.004,0],.013,8,True)
    if k!='classic4': r.derz([(r.c.sz(af+ra+.012),.60),(1.30 if k in('slim','hatch','ygrille','diamond','barlight','claw') else 1.02,.62)])
def back():
    r=RR; k=S['rear']; f,l,o,bars=r.f,r.l,r.o,r.bars
    if k=='bar': f([(0,.69),(.96,.69),(1.26,.72),(1.26,.84),(.96,.86),(0,.86)],'hl_house'); l([(0,.775),(.96,.775),(1.23,.78)],'tl',.020,.012); l([(.97,.735),(1.22,.745)],'tl',.018,.006); l([(.97,.815),(1.22,.815)],'tl',.018,.006)
    elif k=='rounds': o(.56,.70,.070,'tl'); o(.82,.70,.070,'tl'); f([(0,.60),(.40,.60),(.40,.80),(0,.80)],'trim')
    elif k=='vert':
        f([(.80,.36),(.98,.36),(.98,.90),(.80,.90)],'hl_house')
        for q in (.42,.545,.67,.795): l([(.82,q+.02),(.96,q+.02)],'tl',.022,.012)
    elif k=='tribar':
        f([(.36,.58),(.97,.58),(.97,.84),(.36,.84)],'trim')
        for s in (.465,.665,.865): f([(s-.082,.605),(s+.082,.605),(s+.082,.815),(s-.082,.815)],'tl')
    elif k=='rect': f([(.52,.56),(.98,.56),(.98,.84),(.52,.84)],'tl'); l([(.52,.70),(.97,.70)],'metal',.022,.006); l([(.52,.55),(.985,.55),(.985,.85),(.515,.85),(.515,.55)],'metal',.020,.005)
    elif k=='claw': f([(.42,.70),(.98,.62),(1.24,.70),(1.24,.86),(.98,.88),(.40,.84)],'hl_house'); l([(.44,.80),(.72,.75),(.98,.83),(1.21,.82)],'tl',.018,.010); l([(.72,.75),(.90,.67),(1.21,.735)],'tl',.018,.008); f([(0,.40),(.60,.40),(.66,.62),(0,.62)],'grille')
    elif k=='ring': o(.84,.70,.084,'tl'); o(.58,.70,.064,'tl')
    elif k=='slit': f([(0,.66),(.98,.66),(1.24,.70),(1.24,.86),(.98,.90),(0,.90)],'hl_house'); l([(.0,.835),(.98,.845),(1.21,.82)],'tl',.022,.008); l([(.20,.735),(.98,.735),(1.21,.745)],'tl',.022,.007)
    elif k=='boom': f([(.34,.78),(.98,.80),(1.22,.78),(1.20,.54),(.98,.46),(.76,.46),(.74,.70),(.34,.72)],'hl_house'); l([(.37,.75),(.80,.755),(1.18,.75)],'tl',.018,.010); l([(.80,.70),(.80,.51),(.98,.51),(1.17,.575)],'tl',.018,.008); l([(.86,.63),(1.16,.65)],'tl',.018,.008)
    if S['front']=='classic4': f([(0,.05),(1.0,.05),(1.0,.27),(0,.27)],'metal',.050,.055)
    elif k=='vert' and S['front']=='block': f([(0,.02),(.97,.02),(.97,.24),(0,.24)],'trim',.05,.06)
    else:
        f([(0,.0),(.84,.0),(.74,.27),(0,.27)],'grille')
        if not low:
            for s in (.12,.27,.42): v=r.c.nokta(np.full(2,s),[.02,.25])[0]; patch('carbon',[[v[0]-[.006,0,-.05],v[1]-[.006,0,-.05]],[v[0]+[-.006,0,-.012],v[1]+[-.006,0,.0]],[v[0]+[.006,0,-.012],v[1]+[.006,0,.0]],[v[0]+[.006,0,.05],v[1]+[.006,0,.05]]],(0,0,-1),True,30)
    for i in range(S['exh']//2):
        s=.58+.135*i if S['exh']>2 else .62; v=r.c.nokta(s,.14)[0][0]; v[1]=max(v[1],S['sill']+.05); D=np.array([0,0,-1.])
        rod('metal',v-D*.10,v+D*.030,.048,28,True); rod('liner',v+D*.026,v+D*.031,.040,26,True)
    if k!='vert' and S['front']!='classic4': r.derz([(r.c.sz(ar-ra-.012),.58),(1.30 if k in('bar','claw','slit','boom') else 1.02,.60)])
    if not S['open'] and z0-zr<.62: r.derz([(.80,.97),(.80,.50),(.72,.44),(0,.44)])
    else: r.derz([(.70,.985),(.70,.62),(.62,.52),(0,.52)])
front(); back()
nF=(lambda x,y:KB.Z(abs(x),y),lambda s,q:tuple(RF.c.nokta(s,q)[0][0][:2]),RF.c.W,float(RF.c.yb[0]),float(RF.c.yt[0]),zf)
nR=(lambda x,y:KB.Zr(abs(x),y),lambda s,q:tuple(RR.c.nokta(s,q)[0][0][:2]),RR.c.W,float(RR.c.yb[0]),float(RR.c.yt[0]),zr)
exhaustX=RR.c.nokta(.62,.14)[0][0]; exhaustX,exhaustY,exhaustZ=float(exhaustX[0]),float(max(exhaustX[1],S['sill']+.05)),float(exhaustX[2]-.04)
node='Aero'
if ex('wing'):
    h,wz,ww=ex('wing'); yb1=float(deck(zr+.12))
    for sd in (-1,1):
        rod('carbon',(sd*ww*.55,yb1-.02,zr+.22),(sd*ww*.55,yb1+h-.02,wz+.02),.022); box('carbon',(sd*ww,yb1+h-.02,wz),(.018,.15,.32),.004)
    box('carbon',(0,yb1+h,wz),(2*ww,.032,.27),.014); box('carbon',(0,yb1+h+.045,wz-.13),(2*ww,.018,.09),.006)
if ex('duck'):
    h=ex('duck')[0]; wd=nR[2]*.75; surf0=surf; surf=lambda z,x:max(surf0(z,x),surf0(zr+.26,x)-.05); X_=np.linspace(-wd,wd,29)
    e_=lambda x:max(0,1-(abs(x)/wd)**6)
    G_=[[[x,surf(zr+.24,abs(x))+.001,zr+.24] for x in X_],[[x,surf(zr+.12,abs(x))+.45*h*e_(x)+.002,zr+.12] for x in X_],[[x,surf(zr+.03,abs(x))+h*e_(x)+.002,zr-.01] for x in X_],[[x,surf(zr+.03,abs(x))+h*e_(x)-.014,zr-.005] for x in X_],[[x,surf(zr+.06,abs(x))-.004,zr+.05] for x in X_]]
    patch('paint',G_,(0,1,-.3)); path('carbon',G_[2],.007); surf=surf0
if ex('roofspoiler'):
    L_,h=ex('roofspoiler'); c=[canopy(t1,u) for u in np.linspace(-U,U,19)]
    patch('carbon' if S['roofmat']=='carbon' else 'paint',[[p+[0,h*q+.012,-L_*q] for p in c] for q in (0,.5,1)],(0,1,0)); patch('trim',[[p+[0,h*q-.02,-L_*q] for p in c] for q in (0,.5,1)],(0,-1,0)); path('trim',[p+[0,h-.004,-L_] for p in c],.018)
if ex('rails'):
    for sd in (-1,1): path('metal' if style%2 else 'trim',[canopy(t,sd*.70)+[0,.055 if .02<i<.98 else .005,0] for i,t in zip(np.linspace(0,1,24),np.linspace(t1+.01,t3-.02,24))],.016)
if ex('lightbar'):
    c=canopy(t3-.03,0); box('trim',(0,c[1]+.06,c[2]),(1.05,.05,.07),.012)
    for x in np.linspace(-.42,.42,4): rod('metal',(x,c[1]+.075,c[2]-.03),(x,c[1]+.075,c[2]+.05),.068,24); rod('lens',(x,c[1]+.075,c[2]+.05),(x,c[1]+.075,c[2]+.056),.058,22)
if ex('spare'):
    y=.98; z=nR[0](0,y); rod('liner',(0,y,z+.02),(0,y,z-.20),R*.93,40); rod('paint',(0,y,z-.20),(0,y,z-.215),R*.62,32); rod('metal',(0,y,z-.215),(0,y,z-.222),R*.16,20)
if ex('scoop'):
    zc0,l_,w_,h=ex('scoop'); patch('paint',[[[x,float(deck(zc0+l_*u_))+.004+h*q*(1-(abs(x)/w_)**4),zc0+l_*u_] for x in np.linspace(-w_,w_,25)] for u_,q in [(0,0),(.35,.7),(.8,1),(1,1)]],(0,1,0))
    zc=zc0+l_; patch('grille',[[[x,float(deck(zc))+.004+h*q*(1-(abs(x)/w_)**4),zc-.004] for x in np.linspace(-w_,w_,25)] for q in (0,1)],(0,0,1))
if ex('roofscoop'):
    t=t3-.06; c=canopy(t,0); box('carbon',(0,c[1]+.045,c[2]-.10),(.34,.09,.42),.03); box('grille',(0,c[1]+.045,c[2]+.112),(.28,.06,.01))
if ex('hoodvents'):
    zc0,n_,w_=ex('hoodvents')
    for i in range(n_):
        z=zc0+i*.066; m=kb.kes(yuvar([(w_,z),(w_+.27,z-.030),(w_+.27,z+.002),(w_,z+.032)],.010,2),ust_uzay); kb.boya(m,'grille') if low else kb.oy(m,lambda X_:X_[:,3:6],.022,'grille','trim')
if ex('stripes'):
    sm=S.get('stripe','metal'); bo=lambda a:a.M==a.no('paint')
    for x0,x1 in ex('stripes')[0]:
        if x1-x0<.01: continue
        for a_,b_ in ((zf+.3,z4-.05),(z0+.05,zr-.3)): kb.boya(kb.kes([(x0,a_),(x1,a_),(x1,b_),(x0,b_)],ust_uzay)&bo(kb),sm)
        if not S['open']:
            v0,v1=x0/S['rw']*U*Wc,x1/S['rw']*U*Wc; kp.boya(kp.kes([(-.2,v0),(Lc+.2,v0),(Lc+.2,v1),(-.2,v1)])&bo(kp),sm)
if ex('rearlouvers'):
    for t in np.linspace(.05,t1-.03,ex('rearlouvers')[0]): patch('trim',[[canopy(a,u)+[0,.022+(.02 if j else 0),0] for u in np.linspace(-U*.92,U*.92,23)] for j,a in enumerate((t,t+.035))],(0,1,0))
if ex('sideintake'):
    zc0,l_,y0,h=ex('sideintake'); m=kb.kes(yuvar([(zc0,y0),(zc0+l_*.9,y0+h*.34),(zc0+l_,y0+h*.72),(zc0+.02,y0+h)],.030,4),yan_uzay)
    if low: kb.boya(m,'grille')
    else:
        kb.oy(m,lambda X_:np.tile([1.,0,.25],(len(X_),1)),.075,'grille','trim')
        for q in (.30,.52,.74): z_=np.linspace(zc0+.05,zc0+l_*.86,12); y_=y0+h*(.10+q*.80)+0*z_-(1-q)*.0; y_=y0+h*(q+(.34+.38*q-q)*np.clip((z_-zc0)/l_,0,1)); path('carbon',np.c_[KB.X(z_,y_)-.022,y_,z_],.008,6,True)
if ex('sidepipes'):
    for sd in (-1,1):
        x=lambda z:float(width(z))-.02
        path('metal',[(sd*x(z),S['sill']+.055,z) for z in np.linspace(ar+ra+.10,af-ra-.05,24)],.042,14); path('trim',[(sd*(x(z)+.004),S['sill']+.055,z) for z in np.linspace(ar+ra+.35,af-ra-.35,12)],.047,14)
if ex('fin'):
    h=ex('fin')[0]; a=canopy(t1,0.); add('paint',(lambda v:(v,orient_out(v,np.array([[0,1,2],[0,2,3],[4,6,5],[4,7,6]]),np.array([[1,0,0],[1,0,0],[-1,0,0],[-1,0,0]]))))(rnd([[sg*.008,y,z] for sg in (1,-1) for y,z in [(a[1]-.02,a[2]+.10),(a[1]+h,a[2]-.35),(float(deck(zr+.05))+h*1.1,zr+.02),(float(deck(zr+.05))-.02,zr+.05)]])))
if ex('overfender'):
    e=ex('overfender')[0]
    for sd in (-1,1):
        for a in axles:
            g_=[]
            for t in np.linspace(.12,pi-.12,17 if low else 37):
                z,y=a+(ra+.004)*cos(t),R+(ra+.004)*sin(t); z2,y2=a+(ra+.085)*cos(t),R+(ra+.085)*sin(t); w=float(width(a))
                g_.append([[sd*(w-.03),y,z],[sd*(w+e),y,z],[sd*(w+e*.96),y*.6+y2*.4,z*.6+z2*.4],[sd*(float(width(z2))-.012),y2,z2]])
            patch('trim' if S['flat'] else 'paint',g_,(sd,.5,0))
            for t in np.linspace(.4,pi-.4,7): rod('metal',(sd*(w+e*.5),R+(ra+.05)*sin(t),a+(ra+.05)*cos(t)),(sd*(w+e+.004),R+(ra+.05)*sin(t),a+(ra+.05)*cos(t)),.009,8)
if ex('splitter'):
    # on dudak burun ve kose kavisini izler
    s_=np.linspace(0,1.45,40); v,_=RF.c.nokta(s_,np.full(40,.03)); D=RF.c.yon(s_); e=(.060*(1-.45*np.clip(s_/1.45,0,1)**2))[:,None]; y_=S['sill']+S['tuck'][0]*.6
    A=v+D*e; A[:,1]=y_; B=v-D*.20; B[:,1]=y_; patch('carbon',np.stack([B+[0,.018,0],A+[0,.014,0]-D*.004,A+[0,.007,0],A-D*.004,B-[0,.002,0]],1),(0,0,1),True)
if ex('canards'):
    for q,l_ in ((.30,.20),(.58,.16)):
        y=nF[3]+(nF[4]-nF[3])*q*.8; s_=np.linspace(1.02,1.02+l_*1.6,12); v,_=RF.c.nokta(s_,np.interp(y,[nF[3],nF[4]],[0,1])+0*s_); D=RF.c.yon(s_); k_=np.sin(np.linspace(.06,1,12)*pi*.62)[:,None]; u_=np.linspace(0,1,12)[:,None]*[[0,.055,0]]
        patch('carbon',np.stack([v-D*.01+u_,v+D*.060*k_+u_+[0,.004,0],v+D*.060*k_+u_-[0,.004,0],v-D*.01+u_-[0,.010,0]],1),(0,1,0),True)
if ex('chromeline'):
    for sd in (-1,1): path('metal',[(sd*(float(width(z))+.002),S['sill']+ex('chromeline')[0],z) for z in np.linspace(ar+ra+.03,af-ra-.03,30)],.010)
if ex('humps'):
    for sd in (-1,1):
        patch('paint',[[[sd*.37+x,surf(min(z,zcut0),abs(sd*.37+x))+.20*max(0,1-(x/.21)**2)*max(0,min(1,(z-(zr+.35))/.75))**.7,z] for x in np.linspace(-.21,.21,15)] for z in np.linspace(zr+.35,zcut0+.10,18)],(0,1,0))
        path('metal',[(sd*.37+.17*cos(a),surf(zcut0,.37)+.16+.10*sin(a),zcut0+.10) for a in np.linspace(0,pi,16)],.018)
node='Cockpit'
box('trim',(.364,.741,.465),(.394,.114,.147),.04)

for side in [-1,1]:
    for i in range(4):
        box('liner',(side*.565,.681+.011*i,.385),(.115,.005,.012))

for side in [-1,1]:
    x=.37*side
    box('seat',(x,.385,-.19),(.485,.116,.48),.052)
    a=.21
    Rt=np.array([[1,0,0],[0,cos(a),-sin(a)],[0,sin(a),cos(a)]])
    box('seat',(x,.712,-.399),(.459,.659,.122),.059,Rt)
    box('trim',(x,.99,-.477),(.267,.221,.125),.06,Rt)
    for sg in [-1,1]:
        box('trim',(x+sg*.199,.67,-.311),(.086,.515,.153),.041,Rt)
        path('stitch',[(x+sg*.152,y,-.285-.219*(y-.48)) for y in [.49,.75,.91]],.004)
box('trim',(0,.681,.631),(1.52,.15,.483),.059)
box('metal',(0,.657,.386),(1.384,.015,.021))
box('interior',(0,.422,.004),(.237,.227,.884),.058)
box('trim',(0,.692,.371),(.304,.187,.033),.016)


path('interior',[(.366+.162*cos(t),.667+.147*sin(t),.185-.032*sin(t)) for t in np.linspace(0,2*pi,51)],.019)
rod('trim',(.366,.667,.142),(.366,.657,.434),.061,24)
for t in (0,pi,1.5*pi):
    rod('metal',(.366,.667,.186),(.366+.153*cos(t),.667+.146*sin(t),.185-.032*sin(t)),.018)
# Driver silhouette for exterior cameras. Wheel centre at X=.366.
node='StreetDriver'
def oval(mat,c,r):
    A=np.linspace(0,pi,8 if low else 15)
    B=np.linspace(0,2*pi,11 if low else 23)
    grid=np.array([[c+np.array(r)*[sin(a)*cos(b),cos(a),sin(a)*sin(b)] for b in B] for a in A])
    verts=grid.reshape(-1,3)
    faces=np.vstack(grid_faces(len(A),len(B)))
    add(mat,(verts,orient_out(verts,faces,verts[faces].mean(1)-c)),smooth=85)
x=.366
oval('jacket',[x,.666,-.196],[.193,.268,.126])
oval('trim',[x,.831,-.22],[.163,.063,.12])
rod('silhouette',(x,.818,-.186),(x,.951,-.166),.062)
# Cloth hood over a separate angular synthetic face. No human skin or eyes.
oval('jacket',[x,1.008,-.192],[.118,.145,.131])
oval('jacket',[x,.876,-.238],[.149,.071,.117])
for side in (-1,1):
    path('jacket',[(x+side*dx,h,z) for dx,h,z in [(0,1.127,-.083),(.058,1.113,-.076),(.096,1.066,-.089),(.101,.993,-.096),(.088,.918,-.096),(.061,.872,-.131)]],.019)
    path('trim',[(x+side*.066,.87,-.124),(x+side*.059,.79,-.091),(x+side*.079,.741,-.074)],.004)
    def panel(mat,pts):
        v=np.array([(x+side*a,b,c) for a,b,c in pts])
        f=np.array([[0,i,i+1] for i in range(1,len(v)-1)])
        add(mat,(v,orient_out(v,f,np.array([side*.5,0,1]))))
    panel('maskAlloy',[(0,1.103,-.048),(.053,1.093,-.051),(.094,1.056,-.084),(.09,.982,-.083),(0,.996,-.022)])
    panel('hl_house',[(0,1.066,-.024),(.097,1.057,-.077),(.093,.984,-.074),(0,.979,-.019)])
    panel('maskAlloy',[(0,.994,-.019),(.089,1.003,-.068),(.073,.938,-.071),(.025,.899,-.056),(0,.902,-.047)])
    path('drl',[(x,1.014,-.017),(x+side*.052,1.022,-.042),(x+side*.091,1.034,-.068)],.004)
    for h in [.932,.946,.96]:
        path('liner',[(x+side*.011,h,-.021-(.966-h)*.39),(x+side*.052,h+.017,-.049)],.003)
    shoulderPt=(x+side*.174,.787,-.182)
    elbow=(x+side*.224,.617,-.032)
    wrist=(x+side*.165,.708,.135)
    oval('jacket',shoulderPt,[.07,.077,.076])
    rod('jacket',shoulderPt,elbow,.062)
    oval('jacket',elbow,[.061,.063,.06])
    rod('jacket',elbow,wrist,.047)
    oval('silhouette',[x+side*.159,.722,.172],[.039,.051,.041])
    oval('silhouette',[x+side*.132,.735,.157],[.017,.031,.021])
path('liner',[(.52,.846,-.172),(.444,.772,-.093),(.333,.66,-.063),(.212,.525,-.118)],.021)


# ------------------------------------------------------------------ kesilmis kabugu yaz
node='Body'
for a in (kb,kp):
    for m,X_,F_ in a.parcalar(): ham({'dlo':'trim'}.get(m,m),X_,F_)
# ------------------------------------------------------------------ tekerlek: capi ve janti arac basina
offset={}
rk,rn=S['rim'][0],S['rim'][1]; r0=R*S.get('rimk',.745); tw=S.get('tw',.128)
for side,label in [(1,'L'),(-1,'R')]:
    for z,ax in zip(axles,'RF'):
        node='Wheel_'+ax+label; wx=agiz[z]-tw-.016+(ex('overfender')[0]*.78 if ex('overfender') else 0)
        offset[node]=(side*wx,R,z); N=28 if low else 80
        def lathe(profile,m):
            A=np.linspace(0,2*pi,N+1); p=np.array([np.stack([np.full_like(A,x*side),r*cos(A),r*sin(A)],1) for x,r in profile]); f=np.vstack(grid_faces(*p.shape[:2]))
            add(m,(p.reshape(-1,3),f if side==1 else f[:,::-1]),smooth=55)
        kx=tw/.143; sw=lambda q:r0+(R-r0)*q
        prof=[(.115,sw(.0)),(.136,sw(.13)),(.143,sw(.36)),(.141,sw(.65)),(.131,sw(.86)),(.111,sw(.98)),(.09,R),(.075,R-.005),(.068,R),(.03,R),(.023,R-.005),(.016,R)]
        prof=[(x*kx,r) for x,r in prof]; lathe(prof+[(-x,r) for x,r in prof[::-1]],'tire')
        lathe([(.137*kx,r0-.005),(.138*kx,r0+.005),(.127*kx,r0+.011),(-.114*kx,r0+.008),(-.114*kx,r0-.010),(.106*kx,r0-.013),(.137*kx,r0-.005)],'rim')
        rod('rotor',(-side*.006,0,0),(side*.022,0,0),r0*.83,N)
        face=.112*kx-S['dish']
        rod('rim',(0,0,0),(side*(face+.004),0,0),.066,28); rod('metal',(side*(face+.002),0,0),(side*(face+.012),0,0),.030,22)
        def p(x,r,t):return [side*x,r*cos(t),r*sin(t)]
        def spoke(a,wi,wo,twist=0.,th=.026,ri=.050,ro=None,xo=None,m='rim'):
            ro=ro or r0; xo=face+.022+S['dish']*.0 if xo is None else xo
            v=np.array([p(face,ri,a-wi),p(face,ri,a+wi),p(xo,ro,a+twist+wo),p(xo,ro,a+twist-wo)]); v=np.vstack([v,v-[th*side,0,0]]); f=[[0,1,2],[0,2,3],[4,6,5],[4,7,6]]
            for k in range(4): j=(k+1)%4; f.extend([[k,j,k+4],[j,j+4,k+4]])
            f=np.array(f); add(m,(v,orient_out(v,f,v[f].mean(1)-v.mean(0))))
        for a in np.arange(rn)*2*pi/rn:
            if rk=='split':
                for sg in (-1,1): spoke(a,.25,.047,sg*(.98/rn))
            elif rk=='solid': spoke(a,.42,.15)
            elif rk=='star': spoke(a,.50,.06); path('metal',[p(face+.002,.07,a),p(face+.024,r0*.97,a)],.004)
            elif rk=='mesh':
                for sg in (-1,1): spoke(a,.10,.022,sg*(2.2/rn),.018)
            elif rk=='blade': spoke(a,.16,.085,.38*side,.030)
            elif rk=='twin':
                for sg in (-1,1): spoke(a+sg*.10,.07,.030,0,.022)
        if rk=='disc':
            lathe([(face+.018,.05),(face+.026,r0*.55),(face+.020,r0*.98)],'rim')
            for a in np.arange(rn)*2*pi/rn: rod('liner',p(face+.012,r0*.76,a),p(face+.030,r0*.76,a),.022,12)
        if rk=='steel':
            lathe([(face+.016,.05),(face+.030,r0*.42),(face-.012,r0*.62),(face+.010,r0*.98)],'rim'); rod('metal',(side*(face+.01),0,0),(side*(face+.036),0,0),.072,26)
            for a in np.arange(rn)*2*pi/rn: rod('liner',p(face-.015,r0*.74,a),p(face+.012,r0*.74,a),.020,12)
        if S['dish']>.02: lathe([(.128*kx,r0*.985),(face+.02,r0*.93),(face+.018,r0*.90)],'metal')
        node='Caliper_'+ax+label; offset[node]=(side*wx,R,z); box('caliper',(side*.030,0,-r0*.70),(.050,.165,.070),.021)
node='Underbody'
for z in axles:
    rod('liner',(-.76,R,z),(.76,R,z),.048)
    for side in [-1,1]:
        for s in [-1,1]: rod('metal',(side*.41,S['sill']+.06,z+s*.26),(side*.70,R-.10,z),.022)
        rod('trim',(side*.62,R-.12,z),(side*.56,min(.64,R+.28,surf(z,.56)-.08),z),.042)
for side in [-1,1]:
    rod('metal',(side*.31,S['sill']+.018,af-.65),(side*.31,S['sill']+.018,zr+.32),.033); box('rotor',(side*.484,S['sill']+.056,zr+.24),(.283,.110,.30),.04)
# Gloss, metal response, and low-reflection glazing. Texture coordinates follow glTF top-left.
g=GlbOut('LenstedReal / '+cid)
for name,col,metal,rough in [
 ('LR_Silver','f6f8ff',.72,.21),('silhouette','151a21',.01,.56),('maskAlloy','dadfe4',.46,.28),('jacket','636c77',0,.63),
 ('paint',color,.66,.24),('trim','141921',.25,.34),('liner','090d11',0,.72),('grille','080b0e',.17,.48),
 ('rim',S.get('rimcol',['454d5a','858b93','333741','937958','585964'][style]),.88,.245),('metal','c0c7cd',.94,.235),('carbon','1a2028',.42,.31),
 ('tl','fa0811',.1,.26),('drl','edfaff',.09,.22),('hl_house','08111c',.42,.21),('lens','84abc9',.57,.095),
 ('glass','819aa7',.01,.026),('glass_koyu','0b0f14',.01,.03),('gap','040506',0,.9),('seat',S.get('seat','ad6646'),.02,.48),('stitch','d38e4d',0,.51),
 ('interior','282128',.03,.53),('screen','174461',.12,.16),('rotor','797e84',.78,.4),
 ('tire','212328',0,.78),('caliper','fd871c',.45,.28),('plate','ffffff',.08,.39),('logo','ffffff',.14,.32)]:
    rgb=[(x/255)**2.2 for x in bytes.fromhex(col)]
    pbr=dict(baseColorFactor=rgb+[{'glass':.064,'glass_koyu':.60}.get(name,1)],metallicFactor=metal,roughnessFactor=rough)
    m=dict(name=name,pbrMetallicRoughness=pbr,doubleSided=True)
    if name=='LR_Silver':m['emissiveFactor']=[.26,.27,.29]
    if name=='paint':m['extensions']={'KHR_materials_clearcoat':dict(clearcoatFactor=.91,clearcoatRoughnessFactor=.1)}
    if name in ('maskAlloy','seat','jacket'):m['emissiveFactor']=[v*.105 for v in rgb]
    if name in ('glass','glass_koyu'):m['alphaMode']='BLEND'
    if name in ('drl','tl','screen'):m['emissiveFactor']=rgb
    if name in ('plate','logo'):
        from PIL import Image,ImageFont,ImageDraw
        import io
        if name=='logo':
            im=Image.new('RGB',(768,512),'#ff7811')
            d=ImageDraw.Draw(im)
            for w,h,c in [(351,234,'#ffb042'),(335,223,'#211914'),(317,211,'#101219')]:
                d.polygon([(384,256-h),(384+w,256),(384,256+h),(384-w,256)],fill=c)
        else:
            im=Image.new('RGB',(1578,336),'#f1f3ee')
            d=ImageDraw.Draw(im)
            d.rounded_rectangle((7,7,1570,328),radius=26,outline='#141820',width=12)
            letters=Image.new('L',(1850,300))
            pen=ImageDraw.Draw(letters)
            pen.text((0,0),'LENSTEDREAL',font=ImageFont.truetype('DejaVuSans-Bold.ttf',213),fill=255,anchor='lt')
            letters=letters.crop(letters.getbbox()).resize((1283,209),Image.Resampling.LANCZOS)
            im.paste('#a5a9ab',(150,68,1433,277),letters)
            im.paste('#10141b',(147,63,1430,272),letters)
        buf=io.BytesIO();im.save(buf,format='PNG');data=buf.getvalue()
        pbr['baseColorTexture']=dict(index=g.image(name,data))
        m['alphaMode']='OPAQUE'
    g.material(m)

kids=[]
g_mesh=g.mesh
dy=S['dy']; dz=S['dz'] if S['dz'] is not None else (z4-S['sweepF'])-.94
def mesh(key,prims):
    o=[]
    for m,v,n_,uv,f in prims:
        v=np.array(v,float)
        if key in ('Cockpit','StreetDriver','Dash','Center'): v[:,1]+=dy; v[:,2]+=dz
        o.append((m,v,n_,uv,f))
    return g_mesh(key,o)
g.mesh=mesh
for node,prims in st.merged().items():
    kids.append(g.node(node,g.mesh(node,[(m,v,n_,None,f) for m,v,n_,f in prims]),offset.get(node)))
from PIL import Image,ImageDraw,ImageFont
import io
for x,y,z,w,h,label in [(0,.692,.351,.286,.162,'Center'),(.364,.738,.387,.355,.086,'Dash')]:
    W=768; H=int(W*h/w)
    dimg=Image.new('RGB',(W,H),'#081322')
    d=ImageDraw.Draw(dimg)
    def text(pos,txt,size,color):
        d.text(pos,txt,fill=color,font=ImageFont.truetype('DejaVuSans-Bold.ttf',size),anchor='mm')
    if label=='Dash':
        text((380,79),'000',91,'white');text((380,150),'KM/H',24,'#8ee6ff')
        for c in [117,651]:
            for a in range(130,411,11):
                d.arc((c-78,14,c+78,170),a,a+8,fill='#80d1ef' if a<355 else '#ff6822',width=11)
        text((117,93),'P',58,'white');text((651,92),'88°C',34,'white')
    else:
        text((172,54),'LR  /  '+cid.upper().replace('_',' '),34,'#eaeef4')
        text((652,54),'22:46',32,'#f89f55')
        for i in range(25):
            xx=70+26*i
            d.rounded_rectangle((xx,266-95*(.5+.4*sin(i*.74)+.2*cos(i*.5)),xx+17,277),4,fill='#61b7de')
        text((374,336),'S P O R T    /    B O Ğ A Z',31,'white')
    buff=io.BytesIO();dimg.save(buff,format='PNG')
    tex=g.image(label,buff.getvalue())
    g.material(dict(name=label,pbrMetallicRoughness=dict(baseColorTexture=dict(index=tex),metallicFactor=0,roughnessFactor=.37),emissiveTexture=dict(index=tex),emissiveFactor=[.7,.7,.7]))
    v=np.array([[x-w*a,y+h*b,z] for a,b in [(-.5,.5),(.5,.5),(.5,-.5),(-.5,-.5)]])
    kids.append(g.node(label,g.mesh(label,[(label,v,np.tile([0,0,-1],(4,1)),np.array([[0,0],[1,0],[1,1],[0,1]]),np.array([[0,2,1],[0,3,2]]))])))
yer={}
for side,tag,r_ in [(1,'Front',RF),(-1,'Rear',RR)]:
    pq,eq=S['plate'][0 if side>0 else 1],S['eq'][0 if side>0 else 1]; yp,ye=float(r_.c.yy(0.,pq)),float(r_.c.yy(0.,eq))
    if ex('spare') and side<0: yp,ye=float(r_.c.yy(0.,.13)),.98
    yer[tag]=(yp,ye)
    for nm,mat in (('Plate','plate'),('Emblem','logo')):
        v=np.array([[-.01,0,side*3.],[.01,0,side*3.],[0,.01,side*3.]])
        for a,m in ((nm+'_'+tag,mat),(nm+'Mount'+tag,'trim')): kids.append(g.node(a,g.mesh(a,[(m,v,np.tile([0,0,side],(3,1)),np.zeros((3,2)),np.array([[0,1,2]]))])))
for sd in (-1,1): kids.append(g.node('FX_ExhaustTip',None,(sd*exhaustX,exhaustY,exhaustZ)))
print(cid,g.write(str(out),g.node('VEHICLE_ROOT',children=kids)),'uzunluk %.2f yukseklik %.2f'%(zf-zr+.2,ymax))
import kimlik; kimlik.uygula(out,low,yer=yer,serbest=S.get('eserbest',.05))
