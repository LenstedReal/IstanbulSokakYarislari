"""Rebuild the driver node in the v5 fleet. Preserves the GLB's original materials and transforms."""
from pathlib import Path
import json,struct
import numpy as np
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from isy_glb import GlbIn,GlbOut
root=Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources/Cars'

def split_part(m,v,n,u,f,pivot):
    # Never cut triangles across collar/hood. Join coincident seam vertices for classification only.
    _,ids=np.unique(v.round(5),axis=0,return_inverse=True)
    i=ids.reshape(-1)[f]
    adj=coo_matrix((np.ones(i.size),(i.ravel(),np.roll(i,1,1).ravel())),shape=(ids.max()+1,)*2)
    _,labels=connected_components(adj,directed=False)
    labels=labels[ids.reshape(-1)]
    head=np.zeros(len(v),bool)
    if m in ('maskAlloy','hl_house','drl'):head[:]=True
    elif m in ('liner','jacket'):
        for part in np.unique(labels):
            q=labels==part
            if v[q,1].max()>pivot[1]+.045:head[q]=True
    assert (head[f]==head[f[:,0,None]]).all()
    for use in [False,True]:
        tris=f[head[f[:,0]]==use]
        if not len(tris):continue
        keep,inv=np.unique(tris,return_inverse=True)
        yield use,(m,v[keep]-(pivot if use else 0),n[keep],None if u is None else u[keep],inv.reshape(-1,3))

def build(path):
    g=GlbIn(path)
    j=g.J
    if g.nodes_named('Driver_Head'):return
    _,driver=g.node('StreetDriver')
    parts=g.mesh_prims(driver['mesh'])
    mask=next(v for m,v,*_ in parts if m=='maskAlloy')
    pivot=np.array([np.mean([mask[:,0].min(),mask[:,0].max()]),mask[:,1].min()+.008,mask[:,2].max()-.147])
    groups=[[],[]]
    for part in parts:
        for k,arr in split_part(*part,pivot):groups[k].append(arr)
    assert {'jacket','maskAlloy','drl','hl_house','liner'} <= {m for m,*_ in groups[1]}
    assert 'silhouette' in {m for m,*_ in groups[0]}
    writer=GlbOut()
    writer.matindex={m['name']:i for i,m in enumerate(j['materials'])}
    writer.views=j['bufferViews'];writer.accessors=j['accessors'];writer.bin=bytearray(g.bin)
    # Reuse original driver mesh slot, then compact unused accessors and binary views.
    writer.mesh('StreetDriver',groups[0]);writer.mesh('Driver_Head',groups[1])
    j['meshes'][driver['mesh']]=writer.meshes[0]
    driver.setdefault('children',[]).append(len(j['nodes']))
    j['nodes'].append(dict(name='Driver_Head',mesh=len(j['meshes']),translation=pivot.tolist()))
    j['meshes'].append(writer.meshes[1])
    prim=[p for mesh in j['meshes'] for p in mesh['primitives']]
    acc=j['accessors']; raw=writer.bin
    removed=0
    for p in prim:
        def read(k,dtype,dim):
            a=acc[k];view=writer.views[a['bufferView']]
            return np.frombuffer(raw,dtype,count=a['count']*dim,offset=view.get('byteOffset',0)+a.get('byteOffset',0)).reshape(-1,dim)
        v=read(p['attributes']['POSITION'],'<f4',3).astype('f8')
        idx=acc[p['indices']]
        f=read(p['indices'],{5125:'<u4',5123:'<u2'}[idx['componentType']],1).reshape(-1,3).copy()
        a,b,c=v[f[:,0]],v[f[:,1]],v[f[:,2]]
        ok=np.linalg.norm(np.cross(b-a,c-a),axis=1)>=1e-10
        if not ok.all():
            assert ok.any()
            removed+=int((~ok).sum())
            p['indices']=writer._acc(f[ok].astype('<u4').ravel(),5125,'SCALAR',34963)
    used=sorted({p['indices'] for p in prim}|{a for p in prim for a in p['attributes'].values()})
    lookup={x:i for i,x in enumerate(used)}
    j['accessors']=[acc[x] for x in used]
    for p in prim:
        p['indices']=lookup[p['indices']]
        p['attributes']={k:lookup[v] for k,v in p['attributes'].items()}
    refs=j['accessors']+j.get('images',[])
    buf=bytearray();views=[];indices={}
    for r in refs:
        old=r['bufferView']
        if old not in indices:
            view=writer.views[old]
            off=view.get('byteOffset',0)
            indices[old]=len(views)
            views.append(dict(view,byteOffset=len(buf)))
            buf.extend(raw[off:off+view['byteLength']]);buf.extend(bytes(-len(buf)%4))
        r['bufferView']=indices[old]
    j['bufferViews']=views;j['buffers'][0]['byteLength']=len(buf)
    header=json.dumps(j,separators=(',',':')).encode()
    header+=b' '*(-len(header)%4)
    out=path.with_suffix('.pending')
    out.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(header)+len(buf),len(header),0x4e4f534a)+header+struct.pack('<II',len(buf),0x4e4942)+buf)
    check=GlbIn(out)
    assert len(check.nodes_named('Driver_Head'))==1
    for node,m,v,n,uv,f in check.world_prims():
        assert np.isfinite(v).all() and f.min()>=0 and f.max()<len(v)
    out.replace(path)
    print(path.stem,removed,flush=True)

if __name__=='__main__':
    cars=sorted(root.glob('*.bytes'))
    assert len(cars)==42
    for p in cars:build(p)
