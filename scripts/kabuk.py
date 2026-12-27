"""Arac kabugu v4: ana hatlardan kurulan kafes + Catmull-Clark bolme yuzeyi.

Govde, burun ve kuyruk tek parca yuzeydir (kapak dikisi yok). Kafes, tasarim21 olculerinden kurulan yedi boylamsal
hatla tanimlanir: orta cizgi, kaput kirimi, camurluk tepesi, omuz, yan orta, marspiyel ustu, alt kenar.
Yuzey fonksiyonlari (nose, surf, width...) sonuc agdan okunur; far, izgara, plaka bunlara oturur.
"""
import numpy as np
from scipy.interpolate import PchipInterpolator as spline
from oyma import Olcer
rnd=lambda a:np.array(a,float)
# ------------------------------------------------------------------ Catmull-Clark
def bol(V,Q,K):
    """V: noktalar, Q: dortgenler, K: {(a,b):keskinlik}"""
    n,m=len(V),len(Q);C=V[Q].mean(1)
    E=np.sort(np.stack([Q,np.roll(Q,-1,1)],2).reshape(-1,2),1);U,inv=np.unique(E,axis=0,return_inverse=True);inv=inv.ravel();fi=np.repeat(np.arange(m),4)
    say=np.bincount(inv,minlength=len(U));orta=V[U].mean(1);ft=np.zeros((len(U),3));np.add.at(ft,inv,C[fi]);ks=np.array([K.get((a,b),0.) for a,b in U]);ks[say==1]=9
    yum=(V[U].sum(1)+ft)/np.maximum(2+say,1)[:,None];s=np.clip(ks,0,1)[:,None];EP=yum*(1-s)+orta*s
    # kose noktalari
    val=np.bincount(U.ravel(),minlength=n);Fo=np.zeros((n,3));np.add.at(Fo,Q.ravel(),np.repeat(C,4,0));nf=np.bincount(Q.ravel(),minlength=n);Ro=np.zeros((n,3))
    for k in(0,1): np.add.at(Ro,U[:,k],orta)
    v=np.maximum(val,1)[:,None];VP=(Fo/np.maximum(nf,1)[:,None]+2*Ro/v+(v-3)*V)/v
    kn=np.zeros(n);kt=np.zeros((n,3));ka=np.zeros(n);sel=ks>0
    for k in(0,1): np.add.at(kn,U[sel,k],1);np.add.at(kt,U[sel,k],V[U[sel,1-k]]);np.add.at(ka,U[sel,k],ks[sel])
    ik=kn==2;w=np.clip(ka/np.maximum(kn,1),0,1)[:,None];cr=.75*V+.125*kt;VP=np.where(ik[:,None],VP*(1-w)+cr*w,VP);VP=np.where((kn>2)[:,None],VP*(1-w)+V*w,VP)
    W=np.vstack([VP,EP,C]);e=inv.reshape(m,4)+n;c=np.arange(m)+n+len(U)
    NQ=np.stack([np.stack([Q[:,i],e[:,i],c,e[:,i-1]],1) for i in range(4)],1).reshape(-1,4)
    NK={}
    for i in np.flatnonzero((ks>1)&(say>1)):
        a,b=U[i];p=n+i;q=ks[i]-1;NK[(min(a,p),max(a,p))]=q;NK[(min(b,p),max(b,p))]=q
    return W,NQ,NK
def ucgen(Q): return np.vstack([Q[:,[0,1,2]],Q[:,[0,2,3]]])
def normaller(V,F):
    f=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]);N=np.zeros_like(V)
    for k in range(3): np.add.at(N,F[:,k],f)
    return N/(np.linalg.norm(N,axis=1)[:,None]+1e-12)
# ------------------------------------------------------------------ kafes
class Kabuk:
    def __init__(s,S,low=False):
        s.S=S;R=S['wR'];W=S['W'];zr,zf=S['z'];ar,af=S['ax'];B=S['box'];sill=S['sill'];s.ra=ra=R+.042;deck=spline(*zip(*S['deck']));s.deck=deck
        g=S.get('kafes',{});corF=g.get('kose_on',.40-.24*B);corR=g.get('kose_arka',.26-.14*B)
        tepe=R*2+g.get('camurluk',.105)                              # camurluk tepesi: tekerin hemen ustu
        cs=lambda z,a,g_:np.exp(-((z-a)/g_)**2)
        def genis(z):
            f=np.clip((z-af)/(zf-af),0,1);r=np.clip((ar-z)/(ar-zr),0,1)
            w=W*(1-(1-S['nosew'])*.55*f**2-(1-S['tailw'])*.6*r**2);mid=(ar+af)/2
            return w+S['flare']*.6*(cs(z,af,.42)+cs(z,ar,.48))-W*.35*S['waist']*cs(z,mid,(af-ar)*.30)
        def satir(z):
            """tek istasyonun hatlari: (x,y) j=0..8"""
            w=genis(z);d=float(deck(z));ka=max(cs(z,af,.50),cs(z,ar,.56));on=z>(ar+af)/2
            c=max(d-S['drop']-.012,(tepe)*ka+(d-S['drop']-.03)*(1-ka));c=c if ka>.02 else d-S['drop']-.012
            fark=c-d;mid=(ar+af)/2;ic=cs(z,mid,(af-ar)*.27)
            alt=sill+(S['tuck'][0]*np.clip((z-af-ra)/max(.05,zf-af-ra),0,1) if on else S['tuck'][1]*np.clip((ar-ra-z)/max(.05,ar-ra-zr),0,1))
            k=1-B
            return [(0,d),(.30*w,d-.006*k+max(0,fark)*.05),(.56*w,d-.010*k+fark*.42),(.79*w,c+.004*k),(w*(.945+.03*B),c-(.045-.020*B)*(1-.45*ka)),
                    (w,c-(.135-.02*B)*(1-.52*ka)),(w-(.012+.050*ic)*(1-.5*B),(c-.135)*(.50+.12*ka)+alt*(.50-.12*ka)),(w-(.020+.030*ic)*(1-.6*B),alt+.115),(w-.012,alt+.006)]
        zs=sorted(set([zr,zr+.10,zr+.26,ar-ra-.02,ar-.20,ar,ar+.20,ar+ra+.04,(ar+af)/2-.22,(ar+af)/2+.22,af-ra-.04,af-.20,af,af+.20,af+ra+.02,zf-.22,zf-.08,zf]))
        t=[zs[0]]
        for z in zs[1:]:
            if z-t[-1]>.075: t.append(z)
        t[-1]=zf;zs=t;V=[];idx={};Q=[];K={}
        def nok(p): V.append(p);return len(V)-1
        for i,z in enumerate(zs):
            for j,(x,y) in enumerate(satir(z)):
                e=(x/genis(z));f=np.clip((z-(zf-.62))/.62,0,1);r=np.clip(((zr+.55)-z)/.55,0,1)
                # planda yuvarlak kose: yanlar geride biter
                zz=z-corF*f**1.5*e**3+corR*r**1.5*e**3;xx=x*(1-.055*f**2*(e>.5)-.035*r**2*(e>.5))
                idx[i,j]=nok((xx,y,zz))
        n=len(zs);J=9
        for i in range(n-1):
            for j in range(J-1): Q.append([idx[i,j],idx[i+1,j],idx[i+1,j+1],idx[i,j+1]])
        def kr(a,b,q): K[(min(a,b),max(a,b))]=q
        # burun ve kuyruk yuzu: ust kenar 4 hucre, yan kenar 4 hucre
        def yuz(i,sign,bul,lean):
            T=[idx[i,j] for j in range(5)];Y=[idx[i,4+k] for k in range(5)];G={}
            for a in range(5): G[a,0]=T[a]
            for k in range(5): G[4,k]=Y[k]
            Vt=np.array(V);yt,yb=Vt[T[0]][1],Vt[Y[4]][1]
            for a in range(4):
                for k in range(1,5):
                    q=k/4;x=Vt[T[a]][0]*(1-q)+Vt[Y[k]][0]*(a/4)*q;y=Vt[T[a]][1]*(1-q)+(yb)*q
                    zt=Vt[T[a]][2]*(1-q)+(Vt[Y[k]][2]+(Vt[T[a]][2]-Vt[Y[4]][2])*(1-(a/4)**2.4))*q
                    z=zt+sign*(bul*np.sin(np.pi*min(1,q*.80+.12))*(1-(a/4)**2)+lean*q*(1-(a/4)**2));G[a,k]=nok((x,y,z))
            for a in range(4):
                for k in range(4):
                    f=[G[a,k],G[a+1,k],G[a+1,k+1],G[a,k+1]];Q.append(f if sign<0 else f[::-1])
            for a in range(4): kr(G[a,0],G[a+1,0],g.get('burun_kirim',.9+1.3*B) if sign>0 else g.get('kuyruk_kirim',1.6+.8*B))
            for k in range(3): kr(G[4,k],G[4,k+1],.3+1.2*B)
        yuz(n-1,1,.035+.42*max(0,S['nose'][0]),S['nose'][1]);yuz(0,-1,.03+.30*max(0,S['tail'][0]),S['tail'][1])
        for i in range(n-1):
            kr(idx[i,4],idx[i+1,4],g.get('omuz',.45+1.5*B));kr(idx[i,7],idx[i+1,7],1.0)
            if B>.6: kr(idx[i,3],idx[i+1,3],.8)
        V=rnd(V);Q=np.array(Q)
        # ayna: orta cizgi noktalari ortak
        o=np.abs(V[:,0])<1e-9;M=np.arange(len(V));M[~o]=len(V)+np.arange((~o).sum());V2=np.vstack([V,V[~o]*[-1,1,1]]);Q2=np.vstack([Q,M[Q][:,::-1]])
        K2=dict(K);K2.update({(min(M[a],M[b]),max(M[a],M[b])):q for (a,b),q in K.items()})
        for i in range(4):                                            # olcum hep 4. seviyeden; oyuna 3 (uzakta 2) gider
            V2,Q2,K2=bol(V2,Q2,K2)
            if i==(1 if low else 2): Vg,Qg=V2,Q2
        def duz(V,Q):
            F=ucgen(Q);N=normaller(V,F)
            return (V,F[:,::-1],-N) if (N[:,1]*(V[:,1]>.6)).sum()<0 else (V,F,N)
        s.V,s.F,s.N=duz(Vg,Qg);V2,F,N=duz(V2,Q2);s.zr,s.zf=zr,zf;s.ax=(ar,af);s.R=R;s.genis=genis;s.satir=satir
        s.mx=V2[:,0].max();s.alt=V2[:,1].min()
        q=V2[:,0]>-.02
        s.iV,s.iF,s.iN=V2,F,N;s.o=o=Olcer(V2,N,F)
        def oku(o0,d,e,yedek):
            """tek ya da toplu okuma; isin kacarsa yakin komsudan alir"""
            def f(u,v):
                U,Vv=np.broadcast_arrays(np.asarray(u,float),np.asarray(v,float));sh=U.shape;P=o0(U.ravel(),Vv.ravel());p,_,i=o.at(P,d);k=i<0
                if k.any():
                    for h in(.012,-.012,.03,-.03,.07,-.07):
                        if not k.any(): break
                        q,_,j=o.at(P[k]+np.array(yedek)*h,d);ii=np.flatnonzero(k)[j>=0];p[ii]=q[j>=0];k[ii]=False
                    p[k,e]=s.genis(np.clip(P[k,2],zr,zf)) if e==0 else np.nan_to_num(p[k,e])
                return p[:,e].reshape(sh) if sh else float(p[0,e])
            return f
        s.genis=genis
        s.Z=oku(lambda x,y:np.c_[x,y,np.full(len(x),9.)],[0,0,-1],2,[0,1,0]);s.Zr=oku(lambda x,y:np.c_[x,y,np.full(len(x),-9.)],[0,0,1],2,[0,1,0])
        s.Y=oku(lambda z,x:np.c_[x,np.full(len(z),5.),z],[0,-1,0],1,[0,0,1]);s.X=oku(lambda z,y:np.c_[np.full(len(z),5.),y,z],[-1,0,0],0,[0,1,0])
        zz=np.linspace(V2[:,2].min()+.01,V2[:,2].max()-.01,240);b=np.digitize(V2[:,2],zz);mx=np.array([np.sort(V2[np.abs(V2[:,2]-z)<.035,0])[-4:].mean() for z in zz])
        from scipy.ndimage import gaussian_filter1d;mx=gaussian_filter1d(mx,2.2);s.w=lambda z:np.interp(z,zz,mx)
    def yarim(s):
        """sag yarim ag (x>=0); sol taraf en sonda aynalanir"""
        k=s.V[s.F].mean(1)[:,0]>0;f=s.F[k];v,inv=np.unique(f,return_inverse=True);N=s.N[v].copy();m=np.abs(s.V[v,0])<1e-6;N[m,0]=0;return s.V[v],N/(np.linalg.norm(N,axis=1)[:,None]+1e-12),inv.reshape(-1,3)

class Yuzler:
    """govde.py'nin eski fonksiyon adlarini yeni kabuktan okur."""
    def __init__(s,k):
        s.k=k;S=k.S;s.width=lambda z:k.w(np.asarray(z,float))
        s.surf=lambda z,x:float(k.Y(z,abs(x)))
        s.shoulder=lambda z:np.array([k.satir(float(q))[4][1]-.012 for q in np.atleast_1d(z)]).reshape(np.shape(z)) if np.ndim(z) else k.satir(float(z))[4][1]-.012
        s.yan=lambda z,y:float(k.X(z,y))
    def cap(s,sign):
        k=s.k;S=k.S;z=k.zf if sign>0 else k.zr;H=np.array(k.satir(z)[:5]);kk=.945 if sign>0 else .965
        X=H[:,0]*np.array([1,1,kk,kk,kk]);Yt=H[:,1]-.014;wE=X[-1]*.985;yb=S['sill']+S['tuck'][0 if sign>0 else 1]*.9+.012
        ytop=lambda x:float(np.interp(abs(x),X,Yt));f=k.Z if sign>0 else k.Zr
        def nose(x,y): return float(f(min(abs(x),wE*1.01),max(yb-.01,min(y,ytop(x)))))
        def pt(q0,q): x=q0*wE;return x,yb+(ytop(x)-yb)*q
        return nose,pt,wE,yb,float(Yt.max()),z
