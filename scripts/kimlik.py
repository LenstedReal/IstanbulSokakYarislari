"""LR amblemi ve LENSTEDREAL plakasi: gercek kabartma geometri, govde yuzeyine oturur.

Yuzey yuksekligi araca ait ucgenlerden olculur; plaka burnun kavisine gore bukulur ve egilir.
Birim metre. Yerel eksen: x saga (bakana gore), y yukari, h disari.
"""
import io
from pathlib import Path
import numpy as np, cv2
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from scipy.spatial import Delaunay
from oyma import Olcer
HERE=Path(__file__).parent
FONT='/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf'
# on yuzde elle verilen yukseklikler: (plaka, amblem). Yuksek izgarada LR izgaranin ustune oturur
ELLE={'pars_400':(.350,.690)}
PW,PH=.520,.112            # plaka
EW,EH=.236,.150            # amblem
TW,TH=1536,331
# ------------------------------------------------------------------ yuzey olcumu
class Yuzey:
    def __init__(s,V,F,side,y0,w,h,egim=.62,mal=None):
        s.side=side;s.y0=y0;s.k=1.;s.ince=.62;s.e=0.;s.izgara=False;s.mal=None
        s.o,s.fm=V;s.mal=mal
        s.t=0.;s.cs=1.
        for tur in range(4):                                     # yamuk alan egime gore kisalir
            hh=h*s.cs;gx,gy=np.meshgrid(np.linspace(-w/2,w/2,89),y0+np.linspace(-hh/2,hh/2,45));gx,gy=gx.ravel(),gy.ravel()
            if egim>1: k=np.abs(gx)/(w/2)+np.abs(gy-y0)/(hh/2)<=1.02;gx,gy=gx[k],gy[k]
            p=np.c_[gx,gy];z=s.olc(p);ok=np.isfinite(z)
            if ok.sum()<8: raise ValueError('yuzey bulunamadi')
            q=p[ok];zz=z[ok]
            # govdeyi izleyen yumusak yuzey: z=c+b x^2+t (y-y0); tamami olculen yuzeyin ustunde
            A=np.c_[np.ones(len(q)),q[:,0]**2,q[:,1]-y0,(q[:,1]-y0)**2][:,:4 if egim>1 else 3];wt=np.ones(len(q))
            for _ in range(12):
                c=np.linalg.lstsq(A*wt[:,None],zz*wt,rcond=None)[0];r=zz-A@c;wt=1/(1+np.abs(r)/.006)
            s.b=float(np.clip(c[1],-1.1,.10));s.t=float(np.clip(c[2],-egim,.30));s.cs=1/np.sqrt(1+s.t**2);s.e=float(np.clip(c[3],-9,1.)) if egim>1 else 0.
        s.c=0;fark=zz-s(q[:,0],q[:,1]);s.c=float(fark.max());s.cikinti=(s.c-float(np.median(fark)))*s.cs
    def olc(s,p,malzeme=False):
        """(x,y) noktalarinda disaridan bakinca gorulen ilk yuzey: z*yon"""
        p=np.asarray(p,float);v,_,i=s.o.at(np.c_[p,np.full(len(p),9.*s.side)],[0,0,-s.side]);z=np.where(i>=0,v[:,2]*s.side,-np.inf);return (z,np.where(i>=0,s.fm[i],-1)) if malzeme else z
    def __call__(s,x,y): return s.c+s.b*x**2+s.t*(y-s.y0)+s.e*(y-s.y0)**2
# ------------------------------------------------------------------ ag kurma
class Ag:
    """Parcalari toplar; normaller bukulmeden sonra, acili kirilmayla hesaplanir."""
    def __init__(s): s.p=[]
    def ekle(s,mat,xyh,F,uv=None,aci=32): s.p.append((mat,np.asarray(xyh,float),np.asarray(F,int),uv,aci))
    def halka(s,mat,rings,uvf=None,kapat=True,aci=32):
        n=len(rings[0]);V=np.vstack(rings);F=[]
        for r in range(len(rings)-1):
            for i in range(n):
                j=(i+1)%n;a,b,c,d=r*n+i,r*n+j,(r+1)*n+j,(r+1)*n+i;F+=[[a,b,c],[a,c,d]]
        if kapat:
            m=len(V);V=np.vstack([V,rings[-1].mean(0)]);F+=[[(len(rings)-1)*n+i,(len(rings)-1)*n+(i+1)%n,m] for i in range(n)]
        s.ekle(mat,V,F,uvf(V) if uvf else None,aci)
    def yerlestir(s,yz,bosluk):
        out={}
        for mat,X,F,uv,aci in s.p:
            etek=X[:,2]<=-.02;X=X*[yz.k,yz.k,yz.k*(yz.ince if yz.mal is not None else 1.)]
            if yz.mal is not None: X[etek,2]=0.
            h=bosluk+X[:,2];V=np.c_[yz.side*X[:,0],yz.y0+(X[:,1]-yz.t*h)*yz.cs,yz.side*(yz(X[:,0],yz.y0+X[:,1]*yz.cs)+h*yz.cs)]
            if yz.mal is not None and etek.any():
                z=yz.olc(np.c_[V[etek,0],V[etek,1]]);u=V[etek,2]*yz.side;V[etek,2]=yz.side*np.where(np.isfinite(z),np.minimum(z,yz(V[etek,0],V[etek,1]))-.004,u)
            n=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]])
            # disari yonlendir (yerel duzende halkalar saat yonu tersine)
            key=np.unique(np.round(X,7),axis=0,return_inverse=True)[1].ravel();ln=np.linalg.norm(n,axis=1);ok=ln>1e-13;F,n,ln=F[ok],n[ok],ln[ok]
            u=n/ln[:,None];inc=[[] for _ in range(key.max()+1)]
            for i,f in enumerate(F):
                for k in f: inc[key[k]].append(i)
            N=np.zeros((len(F),3,3));c=np.cos(np.radians(aci))
            for i,f in enumerate(F):
                for j,k in enumerate(f):
                    l=[q for q in inc[key[k]] if u[q]@u[i]>c];N[i,j]=n[l].sum(0)
            N=N.reshape(-1,3);N/=np.linalg.norm(N,axis=1)[:,None]+1e-20
            P=V[F].reshape(-1,3);T=(uv[F].reshape(-1,2) if uv is not None else np.zeros((len(P),2)))
            K,inv=np.unique(np.round(np.c_[P,N,T],6),axis=0,return_inverse=True)
            out.setdefault(mat,[]).append((K[:,:3],K[:,3:6],K[:,6:],inv.reshape(-1,3)))
        r=[]
        for mat,L in out.items():
            o=np.cumsum([0]+[len(a[0]) for a in L]);r.append((mat,*[np.vstack([a[i] for a in L]) for i in range(3)],np.vstack([a[3]+o[i] for i,a in enumerate(L)])))
        return r
def yuv(w,h,r,k):
    """Yuvarlak koseli dikdortgen, saat yonu tersi; kenarlar bukulme icin bolunur."""
    P=[]
    for cx,cy,a0 in [(w/2-r,h/2-r,0),(-w/2+r,h/2-r,90),(-w/2+r,-h/2+r,180),(w/2-r,-h/2+r,270)]:
        a=np.radians(np.linspace(a0,a0+90,k));P.append(np.c_[cx+r*np.cos(a),cy+r*np.sin(a)])
    out=[]
    for i in range(4):
        out.append(P[i]);a,b=P[i][-1],P[(i+1)%4][0];n=12 if i%2==0 else 2
        out.append(a+(b-a)*np.linspace(0,1,n+1)[1:-1,None])
    return np.vstack(out)
def romb(w,h,r,k=5):
    """Koseleri hafif yuvarlak elmas."""
    C=np.array([[w/2,0],[0,h/2],[-w/2,0],[0,-h/2]]);P=[]
    for i in range(4):
        a,b,c=C[i-1],C[i],C[(i+1)%4];u=(a-b)/np.linalg.norm(a-b);v=(c-b)/np.linalg.norm(c-b)
        for t in np.linspace(0,1,k): P.append((1-t)**2*(b+u*r)+2*t*(1-t)*b+t*t*(b+v*r))
    return np.array(P)
def kabart(mask,px,bev,alt,ust,eps,adim):
    """Ikili maskeden pahli kabartma. Doner: (V,ust yuz), (V,pah), (V,yan). px: metre/piksel, merkez orijin."""
    H,W=mask.shape;big=(mask>127).astype(np.uint8);b=bev/px;orta=alt+(ust-alt)*.5
    dun=lambda c,h:np.c_[(c[:,0]-W/2+.5)*px,(H/2-c[:,1]-.5)*px,np.full(len(c),h)]
    ic=[];pV,pF,yV,yF=[],[],[],[];np_=ny=0
    for c in cv2.findContours(big,cv2.RETR_CCOMP,cv2.CHAIN_APPROX_NONE)[0]:
        c=cv2.approxPolyDP(c,eps,True)[:,0].astype(float)
        if len(c)<3: continue
        # icerisi hep solda kalsin (goruntu y asagi oldugundan metrede ters cevrilir)
        e=np.roll(c,-1,0)-c;e/=np.linalg.norm(e,axis=1)[:,None];nr=np.c_[-e[:,1],e[:,0]]
        m=(c+np.roll(c,-1,0))/2+nr*2.5;q=np.clip(np.round(m).astype(int),0,[W-1,H-1])
        if big[q[:,1],q[:,0]].mean()<.5: c=c[::-1];e=np.roll(c,-1,0)-c;e/=np.linalg.norm(e,axis=1)[:,None];nr=np.c_[-e[:,1],e[:,0]]
        pn=np.roll(nr,1,0);mt=pn+nr;mt/=np.maximum((mt*nr).sum(1),.42)[:,None]          # gonye
        i_=c+mt*b;o,n=[],[]
        for k in range(len(c)):
            l=(k+1)%len(c);t=np.arange(max(1,int(np.ceil(np.linalg.norm(c[l]-c[k])/adim))))[:,None];t=t/len(t)
            o.append(c[k]+(c[l]-c[k])*t);n.append(i_[k]+(i_[l]-i_[k])*t)
        o,n=np.vstack(o),np.vstack(n);ic.append(n);K=len(o)
        r=np.arange(K);l=(r+1)%K
        # goruntude icerisi "sag el" tarafinda: metre duzleminde saat yonu
        pV.append(np.vstack([dun(o,orta),dun(n,ust)]));pF.append(np_+np.vstack([np.c_[r,r+K,l+K],np.c_[r,l+K,l]]));np_+=2*K
        yV.append(np.vstack([dun(o,alt),dun(o,orta)]));yF.append(ny+np.vstack([np.c_[r,r+K,l+K],np.c_[r,l+K,l]]));ny+=2*K
    P=np.vstack(ic);im=np.zeros((H*2,W*2),np.uint8);cv2.fillPoly(im,[np.round(x*2).astype(np.int32) for x in ic],1)
    im=cv2.dilate(im,np.ones((3,3),np.uint8));tri=Delaunay(P+np.random.default_rng(1).normal(0,1e-4,P.shape)).simplices
    def ici(q): q=np.clip(np.round(q*2).astype(int),0,[W*2-1,H*2-1]);return im[q[:,1],q[:,0]]>0
    T=P[tri];m=ici(T.mean(1))
    for u,v in((0,1),(1,2),(2,0)):
        for t in(.25,.5,.75): m&=ici(T[:,u]*t+T[:,v]*(1-t))
    tri=tri[m];U=dun(P,ust);p,q=U[tri[:,1]]-U[tri[:,0]],U[tri[:,2]]-U[tri[:,0]];tri[p[:,0]*q[:,1]-p[:,1]*q[:,0]<0]=tri[p[:,0]*q[:,1]-p[:,1]*q[:,0]<0][:,::-1]
    pV,pF,yV,yF=np.vstack(pV),np.vstack(pF),np.vstack(yV),np.vstack(yF)
    # pah yuzleri disa/yukari baksin
    t=pV[pF];z=np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])[:,2]
    if np.median(z)<0: pF=pF[:,::-1];yF=yF[:,::-1]
    kabart.oran=float((np.abs(np.cross(np.c_[(U[tri[:,1]]-U[tri[:,0]])],(U[tri[:,2]]-U[tri[:,0]]))[:,2]).sum()/2)/(im.sum()/4*px*px))
    return (U,tri),(pV,pF),(yV,yF)
# ------------------------------------------------------------------ yazi ve doku
def yazi(renk='beyaz'):
    k=2;W,H=TW*k,TH*k;f=ImageFont.truetype(FONT,int(H*.80));f.set_variation_by_axes([100,700]) if f.get_variation_axes()[0]['name'] in(b'Weight','Weight') and False else None
    ax=[a['name'].decode() if isinstance(a['name'],bytes) else a['name'] for a in f.get_variation_axes()];f.set_variation_by_axes([700 if 'eight' in a else 84 for a in ax])
    L=Image.new('L',(W,H));x=0;g=[]
    for ch in 'LENSTEDREAL':
        t=Image.new('L',(H,H*2));ImageDraw.Draw(t).text((80,80),ch,font=f,fill=255);t=t.crop(t.getbbox());g.append(t)
    hh=int(H*.60);g=[t.resize((int(t.width*hh/t.height),hh),Image.LANCZOS) for t in g]
    ara=int(W*.0205);tot=sum(t.width for t in g)+ara*(len(g)-1);olc=min(1.16,W*.800/tot);g=[t.resize((int(t.width*olc),hh),Image.LANCZOS) for t in g];tot=sum(t.width for t in g)+ara*(len(g)-1);x=(W-tot)//2
    for t in g: L.paste(t,(x,(H-hh)//2));x+=t.width+ara
    return L.resize((TW,TH),Image.LANCZOS)
def plaka_doku(L,siyah=False):
    zem,yz=((238,240,236),(15,17,21)) if not siyah else ((17,19,23),(232,236,240));a=np.ones((TH,TW,3),np.float32)*np.array(zem,np.float32)
    l=np.asarray(L,np.float32)/255;ao=cv2.GaussianBlur(l,(0,0),9);a*=(1-.17*ao*(1-l))[...,None]     # harf dibinde ince golge
    im=Image.fromarray(np.clip(a,0,255).astype(np.uint8));d=ImageDraw.Draw(im);d.rounded_rectangle((20,20,TW-21,TH-21),28,outline=yz,width=7)
    im.paste(yz,(0,0),Image.fromarray((np.clip(cv2.dilate((l*255).astype(np.uint8),np.ones((3,3))),0,255))))
    return im.filter(ImageFilter.GaussianBlur(.5))
def amblem_doku(tip):
    N=512;yy,xx=np.mgrid[0:N,0:N];r=np.hypot(xx-N/2,(yy-N*.30))/N;an=np.arctan2(yy-N*.5,xx-N/2)
    if tip=='turuncu':
        c=np.array([255,122,18])[None,None]*(1.10-.62*r)[...,None]+(np.sin(an*90)*3.0)[...,None]
    else: c=np.array([19,21,27])[None,None]*(1.5-.9*r)[...,None]+0
    return Image.fromarray(np.clip(c,0,255).astype(np.uint8))
_L=None
def plaka(yz,low=False,siyah=False):
    global _L
    if _L is None:_L=yazi()
    a=Ag();k=3 if low else 7;R=lambda i,h:np.c_[yuv(PW-2*i,PH-2*i,max(.002,.011-i),k),np.full(len(yuv(PW,PH,.011,k)),h)]
    uv=lambda V:np.c_[V[:,0]/PW+.5,.5-V[:,1]/PH]
    # tasiyici: ince parlak cerceve + govdeye inen dar yuva (golge boslugu)
    a.halka('trim',[R(-.0075,-.010),R(-.0085,-.004),R(-.0085,.002),R(-.0070,.0046),R(-.0025,.0046),R(-.0008,.0020)],kapat=False,aci=40)
    a.halka('liner',[R(.036,-.055),R(.016,-.010),R(-.0075,-.010)],kapat=False)
    # sac: kivrik kenar, sonra duz alan
    e=.0008;Z=[R(e,.0004),R(e+.0006,.0030),R(e+.0018,.0040),R(e+.0040,.0040),R(e+.0055,.0026)]
    a.halka('plate',Z,uv,kapat=False,aci=50)
    # duz alan x boyunca bolunur (bukulme duzgun olsun)
    ic=yuv(PW-2*(e+.0055),PH-2*(e+.0055),.005,k);g=np.array([[x,y] for x in np.linspace(-PW*.47,PW*.47,13) for y in(-PH*.2,PH*.2)]);P=np.vstack([ic,g]);t=Delaunay(P).simplices
    X=P[t];p,q=X[:,1]-X[:,0],X[:,2]-X[:,0];s=p[:,0]*q[:,1]-p[:,1]*q[:,0];t[s<0]=t[s<0][:,::-1];V=np.c_[P,np.full(len(P),.0026)];a.ekle('plate',V,t,uv(V))
    if not low:
        [a.ekle('plate',V,F_,uv(V),25) for V,F_ in kabart(np.asarray(_L),PW/TW,.0013,.0024,.0043,.8,40)]
        for x in(-.236,.236):
            an=np.linspace(0,2*np.pi,17)[:-1];c=lambda r,h:np.c_[x+r*np.cos(an),r*np.sin(an),np.full(16,h)]
            a.halka('metal',[c(.0052,.0026),c(.0050,.0040),c(.0036,.0050),c(.0024,.0050),c(.0020,.0036)],aci=40)
    return a.yerlestir(yz,.0105)
def amblem(yz,low=False,tip='turuncu'):
    a=Ag();k=3 if low else 6;s=np.hypot(EW,EH)/(EW*EH)*1.0   # kenar kalinligini her yonde esit tut
    def R(i,h):
        f=1-2*i*np.hypot(EW,EH)/(EW*EH)*1.0;return np.c_[romb(EW*f,EH*f,.014*f,k),np.full(4*k,h)]
    uv=lambda V:np.c_[V[:,0]/EW+.5,.5-V[:,1]/EH]
    ust=.0055 if yz.izgara else 0.
    if yz.izgara: a.halka('trim',[R(-.0095,-.030),R(-.0095,.0025),R(-.0080,.0050),R(-.0035,.0056),R(-.0015,.0036),R(.004,.0036)],kapat=False,aci=38)
    a.halka('trim',[R(0,-.030),R(0,.0030)],kapat=False)
    a.halka('metal',[R(0,.0030),R(.0008,.0056),R(.0022,.0070),R(.0038,.0070),R(.0050,.0056),R(.0053,.0036)],kapat=False,aci=38)
    if tip=='siyah':
        a.halka('mine',[R(.0053,.0036),R(.0060,.0046),R(.0085,.0050),R(.0112,.0046),R(.0118,.0034)],kapat=False,aci=60)
        a.halka('metal',[R(.0118,.0034),R(.0120,.0050),R(.0130,.0050),R(.0134,.0026)],kapat=False,aci=38)
        a.halka('logo',[R(.0134,.0026),R(.030,.0030)],uv,aci=60)
    else: a.halka('logo',[R(.0053,.0036),R(.012,.0044),R(.026,.0054),R(.040,.0058)],uv,aci=70)
    art=Image.open(HERE/'amblem_lr.png').convert('RGBA').getchannel('A');W=512 if low else 1024;H=round(W*1040/2048);m=np.asarray(art.resize((W,H),Image.LANCZOS));pad=W//12;m=np.pad(m,pad)
    w=.122 if tip=='siyah' else .121;px=w/W;z=.0028 if tip=='siyah' else .0050
    if tip!='siyah':
        d=cv2.dilate(m,cv2.getStructuringElement(cv2.MORPH_ELLIPSE,(2*(W//46)+1,)*2));[a.ekle('silhouette',V,F_) for V,F_ in kabart(d,px,.0006,z-.002,z+.0014,1.4,60)];z+=.0012
    t,p,y=kabart(m,px,.0034,z,z+.0058,1.1 if not low else 2.4,60)
    a.ekle('LR_Silver',*t);a.ekle('metal',*p,None,26);a.ekle('metal',*y,None,40)
    if yz.izgara: yz.c-=min(.0026,.65*yz.cikinti)            # citalar yuvanin icine girer
    return a.yerlestir(yz,.0004)
# ------------------------------------------------------------------ modele isleme
def uygula(yol,low=None,yer=None,serbest=.05):
    """GLB icindeki plaka ve amblemi yeni kabartma parcalarla degistirir; dugum adlari ayni kalir."""
    from isy_glb import GlbIn,GlbOut
    yol=str(yol);low=('_lod1' in yol) if low is None else low;g=GlbIn(yol);J=g.J;o=GlbOut(J['asset'].get('generator','LR'))
    W=g.world_prims();eski=lambda n:n.startswith(('Plate','Emblem'));kutu={n:(P.min(0)+P.max(0))/2 for n,m,P,_,_,_ in W if n in('Plate_Front','Plate_Rear','Emblem_Front','Emblem_Rear')}
    V=[];F=[];MT=[];k=0;sinif=lambda m:0 if m in('paint','carbon','caliper') else 1 if m in('grille','trim','liner','metal') else 2 if m in('drl','lens','tl','hl_house') else 3
    for n,m,P,_,_,I in W:
        if eski(n) or m in('glass','glass_koyu'): continue
        V.append(P);F.append(I+k);MT.append(np.full(len(I),sinif(m)));k+=len(P)
    MT=np.concatenate(MT);V=np.vstack(V);F=np.vstack(F);V=(Olcer(V,np.zeros_like(V)+[0,1,0],F),MT);F=None;yeni={};rap=[]
    for side,tag in((1,'Front'),(-1,'Rear')):
        yp,ye=yer[tag] if yer else (kutu['Plate_'+tag][1],kutu['Emblem_'+tag][1])
        el=ELLE.get(Path(yol).stem.replace('_lod1','')) if side>0 else None
        if el: yp,ye=el
        # on plaka tampondan asagi tasmasin: cevresi tamamen govdeye oturana kadar yukari
        if side>0 and not el:
            for d in np.arange(0,.19,.01):
                z=Yuzey(V,F,side,yp+d,PW+.03,PH+.05);gx,gy=np.meshgrid(np.linspace(-.27,.27,13),yp+d+np.linspace(-PH/2-.028,PH/2+.012,5));p=np.c_[gx.ravel(),gy.ravel()]
                if (z.olc(p)>z(p[:,0],p[:,1])-.10).all(): break
            else: d=0.
            yp+=d
            if d and not low: print('  on plaka yukari %.2f m'%d,Path(yol).stem)
        # difuzor kanadi gibi cikintilar plakayi delmesin: arkada en yakin duz yere kaydir
        if side<0:
            D=[(Yuzey(V,F,side,yp+d,PW,PH).cikinti,d) for d in np.arange(0,.15,.015)];d=next((d for c,d in D if c<.014),min(D)[1]);yp+=d
            if d: print('  arka plaka kaydi %.3f m'%d,Path(yol).stem)
        for ad,y,w,h,fn in(('Plate',yp,PW,PH,plaka),('Emblem',ye,EW,EH,amblem)):
            if ad=='Emblem':
                # amblem tek bir yuzeye oturur: farin, izgara kenarinin, kaput cizgisinin ustune binmez
                A=[]
                for d in ([0.] if el else np.arange(-serbest,serbest+1e-6,.01) if yer else np.arange(-.22,.24,.01)):
                    for k in (1.,.88,.77):
                        try: z=Yuzey(V,F,side,y+d,w*k,h*k,2.6,MT)
                        except ValueError: continue
                        if ye>yp and z.y0-h*k/2*z.cs<yp+PH/2+.014: continue
                        t=np.linspace(0,2*np.pi,24,endpoint=False);kk=np.abs(np.cos(t))+np.abs(np.sin(t))
                        p=np.vstack([np.c_[np.cos(t)/kk*w*k/2*q,y+d+np.sin(t)/kk*h*k/2*q*z.cs] for q in(1.12,.8,.4)]);zz,m=z.olc(p,True)
                        if (~np.isfinite(zz)).any(): continue
                        n=np.array([(m==j).mean() for j in range(4)])          # 0 govde 1 izgara 2 isik 3 diger
                        z.izgara=bool(n[1]>.5);z.k=k;kaybi=1-max(n[0],n[1])
                        A.append(((1. if z.izgara else 5.)*z.cikinti+.22*abs(d)+.20*kaybi+.6*n[2]+.035*max(0,-z.t-.6)+.07*(1-k),z))
                if not A:                                             # sikisik burun: en kucuk boy, tasarimdaki yer
                    z=Yuzey(V,F,side,max(y,yp+PH/2+.055) if ye>yp else y,w*.7,h*.7,2.6,MT);z.k=.7;A=[(0,z)]
                yz=min(A,key=lambda a:a[0])[1];rap.append('k%.2f %s'%(yz.k,'izgara' if yz.izgara else 'govde'))
            else: yz=Yuzey(V,F,side,y,w,h)
            rap.append('%s_%s %.3f/%.1f/%+.2f'%(ad,tag,yz.cikinti,yz.t,yz.y0-y));P=fn(yz,low);ana='plate' if ad=='Plate' else 'logo'
            yeni[ad+'_'+tag]=[p for p in P if p[0]==ana];yeni[ad+'Mount'+tag]=[p for p in P if p[0]!=ana]
    def png(im): b=io.BytesIO();im.quantize(96,dither=0).save(b,'PNG',optimize=False);return b.getvalue()
    for m in J['materials']:
        m=dict(m);n=m['name'];p=m['pbrMetallicRoughness']=dict(m.get('pbrMetallicRoughness',{}))
        if n=='plate': p.update(baseColorTexture=dict(index=o.image('plate',png(plaka_doku(_L,True)))),metallicFactor=.05,roughnessFactor=.36)
        elif n=='logo': p.update(baseColorTexture=dict(index=o.image('logo',png(amblem_doku('turuncu')))),metallicFactor=.3,roughnessFactor=.2);m['extensions']={'KHR_materials_clearcoat':dict(clearcoatFactor=.7,clearcoatRoughnessFactor=.1)}
        elif n=='LR_Silver': m['emissiveFactor']=[.05,.052,.055];p.update(metallicFactor=.6,roughnessFactor=.24)
        else:
            for yer,a in((p,'baseColorTexture'),(m,'emissiveTexture')):
                if a in yer:
                    im=J['images'][J['textures'][yer[a]['index']]['source']];yer[a]=dict(index=o.image(im.get('name',n),g.view_bytes(im['bufferView'])))
        o.material(m)
    done={}
    def dugum(i):
        n=J['nodes'][i];ad=n['name'];ch=[dugum(c) for c in n.get('children',[])];me=None
        if 'mesh' in n:
            if ad in yeni: me=o.mesh(ad,[(m,v,nn,uv if m in('plate','logo') else None,f) for m,v,nn,uv,f in yeni[ad]])
            else:
                if n['mesh'] not in done: done[n['mesh']]=o.mesh(J['meshes'][n['mesh']].get('name',ad),g.mesh_prims(n['mesh']))
                me=done[n['mesh']]
        assert 'rotation' not in n and 'scale' not in n
        return o.node(ad,me,n.get('translation'),ch)
    if not low: print('  cikinti',Path(yol).stem,rap)
    o.write(yol,dugum(J['scenes'][0]['nodes'][0]))
    return sum(len(p[4]) for L in yeni.values() for p in L)
if __name__=='__main__':
    import sys
    for y in sys.argv[1:]: print(Path(y).name,uygula(y))
