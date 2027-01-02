#!/usr/bin/env python3
"""Sabah / ogle / aksam ufku: gece ufkuyla ayni yerlesim (kopru, kule, camiler ayni yerde), cizim bize ait.
Cikti: Resources/World/ufuk_{bogaz,kadikoy}_{sabah,ogle,aksam}.jpg (2048x392)"""
import os,sys,numpy as np
from PIL import Image,ImageDraw
from scipy import ndimage as N
H0=os.path.dirname(os.path.abspath(__file__));R=H0+'/../../unity-game/Assets/_Project/Resources/World/'
C=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])/255.
W,H,S=2048,392,3
#          tepe     ufuk     gunes    isik              golge          deniz    pus
Z={'sabah':('86A9CC','F4D6B6','FFE6C4',(1.04,.95,.84),(.62,.66,.78),'86A2B4',.46),
   'ogle': ('5C9BD6','D3E6F2','FFFFFF',(1.02,1.0,.96),(.62,.68,.78),'3F7BA3',.26),
   'aksam':('414C7E','F2955A','FFBE82',(.74,.56,.50),(.34,.31,.44),'60587A',.34)}
Y={'bogaz':(291,[(0,255),(120,212),(180,188),(260,180),(350,187),(450,206),(620,220),(780,205),(930,194),(1000,212),(1060,236),(1150,232),(1300,222),(1500,218),(1650,224),(1800,212),(1900,197),(1980,190),(2048,196)]),
   'kadikoy':(320,[(0,272),(150,258),(300,249),(500,247),(700,246),(880,238),(1000,222),(1150,212),(1300,207),(1450,208),(1600,214),(1800,222),(1950,236),(2048,244)])}
DV=[(236,228,214),(226,212,190),(214,196,172),(240,236,230),(222,190,168),(206,176,150),(232,214,178),(200,198,196)]
CT=[(176,98,70),(160,84,62),(188,116,84),(150,92,74)]
YS=[(70,98,66),(58,86,58),(84,110,72),(64,92,74)]
def sehir(t,lit,sh):
    su,pts=Y[t];rn=np.random.default_rng(11 if t=='bogaz' else 12)
    im=Image.new('RGBA',(W*S,H*S),(0,0,0,0));d=ImageDraw.Draw(im)
    px,py=zip(*pts);ust=np.interp(np.arange(W),px,py)+np.interp(np.arange(W),np.arange(0,W+16,16),rn.normal(0,1.3,W//16+1))
    col=lambda c,k,a=255:tuple(int(min(255,max(0,c[i]*k[i]))) for i in range(3))+(a,)
    R4=lambda x0,y0,x1,y1,c:d.rectangle((x0*S,y0*S,x1*S,y1*S),fill=c)
    d.polygon([(0,su*S)]+[(x*S,ust[x]*S) for x in range(W)]+[(W*S,su*S)],fill=col((88,108,80),sh))
    n=15
    for r in range(n):                       # arkadan one sira sira ev ve agac
        k=r/(n-1);x=-10.
        while x<W+10:
            xi=int(min(W-1,max(0,x)));y=ust[xi]+(su-1-ust[xi])*(k**.9)+rn.normal(0,1.2);b=1.0+.75*k
            if y>su-.5:y=su-.5
            if rn.random()<(.50 if t=='bogaz' and xi>1060 else .30)*(1 if r<n-1 else .35):
                for _ in range(rn.integers(2,5)):
                    q=rn.uniform(2.2,4.6)*b;cx=x+rn.uniform(-3,3);c=YS[rn.integers(4)]
                    d.ellipse(((cx-q)*S,(y-q*1.5)*S,(cx+q)*S,(y+q*.3)*S),fill=col(c,sh));d.ellipse(((cx-q*.8)*S,(y-q*1.45)*S,(cx+q*.35)*S,(y-q*.4)*S),fill=col(c,lit))
                x+=rn.uniform(4,8)*b
            else:
                w=rn.uniform(5,11)*b*(1.5 if r==n-1 else 1);h=rn.uniform(5,9.5)*b*(1.15 if r==n-1 else 1);c=DV[rn.integers(8)];y=min(y,su-.5)
                R4(x,y-h,x+w,y,col(c,lit));R4(x+w*.72,y-h,x+w,y,col(c,sh))
                if rn.random()<.72:
                    q=CT[rn.integers(4)];e=1.9*b;d.polygon([((x-.5)*S,(y-h)*S),((x+w*.22)*S,(y-h-e)*S),((x+w*.8)*S,(y-h-e)*S),((x+w+.5)*S,(y-h)*S)],fill=col(q,lit))
                wc=col((92,98,112),sh,210);ny=max(2,int(h/3.1));nx=max(2,int(w/2.7))
                for i in range(nx):
                    for j in range(ny):
                        a=x+w*(i+.3)/nx;e=y-h+h*(j+.25)/ny;R4(a,e,a+w/nx*.38,e+h/ny*.45,wc)
                x+=w*rn.uniform(.82,1.12)
    def minare(x,y0,y1,w=2.6):
        c=(228,222,210);R4(x-w/2,y1+9,x+w/2,y0,col(c,lit));R4(x+w*.12,y1+9,x+w/2,y0,col(c,sh))
        for s in(.38,.62):
            e=y1+9+(y0-y1)*s;R4(x-w*.95,e,x+w*.95,e+1.5,col(c,lit))
        d.polygon([((x-w*.62)*S,(y1+9)*S),(x*S,y1*S),((x+w*.62)*S,(y1+9)*S)],fill=col((110,122,134),sh))
    def kubbe(x,y,r,k=.72):
        d.pieslice(((x-r)*S,(y-r*k)*S,(x+r)*S,(y+r*k)*S),180,360,fill=col((138,150,160),sh));d.pieslice(((x-r)*S,(y-r*k)*S,(x+r*.45)*S,(y+r*k)*S),180,360,fill=col((158,168,176),lit))
    def cami(x,y,b):
        c=(222,214,198);R4(x-38*b,y-17*b,x+38*b,y,col(c,lit));R4(x+18*b,y-17*b,x+38*b,y,col(c,sh))
        for i in(-30,-15,15,30):kubbe(x+i*b,y-17*b,8*b)
        R4(x-23*b,y-27*b,x+23*b,y-15*b,col(c,lit));R4(x+10*b,y-27*b,x+23*b,y-15*b,col(c,sh));kubbe(x-15*b,y-26*b,11*b);kubbe(x+15*b,y-26*b,11*b)
        R4(x-16*b,y-34*b,x+16*b,y-26*b,col(c,lit));kubbe(x,y-33*b,16*b,.85);R4(x-.5,y-52*b,x+.5,y-46*b,col((210,180,110),lit))
        for i in range(9):R4(x-34*b+i*8*b,y-11*b,x-31.4*b+i*8*b,y-5*b,col((96,98,108),sh))
    if t=='kadikoy':
        cami(1250,226,1.1)
        for x,e in((1192,132),(1205,146),(1296,146),(1308,130)):minare(x,226,e,3.3)
        cami(672,258,.8)
        for x in(636,646,700,711):minare(x,258,190)
        cami(200,264,.66);minare(168,264,203);minare(232,264,203);minare(833,250,182,3);cami(812,252,.42);minare(1354,216,178,2.2)
    else:
        x,y0=201,194;c=(214,200,178);R4(x-13,y0-44,x+13,y0+4,col(c,lit));R4(x+3,y0-44,x+13,y0+4,col(c,sh));R4(x-15.5,y0-46,x+15.5,y0-43,col(c,lit))
        R4(x-12,y0-52,x+12,y0-45,col((196,182,160),lit));d.polygon([((x-14)*S,(y0-51)*S),(x*S,(y0-72)*S),((x+14)*S,(y0-51)*S)],fill=col((120,128,138),sh));d.polygon([((x-14)*S,(y0-51)*S),(x*S,(y0-72)*S),((x+2)*S,(y0-51)*S)],fill=col((140,148,158),lit))
        for j in range(4):
            for i in range(4):R4(x-9+i*6,y0-40+j*10,x-7+i*6,y0-35+j*10,col((90,88,92),sh))
    return im,su
def kopru(lit,sh):
    im=Image.new('RGBA',(W*S,H*S),(0,0,0,0));d=ImageDraw.Draw(im);ce=(172,180,190)
    col=lambda k,c=ce:tuple(int(min(255,c[i]*k[i])) for i in range(3))+(255,)
    A,B=(1128,155),(1772,126);ty=lambda x:np.interp(x,[1020,1128,1772,1920],[244,239,219,215])
    def kablo(x):
        if x<A[0]:return np.interp(x,[1032,A[0]],[243,A[1]])
        if x>B[0]:return np.interp(x,[B[0],1905],[B[1],215])
        u=(x-A[0])/(B[0]-A[0]);return A[1]+(B[1]-A[1])*u+4*u*(1-u)*(222-(A[1]+B[1])/2)
    xs=np.arange(1032,1906,2);d.line([(x*S,kablo(x)*S) for x in xs],fill=col(sh),width=5)
    for x in range(1044,1900,11):
        if kablo(x)<ty(x)-2:d.line((x*S,kablo(x)*S,x*S,ty(x)*S),fill=col(sh)[:3]+(170,),width=2)
    d.polygon([(1020*S,244*S),(1128*S,239*S),(1772*S,219*S),(1920*S,215*S),(1920*S,219*S),(1772*S,224*S),(1128*S,243.5*S),(1020*S,248*S)],fill=col(sh));d.line([(1020*S,244*S),(1128*S,239*S),(1772*S,219*S),(1920*S,215*S)],fill=col(lit),width=5)
    for (x,y),w in((A,11),(B,14)):
        for s in(-1,1):d.rectangle(((x+s*w-2.6)*S,y*S,(x+s*w+2.6)*S,291*S),fill=col(lit));d.rectangle(((x+s*w+.8)*S,y*S,(x+s*w+2.6)*S,291*S),fill=col(sh))
        for e in(y+2,y+(ty(x)-y)*.48,ty(x)+14):d.rectangle(((x-w)*S,e*S,(x+w)*S,(e+4.5)*S),fill=col(sh))
    return im
def yap(t):
    for z,(tp,uf,gn,lit,sh,dz,pus) in Z.items():
        tp,uf,gn,dz=map(C,(tp,uf,gn,dz));rn=np.random.default_rng(5);im,su=sehir(t,lit,sh);f=lambda q:np.asarray(q.resize((W,H),Image.LANCZOS),float)/255
        yy=np.arange(H)[:,None];v=np.clip(yy/su,0,1);gok=np.repeat((tp+(uf-tp)*(v**1.7)[...,None]),W,1)
        g=sum(np.asarray(Image.fromarray(rn.standard_normal((a,b))).resize((W,H),3))*k for a,b,k in((7,14,1),(14,30,.55),(30,64,.32),(64,140,.18),(130,300,.1)))
        g=(g-g.mean())/g.std();bulut=np.clip((g-.35)*.75,0,1)**1.2*np.sin(np.pi*np.clip(v*1.02,0,1))**.8;gok=gok+(gn-gok)*(bulut*.62)[...,None]
        o=gok.copy();s=f(im);der=np.clip((yy-150)/(su-150),0,1);p=np.clip(pus*(1.45-.85*der),0,.9)[...,None]
        o=o*(1-s[...,3:])+(s[...,:3]*(1-p)+uf*p)*s[...,3:]
        if t=='bogaz':k=f(kopru(lit,sh));q=pus*.55;o=o*(1-k[...,3:])+(k[...,:3]*(1-q)+uf*q)*k[...,3:]
        o[np.arange(H)>=su]=0;ay=o[np.clip(2*su-1-np.arange(H),0,H-1)];ay=N.gaussian_filter(ay,(7,1.6,0))
        dal=N.gaussian_filter(rn.standard_normal((H,W)),(.7,7));dal/=dal.std();de=np.clip((yy-su)/(H-su),0,1)
        den=dz*(.50+.25*de)[...,None]+ay*(.50-.25*de)[...,None];den=den*(1+.06*dal*(.35+1.3*de))[...,None]+gn*(np.clip(dal-1.9,0,1)*.25)[...,None]
        o=np.where((yy>=su)[...,None],den,o)
        kn=np.clip(np.minimum(np.arange(W),W-1-np.arange(W))/(W*.06),0,1)[None,:,None];kn=kn*kn*(3-2*kn);duz=np.where((yy>=su)[...,None],dz*.6+uf*.4,tp+(uf-tp)*(v**1.7)[...,None])
        o=o*kn+duz*(1-kn);ut=np.clip(yy/50,0,1)[...,None];o=o*ut+tp*(1-ut)
        Image.fromarray((np.clip(o,0,1)*255+.5).astype(np.uint8)).save(R+f'ufuk_{t}_{z}.jpg',quality=90)
yap('bogaz');yap('kadikoy')
