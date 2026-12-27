"""Render from the actual GLBs. Preview only, no simulation or Unity HUD."""
import sys
from pathlib import Path
import numpy as np
import wload as wl,wrender as wr
from city import NAMES,OUT
track,output=sys.argv[1:3]
hero=len(sys.argv)>3
sc=wl.old_track_scene(track,-48,65,False)
wl.add_glb(sc,str(OUT/(NAMES[track]+'.bytes')))
wl.add_car(sc,'alaz_x1.bytes',(1.75,0,-2.4))
wl.add_car(sc,'poyraz_zr.bytes',(-1.75,0,-.18))
sc.finalize()
for m in sc.mats:
    if m['name'].endswith('glass'):m['smooth']=.95
    if 'tabela' in m['name'] or 'f_' in m['name']:m['ecol']*=.47
sc.lights=[(x,y*np.array([.37,.49,.7]),z) for x,y,z in sc.lights]
sc.env.update(amb_sky=(.34,.4,.56),amb_eq=(.22,.25,.34),moon=(.24,.32,.55))
if hero:
    view=((6.91,.89,3.7),(.8,1.11,-2.04),39)
else:
    view=((8.5,1.02,-1.1),(-2,1.24,-1.98),44)
frame=wr.render(sc,*view,W=1920 if hero else 1024,H=1080 if hero else 576,ss=1)
frame.save(output,quality=95)
