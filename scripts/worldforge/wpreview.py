#!/usr/bin/env python3
"""LR / Istanbul Sokak Yarislari - preview cameras that match Stage.cs.

race : 2.5D side camera (Stage.UpdateRace) at car z  -> pos (8.4, 1.45, z - 0.8), look (-3, 2.05, z), fov ~58
garage: orbit camera (Stage.UpdateGarage) yaw 215 / pitch 7 / dist 6.4 around GaragePos (1.75, 0, -36), fov 40
bet  : Stage.EnterBet camera (0, 1.0, -8.4) looking at (0, 0.85, -2.0), fov 44

Usage: python3 wpreview.py old <track> [out.png]
"""
import math, os, sys, time
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import wrender as wr

FONT = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'


def race_cam(z, fov=58.0):
    return (8.4, 1.45, z - 0.8), (-3.0, 2.05, z), fov


def garage_cam(yaw=215.0, pitch=7.0, dist=6.4, fov=40.0, shift=-0.9):
    c = np.array([1.75, 0.65, -36.0])
    y, p = math.radians(yaw), math.radians(pitch)
    fwd = np.array([math.sin(y) * math.cos(p), -math.sin(p), math.cos(y) * math.cos(p)])
    pos = c - fwd * dist
    if pos[1] < 0.25:
        pos[1] = 0.25
    f = c - pos; f /= np.linalg.norm(f)
    r = np.cross([0, 1.0, 0], f); r /= np.linalg.norm(r)
    pos = pos + r * (-shift)
    return tuple(pos), tuple(c + r * (-shift)), fov


def bet_cam():
    return (0.0, 1.0, -8.4), (0.0, 0.85, -2.0), 44.0


def label(im, text, sub=''):
    d = ImageDraw.Draw(im)
    try:
        f = ImageFont.truetype(FONT, max(14, im.size[0] // 55)); f2 = ImageFont.truetype(FONT, max(11, im.size[0] // 80))
    except Exception:
        f = f2 = None
    d.rectangle([0, 0, im.size[0], im.size[1] // 18 + 8], fill=(0, 0, 0))
    d.text((12, 6), text, fill=(240, 240, 245), font=f)
    if sub:
        d.text((im.size[0] // 2, 9), sub, fill=(170, 175, 190), font=f2)
    return im


def sheet(sc, title, W=960, H=540, ss=2, race_z=-2.4, extra=None):
    """Three panels: race side camera (big), garage 3/4, bet view."""
    t0 = time.time()
    p, t, f = race_cam(race_z)
    a = wr.render(sc, p, t, f, W * 2 // 1, H * 2 // 1 // 1, ss=1)
    p, t, f = garage_cam()
    b = wr.render(sc, p, t, f, W, H, ss=ss)
    p, t, f = bet_cam()
    c = wr.render(sc, p, t, f, W, H, ss=ss)
    out = Image.new('RGB', (W * 2, H * 3), (0, 0, 0))
    out.paste(a, (0, 0)); out.paste(b, (0, H * 2)); out.paste(c, (W, H * 2))
    label(out, title, '%d tris in scene, %.0fs' % (sc.tris, time.time() - t0))
    return out


if __name__ == '__main__':
    import wload
    mode, tid = sys.argv[1], sys.argv[2]
    out = sys.argv[3] if len(sys.argv) > 3 else '/tmp/%s_%s.png' % (tid, mode)
    sc = wload.old_track_scene(tid)
    im = sheet(sc, tid + (' (yeni)' if 'yeni' in out else ' (mevcut)'))
    im.save(out)
    print(out)
