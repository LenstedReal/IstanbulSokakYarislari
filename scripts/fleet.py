"""Build standalone 21-car model archive. No repository or game changes."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import tempfile,subprocess,sys
from series import series
from alaz_test import pair
here=Path(__file__).resolve().parent
dest=Path(sys.argv[1]).resolve()
dest.mkdir(exist_ok=True,parents=True)
keys=list(series)
def render(src,out,angle,size,spp):
    subprocess.run(['blender','-b','-t','2','--python-exit-code','1','-P',here/'alaz_studio.py','--',src,out,angle,str(size),str(spp)],stdout=subprocess.DEVNULL,check=True)
    assert out.stat().st_size>10000
with tempfile.TemporaryDirectory() as tmp, ZipFile(dest/'LR21.zip','w',compression=ZIP_DEFLATED,compresslevel=4) as z:
    for key in ['alaz_x1','bozkurt_x','ruzgar_s','yildirim_hb','pars_400','koray_v8']+[k for k in keys if k not in ('alaz_x1','bozkurt_x','ruzgar_s','yildirim_hb','pars_400','koray_v8')]:
        paths=[]
        for suffix,args in [('',[]),('_lod1',['--low'])]:
            path=Path(tmp)/(key+suffix+'.glb')
            subprocess.run([sys.executable,here/'alaz_gt.py',path,'--id',key,*args],check=True)
            paths.append(path)
        pair(*paths)
        for p in paths:z.write(p,'GLB/'+p.name)
        img=dest/(key+'.jpg')
        render(paths[0],img,'race',960,9)
        z.write(img,'Preview/'+img.name)
        if key=='alaz_x1':
            for angle in ['rearbadge','badge']:
                out=dest/('LR-'+angle+'.jpg')
                render(paths[0],out,angle,850,7)
                z.write(out,'Preview/'+out.name)
        for p in paths:p.unlink()
        print('READY',key,flush=True)
