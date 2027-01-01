"""SIMSEK R ve RUZGAR S: koltuk, baslik ve surucu govdeyi/tavani deliyordu; iceri sigdirilir. Bir kez calistirilir (Driver_Head extras.sigdi isareti)."""
import json,struct,sys
from pathlib import Path
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
C=Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources/Cars'
# koltuk kaymasi (y,z), surucu govdesi olcegi + sabit nokta, kafa kaymasi (y,z), koltuk secim kutusu (z ust siniri)
AY=dict(simsek_r=dict(k=(-.085,.03),s=.93,p=(.366,.52,.10),h=(-.040,.012),z=-.02),ruzgar_s=dict(k=(-.10,.15),dar=.74,s=.95,p=(.366,.55,-.28),h=(-.010,.055),z=-.38))
def isle(ad,a):
    y=C/(ad+'.bytes');b=y.read_bytes();n=struct.unpack('<I',b[12:16])[0];j=json.loads(b[20:20+n]);B=bytearray(b[28+n:]);nd={x['name']:x for x in j['nodes'] if 'name' in x};H=nd['Driver_Head']
    if H.get('extras',{}).get('sigdi'):return
    for p in j['meshes'][nd['Cockpit']['mesh']]['primitives']:
        q=j['accessors'][p['attributes']['POSITION']];ix=j['accessors'][p['indices']];of=lambda q:j['bufferViews'][q['bufferView']].get('byteOffset',0)+q.get('byteOffset',0)
        V=np.frombuffer(B,'<f4',q['count']*3,of(q)).reshape(-1,3).copy();I=np.frombuffer(B,{5125:'<u4',5123:'<u2'}[ix['componentType']],ix['count'],of(ix)).reshape(-1,3)
        _,k=np.unique(V.round(4),axis=0,return_inverse=True);k=k.reshape(-1);e=np.concatenate([I[:,[0,1]],I[:,[1,2]]]);m,l=connected_components(coo_matrix((np.ones(len(e)),(k[e[:,0]],k[e[:,1]])),shape=(k.max()+1,)*2),directed=False);l=l[k]
        for c in range(m):
            w=l==c;lo,hi=V[w].min(0),V[w].max(0)
            if abs(lo[0]+hi[0])/2>.12 and max(abs(lo[0]),abs(hi[0]))<.63 and hi[2]<a['z'] and hi[1]>.33 and lo[2]<a['z']-.1 and hi[2]-lo[2]<.55:V[w]+=np.array([0,a['k'][0],a['k'][1]-(.10 if 'dar' in a and hi[1]-lo[1]>.45 and hi[0]-lo[0]<.12 else 0)],'f4');mx=.345*np.sign(lo[0]+hi[0]);V[w,0]=mx+(V[w,0]-np.sign(mx)*.37)*a.get('dar',1.) if 'dar' in a else V[w,0]
        B[of(q):of(q)+V.nbytes]=V.astype('<f4').tobytes();q['min']=V.min(0).tolist();q['max']=V.max(0).tolist()
    s,p=a['s'],np.array(a['p']);nd['StreetDriver']['translation']=(p*(1-s)).tolist();nd['StreetDriver']['scale']=[s]*3
    t=H['translation'];H['translation']=[t[0],t[1]+a['h'][0],t[2]+a['h'][1]];H['extras']={'sigdi':1}
    h=json.dumps(j,separators=(',',':')).encode();h+=b' '*(-len(h)%4);y.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(h)+len(B),len(h),0x4e4f534a)+h+struct.pack('<II',len(B),0x4e4942)+B)
def olc(ad):
    from isy_glb import GlbIn
    pr=[(nn,mn,V,I) for nn,mn,V,N,UV,I in GlbIn(C/(ad+'.bytes')).world_prims()];tri=np.concatenate([V[I] for nn,mn,V,I in pr if nn in('Body','Aero')])
    for ad2,sec in(('kafa',lambda nn,mn,V:nn=='Driver_Head'),('govde',lambda nn,mn,V:nn=='StreetDriver'),('koltuk',lambda nn,mn,V:nn=='Cockpit' and mn in('seat','trim'))):
        P=np.concatenate([V for nn,mn,V,I in pr if sec(nn,mn,V)]);P=P[P[:,1]>np.percentile(P[:,1],55)];P=np.unique(P.round(2),axis=0);w=(-9,None)
        for p in P:
            a,b,d=tri[:,0],tri[:,1],tri[:,2];s=lambda u,v:(v[:,0]-u[:,0])*(p[2]-u[:,2])-(v[:,2]-u[:,2])*(p[0]-u[:,0]);q=[s(a,b),s(b,d),s(d,a)];m=((q[0]>=0)&(q[1]>=0)&(q[2]>=0))|((q[0]<=0)&(q[1]<=0)&(q[2]<=0))
            if not m.any():continue
            S=sum(q);S=np.where(abs(S)<1e-12,1,S);y=((q[1]*a[:,1]+q[2]*b[:,1]+q[0]*d[:,1])/S)[m].max()
            if y<p[1]-.3:continue      # ust acik: altta kalan zemin
            if p[1]-y>w[0]:w=(p[1]-y,p)
        print(ad,ad2,'tasma',round(float(w[0]),3),w[1])
if __name__=='__main__':
    for c in AY:
        for l in('','_lod1'):
            if len(sys.argv)<2:isle(c+l,AY[c])
        olc(c)
