"""Inspect actual vehicle meshes before Unity attaches branding and race effects."""
from pathlib import Path
import sys
import carforge_isy as forge
from isy_render import render_sheet

if __name__ == '__main__':
    target = Path(sys.argv[1])
    target.mkdir(exist_ok=True, parents=True)
    for car in ('alaz_x1','kivilcim_88'):
        src=Path(forge.CARS) / (car+'_v2.bytes')
        if not src.exists():
            src=src.with_name(car+'.bytes')
        render_sheet(str(src), str(target/f'ISY-{car}.png'), car.upper().replace('_',' '), ss=1)
