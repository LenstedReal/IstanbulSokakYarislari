"""Bosphorus timing boards and open-air pit. Coordinates in Unity metres."""
from pathlib import Path
import sys
import math
import numpy as np
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from carforge_isy import Store,rbox,GlbOut
ROOT=Path(__file__).resolve().parents[2]/'unity-game/Assets/_Project/Resources/World'
PALETTE={
    'graphite':([.033,.044,.067],.68,.31,[0,0,0]),
    'ceramic':([.19,.23,.29],.42,.36,[0,0,0]),
    'amber':([.95,.23,.015],.16,.28,[1,.21,.008]),
    'ice':([.74,.88,1],.03,.25,[.55,.81,1]),
}

def build(garage):
    st=Store()
    def bar(color,x,y,z,w,h,d,angle=0):
        c,s=math.cos(angle),math.sin(angle)
        v,f=rbox((-x,y,z),(w,h,d),0,0,np.array([[c,0,s],[0,1,0],[-s,0,c]]))
        st.add('Pier',color,v,f,smooth=30)
    if garage:
        # Segmented flush guide lights leave the tyre contact plane clear.
        for i in range(96):
            a=2*math.pi*i/96
            for radius,width,col in [(3.11,.17,'graphite'),(3.12,.029,'amber' if i%24<6 else 'ice'),(2.89,.023,'ceramic')]:
                bar(col,1.75+radius*math.cos(a),.009 if col=='graphite' else .016,-36+radius*math.sin(a),width,.006,radius*.061,a)
        for z in [-39.6,-32.4]:
            for x in [-.54,4.04]:
                bar('graphite',x,.012,z,.76,.012,.11)
                bar('amber',x,.022,z,.69,.006,.046)
    else:
        # One seven-segment distance board per hectometre. Outside the four lanes.
        segments=['abcdef','bc','abdeg','abcdg','bcfg','acdfg','acdefg','abc','abcdefg']
        for m in range(100,801,100):
            x=-5.42
            bar('graphite',x,1.08,m,.15,1.85,.12)
            bar('ceramic',x,.29,m,.29,.30,.31)
            bar('graphite',x,1.87,m,.16,.96,1.69)
            bar('amber',x+.089,1.46,m,.018,.039,1.61)
            for digit,offset in zip(str(m),[-.48,0,.48]):
                for seg in segments[int(digit)]:
                    ix='abcdefg'.index(seg)
                    hor=seg in 'adg'
                    dz=[0,.16,.16,0,-.16,-.16,0][ix]
                    dy=[.30,.15,-.15,-.30,-.15,.15,0][ix]
                    bar('ice',x+.092,1.91+dy,m+offset+dz,.016,.046 if hor else .247,.28 if hor else .046)
            for j in range(5):
                bar('amber',-4.82,.014,m-6+j,.11,.01,.61)
    name='QuayPit' if garage else 'QuayTiming'
    g=GlbOut('LR Quay')
    for key,(base,metal,rough,emit) in PALETTE.items():
        g.material(dict(name=key,pbrMetallicRoughness=dict(baseColorFactor=base+[1],metallicFactor=metal,roughnessFactor=rough),emissiveFactor=emit))
    mesh=g.mesh(name,[(m,v,n,None,f) for m,v,n,f in st.merged()['Pier']])
    print(name,g.write(str(ROOT/(name+'.bytes')),g.node(name,mesh)))

if __name__=='__main__':
    build(True)
    build(False)
