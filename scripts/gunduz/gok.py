#!/usr/bin/env python3
"""Gunduz gok kubbesi dokusu (ust yarim kure, 2048x512, yatayda dikissiz). Renkler ufuk.py ile ayni."""
import os,numpy as np
from PIL import Image
from scipy import ndimage as N
R=os.path.dirname(os.path.abspath(__file__))+'/../../unity-game/Assets/_Project/Resources/World/'
C=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)])/255.
W,H=2048,512
Z={'sabah':('6F95BE','86A9CC','F4D6B6','FFE6C4'),'ogle':('3F7FC4','5C9BD6','D3E6F2','FFFFFF'),'aksam':('2A3460','414C7E','F2955A','FFBE82')}
rn=np.random.default_rng(21);e=np.linspace(1,0,H)[:,None]      # 1 tepe .. 0 ufuk
def g(a,b):
    k=rn.standard_normal((a,b));x=np.linspace(0,b,W,endpoint=False);y=np.linspace(0,a-1,H);yy,xx=np.meshgrid(y,x,indexing='ij');return N.map_coordinates(k,[yy,xx],order=3,mode='grid-wrap')
n=sum(g(a,b)*k for a,b,k in((5,10,1),(9,22,.55),(18,48,.34),(36,100,.2),(80,230,.11)));n=(n-n.mean())/n.std()
b=np.clip((n-.45)*.8,0,1)**1.1*np.clip(e/.10,0,1)*np.clip((1-e)/.35,0,1)
golge=np.clip((N.gaussian_filter(np.roll(n,14,0),6)-.5)*.5,0,1)*.20
for z,(ze,tp,uf,gn) in Z.items():
    ze,tp,uf,gn=map(C,(ze,tp,uf,gn));im=np.repeat(uf+(tp-uf)*np.clip(e/.34,0,1)**.62+(ze-tp)*np.clip((e-.34)/.66,0,1),W,1).reshape(H,W,3) if False else (uf+(tp-uf)*(np.clip(e/.34,0,1)**.62)[...,None]+(ze-tp)*np.clip((e-.34)/.66,0,1)[...,None])*np.ones((1,W,1))
    im=im+(gn*(1-golge[...,None])-im)*(b*.78)[...,None];Image.fromarray((np.clip(im,0,1)*255+.5).astype(np.uint8)).save(R+f'ufuk_gok_{z}.jpg',quality=88)
