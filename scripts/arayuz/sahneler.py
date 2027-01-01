"""mod kartlari (1600x900), harita kartlari (600x576), yukleme arka plani: hepsi oyundaki arac modelleriyle. python3 sahneler.py [ad..]"""
import sys,os,math,time,glob;sys.path[:0]=[os.path.join(os.path.dirname(os.path.abspath(__file__)),d) for d in('.','..','../worldforge','../isin')]
import numpy as np,cv2,kart_yeni as K,isy_render as IR
from isin import Sahne,seviye,son
from geo import MeshBuilder
from PIL import Image,ImageDraw,ImageFont
OR=K.C+'../World/Ortak/';U1,U2=OR+'arka_plan_9145ab95.bytes',OR+'arka_plan_82b5bf8f.bytes'
def gece(kat=1.):
    H,W=128,256;v=(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;U,V=np.meshgrid(u,v);E=np.zeros((H,W,3),'f4')+np.array([.030,.036,.060])*kat;E[V>.5]*=.4
    def soft(u0,v0,wu,wv,c):
        d=np.minimum(abs(U-u0),1-abs(U-u0));m=1/(1+np.exp((d-wu)/.008))*1/(1+np.exp((abs(V-v0)-wv)/.010));E[:]+=m[...,None]*np.array(c)
    soft(.25,.10,.5,.03,(1.1,1.15,1.3));soft(.0,.40,.10,.03,(1.6,.75,.25));soft(.5,.40,.10,.03,(1.0,1.05,1.3));return seviye(E)
_dk={}
def asfalt():
    if not _dk:
        r=np.random.default_rng(3);g=cv2.GaussianBlur(r.normal(0,1,(512,512)),(0,0),1.1);l=cv2.GaussianBlur(r.normal(0,1,(512,512)),(0,0),22);_dk['a']=(np.clip(46+g/g.std()*7+l/l.std()*5,0,255)[...,None]*np.array([1,1.02,1.07])).clip(0,255).astype('u1')
    return _dk['a']
def ciz(arac,goz,bak,fov,W,H,fon=None,spp=13,ek=None,isik=(),cizgi=True,damali=None,fz=-34.,fg=110.,fy=(-1.6,19.),parlak=.9,zem=.30,nesne=(),fx=0.):
    """arac: [(ad,x,z,yon)] ; fon: arka plan dosyasi (z=fz duzleminde, on +z)"""
    P=[];N=[];U=[];T=[];MI=[];ms=[];ad=[];o=0;L=list(isik)
    for c,x,z,a in arac:
        p,n,u,t,mi,m,ad_,k=K.yukle(K.C+c+'.bytes');cs,sn=math.cos(a),math.sin(a);R=np.array([[cs,0,sn],[0,1,0],[-sn,0,cs]])
        P.append(np.concatenate(p)@R.T+(x,0,z));N.append(np.concatenate(n)@R.T);U.append(np.concatenate(u));T.append(np.concatenate(t)+o);MI.append(np.concatenate(mi)+len(ms));ms+=m;ad+=ad_;o+=k;L.append(((x+3.7*sn,.6,z+3.7*cs),(1.5,1.6,1.8),6.))
    B=MeshBuilder();B.quad('yol',(-60,0,45),(120,0,0),(0,0,-140),(0,0,30,35));M=dict(yol=dict(base=(1,1,1),metal=0,rough=zem,tex=asfalt()))
    if cizgi:
        M['cizgi']=dict(base=(.60,.60,.58),metal=0,rough=.45)
        for x in cizgi if isinstance(cizgi,(list,tuple)) else ():B.quad('cizgi',(x-.06,.004,40),(.12,0,0),(0,0,-90))
    if damali is not None:
        for i in range(40):
            for j in range(2):
                if (i+j)%2==0:B.quad('cizgi',(-10+i*.5,.005,damali+j*.5),(.5,0,0),(0,0,-.5))
    if fon:
        im=np.asarray(Image.open(fon).convert('RGB'));h=fy[1];w=h*im.shape[1]/im.shape[0];M['fon']=dict(base=(0,0,0),metal=0,rough=1,emis=(parlak,)*3,etex=im)
        for k in(-1,0,1):B.quad('fon',(fx-w/2+k*w,fy[0],fz),(w,0,0),(0,h,0),(0,0,1,1) if k==0 else (1,0,-1,1),n=(0,0,1))
    if ek:ek(B,M,L)
    for kur,x,z,a,s in nesne:   # sandik gibi kucuk nesneler: olcekle, dondur, yere koy
        from geo import MeshBuilder as MB
        b=MB();mm=kur(b);cs,sn=math.cos(a),math.sin(a);R=np.array([[cs,0,sn],[0,1,0],[-sn,0,cs]])
        for m,(p,n,u,t) in b.arrays().items():
            t=np.asarray(t).reshape(-1,3);P.append((np.asarray(p)*s)@R.T+(x,0,z));N.append(np.asarray(n)@R.T);U.append(u);T.append(t+o);MI.append(np.full(len(t),len(ms)));ms.append(mm[m]);ad.append(m);o+=len(p)
    for m,(p,n,u,t) in B.arrays().items():t=np.asarray(t).reshape(-1,3);P.append(p);N.append(n);U.append(u);T.append(t+o);MI.append(np.full(len(t),len(ms)));ms.append(M[m]);ad.append(m);o+=len(p)
    S=Sahne(np.concatenate(P),np.concatenate(N),np.concatenate(U),np.concatenate(T),np.concatenate(MI),ms,ad,env=gece());S.isik=L
    e,t=np.array(goz,float),np.array(bak,float);r,u,f=IR.look(e,t);o_,em,_=S.ham(np.concatenate([e,r,u,f]).astype('f4'),.5*H/math.tan(math.radians(fov)/2),W,H,spp,3,L=(.3,1,.5),key=(.22,.23,.28),yumusak=.3,zemin=0,gece=1)
    im=np.asarray(son(o_*1.35,em*.25))[...,::-1].copy();return cv2.fastNlMeansDenoisingColored(im,None,3,3,5,11)
def isiklar(yes):
    """ustte uclu start isigi"""
    def f(B,M,L):
        M.update(kutu=dict(base=(.02,.02,.024),metal=.3,rough=.4),lamba=dict(base=(.1,1,.2),metal=0,rough=.4,emis=(.4,4.4,.8) if yes else (4.6,1.6,.12)))
        for x in(-7.6,7.6):B.box('kutu',(x,2.05,-7),(.24,4.1,.24))
        B.box('kutu',(0,3.85,-7),(15.4,.55,.4))
        for x in(-1.7,0,1.7):B.cyl('lamba',(x,3.85,-6.85),.24,.24,.12,24,axis='z')
        L.append(((0,5.6,-5),(.5,3.2,.8) if yes else (3.,1.2,.2),14.))
    return f
LM=[((-5,5.5,5),(5,4.7,3.6),16.),((5.5,5,4),(4.2,4.4,5.2),16.),((0,6,-6),(2.6,2.4,2.6),14.)]
def duman(im,cx,cy,n=60,sd=1,W=1600,H=900):
    r=np.random.default_rng(sd);m=np.zeros((H//4,W//4),'f4')
    for i in range(n):
        t=r.random();x=cx-t*520+r.normal(0,25);y=cy-t*60*r.random()+r.normal(0,14);cv2.circle(m,(int(x/4),int(y/4)),int((24+t*95)/4),float(.05+.10*(1-t)),-1)
    g=cv2.GaussianBlur(cv2.resize(r.random((H//40,W//40)).astype('f4'),(W//4,H//4),interpolation=3),(0,0),3);m=cv2.GaussianBlur(m,(0,0),7)*(.45+1.0*g);m=np.clip(cv2.resize(m,(W,H)),0,.62)[...,None];return (im*(1-m)+np.array([196,190,186])*m).astype('u1')
# kartin alt ucte biri oyunda koyu yazi seridi: arabalar bu yuzden yuksekte durur
TX,BE=OR+'arka_plan_423ef106.bytes',OR+'arka_plan_df8dae44.bytes'
def F_kariyer():return ciz([('alaz_x1',-2.2,0,.42),('kuzgun_s9',2.2,0,-.42)],(0,1.3,11.2),(0,.45,0),28,1600,900,U1,isik=LM)
def F_bahis():
    import rozet as RZ
    return ciz([('koray_v8',-2.45,-.6,.45),('simsek_r',2.45,-.6,-.45)],(0,1.35,11.0),(0,.42,0),28,1600,900,TX,isik=LM,ek=isiklar(True),nesne=[(RZ.kasa3('altin'),0,2.1,.35,.72)],fz=-30.,fy=(-1.1,15.5),parlak=1.1)
def F_4oyuncu():return ciz([('alaz_x1',-3.9,0,0),('safak_v10',-1.3,0,0),('poyraz_zr',1.3,0,0),('bozkurt_x',3.9,0,0)],(1.6,1.95,13.6),(.15,.30,0),33,1600,900,U2,isik=LM,ek=isiklar(True),cizgi=[-5.2,-2.6,0,2.6,5.2],damali=3.0)
def F_hizli():
    im=ciz([('volkan_8',-.3,0,2.55)],(.6,1.25,8.8),(.2,.35,0),31,1600,900,BE,isik=LM,cizgi=[-3.4,3.4],fz=-22.,fy=(-3.2,15.),parlak=.9);return duman(im,560,560)
def tek(fon,arac,goz=(-2.4,1.15,10.6),**k):return ciz([arac],goz,(.25,1.35,0),29,900,864,fon,isik=LM,cizgi=[-3.4,3.4],spp=12,**k)
def F_m_bogaz():return tek(U1,('alaz_x1',0,0,.75))
def F_m_kadikoy():return tek(U2,('ada_rs',0,0,.75))
def F_m_beyoglu():return tek(glob.glob(OR+'cephe_beyoglu_94*.bytes')[0],('ayaz_gt',0,0,.75),fz=-7.5,fy=(-.35,15.),parlak=.75)
def F_m_taksim():return tek(TX,('safak_v10',0,0,.75),fz=-30.,fy=(-1.1,17.5),parlak=1.1)
def F_yukleme():
    """yukleme arka plani 1920x1080: alt serit cubuk ve yaziya bos kalir"""
    return ciz([('alaz_x1',.0,0,.55)],(-.7,1.0,8.9),(.1,.62,0),26,1920,1080,U1,isik=LM,cizgi=[-3.4,3.4],zem=.24,spp=14)
def F_baslik():
    """baslik karti zemini 2520x1080: yazi ustte, araba altta"""
    return ciz([('alaz_x1',.12,0,.40)],(0,1.0,11.2),(0,1.10,0),17.5,2520,1080,U1,isik=LM,cizgi=[-3.4,3.4],zem=.24,spp=14,fy=(-1.3,14.5),fx=-6.,parlak=.8)
def duvar():
    """gunluk yaris: LR garaj duvari ve buyuk saat"""
    W,H=2400,900;S=2;im=np.zeros((H,W,3),'f4')+np.array([26,27,31]);x=np.arange(W)
    im*=(1+.55*np.exp(-((x-1330)/520.)**2))[None,:,None];im*=np.linspace(1.15,.8,H)[:,None,None];im+=cv2.GaussianBlur(np.random.default_rng(2).normal(0,30,(H,W)),(0,0),6)[...,None]
    a=Image.fromarray(im.clip(0,255).astype('u1')).resize((W*S,H*S));d=ImageDraw.Draw(a)
    for k in range(0,W,300):d.line((k*S,0,k*S,H*S),fill=(12,12,15),width=5*S)
    d.line((0,250*S,W*S,250*S),fill=(12,12,15),width=4*S);d.rectangle((0,660*S,W*S,684*S),fill=(255,106,26));d.rectangle((0,692*S,W*S,696*S),fill=(235,236,240))
    cx,cy,r=1490*S,622*S,96*S;c=lambda q,f:d.ellipse((cx-q,cy-q,cx+q,cy+q),fill=f);c(r+11*S,(255,106,26));c(r+4*S,(14,14,17));c(r,(236,237,241))
    for i in range(60):
        g=math.radians(i*6);q=r-(26*S if i%5==0 else 13*S);d.line((cx+q*math.sin(g),cy-q*math.cos(g),cx+(r-10*S)*math.sin(g),cy-(r-10*S)*math.cos(g)),fill=(20,20,24),width=(7 if i%5==0 else 2)*S)
    f=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',44*S);e=26*S;y=cy+44*S;d.polygon([(cx,y-e),(cx+e,y),(cx,y+e),(cx-e,y)],fill=(255,106,26));d.text((cx-2*S,y),'LR',font=ImageFont.truetype('/root/.fonts/Montserrat-BlackItalic.ttf',20*S),fill=(255,255,255),anchor='mm')
    for g,l,w,k in((305,.52,11,(20,20,24)),(60,.76,8,(20,20,24)),(200,.80,5,(255,106,26))):
        g=math.radians(g);d.line((cx,cy,cx+r*l*math.sin(g),cy-r*l*math.cos(g)),fill=k,width=w*S)
    c(10*S,(20,20,24));a=a.resize((W,H),Image.LANCZOS);a.save('ham/_duvar.png');return 'ham/_duvar.png'
def F_gunluk():return ciz([('safak_v10',-.9,0,.62)],(0,1.3,10.4),(0,.45,0),28,1600,900,duvar(),isik=[((-1,5.2,2.5),(6.,5.4,4.6),14.),((4,4.6,3),(3.4,3.2,3.2),14.)],fz=-4.2,fy=(0,7.6),parlak=1.,cizgi=[],zem=.22)
if __name__=='__main__':os.makedirs('ham',exist_ok=True)
if __name__=='__main__':
    for a in sys.argv[1:] or ['kariyer','bahis','4oyuncu','hizli','m_bogaz','m_kadikoy','m_beyoglu','m_taksim','gunluk']:
        t=time.time();cv2.imwrite(f'ham/{a}.png',globals()['F_'+a]());print(a,round(time.time()-t,1),flush=True)
