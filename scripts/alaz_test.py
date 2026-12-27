"""Check the two presentation meshes, including wheel contact and branding anchors."""
from pathlib import Path
import sys
from isy_glb import GlbIn
import numpy as np
root=Path(sys.argv[1]) if len(sys.argv)>1 else Path(__file__).resolve().parents[1]/'unity-game/Assets/_Project/Resources/Cars'
def inspect(path):
    g=GlbIn(path)
    names={n['name'] for n in g.J['nodes']}
    assert {'StreetDriver','EmblemMountFront','EmblemMountRear'} <= names
    assert {'Cockpit','Dash','Center','PlateMountFront','PlateMountRear','Plate_Front','Plate_Rear','Emblem_Front','Emblem_Rear','Underbody'}<=names
    total=0
    wheels={}
    for node,mat,v,n,uv,indices in g.world_prims():
        assert np.isfinite(v).all() and np.isfinite(n).all()
        assert indices.min()>=0 and indices.max()<len(v)
        if mat=='tire':
            assert abs(v[:,1].min())<.0001
            wheels[node]=g.node(node)[1]['translation']
        if mat in ('logo','plate','Center','Dash'):
            assert uv is not None and np.isfinite(uv).all()
            assert g.image_of_material(mat) is not None
        if mat=='glass':
            assert g.material(mat)['alphaMode']=='BLEND'
        total+=len(indices)
    assert len(wheels)==4
    print(path.name,total,'triangles')
    return wheels,total
def pair(a,b):
    wa,x=inspect(a)
    wb,y=inspect(b)
    assert wa==wb and y<x
    return x,y

if __name__=='__main__':
    from series import series
    for cid in series:
        ext = '.bytes' if (root/(cid+'.bytes')).exists() else '.glb'
        pair(root/(cid+ext),root/(cid+'_lod1'+ext))
