"""Yuzey oyma: ucgen agi 2B parametre uzayinda cokgenle tam sinirindan kesilir.

Kesilen bolge ya silinir (teker agzi, kabin), ya malzemesi degisir (siyah bant, serit), ya da iceri oyulur (far, izgara).
Yapistirma parca kullanilmaz: far ve izgara gercekten govdenin icindedir, kenarda bosluk ya da tirtik kalmaz.
"""
import sys
from pathlib import Path
import numpy as np
sys.path[:0]=[str(Path(__file__).parent/'isin')]
from isin import Olcer
rnd=lambda a:np.array(a,float)
def icinde(P,G):
    """noktalar cokgenin icinde mi (cift-tek)"""
    x,y=P[:,0],P[:,1];r=np.zeros(len(P),bool);G=np.asarray(G,float)
    for (x0,y0),(x1,y1) in zip(G,np.roll(G,-1,0)):
        if y0==y1: continue
        k=((y0>y)!=(y1>y));r[k]^=x[k]<(x1-x0)*(y[k]-y0)/(y1-y0)+x0
    return r
def yuvar(G,r,n=4,olcek=(1.,1.)):
    """cokgen koselerini yuvarla; r tek sayi ya da kose basina liste"""
    G=rnd(G)*olcek;m=len(G);r=np.broadcast_to(r,(m,));o=[]
    for i in range(m):
        a,b,c=G[i-1],G[i],G[(i+1)%m];u,v=a-b,c-b;lu,lv=np.hypot(*u),np.hypot(*v);k=min(r[i],lu*.45,lv*.45)
        if k<1e-6: o.append(b);continue
        p,q=b+u/lu*k,b+v/lv*k
        for t in np.linspace(0,1,n+1): o.append((1-t)**2*p+2*t*(1-t)*b+t*t*q)
    return rnd(o)/olcek
def genislet(G,d,olcek=(1.,1.)):
    """cokgeni d kadar disa otele (eksi ise ice)"""
    G=rnd(G)*olcek;a=.5*np.sum(G[:,0]*np.roll(G[:,1],-1)-np.roll(G[:,0],-1)*G[:,1]);e=np.roll(G,-1,0)-G;e/=np.hypot(*e.T)[:,None]+1e-12;n=np.c_[e[:,1],-e[:,0]]*(1 if a>0 else -1);p=np.roll(n,1,0);m=n+p;m/=np.maximum((m*n).sum(1),.35)[:,None];return (G+m*d)/olcek
def birim(a): return a/(np.linalg.norm(a,axis=-1,keepdims=True)+1e-20)
class Ag:
    """X: konum+normal, F: ucgen, M: malzeme no, Q: kalici 2B parametre (kanopi icin)"""
    def __init__(s,P,N,F,mat='paint',Q=None): s.X=np.c_[rnd(P),rnd(N)];s.F=np.asarray(F,np.int64);s.ad=[mat];s.M=np.zeros(len(F),int);s.Q=None if Q is None else rnd(Q);s.ek=[]
    def no(s,m):
        if m not in s.ad: s.ad.append(m)
        return s.ad.index(m)
    def _kes(s,Q,A,B):
        d=B-A;L=np.hypot(*d)
        if L<1e-9: return Q
        n=np.array([-d[1],d[0]])/L;q=Q[s.F];lo,hi=np.minimum(A,B)-1e-7,np.maximum(A,B)+1e-7
        with np.errstate(invalid='ignore'): k=np.flatnonzero((q.max(1)>=lo).all(1)&(q.min(1)<=hi).all(1))
        if not len(k): return Q
        S=(q[k]-A)@n;S[np.abs(S)<1e-7]=0;b=(S>0).any(1)&(S<0).any(1);k,S=k[b],S[b]
        if not len(k): return Q
        # yalniz parcanin gercekten gectigi ucgenler
        T=((q[k]-A)@d)/L**2;t0,t1=np.full(len(k),np.inf),np.full(len(k),-np.inf)
        for i in range(3):
            j=(i+1)%3;c=S[:,i]*S[:,j]<0;w=np.where(c,S[:,i]/np.where(c,S[:,i]-S[:,j],1),0);t=T[:,i]+w*(T[:,j]-T[:,i]);t0=np.where(c,np.minimum(t0,t),t0);t1=np.where(c,np.maximum(t1,t),t1);z=S[:,i]==0;t0=np.where(z,np.minimum(t0,T[:,i]),t0);t1=np.where(z,np.maximum(t1,T[:,i]),t1)
        b=(t1>1e-6)&(t0<1-1e-6);k,S=k[b],S[b]
        if not len(k): return Q
        F=s.F[k];sg=np.sign(S);z=sg==0;tek=z.sum(1)==1;r=np.where(tek,z.argmax(1),(sg==-np.sign(sg.sum(1))[:,None]).argmax(1));i=np.arange(len(k));a,b_,c=F[i,r],F[i,(r+1)%3],F[i,(r+2)%3];iki=~tek
        E=np.concatenate([np.c_[a,b_][iki],np.c_[a,c][iki],np.c_[b_,c][tek]]);u,inv=np.unique(np.sort(E,1),axis=0,return_inverse=True);inv=inv.ravel()
        s0=(Q[u[:,0]]-A)@n;s1=(Q[u[:,1]]-A)@n;w=(s0/(s0-s1))[:,None];n0=len(s.X)
        s.X=np.vstack([s.X,s.X[u[:,0]]*(1-w)+s.X[u[:,1]]*w]);Q=np.vstack([Q,Q[u[:,0]]*(1-w)+Q[u[:,1]]*w])
        ni=int(iki.sum());e1,e2,e3=n0+inv[:ni],n0+inv[ni:2*ni],n0+inv[2*ni:];ai,bi,ci=a[iki],b_[iki],c[iki];at,bt,ct=a[tek],b_[tek],c[tek];Mi,Mt=s.M[k][iki],s.M[k][tek]
        yeni=np.concatenate([np.c_[ai,e1,e2],np.c_[e1,bi,ci],np.c_[e1,ci,e2],np.c_[at,bt,e3],np.c_[at,e3,ct]]);ym=np.concatenate([Mi,Mi,Mi,Mt,Mt]);kal=np.ones(len(s.F),bool);kal[k]=False
        s.F=np.vstack([s.F[kal],yeni]);s.M=np.r_[s.M[kal],ym];return Q
    def kes(s,G,uzay=None,secim=None):
        """G cokgeni boyunca keser, icerideki ucgenlerin maskesini verir. uzay(X)->(n,2), gecersiz nokta NaN"""
        G=rnd(G);Q=s.Q if uzay is None else uzay(s.X)
        for A,B in zip(G,np.roll(G,-1,0)): Q=s._kes(Q,A,B)
        if uzay is None: s.Q=Q
        c=Q[s.F].mean(1);m=np.zeros(len(s.F),bool);k=np.isfinite(c).all(1);m[k]=icinde(c[k],G);return m&secim(s) if secim is not None else m
    def boya(s,m,mat): s.M[m]=s.no(mat)
    def sil(s,m): s.F=s.F[~m];s.M=s.M[~m]
    def oy(s,m,yon,derin,taban,duvar,kapak=None,tdar=0.):
        """bolgeyi yon(X) boyunca iceri tasi; kenara duvar or; istenirse eski yuzey kapak (cam) olarak kalir"""
        F=s.F[m]
        if not len(F): return
        v,inv=np.unique(F,return_inverse=True);Fi=inv.reshape(-1,3);X=s.X[v];D=birim(yon(X));P2=X[:,:3]-D*derin
        e=np.vstack([Fi[:,[0,1]],Fi[:,[1,2]],Fi[:,[2,0]]]);kod=e[:,0]*(len(v)+1)+e[:,1];ters=e[:,1]*(len(v)+1)+e[:,0];k=~np.isin(kod,ters)&~((np.abs(X[e[:,0],0])<1e-6)&(np.abs(X[e[:,1],0])<1e-6));b=e[k]
        s.ek.append((taban,np.c_[P2,X[:,3:]],Fi))
        A,B=X[b[:,0],:3],X[b[:,1],:3];C,E=P2[b[:,1]],P2[b[:,0]];nn=birim(np.cross(E-A,B-A));n=len(b);W=np.vstack([np.c_[A,nn],np.c_[B,nn],np.c_[C,nn],np.c_[E,nn]]);i=np.arange(n)
        s.ek.append((duvar,W,np.vstack([np.c_[i,i+2*n,i+n],np.c_[i,i+3*n,i+2*n]])))
        if kapak: s.boya(m,kapak)
        else: s.sil(m)
    def parcalar(s):
        """[(malzeme,X,F)]"""
        o=[]
        for i,a in enumerate(s.ad):
            f=s.F[s.M==i]
            if len(f): v,inv=np.unique(f,return_inverse=True);o.append((a,s.X[v],inv.reshape(-1,3)))
        return o+s.ek
def daire(cp,s,q,r,n=28):
    """cephe uzayinda metrik daire"""
    y0=cp.yy(s,q);t=np.linspace(0,2*np.pi,n,endpoint=False);S=s+r*np.cos(t)/cp.W;y=y0+r*np.sin(t);yb,yt=np.interp(S,cp.S,cp.yb),np.interp(S,cp.S,cp.yt);return np.c_[S,(y-yb)/(yt-yb)]
class Cephe:
    """On (+1) ya da arka (-1) yuzun sarmal parametresi: s 0 orta .. 1 kose .. >1 yan yuze donus; q 0 alt kenar .. 1 yuzun ust kenari."""
    def __init__(c,olc,sign,Wc,z0,zs,yalt):
        """olc: Olcer; Wc: kose yari genisligi; z0: burun ucu; zs: gecerli en uzak z; yalt: alt kenar tahmini"""
        c.o=olc;c.g=sign;c.W=Wc;c.px=.55*Wc;v,_,_=olc.at([c.px,yalt+.18,sign*20],[0,0,-sign]);z1=v[0,2] if np.isfinite(v[0,2]) else z0;c.dx=Wc-c.px;c.pz=z1-sign*c.dx;c.zs=zs
        S=c.S=np.linspace(0,1.95,79);Y=np.arange(yalt-.10,1.45,.006);ss,yy=np.meshgrid(S,Y,indexing='ij');o,d=c.isin(ss.ravel(),yy.ravel());v,n,i=olc.at(o,d);on=(-(n*d).sum(1)).reshape(ss.shape);var=(i>=0).reshape(ss.shape);on=np.where(var,on,0)
        yt,yb=[],[]
        for k in range(len(S)):
            j=np.flatnonzero(on[k]>.60);yt.append(Y[j[-1]] if len(j) else np.nan);j=np.flatnonzero(var[k]&(on[k]>.12));yb.append(Y[j[0]] if len(j) else np.nan)
        def duz(a):
            a=np.array(a);k=np.isfinite(a);a=np.interp(np.arange(len(a)),np.flatnonzero(k),a[k]);a=np.r_[a[4:0:-1],a,np.repeat(a[-1],4)];w=np.exp(-.5*(np.arange(-4,5)/1.6)**2);return np.convolve(a,w/w.sum(),'valid')
        c.yt,c.yb=duz(yt),duz(yb)
    def yon(c,s):
        s=np.asarray(s,float);t=(s*c.W-c.px)/c.dx;f=np.where(t<=0,0,np.arctan(np.clip(t,0,1)));r=s-1;u=np.clip((c.dx-r*c.W)/c.dx,0,1);f=np.where(s>1,np.pi/2-np.arctan(u),f);return np.stack([np.sin(f),np.zeros_like(f),c.g*np.cos(f)],-1)
    def isin(c,s,y):
        s,y=np.atleast_1d(s).astype(float),np.atleast_1d(y).astype(float);D=c.yon(s);P=np.zeros((len(s),3));P[:,0]=np.where(s*c.W<=c.px,s*c.W,c.px);P[:,2]=c.pz-c.g*np.maximum(0,(s-1)*c.W-c.dx);P[:,1]=y;return P+D*8,-D
    def yy(c,s,q): return np.interp(s,c.S,c.yb)+(np.interp(s,c.S,c.yt)-np.interp(s,c.S,c.yb))*np.asarray(q,float)
    def nokta(c,s,q,d=0.):
        """yuzey noktasi + disari dogru d; isin kacarsa en yakin gecerli nokta"""
        s,q=np.atleast_1d(rnd(s)),np.atleast_1d(rnd(q));y=c.yy(s,q);o,r=c.isin(s,y);v,n,i=c.o.at(o,r);k=i<0
        if k.any():
            for dy in(-.01,.01,-.03,.03,-.06,.06):
                if not k.any(): break
                o2=o[k].copy();o2[:,1]+=dy;w,m,j=c.o.at(o2,r[k]);ii=np.flatnonzero(k)[j>=0];w=w[j>=0];w[:,1]-=dy;v[ii]=w;n[ii]=m[j>=0];k[ii]=False
        return v-r*np.reshape(d,(-1,1)) if np.ndim(d) else v-r*d,n
    def sz(c,z): return 1+(c.dx+(c.pz-z)*c.g)/c.W
    def uzay(c,X):
        x,z=X[:,0],X[:,2]*c.g;pz=c.pz*c.g;dx,dz=x-c.px,z-pz;f=np.arctan2(dx,dz);s=np.where(x<=c.px,x/c.W,np.where(f<=np.pi/4,(c.px+c.dx*np.tan(np.clip(f,0,np.pi/4)))/c.W,np.where(dz>=0,1+(c.dx-c.dx*np.tan(np.clip(np.pi/2-f,0,np.pi/4)))/c.W,1+(c.dx-dz)/c.W)))
        yb,yt=np.interp(s,c.S,c.yb),np.interp(s,c.S,c.yt);q=(X[:,1]-yb)/(yt-yb);D=c.yon(s);ok=((X[:,3:6]*D).sum(1)>.10)&(z>c.zs*c.g)&(x>-1e-6);Q=np.c_[s,q];Q[~ok]=np.nan;return Q
def yan_uzay(X): Q=X[:,[2,1]].copy();Q[~((X[:,3]>.16)&(X[:,0]>.25))]=np.nan;return Q
def ust_uzay(X): Q=X[:,[0,2]].copy();Q[~(X[:,4]>.16)]=np.nan;return Q
