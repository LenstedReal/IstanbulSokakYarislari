"""Reproducible LR landmarks in Unity metres. Run from the project root."""
from pathlib import Path
from io import BytesIO
import numpy as np
from PIL import Image
import tex, wload, wrender
from geo import MeshBuilder
from isy_glb import GlbOut,GlbIn

OUT=Path(wload.RES)/'World'
NAMES={'beyoglu':'Pera34','taksim':'Taksim34','kadikoy':'Moda34','bogaz':'Bosphorus34'}
class Block:
    def __init__(self,name):
        self.g=GlbOut('LR World / '+name)
        self.name=name
        self.b=MeshBuilder()
        self.box=self.b.box
        self.rng=np.random.default_rng(3417)
        for m,c,metal,em in [
          ('steel',(.044,.064,.092),.64,None),('trim',(.32,.29,.24),.06,None),
          ('red',(.52,.028,.02),.27,None),('glass',(.031,.08,.13),.65,None),
          ('gold',(.49,.27,.08),.72,None),('porcelain',(.73,.68,.56),.1,None),
          ('lamp',(.25,.15,.07),.1,(.68,.42,.19)),('ice',(.048,.17,.26),.2,(.07,.32,.57)),
          ('ruby',(.4,.01,.008),.16,(.65,.017,.01))]:
            self.material(m,c,metal,em)
    def material(self,name,col=(1,1,1),metal=.0,em=None,cell=None):
        p=dict(baseColorFactor=[*col,1],metallicFactor=metal,roughnessFactor=.68-.55*metal)
        m=dict(name=name,pbrMetallicRoughness=p)
        if em:m['emissiveFactor']=list(em)
        if cell is not None:
            for arr,target,key in [(cell.a,p,'baseColorTexture'),(cell.e,m,'emissiveTexture')]:
                if arr.max()<=0:continue
                buf=BytesIO()
                Image.fromarray(np.uint8(np.clip(arr,0,1)*255)).save(buf,'JPEG',quality=92,subsampling=0)
                target[key]=dict(index=self.g.image(name+key,buf.getvalue(),'image/jpeg'))
                if target==m:m['emissiveFactor']=[.84,.84,.84]
        self.g.material(m)
        return name
    def face(self,mat,x,y,z,w,h):
        self.b.quad(mat,(x,y,z-w*.5),(0,0,w),(0,h,0),n=(1,0,0))
    def sign(self,label,x,y,z,width,h,style=0):
        key='lrSign'+str(len(self.g.materials))
        ink=np.array([(.8,.94,1.),(1.,.66,.29),(.28,.93,.86),(.99,.39,.28)][style%4])
        mask=tex.text_layer((640,112),label,'sans',88,stroke=1)[:,:,None]
        cell=tex.Cell(112,640,(.028,.038,.052))
        cell.a[:]=.024+mask*ink*.17
        cell.e[:]=mask*ink
        self.material(key,cell=cell)
        self.box('steel',(x-.1,y+h/2,z),(.18,h+.10,width+.35))
        self.face(key,x,y,z,width,h)
    def rail(self,x,z0,z1):
        for z in np.arange(z0,z1+.01,1.8):
            self.box('steel',(x,.71,z),(.08,1.16,.08))
            self.box('gold',(x,1.31,z),(.11,.068,.11))
        for y in (.37,.77,1.245):
            self.box('steel',(x,y,(z0+z1)/2),(.074,.057,z1-z0))
    def pera(self,labels=('HAN 17','KİTAP EVİ','SAHAF','RİTİM','PERA 34','KAHVE','BİLET','PASAJ','YAKAMOZ'),kat=(3,4,3,3,4,2,4,3,3),duvar=0):
        rng=self.rng
        self.material('stone',cell=tex.ashlar(rng,512,512,(.40,.35,.30),rows=7,cols=4))
        self.material('brick',cell=tex.brick(rng,512,512,(.49,.21,.16),rows=20,cols=6))
        self.material('teal',cell=tex.plaster(rng,512,512,(.15,.32,.36)))
        win=[self.material('w'+k,cell=tex.window(rng,180,300,kind=k,arch=True)) for k in ('warm','lit','cool','curtain','tv')]
        shop=[self.material('shop'+k,cell=tex.shopfront(rng,512,384,kind=k)) for k in ('books','bakery','market','fashion')]
        for i,label in enumerate(labels):
            z=9.2*(i-4)-.28
            x=-8.26+rng.random()*.18
            floors=kat[i]
            height=4.1+floors*3.18
            wall=['stone','teal','brick'][(i+duvar)%3]
            self.box(wall,(x-.24,.15+height/2,z),(.48,height,9.2))
            for k in (-1,0,1):
                a=z+k*2.89
                self.face(shop[(i+k)%4],x+.024,.26,a,2.76,2.78)
                for off in (-1.4,-.69,.69,1.4):self.box('steel',(x+.09,1.65,a+off),(.134,2.97,.066))
                for y in (.45,2.42):self.box('steel',(x+.09,y,a),(.12,.065,2.77))
                for j in range(floors):
                    y=4.63+j*3.18
                    self.face(win[rng.integers(5)],x+.026,y,a,1.66,2.29)
                    for off in (-.92,.92):self.box('trim',(x+.08,y+1.12,a+off),(.154,2.32,.134))
                    self.box('trim',(x+.12,y-.03,a),(.31,.135,2.1))
                    self.box('trim',(x+.09,y+2.3,a),(.20,.16,2.06))
                    if (i+j)%2==0:
                        self.box('trim',(x+.37,y-.18,a),(.9,.18,2.44))
                        for v in np.linspace(-1.13,1.13,10):self.box('steel',(x+.79,y+.37,a+v),(.035,.9,.035))
                        for off in (-1.13,1.13):self.box('steel',(x+.405,y+.83,a+off),(.8,.05,.05))
                        self.box('steel',(x+.79,y+.83,a),(.07,.06,2.35))
            for side in (-1,1):
                self.box('trim',(x+.15,.15+height/2,z+side*4.39),(.38,height,.34))
                self.box('steel',(x+.19,1.74,z+side*4.26),(.42,3.35,.45))
                for y in (.35,2.92,3.04):self.box('gold',(x+.21,y,z+side*4.26),(.46,.075,.52))
            for y in 4.12+np.arange(floors+1)*3.18:
                self.box('trim',(x+.088,y,z),(.24,.17,9.21))
                self.box('trim',(x+.14,y+.098,z),(.36,.065,9.21))
            self.box('steel',(x+.17,3.55,z),(.34,.8,8.58))
            self.sign(label,x+.56,3.164,z,4.7,.77,i)
            self.box('lamp',(x+.37,3.105,z),(.08,.035,8.24))
            self.box('gold',(x+.38,3.967,z),(.04,.06,8.49))
            if i%2==0:
                for k in range(15):
                    self.b.quad('steel' if k%2 else 'teal',(x+.94,2.705,z+4.125-k*.55),(0,0,-.551),(-.92,.385,0))
                self.box('steel',(x+.94,2.65,z),(.045,.126,8.25))
    def square(self,labels=('PASAJ','SAHNE','TAKSİM','GECE 34','SİNEMA','MÜZİK','MEYDAN'),durak=True,boy=(14,24,18,29,20,17,24)):
        for i in range(3):self.material('tower'+str(i),cell=tex.curtain_glass(self.rng,480,640,lit=.36,cols=6,rows=7,warm=i==1))
        self.material('basalt',cell=tex.concrete(self.rng,384,256,(.23,.23,.26)))
        for i,label in enumerate(labels):
            z=(i-3)*13.4
            h=boy[i]
            x=-19.6-(i%3)*.96
            self.box('basalt',(x-2,h/2,z),(4,h,13.35))
            self.face('tower'+str(i%3),x+.01,4.6,z,13.18,h-4.78)
            for q in range(-3,4):self.box('steel',(x+.138,h/2,z+q*2.12),(.28,h,.104))
            for y in np.arange(4.7,h,3.35):
                self.box('steel',(x+.13,y,z),(.4,.18,13.38))
                if i%2:self.box('ice',(x+.35,y,z),(.04,.053,13.24))
            self.box('steel',(x+.56,4.49,z),(1.4,.18,13.24))
            self.box('lamp',(x+1.26,4.51,z),(.024,.057,12.8))
            self.sign(label,x+.55,4.92,z,9,1.68,i+1)
            self.face('tower1',x+.025,.14,z,13.25,4.21)
        if not durak:return
        for z in [-10.8,-6.2,-1.6,3]:
            self.box('steel',(-9.6,2.28,z),(.23,4.32,.17))
            self.box('ice',(-9.47,2.58,z),(.036,3.54,.045))
        self.box('steel',(-10.6,4.36,-3.9),(3.4,.23,14.1))
        self.box('ice',(-8.86,4.36,-3.9),(.05,.08,14))
        self.sign('TAKSİM',-8.93,3.11,-3.92,6.74,1.06,2)
    def coast(self,pier):
        box=self.box
        if pier:
            self.material('teak',cell=tex.boards(self.rng,384,384,(.38,.26,.17)))
            box('teak',(-15,.19,1),(8,.4,23))
            box('porcelain',(-15,4.78,1),(7,.25,21))
            box('steel',(-15,5.04,1),(7.4,.24,21.4))
            box('lamp',(-11.29,4.8,1),(.045,.073,21.32))
            for i in range(-3,4):
                z=1+3.25*i
                box('porcelain',(-12.1,2.49,z),(.42,4.55,.37))
                box('glass',(-12.04,.89,z),(.59,.96,.55))
                box('gold',(-12.04,4.12,z),(.6,.12,.56))
                if i<3:
                    box('glass',(-14,2.12,z+1.625),(.2,3.51,3.23))
                    for j in range(4):box('lamp',(-13.87,3.32,z+.47+j*.76),(.05,.78,.64))
                    box('teak',(-12.78,.71,z+1.62),(.54,.14,2.36))
                    for q in (.57,2.65):box('steel',(-12.78,.5,z+q),(.18,.4,.14))
            self.sign('KADIKÖY',-11.48,3.32,1,8.3,1.28)
            self.rail(-11.27,-10,11)
            self.b.cyl('steel',(-13,5.15,1),1.89,.13,2,20)
            self.b.cyl('gold',(-13,7,1),.087,.04,1.5,10)
        else:
            self.rail(-10.91,-43,44)
            for z in (-74,54):
                for x in (-121,-102):
                    box('porcelain',(x,22,z),(1.72,48,2.16))
                    box('ruby',(x+1,22,z),(.45,47,.38))
                    box('lamp',(x,46.5,z),(1.84,.62,2.38))
                for y in (19,38,44):box('porcelain',(-111.5,y,z),(19.5,1.3,2))
            box('steel',(-111,13,-8),(20,1.86,405))
            box('ruby',(-100.9,13.3,-8),(.28,.7,405))
            for z in range(-192,193,2):
                a=(z+74)%128/128
                h=17+27*(2*a-1)**2
                box('ice',(-100.7,14.4,z),(.48,.48,.63))
                box('lamp',(-101.4,h,z),(.63,.68,1.1))
                if z%4==0:box('porcelain',(-101.4,(14+h)*.5,z),(.105,h-14,.14))
            self.sign('BOĞAZ',-10.8,1.35,1,5.6,.95)
        z=20 if pier else -4
        x=-38 if pier else -28
        box('glass',(x,.23,z),(6.7,1.68,24))
        box('porcelain',(x,1.3,z),(6.9,.42,23.7))
        for j in range(2):
            y=1.64+j*1.97
            box('porcelain',(x,y+1.04,z),(5.7,1.92,19-j*3))
            box('steel',(x,y+2,z),(6.65,.18,20.4-j*3))
            box('lamp',(x+3.34,y+2,z),(.068,.082,20.4-j*3))
            for i in range(-7+j,8-j):box('glass' if i%4==0 else 'lamp',(x+2.88,y+1.2,z+i*1.16),(.13,.84,.95))
        self.b.cyl('gold',(x,5.6,z-2),.97,.9,2.19,14)
        self.b.cyl('steel',(x,7.79,z-2),.94,.94,.52,14)
        self.b.cyl('porcelain',(x,5.6,z+5),.11,.04,5.7,8)
        box('lamp',(x,11.3,z+5),(.25,.22,.24))
    def kiyi(self):
        """Bogaz'in karsi yakasi: tepeler, isikli evler, iki cami, kuleler ve sahil yolu (z -260 .. 1260)."""
        rng=self.rng
        self.material('tepe',(.018,.026,.03));self.material('ev1',(.10,.095,.10));self.material('ev2',(.13,.08,.07));self.material('kiremit',(.10,.035,.025))
        self.material('sicak',(.2,.13,.06),0,(.85,.52,.22));self.material('beyazis',(.2,.2,.2),0,(.62,.70,.82))
        zs=np.arange(-260,1261,20.);xs=np.array([-128,-140,-160,-185,-215,-250.])
        f=lambda x,z:max(0,(-x-128)/122)**.8*(34+13*np.sin(z*.011+1)+9*np.sin(z*.027)+6*np.sin(z*.061+2))*(1-.35*max(0,(-x-215)/35))
        P=[];T=[];n=len(xs)
        for z in zs:
            for x in xs:P.append((x,f(x,z)-.4,z))
        for i in range(len(zs)-1):
            for k in range(n-1):
                a=i*n+k;T+=[[a,a+1,a+n+1],[a,a+n+1,a+n]]
        P=np.array(P);N=np.tile([.5,.85,0.],(len(P),1));self.b.add('tepe',P,N,np.zeros((len(P),2)),T)
        self.box('ev1',(-126,.5,500),(4,1.4,1520))
        for z in np.arange(-255,1256,13.):self.box('lamp',(-124.2,4.2,z),(.5,.5,.7))
        for q in range(1500):
            z=rng.uniform(-255,1255);t=rng.random()**1.25;x=-131-t*105;y=f(x,z);w=rng.uniform(6,12);h=rng.uniform(5,12)*(1 if t<.8 else 1.35);d=7
            self.box('ev1' if rng.random()<.6 else 'ev2',(x,y+h/2-1.5,z),(d,h+3,w),faces='XzZY')
            if rng.random()<.55:self.b.quad('kiremit',(x+d/2+.4,y+h-.05,z-w/2-.3),(0,0,w+.6),(-d/2-.4,2.2,0))
            for a in range(int(h/3)):
                for c in range(int(w/2.4)):
                    if rng.random()<.38:self.b.quad('sicak' if rng.random()<.8 else 'beyazis',(x+d/2+.06,y+a*3+1,z-w/2+.9+c*2.4),(0,0,1.15),(0,1.5,0))
        for z,x in((150,-150),(760,-158)):
            y=f(x,z)+2
            self.box('porcelain',(x,y+6,z),(22,14,26));self.b.sphere('steel',(x,y+13,z),10,16,7,squash=.8,hemi=True)
            for e in(-9,9):self.b.sphere('steel',(x+5,y+11,z+e),4.5,12,5,squash=.8,hemi=True)
            for sx in(-11,11):
                for sz in(-15,15):
                    self.b.cyl('porcelain',(x+sx,y,z+sz),1.1,.85,30,10);self.b.cyl('steel',(x+sx,y+30,z+sz),1.05,.05,7,10)
                    for e in(17,25):self.b.cyl('lamp',(x+sx,y+e,z+sz),1.6,1.6,.35,10)
            for k in range(-4,5):self.b.quad('sicak',(x+11.1,y+3,z+k*2.7-.7),(0,0,1.4),(0,4,0))
        for z in(330,1010):
            y=f(-215,z);self.b.cyl('steel',(-215,y,z),1.5,.4,62,8)
            for e in(20,40,61):self.box('ruby',(-213.6,y+e,z),(1.2,1.4,1.4))
    def seyirci(self):
        """Kaldirimdaki izleyiciler: kapusonlu, sapkali, yuzsuz; bir kismi telefonla ceker (z -14 .. 11)."""
        rng=self.rng
        for n,c in(('mont1',(.10,.012,.012)),('mont2',(.012,.03,.09)),('mont3',(.05,.05,.055)),('mont4',(.16,.13,.09)),('mont5',(.02,.06,.04)),('mont6',(.20,.20,.21)),('kot',(.016,.024,.05)),('ayakk',(.012,.012,.014)),('ten',(.02,.02,.022))):self.material(n,c)
        self.material('ekran',(.1,.1,.1),0,(.55,.75,1.))
        b=self.b;zs=np.concatenate([np.arange(-14,-.6,.62),np.arange(3.2,11,.62)])
        for row,x0 in((0,-7.35),(1,-7.95)):
            for z in zs+(.31 if row else 0):
                if rng.random()<.16:continue
                z=z+rng.uniform(-.12,.12);x=x0+rng.uniform(-.1,.1);h=rng.uniform(.93,1.07);m='mont%d'%rng.integers(1,7);y=.15
                for s in(-1,1):
                    b.cyl('kot',(x,y+.05,z+s*.095),.075,.088,.80*h,7);self.box('ayakk',(x+.05,y+.04,z+s*.095),(.27,.09,.1))
                b.cyl(m,(x,y+.82*h,z),.165,.215,.52*h,9);b.sphere(m,(x,y+1.34*h,z),.215,9,4,squash=.42,hemi=True)
                hd=(x+.02,y+1.55*h,z);b.sphere('ten',hd,.105,9,6,squash=1.2)
                if rng.random()<.6:b.sphere(m,(hd[0]-.035,hd[1]+.02,hd[2]),.135,9,6,squash=1.12)
                else:
                    b.sphere('mont%d'%rng.integers(1,7),(hd[0],hd[1]+.035,hd[2]),.118,9,4,hemi=True);self.box('ayakk',(hd[0]+.13,hd[1]+.045,hd[2]),(.13,.018,.15))
                foto=rng.random()<.4
                for s in(-1,1):
                    o=np.array([x,y+1.30*h,z+s*.215]);e=o+(np.array([.20,-.02,-s*.03]) if foto else np.array([.03,-.28,s*.04]));t=e+(np.array([.13,.21,-s*.10]) if foto else np.array([.10,-.24,-s*.03]))
                    for p,q,r in((o,e,.055),(e,t,.045)):
                        d=q-p;L=np.linalg.norm(d);d=d/L;u=np.cross(d,[0,0,1.]);u/=np.linalg.norm(u)+1e-6;v=np.cross(d,u);P=[];N=[];T=[]
                        for k in range(7):
                            a=k*np.pi/3;n=u*np.cos(a)+v*np.sin(a);P+=[p+n*r,q+n*r*.85];N+=[n,n]
                            if k<6:T+=[[2*k,2*k+2,2*k+3],[2*k,2*k+3,2*k+1]]
                        b.add(m,P,N,np.zeros((14,2)),T)
                if foto:
                    self.box('ayakk',(x+.35,y+1.51*h,z),(.014,.085,.16));self.box('ekran',(x+.34,y+1.51*h,z),(.01,.07,.14))
    def save(self):
        g=self.g
        prim=[(m,p*[-1,1,1],n*[-1,1,1],uv,t[:,[0,2,1]]) for m,(p,n,uv,t) in self.b.arrays().items()]
        path=OUT/(getattr(self,'dosya',self.name)+'.bytes')
        g.write(str(path),g.node(self.name,g.mesh(self.name,prim)))
        total=0
        for node,m,v,n,uv,t in GlbIn(path).world_prims():
            assert t.min()>=0 and t.max()<len(v) and np.isfinite(v).all()
            total+=len(t)
        assert total==self.b.tris()
        print(path.name,total,flush=True)
if __name__=='__main__':
    # parkur boyunca donusumlu ikinci bloklar ve karsi kiyi
    b=Block('Pera34B');b.rng=np.random.default_rng(71);b.pera(('ÇINAR','PLAK 45','GALATA','TERZİ','LR GARAJ','FIRIN','ANTİKA','SİNEMA','NAR'),(4,3,2,4,3,4,3,2,4),1);b.save()
    b=Block('Taksim34B');b.rng=np.random.default_rng(72);b.square(('OTEL 34','LR','KÜLTÜR','BANKO','TİYATRO','PLAK','GECE'),False,(22,16,27,19,25,15,21));b.save()
    b=Block('ExtrasSeyirci');b.seyirci();b.dosya='Seyirci34';b.save()
    b=Block('Kiyi34');b.kiyi();b.save()
    import sys
    if '--hepsi' not in sys.argv:raise SystemExit   # ilk dort blok teslim edilen haliyle durur
    for key,name in NAMES.items():
        block=Block(name)
        if key=='beyoglu':block.pera()
        elif key=='taksim':block.square()
        else:block.coast(key=='kadikoy')
        block.save()
