"""3.0 rozetleri: maske -> kabartma metal (mesafe alanindan egim, ortam yansimali). python3 rozet.py"""
import os,subprocess,math,numpy as np,cv2,re
from PIL import Image,ImageDraw,ImageFont
import ikon as K
N=768
def ras(ic,vb='0 0 100 100'):
    s=f'<svg xmlns="http://www.w3.org/2000/svg" width="{N}" height="{N}" viewBox="{vb}">{K.DEF}{ic}</svg>'
    d=subprocess.run(['rsvg-convert'],input=s.encode(),capture_output=True,check=True).stdout
    import io;return np.asarray(Image.open(io.BytesIO(d)).convert('RGBA')).astype('f4')/255
def maske(ic,vb='0 0 100 100'):return ras(f'<g fill="#fff">{ic}</g>',vb)[...,3]
def ort(n):   # kucuk studyo: ust yumusak kutu, ufuk bandi, sicak yan isik
    y=n[...,1];x=n[...,0]
    v=.035+.95*np.clip(y+.10,0,1)**1.3+2.3*np.exp(-((y-.70)/.10)**2)+1.1*np.exp(-((y+.30)/.06)**2)+.40*np.exp(-((y+.80)/.16)**2)+.9*np.exp(-((x+y*.35-.62)/.07)**2)+.7*np.exp(-((x+y*.35+.70)/.06)**2);return v
def metal(m,renk,b=20,duz=.0,puru=.0,sd=0,ic=None):
    """m maske, b egim genisligi (px). duz: ust yuzey hafif bombe"""
    d=cv2.distanceTransform((m>.5).astype('u1'),cv2.DIST_L2,5);h=np.where(d<b,np.sqrt(np.clip(1-(1-np.clip(d/b,0,1))**2,0,1))*b,b)+duz*np.sqrt(d+1e-3)*3
    if ic is not None:h=h+ic
    h=cv2.GaussianBlur(h.astype('f4'),(0,0),3.2);gx=cv2.Sobel(h,cv2.CV_32F,1,0,ksize=3)/8;gy=cv2.Sobel(h,cv2.CV_32F,0,1,ksize=3)/8
    if puru:
        r=np.random.default_rng(sd).normal(0,1,(N,N)).astype('f4');r=cv2.GaussianBlur(r,(0,0),sigmaX=26,sigmaY=.7);gy=gy+r/r.std()*puru
    n=np.dstack([-gx,gy,np.ones_like(gx)]);n/=np.linalg.norm(n,axis=2,keepdims=True)
    r=np.dstack([2*n[...,2]*n[...,0],2*n[...,2]*n[...,1],2*n[...,2]**2-1]);Y=np.mgrid[0:N,0:N][0]/N
    r[...,1]+=(.46-Y)*1.25;v=ort(r);dif=np.clip(n@np.array([-.35,.62,.70]),0,1);c=np.array(renk)
    w=v[...,None];return np.clip(w*c*.80+dif[...,None]*c*.20+np.clip(w-1.5,0,3)*.42,0,4)
def birles(L):
    """L: (rgb lineer, maske, golge) alttan uste"""
    C=np.zeros((N,N,3),'f4');A=np.zeros((N,N),'f4')
    for rgb,m,g in L:
        if g:
            s=cv2.GaussianBlur(np.roll(m,(int(g*.7),int(g*.15)),(0,1)),(0,0),g)*.75;C*=1-(s*(A>0))[...,None]*1.;A=np.maximum(A,0)
        C=C*(1-m[...,None])+rgb*m[...,None];A=A+m-A*m
    x=C*1.05;x=np.clip(x*(2.51*x+.03)/(x*(2.43*x+.59)+.14),0,1)**(1/2.2);return Image.fromarray((np.dstack([x,A])*255+.5).astype('u1')).resize((512,512),Image.LANCZOS)
def lin(h):v=np.array([int(h[i:i+2],16)/255 for i in(1,3,5)]);return v**2.2
ME=dict(bronz=(.62,.22,.075),gumus=(.74,.77,.83),altin=(1.0,.50,.075),platin=(.42,.78,.80),elmas=(.22,.46,1.0),efsane=(1.0,.25,.035),celik=(.20,.21,.24),siyah=(.05,.052,.062),turuncu=(1.0,.22,.02),beyaz=(.92,.94,.98))
def pol(P):return '<polygon points="%s"/>'%' '.join(f'{x:.2f},{y:.2f}' for x,y in P)
def yuv(P,r):   # koseleri yuvarlat
    d='';n=len(P)
    for i in range(n):
        p=np.array(P[i],float);a=np.array(P[i-1],float)-p;b=np.array(P[(i+1)%n],float)-p;a=p+a/np.linalg.norm(a)*r;b=p+b/np.linalg.norm(b)*r;d+=f'{"L" if i else "M"}{a[0]:.2f} {a[1]:.2f} Q{p[0]:.2f} {p[1]:.2f} {b[0]:.2f} {b[1]:.2f} '
    return f'<path d="{d}Z"/>'
elm=lambda r,c=(50,50),k=7:yuv([(c[0],c[1]-r),(c[0]+r,c[1]),(c[0],c[1]+r),(c[0]-r,c[1])],k)
def simge(n,s,cx=50,cy=50):
    """simgeyi iki renge ayir: (turuncu maske, beyaz maske)"""
    v=K.duz(K.I[n]);o=ras(f'<g transform="translate({cx-50*s} {cy-50*s}) scale({s})">{v}</g>');r,g,b,a=[o[...,i] for i in range(4)];t=np.clip((r-b-.10)*3.2,0,1)*a;w=np.clip((np.minimum(np.minimum(r,g),b)-.35)*2.6,0,1)*a*(1-t);return t,w
def zemin(m,c1,c2):Y,X=np.mgrid[0:N,0:N]/N;d=np.clip(np.hypot(X-.5,Y-.42)/.5,0,1)[...,None];return (np.array(c1)*(1-d)+np.array(c2)*d).astype('f4')*np.ones((N,N,1))
def yaz(t,sz,x=50,y=50,ek=''):return f'<text x="{x}" y="{y}" font-family="Montserrat" font-weight="900" font-style="italic" font-size="{sz}" text-anchor="middle" {ek}>{t}</text>'
def madalya(n,ton,s=.50,no=''):
    dis,ic=maske(elm(48)),maske(elm(39.5,k=5));cv=maske(elm(37.6,k=5));t,w=simge(n,s*.88 if no else s,50,45 if no else 50);h=ME[ton];ek=[]
    if no:
        gw=13+6.5*len(no);p=maske(yuv([(50-gw/2+3,72),(50+gw/2+3,72),(50+gw/2-3,89),(50-gw/2-3,89)],2.5));y=maske(yaz(no,14,49.6,85.6));ek=[(metal(p,h,6),p,8),(np.array([.006,.006,.008])*np.ones((N,N,1)),y,0)]
    return birles([(metal(dis,h,16,puru=0),dis,0),(metal(ic,ME['celik'],5),ic,0),(zemin(cv,(.075,.026,.012),(.008,.008,.011)),cv,0),(metal(w,ME['beyaz'],9)*.45+np.array([.42,.43,.46]),w,9),(metal(t,ME['turuncu'],9)*.45+np.array([.62,.13,.012]),t,9)]+ek)
def sinif(h,ton):
    P=[(20,8),(96,8),(80,92),(4,92)];q=[(24.5,14),(89,14),(75.5,86),(11,86)];d,i=maske(yuv(P,6)),maske(yuv(q,4));L=maske(yaz(h,74,48.5,76.5));return birles([(metal(d,ME[ton],14,puru=0),d,0),(zemin(i,(.05,.052,.062),(.007,.007,.01)),i,0),(metal(L,ME[ton],15),L,12)])
def lig(k,ton):
    L=[];kan=[0,1,2,3,3,4][k]
    for j in range(kan,0,-1):   # kanatlar
        w=''.join(pol([(50+s*18,34+j*7),(50+s*(33+j*4.2),16+j*8),(50+s*(36+j*3.2),27+j*8.5),(50+s*20,56+j*7)]) for s in(-1,1));m=maske(w);L.append((metal(m,ME[ton],9,puru=0),m,8))
    d=maske(yuv([(50,6),(78,20),(75,62),(50,94),(25,62),(22,20)],5));i=maske(yuv([(50,14),(70.5,24.5),(68,59),(50,83),(32,59),(29.5,24.5)],4));L+= [(metal(d,ME[ton],14,puru=0),d,12),(zemin(i,(.07,.03,.016) if k!=4 else (.02,.04,.12),(.007,.007,.01)),i,0)]
    if k<3:g=''.join(pol([(36,34+j*11+2-k*3+4),(50,43+j*11-k*3+4),(64,34+j*11+2-k*3+4),(64,41+j*11+2-k*3+4),(50,50+j*11-k*3+4),(36,41+j*11+2-k*3+4)]) for j in range(k+1));m=maske(g);L.append((metal(m,ME[ton],7),m,8))
    elif k<5:
        m=maske(pol([(50,24),(65,41),(50,68),(35,41)]) if k==4 else K.G(K.cok(5,18,50,44,-90,7.6)));fc=0
        if k==4:
            Y,X=np.mgrid[0:N,0:N]/N*100;fc=np.where(X<50,(X-35),(65-X))*2.2+np.where(Y<41,(Y-24)*1.6,(68-Y)*.9)
        L.append((metal(m,ME[ton],8,ic=fc),m,10))
    else:
        m=maske(K.G('30,32 41,44 50,25 59,44 70,32 66,60 34,60'));L.append((metal(m,ME['altin'],8),m,10));e=maske(elm(5,(50,71),1));L.append((metal(e,ME['altin'],5),e,6))
    e=maske(elm(9,(50,10) if k else (50,9),2));f=maske(elm(5.6,(50,10) if k else (50,9),1));L+=[(metal(e,ME[ton],7),e,6),(metal(f,ME['turuncu'],8),f,0)];return birles(L)
def kutu(n,s=.62):
    P=[(14,5),(95,5),(86,95),(5,95)];d,i=maske(yuv(P,7)),maske(yuv([(17.5,9),(90.4,9),(82.5,91),(9.6,91)],5));L=[(metal(d,ME['celik'],9,puru=0),d,0),(zemin(i,(.16,.045,.010),(.010,.009,.012)),i,0)];return L
BAS=[('kupa','altin'),('bayrak','bronz'),('yaris','gumus'),('kupa','efsane'),('bayrak','altin'),('hiz','gumus'),('sanziman','gumus'),('garaj','bronz'),('koleksiyon','altin'),('lig','efsane'),('bahis','altin'),('ruhsat','efsane'),('sandik','bronz'),('xp','altin')]
KAZ=1.5
def PARLAK():
    '''metal nesneler icin aydinlik urun cekimi ortami'''
    from isin import seviye
    H,W=128,256;v=(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;U,V=np.meshgrid(u,v);E=np.zeros((H,W,3),'f4')+np.array([.42,.43,.46]);E[V>.55]*=.35
    def soft(u0,v0,wu,wv,c):
        d=np.minimum(abs(U-u0),1-abs(U-u0));m=1/(1+np.exp((d-wu)/.02))*1/(1+np.exp((abs(V-v0)-wv)/.02));E[:]+=m[...,None]*np.array(c)
    soft(.0,.42,.08,.16,(2.4,2.4,2.5));soft(.25,.38,.07,.14,(2.0,2.0,2.1));soft(.5,.42,.08,.16,(2.0,1.7,1.4));soft(.75,.38,.07,.14,(2.0,2.0,2.1));soft(.5,.08,.5,.06,(1.8,1.8,1.9));return seviye(E)
def sahne(kur,H0=.5,uzak=None,yon=(.62,.42,1.),W=768):
    """kucuk nesneyi isin izleme ile, saydam zeminle cizer"""
    import sys;sys.path[:0]=[os.path.join(os.path.dirname(os.path.abspath(__file__)),d) for d in('.','..','../worldforge','../isin')]
    from geo import MeshBuilder;from isin import Sahne,son;import kart_yeni as kart21
    B=MeshBuilder();M=kur(B);P=[];Nn=[];U=[];T=[];MI=[];mats=[];ad=[];k=0
    for m,(p,n,u,t) in B.arrays().items():t=np.asarray(t).reshape(-1,3);P.append(p);Nn.append(n);U.append(u);T.append(t+k);MI.append(np.full(len(t),len(mats)));mats.append(M[m]);ad.append(m);k+=len(p)
    def S(env):return Sahne(np.concatenate(P),np.concatenate(Nn),np.concatenate(U),np.concatenate(T),np.concatenate(MI),mats,ad,env=env)
    s=S(PARLAK());s.isik=[((-2.2,3.,2.6),(2.2,2.2,2.3),12.),((2.6,1.6,2.),(1.6,.8,.3),9.)];kam,fl=s.kamera(yon,(0,H0,0),24.,W,W,None,.92);o,e,_=s.ham(kam,fl,W,W,40,4,L=(-.3,1,.6),key=(1.2,1.2,1.25),yumusak=.2,zemin=0,gece=1)
    d=[]
    for v in(0.,1.):
        q=[dict(base=(0,0,0),metal=0,rough=1.) for _ in mats];eski=mats[:];mats[:]=q;z=S(np.full((1,2,4,3),v,'f4'));z.isik=[];d.append(z.ham(kam,fl,W,W,16,1,L=(0,1,0),key=(0,0,0),zemin=0)[0][...,0]);mats[:]=eski
    a=np.clip(1-(d[1]-d[0])/max(d[1][3,3],1e-6),0,1);im=np.asarray(son(o*KAZ,e*.6));return np.dstack([im,(a*255).astype('u1')])
def _met(c,r=.24):return dict(base=c,metal=1.,rough=r)
def kasa3(ton):
    def f(B):
        bx=B.box;X,Yk,Zk=1.5,.62,.86
        bx('govde',(0,Yk/2+.04,0),(X-.06,Yk,Zk-.06));bx('govde',(0,Yk+.20,0),(X-.06,.26,Zk-.06));bx('ic',(0,Yk+.055,0),(X-.10,.04,Zk-.10))
        for y0,h in((.04,Yk),(Yk+.075,.255)):
            for x in(-1,1):
                for z in(-1,1):
                    bx('metal',(x*(X/2-.075),y0+h/2,z*(Zk/2)),(.15,h,.022));bx('metal',(x*X/2,y0+h/2,z*(Zk/2-.075)),(.022,h,.15))
            for yy in(y0+.02,y0+h-.02):
                for z in(-1,1):bx('metal',(0,yy,z*Zk/2),(X,.04,.03))
                for x in(-1,1):bx('metal',(x*X/2,yy,0),(.03,.04,Zk))
        for x in(-.43,.43):bx('metal',(x,Yk+.06,Zk/2+.02),(.16,.24,.035));bx('koyu',(x,Yk+.04,Zk/2+.045),(.09,.13,.02))
        for z in(-.18,.18):bx('metal',(0,Yk+.335,z*0),(1.02,.015,.30))
        for x in(-.30,.30):bx('metal',(x,Yk+.40,0),(.05,.14,.07))
        bx('koyu',(0,Yk+.475,0),(.66,.055,.085))
        # LR elmasi
        for r,z,m in((.235,.030,'metal'),(.200,.040,'turuncu')):
            q=[(0,r),(r*1.25,0),(0,-r),(-r*1.25,0)];p=[(a,Yk/2+.03+b,Zk/2+z) for a,b in q];B.add(m,p,[(0,0,1)]*4,[(.5,0),(1,.5),(.5,1),(0,.5)],[[0,2,1],[0,3,2]])
            for i in range(4):a,b=np.array(p[i]),np.array(p[(i+1)%4]);n=np.array([(a+b)[0],(a+b)[1]-2*(Yk/2+.03),0]);B.quad('metal',a-(0,0,z),b-a,(0,0,z),n=n/np.linalg.norm(n))
        for x in(-1,1):
            for y in(.13,.56):
                for z in(1,):B.cyl('koyu',(x*(X/2-.075),y,Zk/2+.01),.022,.022,.012,12,axis='z')
        im=Image.new('RGB',(512,512),(255,96,16));dd=ImageDraw.Draw(im);dd.text((250,256),'LR',font=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',190),fill=(255,255,255),anchor='mm');tx=np.asarray(im)
        c=ME[ton];return dict(govde=dict(base=(.030,.032,.040),metal=.35,rough=.40),ic=dict(base=(.01,.01,.01),metal=0,rough=.8),koyu=dict(base=(.02,.02,.023),metal=.2,rough=.4),metal=_met(c),turuncu=dict(base=(1,1,1),metal=0,rough=.3,tex=tx,cc=.8))
    return f
def jeton(B,o,R,r=.5,h=.12,n=72):
    """LR yaris jetonu: tirtikli celik kenar, turuncu mine yuz, beyaz elmas. o: alt yuz merkezi, R: 3x3 donus"""
    o=np.array(o,float);R=np.array(R,float);A=[2*math.pi*k/(2*n) for k in range(2*n)];rr=[r if k%2 else r*.965 for k in range(2*n)]
    P=lambda q,y,a:R@np.array([q*math.sin(a),y,q*math.cos(a)])+o
    def halka(m,q0,y0,q1,y1,yn):   # iki cember arasi serit
        for k in range(2*n):
            a,b=A[k],A[(k+1)%(2*n)];v=[P(q0,y0,a),P(q0,y0,b),P(q1,y1,b),P(q1,y1,a)];nn=[R@np.array([yn[0]*math.sin(t),yn[1],yn[0]*math.cos(t)]) for t in(a,b,b,a)];B.add(m,v,nn,[(0,0)]*4,[[0,1,2],[0,2,3]])
    e=.018
    for k in range(2*n):
        k2=(k+1)%(2*n);a,b=A[k],A[k2];v=[P(rr[k],e,a),P(rr[k2],e,b),P(rr[k2],h-e,b),P(rr[k],h-e,a)];nn=np.cross(v[1]-v[0],v[3]-v[0]);nn/=np.linalg.norm(nn);B.add('celik',v,[nn]*4,[(0,0)]*4,[[0,1,2],[0,2,3]])
    for u in(1,0):
        y=lambda d:h-d if u else d
        s=1 if u else -1;halka('celik',r*.965,y(e),r*.93,y(0),(.6,.8*s));halka('celik',r*.93,y(0),r*.80,y(0),(0,s));halka('celik',r*.80,y(0),r*.785,y(.022),(-.8,.6*s))
        for k in range(2*n):
            a,b=A[k],A[(k+1)%(2*n)];t=lambda a:(.5+.5*math.sin(a),.5+.5*math.cos(a));B.add('yuz',[P(0,y(.022),0),P(r*.79,y(.022),a),P(r*.79,y(.022),b)],[R@np.array([0,s,0])]*3,[(.5,.5),t(a),t(b)],[[0,1,2]])
def jeton_mal():
    S=1024;im=Image.new('RGB',(S,S),(236,70,4));d=ImageDraw.Draw(im);c=S/2;d.ellipse((34,34,S-34,S-34),outline=(255,250,244),width=14)
    e=lambda a,b,f:d.polygon([(c,c-b),(c+a,c),(c,c+b),(c-a,c)],fill=f);e(405,300,(252,252,254));e(365,270,(20,20,25));d.text((c-8,c+4),'LR',font=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',250),fill=(252,252,254),anchor='mm')
    return dict(celik=_met((.62,.64,.70),.22),yuz=dict(base=(1,1,1),metal=0,rough=.5,cc=.15,tex=np.asarray(im)))
def _don(ax,ay):
    c,s=math.cos(ax),math.sin(ax);X=np.array([[1,0,0],[0,c,-s],[0,s,c]]);c,s=math.cos(ay),math.sin(ay);return np.array([[c,0,s],[0,1,0],[-s,0,c]])@X
def jeton3(yigin,dik=()):
    """yigin: [(x,z,adet)], dik: [(x,z,yon)] yigina yaslanan jeton"""
    def f(B):
        r=np.random.default_rng(4)
        for x,z,n in yigin:
            for i in range(n):jeton(B,(x+r.normal(0,.012),i*.122,z+r.normal(0,.012)),_don(0,.45+r.normal(0,.25)))
        for x,z,a in dik:jeton(B,(x,.49,z),_don(math.radians(76),a))
        return jeton_mal()
    return f
def altin3(B):
    """sari altin LR elmaslari: kalin, pahli; uc tanesi"""
    def elmas(o,R,k=1.):
        o=np.array(o,float);a,b,h=.62*k,.45*k,.15*k;q=lambda f,y:[R@np.array(v)+o for v in((0,y,-b*f),(a*f,y,0),(0,y,b*f),(-a*f,y,0))]
        K=[q(1,.03*k),q(1,h-.045*k),q(.88,h),q(.74,h),q(.72,h-.03*k)]
        for u,v in zip(K[:-1],K[1:]):
            for i in range(4):
                m=(i+1)%4;f=[u[m],u[i],v[i],v[m]];n=np.cross(f[1]-f[0],f[3]-f[0]);n/=np.linalg.norm(n)+1e-9
                if n@(np.mean(f,0)-o-R@np.array([0,-3*k,0]))<0:n=-n
                B.add('altin',f,[n]*4,[(0,0)]*4,[[0,1,2],[0,2,3]])
        t=K[-1];B.add('ust',t,[R@np.array([0,1,0])]*4,[(.5,0),(1,.5),(.5,1),(0,.5)],[[0,2,1],[0,3,2]]);t=K[0];B.add('altin',t,[R@np.array([0,-1,0])]*4,[(0,0)]*4,[[0,1,2],[0,2,3]])
    a=.46;ca,sa=math.cos(a),math.sin(a);yer=lambda x,z:(x*ca+z*sa,-x*sa+z*ca)   # kameraya gore sag / on
    for x,z,g in((-.60,-.30,.10),(.60,-.30,-.10)):X,Z=yer(x,z);elmas((X,0,Z),_don(0,a+g))
    X,Z=yer(0,.45);elmas((X,.41,Z),_don(math.radians(64),a))
    im=Image.new('RGB',(900,900),(250,160,18));d=ImageDraw.Draw(im);d.text((444,456),'LR',font=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',300),fill=(120,62,4),anchor='mm')
    return dict(altin=_met((1.0,.50,.045),.2),ust=dict(base=(1,1,1),metal=1,rough=.28,tex=np.asarray(im)))
def nitro3(B):
    r=.30;t=[(0,0),(.24,0),(.30,.05),(.30,1.15),(.27,1.28),(.18,1.38),(.085,1.42),(.085,1.52)];n=64
    for (r0,y0),(r1,y1),m in zip(t[:-1],t[1:],('altin','siyah','sise','sise','sise','sise','krom')):
        for i in range(n):
            a,b=2*math.pi*i/n,2*math.pi*(i+1)/n;nn=np.array([y1-y0,-(r1-r0)]);nn=nn/np.linalg.norm(nn);p=[(r0*math.sin(a),y0,r0*math.cos(a)),(r0*math.sin(b),y0,r0*math.cos(b)),(r1*math.sin(b),y1,r1*math.cos(b)),(r1*math.sin(a),y1,r1*math.cos(a))]
            u=lambda q:(q/n*3)%1.0001;e=[(i/n*2+.424,1),((i+1)/n*2+.424,1),((i+1)/n*2+.424,0),(i/n*2+.424,0)];mm='etiket' if y0==.05 else m;B.add(mm if m!='altin' else 'krom',p,[(math.sin(z)*nn[0],nn[1],math.cos(z)*nn[0]) for z in(a,b,b,a)],e,[[0,1,2],[0,2,3]])
    B.cyl('krom',(0,1.5,0),.12,.12,.13,32);B.cyl('krom',(0,1.56,0),.045,.045,.26,16,axis='x');B.cyl('siyah',(0,1.63,0),.05,.05,.10,16);B.cyl('turuncum',(0,1.72,0),.16,.16,.05,32);
    im=Image.new('RGB',(630,1100),(236,74,12));d=ImageDraw.Draw(im);d.rectangle((0,0,630,60),fill=(18,18,22));d.rectangle((0,1010,630,1100),fill=(18,18,22));d.rectangle((0,330,630,800),fill=(245,246,250));f=lambda s:ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',s);d.text((312,520),'NITRO',font=f(84),fill=(18,18,22),anchor='mm');d.text((312,680),'LR 34',font=f(76),fill=(236,74,12),anchor='mm');d.polygon([(315,110),(400,195),(315,280),(230,195)],fill=(255,255,255));d.text((312,195),'LR',font=f(60),fill=(236,74,12),anchor='mm')
    return dict(sise=dict(base=(.80,.09,.006),metal=0,rough=.25,cc=1),etiket=dict(base=(1,1,1),metal=0,rough=.25,cc=1,tex=np.asarray(im)),krom=_met((.75,.77,.8),.14),siyah=dict(base=(.02,.02,.024),metal=0,rough=.4),turuncum=dict(base=(.8,.09,.006),metal=0,rough=.3,cc=1))
def kart_ust(o,s=.78):
    """nesneyi gunluk odul plakasina oturtur"""
    z=birles(kutu(0));q=Image.fromarray(o).crop(Image.fromarray(o).getbbox());w=int(512*s);q.thumbnail((w,int(512*.72)),Image.LANCZOS);g=Image.new('RGBA',z.size);X,Y=(512-q.width)//2,(512-q.height)//2+6
    a=q.getchannel('A');sh=Image.new('RGBA',z.size);sh.paste((0,0,0,170),(X,Y+16),a);from PIL import ImageFilter;z.alpha_composite(sh.filter(ImageFilter.GaussianBlur(14)));g.paste(q,(X,Y),q);z.alpha_composite(g);return z
def tam(o):q=Image.fromarray(o);q=q.crop(q.getbbox());q.thumbnail((490,490),Image.LANCZOS);z=Image.new('RGBA',(512,512));z.paste(q,((512-q.width)//2,(512-q.height)//2));return z
if __name__=='__main__':os.makedirs('rozet',exist_ok=True)
if __name__=='__main__':
    import json
    import sys
    if '3b' not in sys.argv:
        for k,(n,t) in enumerate(BAS):madalya(n,t,no=['','10','50','150','100','25','100','5','','','10','','10','20'][k]).save(f'rozet/basarim_{k+1:02d}.png')
        for a,t in(('B','gumus'),('A','altin'),('S','efsane')):sinif(a,t).save(f'rozet/sinif_{a}.png')
        for k,t in enumerate(('bronz','gumus','altin','platin','elmas','efsane')):lig(k,t).save(f'rozet/lig{k}.png')
    KAZ=1.25
    ks={t:sahne(kasa3(t),.5) for t in('bronz','gumus','altin')}
    for t,o in ks.items():tam(o).save(f'rozet/sandik_{t}.png')
    KAZ=1.0
    KAZ=.62;Y=(.45,.62,1.);J=[jeton3([(0,0,2)]),jeton3([(-.42,-.15,3)],[(.38,.45,.35)]),jeton3([(-.55,-.2,5),(.55,-.25,3)],[(.05,.62,.2)]),jeton3([(-.85,-.1,5),(.05,-.45,7),(.92,-.1,4)],[(-.25,.70,.15),(.62,.78,.55)])]
    j=[sahne(k,h,yon=Y) for k,h in zip(J,(.12,.3,.35,.42))];KAZ=.68;al=sahne(altin3,.2,yon=(.5,.62,1.))
    # Career: 3. ve 6. gun altin, 7. gun gumus sandik, digerleri jeton
    for d,o,b in((1,j[0],.44),(2,j[1],.44),(3,al,.50),(4,j[2],.54),(5,j[3],.60),(6,al,.60),(7,ks['gumus'],.56)):kart_ust(o,b).save(f'rozet/gunluk_{d}.png')
