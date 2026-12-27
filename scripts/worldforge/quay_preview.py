"""Offline mesh previews using the project's world renderer. Unity adds HUD and badges separately."""
from pathlib import Path
import sys
import wload as wl
import wpreview as wp
import wrender as wr
out=Path(sys.argv[1])
out.mkdir(parents=True, exist_ok=True)
for garage in (True,False):
    scene=wr.Scene()
    wl.env_from_track(scene,wl.OLD_TRACKS['bogaz'])
    folder=Path(wl.RES)/'World'
    wl.add_glb(scene,str(folder/'bogaz.bytes'))
    wl.add_glb(scene,str(folder/('QuayPit.bytes' if garage else 'QuayTiming.bytes')))
    if garage:
        wl.add_car(scene,'alaz_x1.bytes',(1.75,0,-36))
        view=wp.garage_cam(yaw=222,pitch=15,shift=0)
    else:
        wl.add_car(scene,'kivilcim_88.bytes',(1.25,0,98))
        wl.add_car(scene,'alaz_x1.bytes',(-1.25,0,100))
        view=wp.race_cam(99)
    frame=wr.render(scene.finalize(),*view,W=1120,H=630,ss=1,rain=not garage)
    frame.save(out/('ISY-pit.jpg' if garage else 'ISY-bogaz.jpg'),quality=95)
