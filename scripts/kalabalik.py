"""Maskeli seyirciler: 9 robot maske, 3 govde, eklemli kol, telefon/bayrak, bariyer -> Resources/Crowd/Kalabalik.bytes
Her parca kisi ekseninde (ayak y=0, on +z). Renk yuvalari (kod icinde boyanir): 0 kiyafet 1 ikinci renk 2 koyu 3 maske 4 maske koyu 5 led 6 krom 7 pantolon
python3 kalabalik.py"""
import math,struct
from pathlib import Path
import numpy as np
from surucu_kafa import Ag,yuz,plaka,izgara,S,ZC,_D
OMUZ=(.205,1.385,0.);DIRSEK=(.245,1.115,.0);BOYUN=(0,1.50,0);KALCA=.86
class Par:
    def __init__(s):s.L=[]
    def ek(s,yuva,P,N,T):s.L.append((yuva,np.asarray(P,float),np.asarray(N,float),np.asarray(T,int)))
    def ag(s,A,harita,o=(0,0,0),k=1.):
        for m,v,n,u,t in A.bitir():s.ek(harita[m],v*k+np.array(o),n,t)
    def boru(s,yuva,yol,rs,n=8,kapak=True,ez=(1,1)):
        """yol boyunca degisken yaricapli yuvarlak kesit; ez: x,z basiklik"""
        yol=np.asarray(yol,float);P=[];m=len(yol);a=np.linspace(0,2*math.pi,n,endpoint=False)
        for i in range(m):
            d=yol[min(i+1,m-1)]-yol[max(i-1,0)];d/=np.linalg.norm(d)+1e-9;u=np.cross(d,[0,0,1.] if abs(d[2])<.9 else [1.,0,0]);u/=np.linalg.norm(u);w=np.cross(d,u);P.append(yol[i]+rs[i]*(np.cos(a)[:,None]*u*ez[0]+np.sin(a)[:,None]*w*ez[1]))
        P=np.concatenate(P);T=[]
        for i in range(m-1):
            for j in range(n):k=(j+1)%n;q=i*n;T+=[(q+j,q+n+j,q+n+k),(q+j,q+n+k,q+k)]
        if kapak:
            c=len(P);P=np.concatenate([P,[yol[0],yol[-1]]]);T+=[(c,j,(j+1)%n) for j in range(n)]+[(c+1,(m-1)*n+(j+1)%n,(m-1)*n+j) for j in range(n)]
        s.duz(yuva,P,T)
    def duz(s,yuva,P,T,kir=60):
        P=np.asarray(P,float);T=np.asarray(T);A=Ag();c=P.mean(0);A.ekle('x',P,T,kir=kir);(_,v,n,u,t),=A.bitir()
        if ((v-c)*n).sum()<0:n=-n;t=t[:,::-1]
        s.ek(yuva,v,n,t)
    def kutu(s,yuva,c,b,R=np.eye(3)):
        c=np.array(c);q=np.array([(x,y,z) for x in(-1,1) for y in(-1,1) for z in(-1,1)])*np.array(b)/2@R.T+c;s.duz(yuva,q,[(0,1,3),(0,3,2),(4,6,7),(4,7,5),(0,4,5),(0,5,1),(2,3,7),(2,7,6),(0,2,6),(0,6,4),(1,5,7),(1,7,3)],kir=10)
    def bitir(s):
        o=0;V=[];N=[];C=[];T=[]
        for y,v,n,t in s.L:V.append(v);N.append(n);C.append(np.full(len(v),y));T.append(t+o);o+=len(v)
        return np.concatenate(V),np.concatenate(N),np.concatenate(C),np.concatenate(T)
Hm=dict(maskAlloy=3,hl_house=4,drl=5,jacket=0,liner=2,logo=1)
def govde(tur):
    p=Par();k=dict(ez=(1.,.66))
    if tur==0:   # kapusonlu
        p.boru(0,[(0,.80,0),(0,.86,0),(0,1.10,.005),(0,1.30,.0),(0,1.42,-.01),(0,1.50,-.01)],[.172,.190,.186,.205,.165,.075],10,**k);p.boru(1,[(0,.79,0),(0,.845,0)],[.176,.178],10,**k);p.kutu(1,(0,.98,.128),(.20,.12,.02))
        for x in(-.03,.03):p.boru(2,[(x,1.42,.10),(x*1.3,1.25,.142)],[.006,.006],4)
    elif tur==1: # sisme mont: bogumlu
        y=np.array([.80,.83,.90,.95,.965,1.02,1.08,1.095,1.15,1.21,1.225,1.28,1.34,1.40,1.47,1.53]);r=[.165,.195,.215,.200,.190,.222,.212,.196,.230,.216,.200,.232,.215,.180,.112,.108];p.boru(0,[(0,a,0) for a in y],r,10,ez=(1.,.72));p.kutu(2,(0,1.15,.158),(.016,.62,.02))
    else:        # uzun mont, kemerli
        p.boru(0,[(0,.55,0),(0,.70,0),(0,.92,0),(0,1.0,0),(0,1.30,0),(0,1.42,-.01),(0,1.49,-.01)],[.235,.215,.178,.172,.206,.168,.090],10,**k);p.boru(2,[(0,.94,0),(0,1.0,0)],[.184,.180],10,**k);p.kutu(6,(0,.97,.122),(.06,.05,.02))
        for s in(-1,1):p.duz(1,[(s*.02,1.02,.125),(s*.13,1.40,.095),(s*.05,1.47,.085),(s*.015,1.30,.146)],[(0,1,2),(0,2,3)])
    p.boru(2,[(0,1.44,0),(0,1.56,.0)],[.062,.058],7);return p.bitir()
def bacak():
    p=Par()
    for s in(-1,1):
        x=s*.092;p.boru(7,[(x,.88,0),(x,.62,.006),(x*1.05,.47,.012),(x*1.05,.28,0),(x*1.08,.085,0)],[.092,.080,.064,.062,.055],7);p.boru(1,[(x*1.1,.07,-.075),(x*1.12,.075,.02),(x*1.15,.055,.12),(x*1.15,.04,.165)],[.050,.058,.047,.022],6,ez=(1.,1.));p.kutu(6,(x*1.13,.016,.04),(.10,.03,.27))
    return p.bitir()
def kol():   # sag kol (+x); solu kodda aynalanir. ust ve on kol ayri parca
    a=Par();o,d=np.array(OMUZ),np.array(DIRSEK);a.boru(0,[o+(-.03,.03,0),o,(o+d)/2,d],[.060,.076,.064,.054],8)
    b=Par();e=np.array((.255,.87,.015));b.boru(0,[d+(0,.02,0),(d+e)/2,e],[.056,.052,.044],8);b.boru(1,[e+(0,.012,0),e-(0,.014,0)],[.049,.047],8);b.boru(2,[e,e-(0,.055,-.004),e-(0,.105,-.008)],[.036,.046,.030],7);b.boru(2,[e-(.025,.03,-.02),e-(.052,.075,-.030)],[.017,.013],5)
    return a.bitir(),b.bitir()
EL=(.255,.80,.02)
def temel(A,n=(12,7)):T,Y=np.meshgrid(np.linspace(-88,88,n[0]+1),np.linspace(-.010,.198,n[1]+1),indexing='ij');A.ekle('hl_house',yuz(T,Y,np.zeros(T.shape))[0].reshape(-1,3),izgara(*n))
def tac(A,m,th,y,r0,r1,o,n=12,kal=0):   # yuzde halka/disk
    c,nn=yuz(np.array(float(th)),np.array(float(y)),np.array(o));up=np.array([0,1,0])-nn*nn[1];up/=np.linalg.norm(up);rt=np.cross(up,nn);a=np.linspace(0,2*math.pi,n,endpoint=False);d=np.cos(a)[:,None]*rt+np.sin(a)[:,None]*up
    if r0<=0:P=np.concatenate([[c],c+d*r1,c+d*r1-nn*(kal+.004)]);T=[(0,1+i,1+(i+1)%n) for i in range(n)]+[x for i in range(n) for x in((1+i,1+n+i,1+n+(i+1)%n),(1+i,1+n+(i+1)%n,1+(i+1)%n))]
    else:P=np.concatenate([c+d*r0,c+d*r1,c+d*r1-nn*(kal+.004)]);T=[x for i in range(n) for x in((i,n+i,n+(i+1)%n),(i,n+(i+1)%n,(i+1)%n),(n+i,2*n+i,2*n+(i+1)%n),(n+i,2*n+(i+1)%n,n+(i+1)%n))]
    A.ekle(m,P,T)
B=lambda v:(lambda u:v+0*u)
def kapuson(p,dar=1.):
    A=Ag();ns,nt=14,6;f=np.linspace(0,2*math.pi,ns+1);L=[]
    for t in np.linspace(0,1,nt+1)**1.15:
        s=(1-t**2.7)**.5;sx,sy=np.sin(f),np.cos(f);w=(.106+.0135*math.sin(math.pi*min(t*1.5,1)))*s;L.append(np.stack([sx*w,.098+.012*t+np.where(sy>0,sy*.138*s,sy*.140*s**.8),np.full(ns+1,.106-.258*t)+.020*np.clip(sy,0,1)**2*(1-t)],-1))
    P=np.stack(L);A.ekle('jacket',P.transpose(1,0,2).reshape(-1,3),izgara(ns,nt)[:,::-1],kir=70);R=P[0];c=np.array([0,.098,0]);d=(R-c)*[1,1,0];Q=np.stack([R,R-d*.10+[0,0,.004],R-d*.24-[0,0,.10]]);A.ekle('liner',Q.transpose(1,0,2).reshape(-1,3),izgara(ns,2),kir=70);p.ag(A,Hm,KO)
def kasket(p,ters=False):
    P=Par();a=np.linspace(0,math.pi/2,5);P.boru(1,[(0,.135+.105*math.sin(x),-.015) for x in a],[.112*max(.02,math.cos(x)) for x in a],12,ez=(1,1.1))
    z=-1 if ters else 1;P.duz(1,[(-.085,.150,z*.085),(.085,.150,z*.085),(.070,.142,z*.180),(-.070,.142,z*.180),(-.085,.142,z*.085),(.085,.142,z*.085),(.070,.134,z*.180),(-.070,.134,z*.180)],[(0,1,2),(0,2,3),(4,6,5),(4,7,6),(3,2,6),(3,6,7),(0,3,7),(0,7,4),(1,5,6),(1,6,2)],kir=20)
    for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
def ense(p,yuva=4):   # kapusonsuz kafanin arkasi
    P=Par();P.boru(yuva,[(0,-.01,-.01),(0,.05,-.025),(0,.11,-.03),(0,.165,-.025),(0,.205,-.01),(0,.222,0)],[.060,.088,.098,.092,.062,.012],10,ez=(1,1.05))
    for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
KO=(0,1.545,-.01)
def kafa(i):
    p=Par();A=Ag();temel(A);M='maskAlloy';D='drl';X=dict(ayna=True)
    alin=lambda h=.0068:plaka(A,M,-68,68,lambda u:.1385+.0135*abs(2*u-1)**1.2,lambda u:.190-.020*(2*u-1)**2,h,8,2)
    if i==0:   # yarisci
        alin();plaka(A,M,29,75,lambda u:.0395+.026*u,lambda u:.080+.024*u,.007,4,1,**X);plaka(A,M,-26,26,lambda u:-.0088+.016*abs(2*u-1)**2,lambda u:.0905-.023*abs(2*u-1)**1.6,.010,6,3,tepe=lambda u,w:.5*(1-(2*u-1)**2));plaka(A,D,15,62,lambda u:.1035+.0235*u,lambda u:.1130+.0165*u,.0062,4,1,pah=.001,**X);kapuson(p)
    elif i==1: # samuray
        alin(.011);plaka(A,D,12,60,lambda u:.098+.022*u,lambda u:.1035+.022*u,.006,3,1,pah=.001,**X);plaka(A,M,-70,70,lambda u:-.008+.022*abs(2*u-1)**1.5,lambda u:.030+.030*abs(2*u-1),.010,8,1)
        for t in range(-30,31,12):plaka(A,M,t-3,t+3,B(.036),B(.074),.008,1,1,pah=.001)
        P=Par()
        for s in(-1,1):P.boru(1,[(s*.03,.178,.105),(s*.075,.215,.105),(s*.105,.265,.085),(s*.100,.325,.060)],[.014,.013,.009,.001],6)
        for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
        ense(p,3)
    elif i==2: # kedi
        alin();plaka(A,M,-72,72,lambda u:-.005+.030*abs(2*u-1)**2,lambda u:.078+.010*abs(2*u-1),.0075,8,3,tepe=lambda u,w:.6*(1-(2*u-1)**2)*w)
        for s in(1,-1):
            q=lambda t0,t1,a,b:plaka(A,D,t0,t1,a,b,.006,3,1,pah=.0008,ayna=False);n=22
            for a,b,c in((15,33,1),(33,51,-1)):
                f=(lambda u,c=c:.100+(.022*u if c>0 else .022*(1-u)));x0,x1=(a,b) if s>0 else (-b,-a);g=f if s>0 else (lambda u,f=f:f(1-u));plaka(A,D,x0,x1,g,lambda u,g=g:g(u)+.0065,.006,2,1,pah=.0008)
        P=Par()
        for s in(-1,1):P.boru(3,[(s*.062,.195,.03),(s*.082,.262,.025)],[.036,.002],5,ez=(1,.55));P.boru(5,[(s*.064,.198,.046),(s*.079,.240,.036)],[.018,.002],4,ez=(1,.3))
        for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
        ense(p,3)
    elif i==3: # tek goz
        plaka(A,M,-72,72,lambda u:.150+0*u,lambda u:.192-.018*(2*u-1)**2,.008,8,2);plaka(A,M,-72,72,lambda u:-.008+.030*abs(2*u-1)**2,lambda u:.072+0*u,.008,8,3);tac(A,'maskAlloy',0,.111,.026,.036,.012,14);tac(A,D,0,.111,0,.021,.010,12);plaka(A,D,-50,50,B(.082),B(.0845),.004,8,1,pah=.0005);kapuson(p)
    elif i==4: # siritan led dis
        alin();plaka(A,D,14,46,lambda u:.106+.012*u,lambda u:.124+.004*u,.006,3,1,pah=.001,**X);plaka(A,M,-72,72,lambda u:.066+.012*abs(2*u-1),lambda u:.084+.010*abs(2*u-1),.008,8,1);plaka(A,M,-60,60,lambda u:-.009+.024*abs(2*u-1)**2,lambda u:.014+.024*abs(2*u-1)**1.6,.008,8,1)
        for t in range(-48,49,12):y=.022+.026*abs(t/60)**1.6;plaka(A,D,t-4.4,t+4.4,B(y),B(y+.026),.005,1,1,pah=.0008)
        kapuson(p)
    elif i==5: # X goz + ibik
        alin();plaka(A,M,-72,72,lambda u:-.008+.028*abs(2*u-1)**2,lambda u:.076+.012*abs(2*u-1),.008,8,2)
        for s in(1,-1):
            for e in(0,1):
                f=(lambda u,e=e:.098+.026*(u if e else 1-u));plaka(A,D,*((20,46) if s>0 else (-46,-20)),f,lambda u,f=f:f(u)+.006,.006+.0006*e,3,1,pah=.0008)
        P=Par()
        for k,(y,z,h) in enumerate(((.185,.085,.055),(.205,.045,.075),(.212,.0,.085),(.200,-.045,.075),(.17,-.085,.055))):P.boru(1,[(0,y-.01,z),(0,y+h,z-.012)],[.026,.004],5,ez=(.45,1))
        for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
        ense(p,4)
    elif i==6: # led bant + kulaklik + kasket
        plaka(A,M,-72,72,lambda u:-.008+.026*abs(2*u-1)**2,lambda u:.088+0*u,.0085,8,3,tepe=lambda u,w:.35*(1-(2*u-1)**2));plaka(A,D,-64,64,B(.104),B(.121),.006,10,1,pah=.001);kasket(p);ense(p,4);P=Par()
        for s in(-1,1):P.boru(1,[(s*.088,.10,-.01),(s*.122,.10,-.01)],[.042,.036],10);P.boru(5,[(s*.120,.10,-.01),(s*.125,.10,-.01)],[.022,.022],8)
        a=np.linspace(-1.35,1.35,8);P.boru(2,[(.114*math.sin(x),.115+.128*math.cos(x),-.012) for x in a],[.012]*8,5)
        for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
    elif i==7: # gaz maskesi
        plaka(A,M,-74,74,lambda u:.018+.020*abs(2*u-1),lambda u:.192-.02*(2*u-1)**2,.004,8,4)
        for s in(-1,1):tac(A,'hl_house',s*30,.112,0,.030,.012,12);tac(A,D,s*30,.112,.022,.030,.0135,12)
        P=Par()
        P.boru(4,[(0,.045,.13),(0,.036,.185)],[.034,.030],9);P.boru(6,[(0,.036,.183),(0,.034,.190)],[.026,.026],9)
        for s in(-1,1):P.boru(4,[(s*.050,.035,.10),(s*.095,.018,.145)],[.030,.030],9);P.boru(1,[(s*.093,.019,.143),(s*.101,.016,.151)],[.031,.028],9)
        for y,v,n,t in P.L:p.ek(y,v+np.array(KO),n,t)
        kapuson(p)
    else:      # gulen yuz (piksel led) + ters kasket
        plaka(A,'hl_house',-74,74,lambda u:.004+.024*abs(2*u-1)**2,lambda u:.176-.012*(2*u-1)**2,.007,8,4)
        for s in(-1,1):plaka(A,D,s*24-6,s*24+6,B(.100),B(.130),.0095,2,1,pah=.001)
        for t in range(-36,37,9):y=.042+.030*(t/36.)**2;plaka(A,D,t-3.9,t+3.9,B(y),B(y+.0105),.0095,1,1,pah=.0008)
        kasket(p,True);ense(p,3)
    p.ag(A,Hm,KO);return p.bitir()
def telefon():p=Par();p.kutu(2,(EL[0],EL[1]-.055,EL[2]+.045),(.158,.080,.012));p.kutu(5,(EL[0],EL[1]-.055,EL[2]+.0525),(.146,.068,.003));return p.bitir()
def bayrak():
    p=Par();x,y,z=EL;p.boru(6,[(x,y+.10,z),(x,y-.78,z)],[.010,.008],5);n=8;P=[];T=[]
    for i in range(n+1):
        for j in(0,1):P.append((x+.012+i/n*.62,y-.78+j*.40,z+.045*math.sin(i*1.1)*i/n))
    T=[t for i in range(n) for t in((2*i,2*i+2,2*i+3),(2*i,2*i+3,2*i+1))];P=np.array(P);T=np.array(T);A=Ag();A.ekle('x',P,T,kir=80);A.ekle('y',P-[0,0,.004],T[:,::-1],kir=80)
    for m,v,nn,u,t in A.bitir():p.ek(1,v,nn,t)
    dz=lambda d:z+.045*math.sin((d-.012)/.62*n*1.1)*(d-.012)/.62     # elmas kumasin dalgasina uyar
    for s in(1,-1):
        for r,yv,k in((1.,5,.006),(.62,1,.009)):
            m=6;Q=[]
            for a in range(m+1):
                d=.33+(-.14+.28*a/m)*r;h=.105*r*(1-abs(2*a/m-1));Q+=[(x+d,y-.58-h,dz(d)+k*s),(x+d,y-.58+h,dz(d)+k*s)]
            p.ek(yv,Q,np.tile([0,0,s],(len(Q),1)),np.array([t for a in range(m) for t in((2*a,2*a+2,2*a+3),(2*a,2*a+3,2*a+1))])[:,::s])
    return p.bitir()
def bariyer():   # 2 m celik bariyer + pano; on +z
    p=Par()
    for x in(-.96,.96):p.boru(6,[(x,.02,0),(x,1.05,0)],[.020,.020],6);p.kutu(6,(x,.02,0),(.05,.03,.50))
    for y in(1.05,.20):p.boru(6,[(-.96,y,0),(.96,y,0)],[.018,.018],6)
    p.kutu(2,(0,.63,.0),(1.84,.72,.03));p.kutu(1,(0,.955,.017),(1.84,.05,.008));p.kutu(5,(0,.30,.017),(1.84,.022,.008))
    for k in(-.62,0,.62):p.ek(1,[(k-.17,.63,.0195),(k,.51,.0195),(k+.17,.63,.0195),(k,.75,.0195)],np.tile([0,0,1.],(4,1)),[(0,1,2),(0,2,3)]);p.ek(2,[(k-.13,.63,.021),(k,.538,.021),(k+.13,.63,.021),(k,.722,.021)],np.tile([0,0,1.],(4,1)),[(0,1,2),(0,2,3)])
    return p.bitir()
def hepsi():
    u,o=kol();return [('govde',govde(0)),('govde',govde(1)),('govde',govde(2)),('bacak',bacak()),('ustkol',u),('onkol',o)]+[('kafa',kafa(i)) for i in range(9)]+[('telefon',telefon()),('bayrak',bayrak()),('bariyer',bariyer())]
TUR=dict(govde=0,bacak=1,ustkol=2,onkol=3,kafa=4,telefon=5,bayrak=6,bariyer=7)
if __name__=='__main__':
    out=Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources/Crowd/Kalabalik.bytes';L=hepsi();b=b'KLB1'+struct.pack('<i',len(L))
    for t,(v,n,c,f) in L:
        assert len(v)<65000 and np.isfinite(v).all() and np.isfinite(n).all()
        # ayni sayilar Unity'nin sol el ekseninde on yuzu yine disa bakar; kol sag/sol isareti shader ile ayni kalir
        b+=struct.pack('<iii',TUR[t],len(v),len(f)*3)+np.concatenate([v,n],1).astype('<f4').tobytes()+c.astype('u1').tobytes()+bytes(-len(c)%4)+f.astype('<u2').tobytes()+bytes(-(f.size*2)%4);print(t,len(v),len(f))
    out.write_bytes(b);print(len(b)>>10,'KB')
