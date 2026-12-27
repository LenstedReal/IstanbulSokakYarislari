"""Mesh additions in wheel-local and vehicle-local metres."""
import numpy as np

def rolling_stock(prims, f, style):
    """Turn the tyre on its axle. Crown grooves, bead and shoulders use actual profiles."""
    tire=next(p[1] for p in prims if p[0]=='tire')
    rx=float(np.max(np.abs(tire[:,0])))
    r=float(tire[:,1].max())
    rim=next(p[1] for p in prims if p[0]=='rim')
    bead=min(.84,float(np.max(np.abs(rim[:,1])))/r-.009)
    outer=[(.76,bead),(.88,bead+.008),(.97,bead+.024),(1,.89),(.99,.92),(.955,.953),(.88,.981),(.78,.997)]
    profile=outer+[(.56,1),(.525,.987),(.49,1),(.215,1),(.18,.986),(.15,1)]
    profile=profile+[(-x,y) for x,y in profile[::-1]]+[profile[0]]
    def spin(profile,steps):
        t=np.linspace(0,np.pi*2,steps+1)
        pts=np.array([np.stack([np.full_like(t,x*rx),np.cos(t)*y*r,np.sin(t)*y*r],1) for x,y in profile])
        V=pts.reshape(-1,3)
        F=np.vstack(f.grid_faces(*pts.shape[:2]))
        # Along +radius at outer crown.
        V,F,N=f.autosmooth(V,F,53)
        uv=np.stack((V[:,0]/(2*rx)+.5,np.arctan2(V[:,1],V[:,2])/(2*np.pi)+.5),1)
        return V,F,N,uv
    V,F,N,uv=spin(profile,64+8*(style%3))
    result=[('tire',V,N,uv,F)]
    for mat,v,n,u,idx in prims:
        if mat=='tire': continue
        if mat=='rotor':
            v=v.copy()
            v[:,1:]*=min(1.,.84*bead*r/np.max(np.linalg.norm(v[:,1:],axis=1)))
        result.append((mat,v,n,u,idx))
    return result

def chassis(st,s,f):
    def tube(a,b,r,m='metal',mirror=True):
        V,F=f.cyl(a,b,r,seg=12,up=(0,0,1))
        st.add('Body',m,V,F,smooth=45,mirror=mirror)
    def pad(pos,size,mat):
        V,F=f.rbox(pos,size,.008,1)
        st.add('Body',mat,V,F,smooth=42)
    y=s['floor']
    # Undertray, longitudinal ribs, inner rails, transmission tunnel.
    pad((0,y+.026,0),(1.08,.045,1.95),'liner')
    for side in [-1,1]:
        for i in range(3):
            pad((side*(.26+.087*i),y+.005,0),(.024,.017,1.72),'trim')
        pad((side*.49,y+.05,0),(.068,.085,2.45),'trim')
    for ax in ('f','r'):
        z=s['zw_'+ax]
        x=s['wx_'+ax]-s['tw']/2-.025
        pad((0,y+.069,z),(.92,.104,.128),'trim')
        for d in [-1,1]:
            tube((.34,y+.071,z+.215*d),(x,y+.088,z),.022,'trim')
        tube((.16,s['wy'],z),(x+.058,s['wy'],z),.025)
        tube((x-.065,y+.083,z),(x-.12,s['wy']+.18,z),.038,'trim')
        for i in range(6):
            h=s['wy']-.046+i*.029
            tube((x-.092,h,z),(x-.092,h+.011,z),.057)
    for p in s['src']['fx']:
        x,ey,z=p
        tube((x,ey+.012,z+.255),(x*.58,y+.055,s['zw_r']+.23),.033,'metal',False)
        pad((x*.58,y+.05,s['zw_r']+.21),(.114,.078,.34),'metal')
