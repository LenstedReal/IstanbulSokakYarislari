"""LR garaji: yeni ana menu mekani. Karakoy'de tas-tugla eski han; tavanda LR elmasi isik halkasi, arkada gece Bogaz manzarasi."""
import sys,math,io
from pathlib import Path
sys.path[:0]=[*[str(Path(__file__).resolve().parents[1]/k) for k in('','worldforge','isin')]]
import numpy as np,cv2
from PIL import Image,ImageDraw,ImageFont,ImageFilter
LX,LZ=5.15,-3.55
from geo import MeshBuilder
from isy_glb import GlbIn
import isy_render as IR
F=str(Path(__file__).resolve().parents[2])+'/unity-game/Assets/_Project/Resources/Fonts/Montserrat-BlackItalic.ttf'
C=str(Path(__file__).resolve().parents[2])+'/unity-game/Assets/_Project/Resources/Cars/'
rg=np.random.default_rng(34)
def gur(h,w,s): 
    a=rg.random((max(2,h//s),max(2,w//s))).astype('f4');a=np.pad(a,1,mode='wrap');return cv2.resize(a,(w+2*s,h+2*s),interpolation=cv2.INTER_CUBIC)[s:s+h,s:s+w]
def fbm(h,w,s,n=5):
    o=0;k=1;t=0
    for _ in range(n):
        o=o+gur(h,w,max(1,s))*k;t+=k;k*=.55;s//=2
        if s<1:break
    return o/t
def nrm_map(H,g=2.):
    dx=cv2.Sobel(H,cv2.CV_32F,1,0)*g;dy=cv2.Sobel(H,cv2.CV_32F,0,1)*g;n=np.dstack([-dx,dy,np.ones_like(H)]);n/=np.linalg.norm(n,axis=2)[...,None];return n
def tugla(N=1024,sat=22,sut=8):
    h=np.zeros((N,N),'f4');c=np.zeros((N,N,3),'f4');bh=N/sat;bw=N/sut
    c[:]=(.27,.25,.235)
    for r in range(sat):
        for k in range(-1,sut+1):
            x0=int((k+(r%2)*.5)*bw)+4;x1=int((k+1+(r%2)*.5)*bw)-4;y0=int(r*bh)+3;y1=int((r+1)*bh)-3
            q=rg.random(3);col=np.array([.36,.155,.10])*(.62+.65*q[0])+np.array([.05,.03,.02])*(q[1]-.5)
            if q[2]<.10: col*=.38
            for a in(0,):
                xs=slice(max(0,x0),min(N,x1));
                if xs.stop>xs.start: c[y0:y1,xs]=col;h[y0:y1,xs]=.55+.35*q[1]
    h=cv2.GaussianBlur(h,(0,0),1.6);n=fbm(N,N,64);h+=.35*fbm(N,N,16);c*=(.70+.6*n)[...,None];k=np.clip((fbm(N,N,200)-.55)*5,0,1)[...,None]
    c=c*(1-.55*k)+np.array([.50,.47,.42])*.55*k*(.7+.5*n[...,None])
    return c,nrm_map(h,1.5),.18+.12*n
def beton(N=1024):
    n=fbm(N,N,256,7);m=fbm(N,N,24,4);c=np.dstack([(.050+.034*(n-.5)+.016*(m-.5))]*3)*np.array([1.,1.01,1.05]);c=np.clip(c,.012,1)
    h=n*.4+m*.12
    for i in(0,N//2):c[i:i+3]*=.35;c[:,i:i+3]*=.35;h[i:i+3]-=.5;h[:,i:i+3]-=.5
    s=np.clip(.80+.30*(n-.5)-.25*np.clip(m-.62,0,1),.4,.93)
    return c,nrm_map(h.astype('f4'),.25),s
u8=lambda a:(np.clip(a,0,1)*255+.5).astype(np.uint8)
srgb=lambda a:u8(np.clip(a,0,1)**(1/2.2))
paket=lambda n,s:np.dstack([u8(n[...,0]*.5+.5),u8(n[...,1]*.5+.5),u8(s)])
def manzara(W=2400,H=800):
    y=np.linspace(0,1,H)[:,None,None];im=np.array([.010,.018,.055])*(1-y)+np.array([.115,.085,.14])*y;im=np.repeat(im,W,1);im+=np.array([.20,.10,.05])*np.exp(-((y-.70)/.10)**2)
    p=Image.fromarray(srgb(im));d=ImageDraw.Draw(p,'RGBA');r=np.random.default_rng(5);ufuk=int(H*.70)
    for kat,(tb,tk,ren,ish) in enumerate(((.50,.10,(24,22,40),.10),(.58,.09,(15,14,27),.22))):
        x=0
        tepe=lambda x:H*(tb-.07*math.sin(x/W*6.3+kat*1.7)-.03*math.sin(x/W*17+kat))
        while x<W:
            w=int(r.uniform(16,46));h0=tepe(x)-r.uniform(0,H*tk);d.rectangle((x,h0,x+w,ufuk),fill=ren+(255,))
            if r.random()<.5:d.polygon([(x-2,h0),(x+w/2,h0-w*.28),(x+w+2,h0)],fill=ren+(255,))
            for yy in range(int(h0)+6,ufuk-4,11):
                for xx in range(x+4,x+w-4,9):
                    if r.random()<ish:
                        q=r.random();cc=(255,205,130) if q<.75 else(200,220,255);d.rectangle((xx,yy,xx+3,yy+5),fill=cc+(int(r.uniform(110,245)),))
            x+=w+int(r.uniform(-3,3))
    # Galata Kulesi
    gx=0;by=0;kt=Image.new('RGBA',(200,640));d0=d;d=ImageDraw.Draw(kt,'RGBA');gx=100;by=570;d.rectangle((gx-46,by-330,gx+46,by+60),fill=(120,96,74,255))
    for i in range(46):d.line((gx-46+i*2,by-330,gx-46+i*2,by+60),fill=(255,190,120,int(100*math.sin(i/46*math.pi))),width=2)
    for yy in(by-300,by-235,by-170,by-90):
        for k in(-24,0,24):d.rounded_rectangle((gx+k-6,yy,gx+k+6,yy+26),6,fill=(255,214,140,255))
    d.rectangle((gx-54,by-344,gx+54,by-330),fill=(170,138,104,255));d.rectangle((gx-38,by-400,gx+38,by-344),fill=(150,120,92,255))
    for k in range(-30,31,15):d.rectangle((gx+k-4,by-390,gx+k+4,by-352),fill=(255,224,160,255))
    d.polygon([(gx-46,by-400),(gx,by-520),(gx+46,by-400)],fill=(62,66,92,255));d.line((gx,by-520,gx,by-552),fill=(190,170,120,255),width=3)
    kt=kt.resize((92,294),Image.LANCZOS);p.paste(kt,(int(W*.437)-46,ufuk-300),kt);d=ImageDraw.Draw(p,'RGBA')
    # cami
    def cami(cx,s,yy):
        ren=(40,36,58,255);d.pieslice((cx-70*s,yy-95*s,cx+70*s,yy+45*s),180,360,fill=ren);d.rectangle((cx-92*s,yy-28*s,cx+92*s,yy+30*s),fill=ren)
        for k in(-120,120):d.rectangle((cx+k*s-5*s,yy-190*s,cx+k*s+5*s,yy+30*s),fill=ren);d.polygon([(cx+k*s-6*s,yy-190*s),(cx+k*s,yy-232*s),(cx+k*s+6*s,yy-190*s)],fill=ren);d.rectangle((cx+k*s-9*s,yy-142*s,cx+k*s+9*s,yy-137*s),fill=(255,214,140,255))
        for k in range(-5,6):d.rectangle((cx+k*13*s-3,yy-16*s,cx+k*13*s+3,yy),fill=(255,205,130,220))
    cami(W*.62,1.15,ufuk-70);cami(W*.12,.8,ufuk-50)
    # su + yansima
    a=np.asarray(p).copy();h=H-ufuk;ref=a[ufuk-h:ufuk][::-1].astype('f4');ref=cv2.GaussianBlur(ref,(0,0),sigmaX=2,sigmaY=15)*.62;w=(np.sin(np.arange(h)[:,None]*1.1+3*np.sin(np.arange(W)[None]*.02))*.16+.88)[...,None];a[ufuk:]=np.clip(ref*w+np.array([5,8,16]),0,255);p=Image.fromarray(a)
    g=np.asarray(p).astype('f4')/255;l=g**2.2;l+=cv2.GaussianBlur(np.maximum(l-.35,0).astype('f4'),(0,0),7)*.9;return srgb(l)
def ekran():
    p=Image.new('RGB',(720,400),(5,10,18));d=ImageDraw.Draw(p)
    for i in range(1,8):d.line((40,i*48,680,i*48),fill=(18,34,50),width=2)
    x=np.linspace(0,1,60);q=[(40+640*t,340-250*(1-(1-t)**2.4)*(1-.25*max(0,t-.8)*5)) for t in x];d.line(q,fill=(255,110,30),width=8);q=[(40+640*t,350-190*t**.7) for t in x];d.line(q,fill=(90,190,255),width=6)
    d.text((44,14),'LR DYNO',font=ImageFont.truetype(F,34),fill=(240,240,240));return np.asarray(p)
def elmas_logo(N=512):
    p=Image.new('RGB',(N*2,N),(6,6,8));d=ImageDraw.Draw(p);w,h=N*2,N
    d.polygon([(w/2,16),(w-24,h/2),(w/2,h-16),(24,h/2)],outline=(255,120,24),width=20)
    f=ImageFont.truetype(F,int(h*.40));d.text((w/2-8,h/2),'LR',font=f,fill=(255,246,236),anchor='mm');return np.asarray(p)
def kur(arac,golge_arac=None,ek=()):
    B=MeshBuilder();X0,X1,Z0,Z1,Y=-7.6,7.6,-6.6,10.,4.7
    def duvar(m,o,eu,ev,L,H,t=3.):B.quad(m,o,np.array(eu)*L,np.array(ev)*H,(0,0,L/t,H/t))
    duvar('beton',(X0,0,Z1),(1,0,0),(0,0,-1),X1-X0,Z1-Z0,4.)
    B.quad('tavan',(X0,Y,Z0),(X1-X0,0,0),(0,0,Z1-Z0),(0,0,4,4),n=(0,-1,0))
    duvar('tugla',(X0,0,Z1),(0,0,-1),(0,1,0),Z1-Z0,Y);duvar('tugla',(X1,0,Z0),(0,0,1),(0,1,0),Z1-Z0,Y);duvar('tugla',(X1,0,Z1),(-1,0,0),(0,1,0),X1-X0,Y)
    # arka duvar: uc kemerli pencere
    pen=[(-5.0,1.55),(0.,2.15),(5.0,1.55)];alt=.85;ust=2.75;ser=26
    def ark(x,cx,r): 
        t=(x-cx)/r;return ust+math.sqrt(max(0,1-t*t))*min(r,1.55) if abs(t)<1 else None
    xs=np.linspace(X0,X1,381)
    for a,b in zip(xs[:-1],xs[1:]):
        m=(a+b)/2;t=None
        for cx,r in pen:
            t=t or ark(m,cx,r)
        parca=[(0,Y)] if t is None else [(0,alt),(t,Y)]
        for y0,y1 in parca:B.quad('tugla',(a,y0,Z0),(b-a,0,0),(0,y1-y0,0),((a-X0)/3,-y1/3,(b-X0)/3,-y0/3),n=(0,0,1))
    dz=-.42
    for cx,r in pen:
        rr=min(r,1.55)
        for s in(-1,1):B.quad('tas',(cx+s*r,alt,Z0 if s<0 else Z0+dz),(0,0,dz if s<0 else -dz),(0,ust-alt,0),(0,0,1,2),n=(-s,0,0))
        B.box('tas',(cx,alt-.05,Z0-.13),(2*r+.34,.12,.70))
        th=np.linspace(0,math.pi,ser+1)
        for a,b in zip(th[:-1],th[1:]):
            P=lambda t,k=0:np.array([cx+math.cos(t)*(r+k),ust+math.sin(t)*(rr+k),Z0]);p0,p1=P(a),P(b);m=(a+b)/2
            B.quad('tas',p0,p1-p0,(0,0,dz),(0,0,.3,.3),n=(-math.cos(m),-math.sin(m),0))
            q0,q1=P(a+.005,.02),P(b-.005,.02);r0,r1=P(a+.005,.34),P(b-.005,.34);z=np.array([0,0,.09])
            B.add('tas',[q0+z,q1+z,r1+z,r0+z],[(0,0,1)]*4,[(0,1),(.4,1),(.4,0),(0,0)],[[0,1,2],[0,2,3]] if np.cross(q1-q0,r1-q0)[2]>0 else [[0,2,1],[0,3,2]])
            for e0,e1,n in((q0,q1,(-math.cos(m),-math.sin(m),0)),(r0,r1,(math.cos(m),math.sin(m),0))):B.quad('tas',e0,e1-e0,z,(0,0,.4,.1),n=n)
        zc=Z0+dz+.04
        for k in np.linspace(-r,r,7 if r>2 else 5)[1:-1]:B.box('celik',(cx+k,(alt+ark(cx+k,cx,r))/2,zc),(.05,ark(cx+k,cx,r)-alt,.07))
        for y in(1.5,2.15,2.8):B.box('celik',(cx,y,zc),(2*r,.05,.07))
        for a,b in zip(th[:-1],th[1:]):
            p0=np.array([cx+math.cos(a)*(r-.04),ust+math.sin(a)*(rr-.04),zc]);p1=np.array([cx+math.cos(b)*(r-.04),ust+math.sin(b)*(rr-.04),zc]);m=(a+b)/2;B.quad('celik',p0,p1-p0,(0,0,.08),n=(-math.cos(m),-math.sin(m),0));o=np.array([math.cos(m),math.sin(m),0])*.06;B.quad('celik',p0+(0,0,.08),p1-p0,o,n=(0,0,1))
    B.quad('manzara',(-15,-1.6,Z0-6.),(30,0,0),(0,10.,0),(0,0,1,1))
    # tavan: celik kirisler ve LR elmas isigi
    for z in(-4.4,-1.6,1.2,4.):
        B.box('celik',(0,Y-.12,z),(X1-X0,.05,.26));B.box('celik',(0,Y-.40,z),(X1-X0,.05,.26));B.box('celik',(0,Y-.26,z),(X1-X0,.26,.03))
        for x in np.arange(X0+.6,X1,1.2):B.box('celik',(x,Y-.26,z),(.04,.26,.24))
    for x in(-5.6,5.6):B.cyl('boru',(x,Y-.62,Z0),.11,.11,Z1-Z0,14,axis='z')
    def halka(m,a,b,y,k,h):
        P=[np.array(q,float) for q in((0,0,-b),(a,0,0),(0,0,b),(-a,0,0))]
        for i in range(4):
            p,q=P[i],P[(i+1)%4];s=1-k/ (a*b/math.hypot(a,b));pi,qi=p*s,q*s;o=np.array([0,y,0])
            n=np.cross(q-p,[0,1,0]);n/=np.linalg.norm(n)
            B.add(m,[p+o,q+o,qi+o,pi+o],[(0,-1,0)]*4,[(0,0)]*4,[[0,1,2],[0,2,3]]);H=np.array([0,h,0])
            B.quad('celik',p+o,q-p,H,n=n*np.sign(np.dot(n,p+q)));B.quad('celik',pi+o,qi-pi,H,n=-n*np.sign(np.dot(n,p+q)))
    halka('led',1.45,2.45,Y-1.30,.11,.10);halka('ledt',1.05,1.78,Y-1.18,.045,.08)
    for x,z in((0,-2.4),(0,2.4),(1.4,0),(-1.4,0)):B.cyl('celik',(x,Y-1.22,z),.012,.012,1.2,6)
    # zemin: elmas cizgi + park alani
    for a,b,w,m in((2.35,3.9,.05,'ledz'),(2.55,4.2,.028,'turuncu')):
        P=[np.array(q,float) for q in((0,0,-b),(a,0,0),(0,0,b),(-a,0,0))]
        for i in range(4):
            p,q=P[i],P[(i+1)%4];B.add(m,[p+(0,.006,0),q+(0,.006,0),q*(1-w/1.6)+(0,.006,0),p*(1-w/1.6)+(0,.006,0)],[(0,1,0)]*4,[(0,0)]*4,[[0,2,1],[0,3,2]])
    # sol duvar: neon LR, takim dolaplari, lastik rafi
    B.quad('logo',(X0+.10,2.15,.55),(0,0,-3.1),(0,1.55,0));B.box('celik',(X0+.05,2.92,-1.0),(.08,1.66,3.2))
    for i in range(6):
        z=2.6-i*1.02-(.0);B.box('dolap',(X0+.38,.52,z),(.70,.94,.98));B.box('siyah',(X0+.38,.03,z),(.62,.08,.94))
        for k,y in enumerate((.17,.33,.47,.60,.73,.86)):B.box('dolapc',(X0+.742,y+.02,z),(.02,.115 if k>1 else .14,.92));B.box('krom',(X0+.765,y+.055,z),(.022,.018,.80))
    B.box('ahsap',(X0+.40,1.02,.05),(.78,.055,6.2))
    tx=X0+.42;ty=1.05
    for z,w,m in((2.15,.52,'dolap'),(-1.95,.46,'mavi')):
        B.box(m,(tx,ty+.11,z),(.26,.22,w));B.box(m,(tx,ty+.245,z),(.20,.05,w-.05));B.box('krom',(tx,ty+.34,z),(.03,.025,w*.5))
        for q in(-1,1):B.box('krom',(tx,ty+.305,z+q*w*.25),(.03,.07,.025));B.box('krom',(tx+.135,ty+.20,z+q*w*.3),(.012,.05,.04))
    B.box('siyah',(tx-.10,ty+.36,.55),(.04,.44,.76));B.quad('ekran',(tx-.078,ty+.16,.91),(0,0,-.72),(0,.40,0));B.box('siyah',(tx-.10,ty+.08,.55),(.05,.16,.07));B.box('siyah',(tx-.05,ty+.012,.55),(.22,.024,.30));B.box('siyah',(tx+.17,ty+.012,.55),(.15,.022,.44))
    for k,(z,h,r,m) in enumerate(((-.12,.26,.045,'turuncum'),(-.25,.22,.05,'krom'),(-.40,.27,.042,'siyah'),(-.53,.19,.055,'mavi'))):B.cyl(m,(tx,ty,z),r,r,h*.78,18);B.cyl(m,(tx,ty+h*.78,z),r,r*.35,h*.14,18);B.cyl('siyah',(tx,ty+h*.92,z),r*.35,r*.35,h*.08,12)
    B.box('celik',(tx+.12,ty+.07,-1.25),(.20,.14,.14));B.box('celik',(tx+.14,ty+.17,-1.25),(.36,.08,.11));B.cyl('krom',(tx+.30,ty+.17,-1.25),.018,.018,.16,10,axis='x');B.cyl('krom',(tx+.42,ty+.07,-1.25),.010,.010,.20,8)
    for k in range(9):
        z=-2.78-k*.0;
    for k in range(8):B.box('krom',(X0+.03,1.52+.02*(k%3),1.95-k*.16),(.02,.34-.02*k,.028));B.box('krom',(X0+.03,1.70+.02*(k%3),1.95-k*.16),(.022,.05,.055))
    def lastik(x,y,z,ax='x'):
        B.cyl('kaucuk',(x-.12,y,z),.33,.33,.24,28,axis='x',cap=False);
        for s in(-1,1):
            th=np.linspace(0,2*math.pi,29)
            for a,b in zip(th[:-1],th[1:]):
                f=lambda t,r:np.array([x+s*.12,y+math.cos(t)*r,z+math.sin(t)*r]);A,Bq,Cq,D=f(a,.33),f(b,.33),f(b,.215),f(a,.215);B.add('kaucuk',[A,Bq,Cq,D],[(s,0,0)]*4,[(0,0)]*4,[[0,1,2],[0,2,3]]);
        B.cyl('jant',(x-.10,y,z),.215,.215,.2,28,axis='x')
        for k in range(10):
            t=k*math.pi/5;p=np.array([x+.105,y,z]);d=np.array([0,math.cos(t),math.sin(t)]);e=np.array([0,-math.sin(t),math.cos(t)])*.022;B.quad('krom',p-e,2*e,d*.205,n=(1,0,0))
    for y in(.36,1.10,1.84):
        for z in(-4.15,-4.86,-5.57):lastik(X0+.40,y,z)
        for x in(X0+.18,X0+.62):B.box('celik',(x,y-.335,-4.86),(.04,.04,2.3))
    for z in(-3.72,-6.0):
        for x in(X0+.10,X0+.70):B.box('celik',(x,1.15,z),(.05,2.3,.05))
    # sag taraf: kolonlu lift + varil + kompresor
    if 0:
        for sg in(-1,1):
            z=LZ+sg*1.42;B.box('mavi',(LX,1.9,z),(.34,3.8,.26));B.box('celik',(LX,.03,z),(.80,.06,.62));B.box('siyah',(LX,1.42,z-sg*.17),(.26,.60,.12))
            for q in(-1,1):
                p=np.array([LX,1.30,z-sg*.20]);r=np.array([LX+q*1.05,1.30,LZ+sg*.62]);e=r-p;n=np.array([-e[2],0,e[0]]);n/=np.linalg.norm(n);B.quad('mavi',p-n*.055+(0,.05,0),e,2*n*.055,n=(0,1,0));B.quad('mavi',p-n*.055-(0,.05,0),e,(0,.1,0),n=-n);B.quad('mavi',p+n*.055-(0,.05,0),e,(0,.1,0),n=n);B.cyl('siyah',(r[0],1.30,r[2]),.08,.08,.12,14)
        B.box('mavi',(LX,3.74,LZ),(.20,.16,2.9))
    for i,(x,z,m) in enumerate(((-5.9,-5.75,'mavi'),(-5.2,-5.95,'turuncum'),(6.9,.6,'mavi'))):
        B.cyl(m,(x,0,z),.29,.29,.88,24)
        for y in(.02,.29,.58,.86):B.cyl('celik',(x,y,z),.302,.302,.025,24)
    for x in(-3.05,3.05):
        B.cyl('celik',(x,3.9,Z0+.30),.03,.03,.02,8);B.box('sicak',(x,2.62,Z0+.13),(.13,.42,.10));B.box('siyah',(x,2.86,Z0+.13),(.17,.05,.15));B.box('siyah',(x,2.38,Z0+.13),(.17,.05,.15))
    tc,tn,ts=tugla();bc,bn,bs=beton();sh=np.full((256,256),.0,'f4')
    M=dict(tugla=dict(base=(1,1,1),metal=0,rough=.8,tex=srgb(tc),ntex=paket(tn,ts),puruz=1.),beton=dict(base=(1,1,1),metal=0,rough=.2,tex=srgb(bc),ntex=paket(bn,bs),puruz=1.),
     tavan=dict(base=(.035,.036,.04),metal=0,rough=.8),tas=dict(base=(.30,.275,.24),metal=0,rough=.7),celik=dict(base=(.045,.047,.053),metal=.6,rough=.42),boru=dict(base=(.30,.10,.035),metal=.75,rough=.38),
     manzara=dict(base=(0,0,0),metal=0,rough=1,emis=(1.25,1.3,1.5),etex=manzara()),led=dict(base=(1,1,1),metal=0,rough=.5,emis=(9,9.4,10.)),ledt=dict(base=(1,.4,.1),metal=0,rough=.5,emis=(9,2.6,.35)),
     ledz=dict(base=(1,.9,.8),metal=0,rough=.4,emis=(1.5,1.45,1.4)),turuncu=dict(base=(1,.3,.03),metal=0,rough=.4,emis=(1.6,.36,.03)),logo=dict(base=(.02,.02,.02),metal=0,rough=.35,emis=(5,5,5),etex=elmas_logo()),
     dolap=dict(base=(.42,.018,.014),metal=.1,rough=.28,cc=.6),dolapc=dict(base=(.50,.022,.016),metal=.1,rough=.24,cc=.7),krom=dict(base=(.75,.76,.78),metal=1,rough=.16),siyah=dict(base=(.018,.018,.02),metal=0,rough=.45),
     ahsap=dict(base=(.20,.105,.05),metal=0,rough=.45),kaucuk=dict(base=(.022,.022,.024),metal=0,rough=.78),jant=dict(base=(.10,.10,.11),metal=.9,rough=.35),mavi=dict(base=(.02,.07,.20),metal=.3,rough=.35),turuncum=dict(base=(.55,.13,.015),metal=.2,rough=.35),ekran=dict(base=(.01,.01,.01),metal=0,rough=.2,emis=(2.2,2.2,2.2),etex=ekran()),sicak=dict(base=(1,.8,.5),metal=0,rough=.5,emis=(7,4.3,1.9)))
    P,N,U,T,MI,mats,ad=[],[],[],[],[],[],[];k=0
    for n,(p,nn,u,t) in B.arrays().items():
        P.append(p);N.append(nn);U.append(u);T.append(t+k);MI.append(np.full(len(t),len(mats)));mats.append(M[n]);ad.append(n);k+=len(p)
    def ekle(yol,ac=0,o=(0,0,0),boya=None):
        nonlocal k
        g=GlbIn(yol);mid={};c,s=math.cos(ac),math.sin(ac);R=np.array([[c,0,s],[0,1,0],[-s,0,c]])
        for nn,mn,V,Nw,UV,I in g.world_prims():
            if 'driver' in nn.lower() or mn.lower() in('suit','helmet','visor','jacket','skin','glove','gloves','mask'):continue
            if mn not in mid:
                ti=g.image_of_material(mn);tx=np.asarray(Image.open(io.BytesIO(ti[0])).convert('RGB')) if ti else None;q=IR.mat_props(mn,g.material(mn),None);q['tex']=tx
                if boya is not None and mn=='paint':q['base']=np.array(boya)
                mid[mn]=len(mats);mats.append(q);ad.append(mn)
            P.append(V@R.T+np.array(o));N.append(Nw@R.T);U.append(UV if UV is not None else np.zeros((len(V),2)));T.append(I+k);MI.append(np.full(len(I),mid[mn]));k+=len(V)
    if arac:ekle(C+arac+'.bytes')
    if golge_arac:ekle(C+golge_arac+'.bytes',math.pi*.40,(4.9,0,-3.7))
    from isin import Sahne,seviye
    # ortam: odanin kendi yumusak isigi
    H,W=128,256;v=(np.arange(H)+.5)/H*math.pi;y=np.cos(v)[:,None,None];E=np.repeat(np.where(y>0,np.array([.050,.056,.078])*(.35+.9*np.abs(y)),np.array([.016,.016,.018])),W,1);E+=np.exp(-((y-.95)/.06)**2)*np.array([2.2,2.3,2.4])
    S=Sahne(np.concatenate(P),np.concatenate(N),np.concatenate(U),np.concatenate(T),np.concatenate(MI),mats,ad,env=seviye(E.astype(np.float32)))
    L=[]
    for a,b in(((0,-2.45),(1.45,0)),((1.45,0),(0,2.45)),((0,2.45),(-1.45,0)),((-1.45,0),(0,-2.45))):
        for t in(.17,.5,.83):L.append(((a[0]*(1-t)+b[0]*t,Y-1.36,a[1]*(1-t)+b[1]*t),(1.02,1.08,1.20),10.))
    for x in(-3.05,3.05):L.append(((x,2.62,Z0+.42),(2.9,1.5,.55),6.5))
    L.append(((X0+.7,2.9,-1.),(2.3,.80,.22),6.5));L.append(((X0+1.6,Y-.6,1.),(.42,.42,.44),7.));L.append(((5.4,Y-.6,-1.2),(.7,.72,.8),7.));L.append(((0,2.4,Z0+.5),(.30,.38,.75),9.))
    S.isik=L;return S
if __name__=='__main__':
    from isin import son
    W,H=int(sys.argv[1]),int(sys.argv[2]);sp=int(sys.argv[3]);S=kur('alaz_x1','yakamoz_gt')
    e=np.array([4.75,1.02,6.75]);t=np.array([-.05,1.30,-.4]);r,u,f=IR.look(e,t);kam=np.concatenate([e,r,u,f]).astype('f4');fl=.5*H/math.tan(math.radians(36.5)/2)
    import time;q=time.time();o,em,_=S.ham(kam,fl,W,H,sp,4,L=(.1,1,.1),key=(0,0,0),zemin=0);print(time.time()-q);son(o*1.0,em*.55).save(sys.argv[4])
