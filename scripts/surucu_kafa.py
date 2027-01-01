"""Surucu kafasi (Driver_Head): kapusonlu robot maske. 21 arac + LOD1 icin ayni kafa, yerel eksen: y yukari, z on.
Zarf eski kafayla ayni (x +-.12, y -.048...246, z -.156...155): tavana ve boyna degmez, animasyon pivotu degismez.
python3 surucu_kafa.py  -> tum araclara yazar"""
import math,sys
import numpy as np
from scipy.interpolate import PchipInterpolator as Pc
_Y=[-.010,.012,.045,.085,.125,.165,.198]
_W=Pc(_Y,[.047,.064,.080,.089,.092,.086,.066]);_D=Pc(_Y,[.100,.111,.114,.118,.119,.108,.080])
ZC=.028
def yuz(th,y,o=0.):
    """yuz kabugu: th derece, y yukseklik, o disari pay -> (nokta, normal)"""
    def f(t,y):t=np.radians(t);c=np.cos(t);return np.stack([_W(y)*np.sin(t),y,ZC+_D(y)*np.sign(c)*np.abs(c)**.82],-1)
    th=np.asarray(th,float);y=np.asarray(y,float);p=f(th,y);a=f(th+.2,y)-f(th-.2,y);b=f(th,y+4e-4)-f(th,y-4e-4);n=np.cross(a,b);n/=np.linalg.norm(n,axis=-1,keepdims=True)+1e-12;return p+n*np.asarray(o)[...,None],n
class Ag:
    def __init__(s):s.g={}
    def ekle(s,m,P,I,UV=None,kir=38):
        """ucgenleri ekler; kir derecesinden keskin kenarlar ayrilir (net pah, duz yuzeyde yumusak gecis)"""
        P=np.asarray(P,float);I=np.asarray(I);a,b,c=P[I[:,0]],P[I[:,1]],P[I[:,2]];fn=np.cross(b-a,c-a);A=np.linalg.norm(fn,axis=1);ok=A>1e-11;I=I[ok];fn=fn[ok];A=A[ok];U=fn/A[:,None]
        _,k=np.unique(np.round(P,6),axis=0,return_inverse=True);k=k.reshape(-1);kom={}
        for f,t in enumerate(I):
            for v in t:kom.setdefault(k[v],[]).append(f)
        cs=math.cos(math.radians(kir));V=[];N=[];T=[];O=[];son={}
        for f,t in enumerate(I):
            q=[]
            for v in t:
                nb=[g for g in kom[k[v]] if U[g]@U[f]>cs];n=(fn[nb]).sum(0);n/=np.linalg.norm(n)+1e-12;key=(v,)+tuple(np.round(n,3))
                if key not in son:son[key]=len(V);V.append(P[v]);N.append(n);O.append((0,0) if UV is None else UV[v])
                q.append(son[key])
            T.append(q)
        s.g.setdefault(m,[]).append((np.array(V),np.array(N),np.array(O),np.array(T)))
    def bitir(s):
        R=[]
        for m,L in s.g.items():
            o=0;I=[]
            for v,n,u,t in L:I.append(t+o);o+=len(v)
            R.append((m,np.concatenate([l[0] for l in L]),np.concatenate([l[1] for l in L]),np.concatenate([l[2] for l in L]),np.concatenate(I)))
        return R
def izgara(nu,nv):return np.array([t for i in range(nu) for j in range(nv) for t in((i*(nv+1)+j,(i+1)*(nv+1)+j,(i+1)*(nv+1)+j+1),(i*(nv+1)+j,(i+1)*(nv+1)+j+1,i*(nv+1)+j+1))])
def plaka(A,m,t0,t1,alt,ust,h,nu,nv,pah=.0022,taban=0.,tepe=None,ayna=False):
    """yuze oturan kalin plaka: ust yuzey, 45 derece pah, kenar duvari"""
    for s in((1,-1) if ayna else (1,)):
        q=np.linspace(0,1,nu+1);w=np.linspace(0,1,nv+1);Q,W=np.meshgrid(q,w,indexing='ij')
        def kat(ic,o):
            dt=ic/.0019*1.0;a=t0+dt;b=t1-dt;T=a+(b-a)*Q;u=(T-t0)/(t1-t0);lo=alt(u)+ic;hi=ust(u)-ic;hi=np.maximum(hi,lo+1e-4);Y=lo+(hi-lo)*W;oo=o+(tepe(u,W)*h if tepe is not None and ic>0 else 0);return yuz(T*s,Y,np.broadcast_to(oo,T.shape))[0]
        U_=kat(pah,h);M=kat(0,h-pah);B=kat(0,taban);n=(nu+1)*(nv+1);K=[(i,0) for i in range(nu)]+[(nu,j) for j in range(nv)]+[(i,nv) for i in range(nu,0,-1)]+[(0,j) for j in range(nv,0,-1)];ix=[i*(nv+1)+j for i,j in K]
        P=np.concatenate([U_.reshape(-1,3),M.reshape(-1,3)[ix],B.reshape(-1,3)[ix]]);I=list(izgara(nu,nv));r=len(ix)
        for e in range(r):
            f=(e+1)%r;a,b=ix[e],ix[f];c,d=n+e,n+f;g,k=n+r+e,n+r+f;I+=[(c,d,b),(c,b,a),(g,k,d),(g,d,c)]
        I=np.array(I);A.ekle(m,P,I if s>0 else I[:,::-1])
S=lambda u:u*u*(3-2*u)
def kafa(lod=0):
    A=Ag();k=(lambda a,b:b if lod else a)
    # kabuk (parlak siyah)
    nu,nv=k((30,18),(12,8));T,Y=np.meshgrid(np.linspace(-88,88,nu+1),np.linspace(-.010,.198,nv+1),indexing='ij');A.ekle('hl_house',yuz(T,Y,np.zeros(T.shape))[0].reshape(-1,3),izgara(nu,nv))
    # vizor: tek parca kavisli cam
    plaka(A,'hl_house',-74,74,lambda u:.0935+.016*abs(2*u-1)**1.3,lambda u:.1335+.0135*abs(2*u-1)**1.2,.0045,*k((28,4),(12,1)))
    # alin: iki yan plaka + orta tarak
    plaka(A,'maskAlloy',10,70,lambda u:.1385+.0135*u**1.2,lambda u:.187-.017*u**2,.0068,*k((12,5),(5,2)),ayna=True)
    plaka(A,'maskAlloy',-7.5,7.5,lambda u:.1355+0*u,lambda u:.192+0*u,.0100,*k((4,7),(2,2)),tepe=lambda u,w:-.18*(2*u-1)**2)
    # kas cikintisi: gozlerin ustunde sert golge veren kenar
    plaka(A,'maskAlloy',11,72,lambda u:.1355+.0145*u**1.2,lambda u:.1405+.0150*u**1.2,.0115,*k((12,1),(5,1)),pah=.0015,ayna=True)
    # yanak: kulaktan maskeye inen genis plaka + altinda ince ikinci plaka
    plaka(A,'maskAlloy',29,75,lambda u:.0395+.026*u**1.2,lambda u:.0800+.0240*S(u),.0070,*k((12,5),(5,2)),ayna=True)
    plaka(A,'maskAlloy',31,74,lambda u:.0105+.036*u**1.1,lambda u:.0345+.0265*u**1.1,.0052,*k((10,3),(4,1)),ayna=True)
    # solunum maskesi: burundan ceneye tek parca, one cikik
    plaka(A,'maskAlloy',-26,26,lambda u:-.0088+.016*abs(2*u-1)**2.2,lambda u:.0905-.0230*abs(2*u-1)**1.6,.0100,*k((16,9),(8,3)),pah=.0028,tepe=lambda u,w:(.62-.45*w)*(1-(2*u-1)**2)**1.2)
    # maskede egik hava yariklari
    for q in range(k(3,2)):
        y0=.0175+q*k(.0125,.018);kb=lambda u,y0=y0:y0+.0085*u
        yt=lambda th:.0100*(1+(.62-.45*np.clip((y0+.004+.0088)/.095,0,1))*(1-(th/26.)**2)**1.2)
        for sg in(1,-1):
            t=np.linspace(6.5,20.5-1.2*q,k(7,3));u=(t-6.5)/14;lo=kb(u)+.0022*(u<.02);hi=kb(u)+.0046*np.clip(1.15-u*.55,0,1);P=np.concatenate([yuz(t*sg,lo,yt(t)+.0011)[0],yuz(t*sg,hi,yt(t)+.0011)[0]]);n=len(t);I=[x for e in range(n-1) for x in((e,e+1,n+e+1),(e,n+e+1,n+e))];I=np.array(I);A.ekle('hl_house',P,I if sg>0 else I[:,::-1])
    # goz ledleri: disari dogru yukselen, incelen iki cizgi + alt ince cizgi
    gz=lambda u:.1035+.0235*u**1.15
    plaka(A,'drl',15,62,lambda u:gz(u),lambda u:gz(u)+.0082*(1-u)**.55+.0016,.0062,k(12,5),1,pah=.0009,taban=.003,ayna=True)
    if not lod:plaka(A,'drl',34,70,lambda u:.0372+.0262*u**1.1,lambda u:.0386+.0264*u**1.1,.0040,8,1,pah=.0004,taban=.001,ayna=True)
    # alinda LR elmasi
    def duz(o):   # alinda duz rozet duzlemi
        c,n=yuz(np.array(0.),np.array(.166),np.array(o));up=np.array([0,1,0])-n*n[1];up/=np.linalg.norm(up);return c,np.cross(up,n),up
    def cokgen(m,P,o,uv=None):c,rt,up=duz(o);A.ekle(m,[c+rt*x+up*y for x,y in P],[[0,i,i+1] for i in range(1,len(P)-1)],uv)
    el=lambda a,b:[(-a,0),(0,-b),(a,0),(0,b)]
    cokgen('maskAlloy',el(.0205,.0150),.0112);cokgen('logo',el(.0178,.0126),.0117,[(.07,.5),(.5,.93),(.93,.5),(.5,.07)])
    if not lod:
        e=lambda x,y:(x+y*.22,y);b=lambda x0,y0,x1,y1:cokgen('maskAlloy',[e(x0,y0),e(x1,y0),e(x1,y1),e(x0,y1)],.0122)
        b(-.0086,-.0042,-.0064,.0042);b(-.0086,-.0042,-.0022,-.0022)                                                     # L
        b(-.0002,-.0042,.0020,.0042);b(.0020,.0022,.0062,.0042);b(.0046,.0004,.0066,.0036);b(.0020,-.0012,.0062,.0006);cokgen('maskAlloy',[e(.0030,-.0012),e(.0050,-.0042),e(.0074,-.0042),e(.0054,-.0012)],.0122)   # R
    # kapuson: on agizdan enseye kesitler; tepe hafif sivri, yanlarda kumas kivrimi
    ns,nt=k((44,16),(18,7));f=np.linspace(0,2*math.pi,ns+1)
    def kesit(t,o=0.):
        z=.106-.258*t;s=(1-t**2.7)**.5;sx,sy=np.sin(f),np.cos(f);w=(.1015+.0135*math.sin(math.pi*min(t*1.5,1)))*s;cy=.098+.012*t;hu=.136*s;hd=.140*s**.8
        kv=s*(.0050*np.sin(f*8+t*6)*np.clip(-sy+.45,0,1)*math.sin(math.pi*min(1,t*1.1))+.0040*np.sin(t*17+4*np.abs(sx)+sy*2)*np.abs(sx)*np.clip(t*6-.4,0,1)-.0045*np.exp(-(sx/.05)**2)*(sy>0)*np.clip(t*8-.3,0,1))
        x=sx*np.abs(sx)**-.0*(w+kv+o);y=cy+np.where(sy>0,sy*(hu+o)*1.0,sy*(hd+o));y=y+.006*np.exp(-(sx/.22)**2)*(sy>0)*s;zz=z+.020*np.clip(sy,0,1)**2*(1-t)-.030*np.clip(-sy,0,1)**1.5*(1-t)
        return np.stack([np.clip(x,-.1195,.1195),np.clip(y,-.048,.2455),np.full(ns+1,1.)*zz],-1)
    P=np.stack([kesit(t) for t in np.linspace(0,1,nt+1)**1.15]);A.ekle('jacket',P.transpose(1,0,2).reshape(-1,3),izgara(ns,nt)[:,::-1],kir=70)
    # agiz kenari: dolgun biye + dikis izi, icte koyu astar
    r=.0062;m=k(8,4);R0=kesit(0.);cen=np.array([0,.098,0]);L=[]
    for j in range(m+1):
        g=2*math.pi*j/m;d=R0-cen;d[:,2]=0;d/=np.linalg.norm(d,axis=1)[:,None];L.append(R0-d*r*.7+d*r*math.cos(g)+np.array([0,0,1])*r*math.sin(g))
    A.ekle('jacket',np.stack(L).transpose(1,0,2).reshape(-1,3),izgara(ns,m)[:,::-1],kir=80)
    d=R0-cen;ic=np.stack([R0-d*(.05+.16*t)-np.array([0,0,1])*(.085*t) for t in(0,.5,1.)]);A.ekle('liner',ic.transpose(1,0,2).reshape(-1,3),izgara(ns,2),kir=80)
    return A.bitir()
def yaz(yol):
    """Driver_Head agini degistirir; kullanilmayan veri dosyadan atilir, diger her sey aynen kalir"""
    import json,struct
    from isy_glb import GlbIn,GlbOut
    g=GlbIn(yol);j=g.J;nd=[n for n in j['nodes'] if n.get('name')=='Driver_Head'];assert len(nd)==1
    w=GlbOut();w.matindex={m['name']:i for i,m in enumerate(j['materials'])};w.views=j['bufferViews'];w.accessors=j['accessors'];w.bin=bytearray(g.bin);w.bin.extend(bytes(-len(w.bin)%4))
    w.mesh('Driver_Head',[(m,v,n,u if m=='logo' else None,f) for m,v,n,u,f in kafa('_lod1' in yol.stem)]);j['meshes'][nd[0]['mesh']]=w.meshes[0]
    prim=[p for m in j['meshes'] for p in m['primitives']];acc=j['accessors'];ku=sorted({p['indices'] for p in prim}|{a for p in prim for a in p['attributes'].values()});lk={x:i for i,x in enumerate(ku)};j['accessors']=[acc[x] for x in ku]
    for p in prim:p['indices']=lk[p['indices']];p['attributes']={k:lk[v] for k,v in p['attributes'].items()}
    buf=bytearray();vs=[];ix={}
    for r in j['accessors']+j.get('images',[]):
        o=r['bufferView']
        if o not in ix:
            v=w.views[o];a=v.get('byteOffset',0);ix[o]=len(vs);vs.append(dict(v,byteOffset=len(buf)));buf.extend(w.bin[a:a+v['byteLength']]);buf.extend(bytes(-len(buf)%4))
        r['bufferView']=ix[o]
    j['bufferViews']=vs;j['buffers'][0]['byteLength']=len(buf);h=json.dumps(j,separators=(',',':')).encode();h+=b' '*(-len(h)%4)
    yol.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(h)+len(buf),len(h),0x4e4f534a)+h+struct.pack('<II',len(buf),0x4e4942)+buf)
if __name__=='__main__':
    from pathlib import Path
    L=sorted((Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources/Cars').glob('*.bytes'));assert len(L)==42
    for p in L:yaz(p)
    print(len(L),'dosya')
