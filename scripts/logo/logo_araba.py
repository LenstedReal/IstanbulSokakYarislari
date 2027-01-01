import kart_yeni as K,numpy as np,cv2,math,sys
from isin import Sahne,seviye,son
import isy_render as IR
def ortam():
    H,W=256,512;v=(np.arange(H)+.5)/H;u=(np.arange(W)+.5)/W;U,V=np.meshgrid(u,v);E=np.zeros((H,W,3),'f4')+np.array([.10,.10,.11]);E[V>.5]*=.35
    def soft(u0,v0,wu,wv,c):
        d=np.minimum(abs(U-u0),1-abs(U-u0));m=1/(1+np.exp((d-wu)/.012))*1/(1+np.exp((abs(V-v0)-wv)/.012));E[:]+=m[...,None]*np.array(c)
    soft(.25,.14,.5,.07,(1.5,1.52,1.6));soft(.0,.37,.05,.07,(1.8,1.8,1.9));soft(.5,.37,.05,.07,(1.8,1.8,1.9));return seviye(E)
W=1300;H=780
for ad_,boya in(('kirmizi',None),('siyah',(.012,.012,.014))):
    P,N,U,T,MI,mats,ad,k=K.yukle(K.C+'alaz_x1.bytes');keep=[i for i in range(len(P)) if ad[MI[i][0]].lower() not in('suit','helmet','visor','jacket','skin','glove','gloves','mask')]
    # surucuyu cikar
    off=0;Q=[[],[],[],[],[]];kk=0;s0=0
    for i in range(len(P)):
        if i in keep:Q[0].append(P[i]);Q[1].append(N[i]);Q[2].append(U[i]);Q[3].append(T[i]-s0+kk);Q[4].append(MI[i]);kk+=len(P[i])
        s0+=len(P[i])
    if boya:
        for q,n in zip(mats,ad):
            if n=='paint':q['base']=np.array(boya)
    a=[np.concatenate(q) for q in Q]
    e=np.array([.85,.66,6.5]);t=np.array([.0,.60,0]);r,u,f=IR.look(e,t);fl=.5*H/math.tan(math.radians(19.5)/2);kam=np.concatenate([e,r,u,f]).astype('f4')
    S=Sahne(*a,mats,ad,env=ortam());o,em,_=S.ham(kam,fl,W,H,28,4,L=(-.2,1,.7),key=(1.3,1.3,1.35),yumusak=.3,zemin=0,gece=0);im=np.asarray(son(o*1.05,em*.12))
    d=[]
    for v in(0.,1.):
        m=[dict(base=(0,0,0),metal=0,rough=1.) for _ in mats];d.append(Sahne(*a,m,ad,env=np.full((1,2,4,3),v,'f4')).ham(kam,fl,W,H,16,1,L=(0,1,0),key=(0,0,0),zemin=0)[0][...,0])
    al=np.clip(1-(d[1]-d[0])/max(d[1][3,3],1e-6),0,1);im=cv2.fastNlMeansDenoisingColored(im.copy(),None,2,2,5,13);cv2.imwrite(f'logo/araba_{ad_}.png',np.dstack([im[...,::-1],(al*255).astype('u1')]));print(ad_,flush=True)
