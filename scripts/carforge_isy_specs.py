"""Per-car parameter sets for carforge_isy.py (glTF space: +Z front, +X left, metres)."""

CARSPEC = {}

# ------------------------------------------------------------------------------------------ yildirim_hb
# Kobalt mavi genis govde hot hatch (blueprint 500e3bc3): 5 kapi, siyah tavan, civatali camurluk
# genisleticileri, buyuk petek izgara, keskin LED farlar, cati ucunda kanat, orta egzoz.
CARSPEC['yildirim_hb'] = dict(
    floor=0.145, floor_f=0.06, floor_r=0.05,
    plan=[(-1.70, 0.855), (-1.28, 0.868), (0.0, 0.872), (1.30, 0.866), (1.72, 0.85)],
    flare=0.055, flare_k=1.35, flare_top=0.75,
    top=[(-1.76, 1.03), (-1.71, 1.04), (0.95, 1.02), (1.10, 1.012), (1.30, 1.0), (1.50, 0.982), (1.72, 0.935)],
    belt=[(-1.76, 1.0), (-1.6, 1.05), (-1.4, 1.075), (-1.0, 1.07), (0.0, 1.01), (0.95, 0.968), (1.30, 0.955), (1.72, 0.905)],
    y_rk=0.27, y_mid=0.47, y_fl=0.68, d_sh=0.06, tuck=0.05, tumble=0.03, bt_in=0.045, crown=0.04,
    z_wb=0.95, z_wt=0.12, z_rt=-1.30, z_rb=-1.71, z_rr=-1.76,
    roof=[(0.95, 1.02), (0.70, 1.16), (0.45, 1.285), (0.12, 1.405), (-0.30, 1.445), (-0.80, 1.45), (-1.30, 1.43),
          (-1.50, 1.27), (-1.71, 1.04)],
    roof_x=[(0.12, 0.655), (-0.8, 0.675), (-1.30, 0.64)],
    roof_mat='dlo', pillar_mat='dlo', bpillar=(-0.07, -0.17), z_ge=-1.26, slant=[(-1.26, 0.10)], z_ab=0.82,
    doors=4, door_cuts=[0.86, -0.12, -0.90], handles=[0.02, -0.80],
    hood=(0.60, 1.66), fuel_z=-1.06,
    front=dict(prof=[(0.0, 0.0), (0.05, 0.27), (0.12, 0.40), (0.30, 0.425), (0.55, 0.418), (0.70, 0.395), (0.80, 0.355),
                     (0.86, 0.32), (0.93, 0.19), (1.0, 0.0)], p=3.4, nc=22, nr=22, chin=0.2,
               open=[dict(k=[(0.0, 0.585, 0.815), (0.30, 0.585, 0.815), (0.42, 0.635, 0.765)], depth=0.06, lattice=True, cell=0.064),
                     dict(k=[(0.0, 0.235, 0.425), (0.30, 0.235, 0.425), (0.40, 0.26, 0.41)], depth=0.055, lattice=True, cell=0.056),
                     dict(k=[(0.53, 0.27, 0.50), (0.78, 0.235, 0.58)], depth=0.055, lattice=True, cell=0.05)]),
    rear=dict(prof=[(0.0, 0.0), (0.05, 0.20), (0.13, 0.275), (0.36, 0.28), (0.40, 0.262), (0.62, 0.25), (0.80, 0.215), (0.90, 0.17), (0.96, 0.09), (1.0, 0.0)],
              p=3.6, nc=20, nr=20, chin=0.33,
              open=[dict(k=[(0.0, 0.17, 0.33), (0.58, 0.17, 0.33)], depth=0.07, back='trim', wall='trim'),
                    dict(k=[(0.66, 0.36, 0.43), (0.80, 0.34, 0.47)], depth=0.03, back='trim')]),
    head=[dict(kind='house', pts=[(0.43, 0.70), (0.56, 0.735), (0.70, 0.765), (0.80, 0.78)], w=0.075),
          dict(kind='led', pts=[(0.43, 0.733), (0.56, 0.768), (0.70, 0.798), (0.81, 0.812)], w=0.011, h=0.004),
          dict(kind='led', pts=[(0.43, 0.733), (0.455, 0.69), (0.50, 0.672)], w=0.009, h=0.004),
          dict(kind='lens', pts=[(0.585, 0.73, 0.024), (0.67, 0.75, 0.021)])],
    tail=[dict(kind='house', pts=[(0.40, 0.905), (0.58, 0.925), (0.79, 0.935)], w=0.075),
          dict(kind='led', pts=[(0.40, 0.93), (0.58, 0.952), (0.79, 0.962)], w=0.012, h=0.004),
          dict(kind='led', pts=[(0.40, 0.93), (0.43, 0.888), (0.60, 0.885)], w=0.008, h=0.003)],
    wing=dict(span=1.36, chord=0.26, y=1.555, z=-1.36, aoa=10, up_x=0.42, base_y=1.395, base_z=-1.40, ep_h=0.17, sweep=0.04),
    vents=[dict(box=(0.36, 0.55, 1.20, 1.42), skew=0.05, louvres=4)],
    gills=[dict(box=(0.84, 0.91, 0.50, 0.70), n=2, slant=0.03)],
    overfender=True, rivets=True, of_out=0.024, of_w=0.065, canards=False, splitter=0.05,
    exhaust='round', ex_r=0.045, mirror_dz=0.15,
)

# ------------------------------------------------------------------------------------------ koray_v8
# Bakir-turuncu cift seritli GT coupe (blueprint 7e5b410a): uzun kaput, on yuzde tam genislik LED "vizor"
# bandi, on camurluk arkasinda solungac, kammback kuyruk + ducktail, tam genislik stop bandi, dortlu egzoz.
CARSPEC['koray_v8'] = dict(
    floor=0.15, floor_f=0.06, floor_r=0.05, z_ff=2.0, z_rr=-2.08,
    plan=[(-2.0, 0.875), (-1.36, 0.885), (0.0, 0.89), (1.40, 0.885), (2.0, 0.875)],
    flare=0.04, flare_f=0.035, flare_r=0.06, flare_k=1.45, flare_top=0.55,
    top=[(-2.0, 1.035), (-1.80, 1.05), (-1.55, 1.07), (0.80, 0.985), (1.30, 0.99), (1.70, 0.985), (2.0, 0.965)],
    belt=[(-2.0, 0.985), (-1.6, 1.01), (-1.0, 1.0), (0.0, 0.975), (0.8, 0.955), (1.4, 0.955), (2.0, 0.93)],
    y_rk=0.28, y_mid=0.50, y_fl=0.74, d_sh=0.07, tuck=0.055, tumble=0.04, bt_in=0.05, crown=0.035, scallop=0.022,
    z_wb=0.80, z_wt=0.04, z_rt=-0.78, z_rb=-1.55,
    roof=[(0.80, 0.985), (0.60, 1.085), (0.30, 1.205), (0.04, 1.282), (-0.35, 1.315), (-0.78, 1.29), (-1.10, 1.20), (-1.55, 1.07)],
    roof_x=[(0.04, 0.62), (-0.35, 0.64), (-0.78, 0.61)],
    roof_mat='paint', pillar_mat='dlo', z_ge=-1.02, slant=[(-1.02, 0.16)], z_ab=0.66,
    door_cuts=[0.93, -0.55], handles=[-0.42], hood=(0.66, 1.98), trunk=(0.62, -1.98), fuel_z=-1.1,
    stripes=(0.055, 0.185), stripe_le=0.86,
    front=dict(prof=[(0.0, 0.0), (0.05, 0.30), (0.12, 0.42), (0.30, 0.44), (0.60, 0.44), (0.75, 0.43), (0.82, 0.40),
                     (0.88, 0.30), (0.95, 0.15), (1.0, 0.0)], p=3.8, nc=22, nr=22, chin=0.2,
               open=[dict(k=[(0.0, 0.60, 0.80), (0.46, 0.60, 0.80), (0.52, 0.64, 0.78)], depth=0.06, lattice=True, cell=0.07),
                     dict(k=[(0.0, 0.215, 0.40), (0.34, 0.215, 0.40), (0.46, 0.24, 0.36)], depth=0.06, lattice=True, cell=0.06),
                     dict(k=[(0.56, 0.24, 0.50), (0.80, 0.21, 0.56)], depth=0.06, lattice=True, cell=0.055)]),
    rear=dict(prof=[(0.0, 0.0), (0.04, 0.30), (0.09, 0.40), (0.40, 0.42), (0.80, 0.415), (0.90, 0.40), (0.96, 0.30), (0.99, 0.12), (1.0, 0.0)],
              p=6.0, nc=20, nr=20, chin=0.36,
              open=[dict(k=[(0.0, 0.17, 0.35), (0.50, 0.17, 0.35), (0.56, 0.20, 0.33)], depth=0.07, back='trim', wall='trim'),
                    dict(k=[(0.66, 0.34, 0.42), (0.82, 0.32, 0.48)], depth=0.03, back='trim')]),
    head=[dict(kind='house', pts=[(0.52, 0.80), (0.68, 0.81), (0.84, 0.80)], w=0.07),
          dict(kind='led', pts=[(0.0, 0.835), (0.30, 0.836), (0.55, 0.835), (0.70, 0.84), (0.85, 0.835)], w=0.010, h=0.004),
          dict(kind='led', pts=[(0.78, 0.835), (0.86, 0.80), (0.86, 0.76)], w=0.010, h=0.004),
          dict(kind='lens', pts=[(0.64, 0.795, 0.025), (0.74, 0.795, 0.025)])],
    tail=[dict(kind='house', pts=[(0.0, 0.955), (0.40, 0.958), (0.70, 0.955), (0.84, 0.945)], w=0.06),
          dict(kind='led', pts=[(0.0, 0.962), (0.40, 0.966), (0.70, 0.964), (0.84, 0.955)], w=0.011, h=0.004),
          dict(kind='led', pts=[(0.62, 0.93), (0.84, 0.93), (0.86, 0.90)], w=0.012, h=0.004)],
    ducktail=(0.80, 0.05, 0.09),
    vents=[dict(box=(0.26, 0.44, 1.38, 1.62), skew=0.0, louvres=4)],
    scoop=(1.15, 1.70, 0.16, 0.045),
    gills=[dict(box=(0.92, 1.02, 0.46, 0.74), n=3, slant=0.06)],
    exhaust='round', ex_r=0.04, mirror_dz=0.18, fins=3,
)

# ------------------------------------------------------------------------------------------ poyraz_zr
# Safir mavi aerodinamik GT superkar (blueprint 8440928d): ortadan motorlu, cok yatik on cam, karbon tavan,
# kapida buyuk yan hava girisi, motor kapagi camli, kugu boyunlu buyuk kanat, tam genislik stop bandi.
CARSPEC['poyraz_zr'] = dict(
    floor=0.14, floor_f=0.05, floor_r=0.05, z_ff=1.84, z_rr=-1.85,
    plan=[(-1.85, 0.87), (-1.32, 0.90), (-0.5, 0.88), (0.3, 0.86), (1.38, 0.89), (1.84, 0.87)],
    flare=0.035, flare_f=0.03, flare_r=0.05, flare_k=1.5, flare_top=0.35,
    top=[(-1.85, 0.905), (-1.6, 0.92), (-1.45, 0.93), (1.08, 0.79), (1.5, 0.765), (1.84, 0.70)],
    belt=[(-1.85, 0.90), (-1.4, 0.935), (-1.0, 0.91), (-0.4, 0.86), (0.4, 0.80), (1.0, 0.80), (1.38, 0.82), (1.84, 0.74)],
    y_rk=0.25, y_mid=0.42, y_fl=0.60, d_sh=0.06, tuck=0.06, tumble=0.04, bt_in=0.04, crown=0.02, scallop=0.03,
    z_wb=1.08, z_wt=0.12, z_rt=-0.30, z_rb=-1.45,
    roof=[(1.08, 0.79), (0.80, 0.925), (0.45, 1.06), (0.12, 1.15), (-0.30, 1.185), (-0.60, 1.165), (-1.0, 1.06), (-1.45, 0.93)],
    roof_x=[(0.12, 0.52), (-0.30, 0.54), (-0.8, 0.50)],
    roof_mat='dlo', pillar_mat='dlo', cpillar_mat='paint', z_ge=-0.62, slant=[(-0.62, 0.22)], z_ab=0.92,
    door_cuts=[1.0, -0.30], handles=[], hood=None, fuel=False,
    front=dict(prof=[(0.0, 0.0), (0.04, 0.42), (0.10, 0.54), (0.25, 0.56), (0.42, 0.52), (0.62, 0.40), (0.82, 0.22), (1.0, 0.0)],
               p=3.0, nc=22, nr=20, chin=0.19,
               open=[dict(k=[(0.0, 0.20, 0.36), (0.32, 0.20, 0.36), (0.40, 0.22, 0.33)], depth=0.06, lattice=True, cell=0.06),
                     dict(k=[(0.46, 0.21, 0.30), (0.62, 0.21, 0.40), (0.78, 0.23, 0.47)], depth=0.07, lattice=True, cell=0.055)]),
    rear=dict(prof=[(0.0, 0.0), (0.05, 0.30), (0.14, 0.44), (0.45, 0.48), (0.75, 0.46), (0.88, 0.38), (0.95, 0.22), (1.0, 0.0)],
              p=3.2, nc=20, nr=20, chin=0.40,
              open=[dict(k=[(0.0, 0.16, 0.40), (0.56, 0.16, 0.40), (0.66, 0.20, 0.36)], depth=0.08, back='trim', wall='trim', lattice=False),
                    dict(k=[(0.10, 0.58, 0.74), (0.62, 0.58, 0.74)], depth=0.05, lattice=True, cell=0.05)]),
    head=[dict(kind='house', pts=[(0.50, 0.535), (0.64, 0.565), (0.80, 0.60)], w=0.06),
          dict(kind='led', pts=[(0.48, 0.56), (0.64, 0.592), (0.81, 0.628)], w=0.010, h=0.004),
          dict(kind='led', pts=[(0.48, 0.56), (0.52, 0.52), (0.60, 0.505)], w=0.008, h=0.004),
          dict(kind='lens', pts=[(0.66, 0.565, 0.02), (0.73, 0.578, 0.018)])],
    tail=[dict(kind='house', pts=[(0.0, 0.84), (0.40, 0.845), (0.70, 0.835), (0.84, 0.82)], w=0.05),
          dict(kind='led', pts=[(0.0, 0.85), (0.40, 0.855), (0.70, 0.845), (0.84, 0.83)], w=0.010, h=0.005)],
    wing=dict(span=1.72, chord=0.30, y=1.26, z=-1.62, aoa=9, up_x=0.36, base_y=0.92, base_z=-1.80, ep_h=0.22, swan=True, sweep=0.05, dip=-0.02),
    vents=[dict(box=(0.20, 0.42, 1.30, 1.55), skew=-0.08, louvres=4)],
    gills=[dict(box=(-0.85, -0.38, 0.34, 0.62), n=4, slant=0.18, frame='paint', slat='trim'),
           dict(box=(0.88, 0.98, 0.38, 0.60), n=2, slant=0.05)],
    skirt_out=0.02, splitter=0.07, exhaust='round', ex_r=0.04, mirror_dz=0.10, fins=4, rear_p=3.2,
)


# ============================================================================================= archetype builder
# Remaining 12 cars: derived from the original model's dimensions (wheel positions, length, height, seat box)
# plus the catalogue description, through a few design "kits" (fascia, headlight, tail light, aero).
import numpy as _np


def _lin(a, b, n):
    return [float(v) for v in _np.linspace(a, b, n)]


def auto_spec(d):
    """d: dict with geometry keys (see calls below). Returns a CARSPEC dict."""
    zf, zr = d['zf'], d['zr']
    zwf, zwr, Ra = d['zwf'], d['zwr'], d['Ra']
    fl = d.get('floor', 0.145)
    H = d['H']
    hw = d['hw']
    z_ff = d.get('z_ff', zwf + Ra + 0.05); z_rr = d.get('z_rr', zwr - Ra - 0.05)
    zwb, zwt, zrt, zrb = d['zwb'], d['zwt'], d['zrt'], d['zrb']
    hood_wb, hood_ff = d['hood_wb'], d['hood_ff']
    deck_rb, deck_rr = d['deck_rb'], d['deck_rr']
    belt_c = d['belt']                     # belt at the B pillar
    wedge = d.get('wedge', 0.03)            # belt rise toward the rear
    s = dict(floor=fl, floor_f=d.get('floor_f', 0.06), floor_r=d.get('floor_r', 0.05), z_ff=z_ff, z_rr=z_rr,
             z_wb=zwb, z_wt=zwt, z_rt=zrt, z_rb=zrb)
    pw = d.get('pinch', 0.015)
    s['plan'] = [(z_rr, hw - 0.012), (zwr, hw), ((zwr + zwf) / 2, hw - pw), (zwf, hw - 0.004), (z_ff, hw - 0.018)]
    s['top'] = [(z_rr, deck_rr), (zrb, deck_rb), (zwb, hood_wb), ((zwb + z_ff) / 2, (hood_wb + hood_ff) / 2 + d.get('hood_dome', 0.01)), (z_ff, hood_ff)]
    if d.get('deck_mid') is not None:
        s['top'].insert(1, ((zrb + z_rr) / 2, d['deck_mid']))
    bf = d.get('belt_f', hood_ff - 0.035)
    s['belt'] = [(z_rr, deck_rr - 0.04), (zwr, d.get('belt_r', belt_c + wedge)), (zrb, min(deck_rb - 0.02, belt_c + wedge)),
                 (0.0 if zrb < 0 < zwb else (zrb + zwb) / 2, belt_c), (zwb, d.get('belt_wb', hood_wb - 0.035)), (zwf, d.get('belt_wf', (hood_wb + hood_ff) / 2 - 0.03)),
                 (z_ff, bf)]
    s['belt'] = sorted(dict(s['belt']).items())
    # roof line
    rk = [(zwb, hood_wb)]
    for t in (0.3, 0.62):
        z = zwb + (zwt - zwb) * t
        y = hood_wb + (H - 0.03 - hood_wb) * (t ** 0.9) + d.get('ws_bow', 0.025) * _np.sin(_np.pi * t)
        rk.append((z, y))
    rk.append((zwt, H - 0.025))
    zp = d.get('z_peak', (zwt + zrt) / 2)
    rk.append((zp, H))
    rk.append((zrt, H - d.get('rt_drop', 0.03)))
    for t in (0.35, 0.7):
        z = zrt + (zrb - zrt) * t
        y = (H - d.get('rt_drop', 0.03)) + (deck_rb - H + d.get('rt_drop', 0.03)) * (t ** d.get('rw_pow', 1.3))
        rk.append((z, y))
    rk.append((zrb, deck_rb))
    s['roof'] = sorted(rk)
    rx = d.get('roof_x', hw - 0.27)
    s['roof_x'] = [(zwt, rx - 0.01), (zp, rx), (zrt, rx - 0.025)]
    for k in ('y_rk', 'y_mid', 'y_fl', 'd_sh', 'tuck', 'tumble', 'bt_in', 'crown', 'scallop', 'flare', 'flare_f', 'flare_r',
              'flare_k', 'flare_top', 'roof_mat', 'pillar_mat', 'cpillar_mat', 'bpillar', 'z_ge', 'slant', 'z_ab', 'doors', 'door_cuts',
              'handles', 'hood', 'trunk', 'fuel', 'fuel_z', 'stripes', 'stripe_le', 'wing', 'ducktail', 'vents', 'gills', 'scoop',
              'overfender', 'rivets', 'of_out', 'of_w', 'skirt_out', 'splitter', 'exhaust', 'ex_r', 'mirror_dz', 'fins', 'roadster',
              'z_cab_r', 'roof_rails', 'arch_e', 'gap', 'diffuser', 'skirts', 'roof_crown', 'gh_bulge', 'gh_extra', 'hard'):
        if k in d:
            s[k] = d[k]
    # branding heights (CarBranding.cs): keep the grille under the emblem and a solid band under the front plate
    g = fl - 0.005
    hgt = H - g
    ye = g + min(max(hgt * 0.5, 0.52), 0.78)
    yp = g + min(max(hgt * 0.3, 0.30), 0.48)
    yrp = g + min(max(hgt * 0.46, 0.48), 0.72)
    yre = yrp + 0.19
    Xe = hw - 0.03
    s['front'] = front_kit(d.get('fkit', 'hex'), d, ye, yp, Xe, hood_ff)
    s['head'] = head_kit(d.get('hkit', 'blade'), d, ye, yp, Xe, hood_ff)
    s['rear'] = rear_kit(d.get('rkit', 'diff'), d, yrp, yre, Xe, deck_rr)
    s['tail'] = tail_kit(d.get('tkit', 'split'), d, yrp, yre, Xe, deck_rr)
    return s


def front_kit(kind, d, ye, yp, Xe, hood_ff):
    fl = d.get('floor', 0.145)
    le = d.get('le', hood_ff - 0.075)                  # hood leading edge height (centre)
    prof = d.get('fprof', [(0.0, 0.0), (0.05, 0.27), (0.12, 0.39), (0.30, 0.42), (0.60, 0.415), (0.76, 0.395), (0.83, 0.35),
                           (0.90, 0.24), (0.96, 0.11), (1.0, 0.0)])
    sc = d.get('fdepth', 1.0)
    prof = [(a, b * sc) for a, b in prof]
    gt = min(ye + 0.085, le - 0.03); gb = max(yp + 0.065, ye - 0.15)
    lb = fl + 0.075; lt = yp - 0.065
    op = []
    if kind == 'hex':
        gw = d.get('gw', 0.40)
        op.append(dict(k=[(0.0, gb, gt), (gw - 0.1, gb, gt), (gw, gb + 0.05, gt - 0.05)], depth=0.06, lattice=True, cell=0.066))
        op.append(dict(k=[(0.0, lb, lt), (gw - 0.1, lb, lt), (gw, lb + 0.03, lt - 0.02)], depth=0.055, lattice=True, cell=0.06))
        op.append(dict(k=[(Xe * 0.64, lb + 0.03, yp + 0.0), (Xe * 0.9, lb, yp + 0.07)], depth=0.055, lattice=True, cell=0.055))
    elif kind == 'wide':          # wide low trapezoid grille + slim lower lip intake
        gw = d.get('gw', 0.52)
        op.append(dict(k=[(0.0, gb, gt), (gw - 0.14, gb, gt), (gw, gb + 0.03, gt - 0.02)], depth=0.06, lattice=True, cell=0.07))
        op.append(dict(k=[(0.0, lb, lt), (gw + 0.05, lb, lt - 0.01), (gw + 0.14, lb + 0.04, lt - 0.03)], depth=0.05, lattice=True, cell=0.06))
        op.append(dict(k=[(Xe * 0.74, lb + 0.04, yp - 0.02), (Xe * 0.9, lb + 0.02, yp + 0.03)], depth=0.05, back='grille'))
    elif kind == 'shark':         # mid-engine / wedge: no upper grille, big lower intakes
        op.append(dict(k=[(0.0, lb, lt + 0.02), (0.30, lb, lt + 0.02), (0.38, lb + 0.03, lt)], depth=0.06, lattice=True, cell=0.06))
        op.append(dict(k=[(0.45, lb, lt - 0.03), (Xe * 0.68, lb, lt + 0.05), (Xe * 0.9, lb + 0.02, lt + 0.11)], depth=0.07, lattice=True, cell=0.055))
        # nose slot (gives the emblem a dark seat)
        op.append(dict(k=[(0.0, ye - 0.05, ye + 0.04), (0.16, ye - 0.04, ye + 0.035), (0.22, ye - 0.01, ye + 0.02)], depth=0.04, lattice=True, cell=0.05))
    elif kind == 'retro':         # 80s wedge: slim slot grille, bumper intake
        op.append(dict(k=[(0.0, ye - 0.035, ye + 0.04), (0.36, ye - 0.035, ye + 0.04)], depth=0.05, lattice=True, cell=0.06))
        op.append(dict(k=[(0.0, lb, lt), (0.48, lb, lt), (0.56, lb + 0.03, lt - 0.02)], depth=0.05, lattice=True, cell=0.06))
        op.append(dict(k=[(Xe * 0.74, lb + 0.04, lt), (Xe * 0.9, lb + 0.04, lt)], depth=0.04, back='grille'))
    elif kind == 'suv':
        gw = d.get('gw', 0.46)
        op.append(dict(k=[(0.0, gb - 0.05, gt), (gw - 0.08, gb - 0.05, gt), (gw, gb, gt - 0.03)], depth=0.06, lattice=True, cell=0.075))
        op.append(dict(k=[(0.0, lb + 0.04, lt), (gw, lb + 0.04, lt), (gw + 0.08, lb + 0.07, lt - 0.03)], depth=0.05, lattice=True, cell=0.065))
        op.append(dict(k=[(Xe * 0.7, lb + 0.06, yp + 0.02), (Xe * 0.9, lb + 0.04, yp + 0.06)], depth=0.05, lattice=True, cell=0.06))
    return dict(prof=prof, p=d.get('front_p', 3.4), nc=22, nr=21, chin=fl + d.get('chin', 0.055), open=op)


def head_kit(kind, d, ye, yp, Xe, hood_ff):
    le = d.get('le', hood_ff - 0.075)
    hy = d.get('hl_y', le - 0.06)
    x0 = d.get('hl_x0', 0.47)
    L = []
    if kind == 'blade':      # angled LED blade + fang, two projectors
        L.append(dict(kind='house', pts=[(x0, hy - 0.03), (0.60, hy - 0.005), (0.72, hy + 0.015), (Xe * 0.95, hy + 0.025)], w=0.07))
        L.append(dict(kind='led', pts=[(x0, hy + 0.003), (0.60, hy + 0.028), (0.72, hy + 0.047), (Xe * 0.96, hy + 0.057)], w=0.011))
        L.append(dict(kind='led', pts=[(x0, hy + 0.003), (x0 + 0.025, hy - 0.04), (x0 + 0.07, hy - 0.055)], w=0.009))
        L.append(dict(kind='lens', pts=[(0.61, hy - 0.004, 0.023), (0.70, hy + 0.012, 0.021)]))
    elif kind == 'twin':     # two stacked thin strips
        L.append(dict(kind='house', pts=[(x0, hy - 0.01), (0.66, hy), (Xe * 0.95, hy + 0.01)], w=0.075))
        L.append(dict(kind='led', pts=[(x0, hy + 0.022), (0.66, hy + 0.03), (Xe * 0.96, hy + 0.04)], w=0.009))
        L.append(dict(kind='led', pts=[(x0 + 0.04, hy - 0.035), (0.66, hy - 0.028), (Xe * 0.93, hy - 0.02)], w=0.008))
        L.append(dict(kind='lens', pts=[(0.58, hy - 0.002, 0.02), (0.65, hy + 0.0, 0.02), (0.72, hy + 0.003, 0.02)]))
    elif kind == 'L':        # L-shaped DRL
        L.append(dict(kind='house', pts=[(x0, hy - 0.015), (0.68, hy), (Xe * 0.95, hy + 0.012)], w=0.08))
        L.append(dict(kind='led', pts=[(Xe * 0.95, hy - 0.05), (Xe * 0.95, hy + 0.035), (0.64, hy + 0.03), (x0, hy + 0.018)], w=0.01))
        L.append(dict(kind='lens', pts=[(0.57, hy - 0.006, 0.024), (0.66, hy - 0.002, 0.024)]))
    elif kind == 'slit':     # mid-engine: very thin slit + vertical fang into the intake
        L.append(dict(kind='house', pts=[(x0, hy - 0.02), (0.64, hy + 0.01), (Xe * 0.96, hy + 0.045)], w=0.05))
        L.append(dict(kind='led', pts=[(x0, hy), (0.64, hy + 0.032), (Xe * 0.97, hy + 0.068)], w=0.009))
        L.append(dict(kind='led', pts=[(x0, hy), (x0 + 0.01, hy - 0.08)], w=0.008))
        L.append(dict(kind='lens', pts=[(0.66, hy + 0.01, 0.017), (0.72, hy + 0.02, 0.016)]))
    elif kind == 'popup':    # 80s: closed pop-up lids (panel lines in the hood) + slim bumper DRL
        L.append(dict(kind='house', pts=[(x0, yp + 0.05), (Xe * 0.9, yp + 0.05)], w=0.05))
        L.append(dict(kind='led', pts=[(x0 + 0.02, yp + 0.06), (Xe * 0.88, yp + 0.06)], w=0.012))
        L.append(dict(kind='led', pts=[(x0 + 0.02, yp + 0.035), (Xe * 0.88, yp + 0.035)], w=0.007))
    elif kind == 'visor':
        L.append(dict(kind='house', pts=[(0.50, hy - 0.01), (0.68, hy), (Xe * 0.95, hy - 0.01)], w=0.065))
        L.append(dict(kind='led', pts=[(0.0, hy + 0.03), (0.4, hy + 0.031), (0.68, hy + 0.033), (Xe * 0.96, hy + 0.025)], w=0.01))
        L.append(dict(kind='lens', pts=[(0.62, hy - 0.006, 0.024), (0.72, hy - 0.006, 0.024)]))
    return L


def rear_kit(kind, d, yrp, yre, Xe, deck_rr):
    fl = d.get('floor', 0.145)
    prof = d.get('rprof', [(0.0, 0.0), (0.04, 0.24), (0.09, 0.30), (0.38, 0.31), (0.42, 0.295), (0.80, 0.29), (0.88, 0.27),
                           (0.94, 0.20), (0.98, 0.09), (1.0, 0.0)])
    sc = d.get('rdepth', 1.0)
    prof = [(a, b * sc) for a, b in prof]
    db = fl + 0.03; dt = min(fl + 0.21, yrp - 0.12)
    op = [dict(k=[(0.0, db, dt), (Xe * 0.62, db, dt), (Xe * 0.70, db + 0.03, dt - 0.02)], depth=0.075, back='trim', wall='trim')]
    if kind == 'diff':
        op.append(dict(k=[(Xe * 0.78, dt + 0.03, dt + 0.10), (Xe * 0.92, dt + 0.01, dt + 0.14)], depth=0.03, back='trim'))
    elif kind == 'vent':      # extra mesh vents at bumper corners
        op.append(dict(k=[(Xe * 0.76, dt + 0.02, dt + 0.14), (Xe * 0.93, dt + 0.0, dt + 0.18)], depth=0.05, lattice=True, cell=0.05))
    return dict(prof=prof, p=max(d.get('rear_p', 3.6), 5.5), nc=20, nr=20, chin=dt + 0.015, open=op)


def tail_kit(kind, d, yrp, yre, Xe, deck_rr):
    ty = d.get('tl_y', max(yre + 0.07, deck_rr - 0.08))
    L = []
    if kind == 'split':
        L.append(dict(kind='house', pts=[(0.40, ty - 0.02), (0.60, ty - 0.005), (Xe * 0.95, ty)], w=0.075))
        L.append(dict(kind='led', pts=[(0.40, ty + 0.006), (0.60, ty + 0.022), (Xe * 0.96, ty + 0.028)], w=0.012))
        L.append(dict(kind='led', pts=[(0.40, ty + 0.006), (0.43, ty - 0.04), (0.62, ty - 0.042)], w=0.008))
    elif kind == 'bar':
        L.append(dict(kind='house', pts=[(0.0, ty), (0.5, ty + 0.002), (Xe * 0.96, ty - 0.008)], w=0.055))
        L.append(dict(kind='led', pts=[(0.0, ty + 0.006), (0.5, ty + 0.008), (Xe * 0.96, ty)], w=0.011))
        L.append(dict(kind='led', pts=[(Xe * 0.72, ty - 0.03), (Xe * 0.96, ty - 0.03), (Xe * 0.97, ty - 0.055)], w=0.01))
    elif kind == 'C':
        L.append(dict(kind='house', pts=[(0.45, ty - 0.01), (Xe * 0.95, ty - 0.01)], w=0.085))
        L.append(dict(kind='led', pts=[(0.47, ty + 0.03), (Xe * 0.94, ty + 0.03), (Xe * 0.96, ty - 0.01), (Xe * 0.94, ty - 0.05), (0.62, ty - 0.05)], w=0.01))
    elif kind == 'twin':
        L.append(dict(kind='house', pts=[(0.30, ty - 0.01), (Xe * 0.95, ty - 0.005)], w=0.08))
        L.append(dict(kind='led', pts=[(0.30, ty + 0.02), (Xe * 0.95, ty + 0.025)], w=0.009))
        L.append(dict(kind='led', pts=[(0.34, ty - 0.03), (Xe * 0.93, ty - 0.025)], w=0.009))
    elif kind == 'retro':     # full-width black panel with red lamps (80s)
        L.append(dict(kind='house', pts=[(0.0, ty - 0.01), (Xe * 0.95, ty - 0.01)], w=0.10))
        L.append(dict(kind='led', pts=[(0.34, ty + 0.02), (Xe * 0.94, ty + 0.02)], w=0.03, h=0.003))
        L.append(dict(kind='led', pts=[(0.34, ty - 0.035), (Xe * 0.94, ty - 0.035)], w=0.012))
    return L


def _std(zf, zr, zwf, zwr, rw, hw, H, **kw):
    d = dict(zf=zf, zr=zr, zwf=zwf, zwr=zwr, Ra=rw + 0.045, hw=hw, H=H)
    d.update(kw)
    return auto_spec(d)


# ---- kivilcim_88: yakut kirmizisi acilir farli turbo coupe (80'ler kama, notchback, siyah kuyruk paneli)
CARSPEC['kivilcim_88'] = _std(2.29, -2.23, 1.32, -1.28, 0.33, 0.895, 1.27,
    floor=0.14, zwb=0.62, zwt=-0.10, zrt=-0.86, zrb=-1.38, z_peak=-0.45,
    hood_wb=0.93, hood_ff=0.80, deck_rb=1.02, deck_rr=1.005, belt=0.95, wedge=0.04, belt_f=0.78, belt_wb=0.90, belt_wf=0.85,
    le=0.76, hood_dome=-0.01, fkit='retro', hkit='popup', rkit='diff', tkit='retro', tl_y=0.90,
    fprof=[(0.0, 0.0), (0.06, 0.26), (0.15, 0.35), (0.40, 0.37), (0.62, 0.36), (0.80, 0.31), (0.92, 0.17), (1.0, 0.0)],
    rprof=[(0.0, 0.0), (0.06, 0.2), (0.15, 0.26), (0.40, 0.27), (0.70, 0.27), (0.88, 0.24), (0.96, 0.12), (1.0, 0.0)],
    front_p=4.5, rear_p=4.5, y_rk=0.26, y_mid=0.44, y_fl=0.62, d_sh=0.04, tumble=0.03, bt_in=0.035, crown=0.02, scallop=0.012,
    hard=(1, 2, 3, 4, 5, 7, 8, 9), roof_x=0.63, rw_pow=1.0, rt_drop=0.02, ws_bow=0.01,
    pillar_mat='dlo', roof_mat='paint', z_ge=-0.98, slant=[(-0.98, 0.05)], z_ab=0.50, door_cuts=[0.80, -0.62], handles=[-0.50],
    hood=(0.62, 1.70), trunk=(0.62, -2.0), fuel_z=-0.95, ducktail=(0.78, 0.045, 0.06),
    vents=[dict(box=(0.40, 0.70, 1.85, 2.05), skew=0.0, louvres=1, frame='gap')],
    flare=0.02, splitter=0.03, exhaust='round', ex_r=0.042, mirror_dz=0.16, fins=2)

# ---- doruk_20t (LR SERAP T): titanyum gri kompakt spor sedan, 4 kapi, genis izgara, ikiz serit far, ikiz stop
CARSPEC['doruk_20t'] = _std(2.29, -2.27, 1.32, -1.30, 0.33, 0.895, 1.37,
    floor=0.145, zwb=0.78, zwt=0.05, zrt=-1.0, zrb=-1.50, z_peak=-0.45,
    hood_wb=1.0, hood_ff=0.93, deck_rb=1.06, deck_rr=1.045, belt=0.99, wedge=0.035,
    fkit='wide', hkit='twin', rkit='diff', tkit='twin', front_p=3.6, rear_p=4.0,
    y_rk=0.28, y_mid=0.50, y_fl=0.72, d_sh=0.06, roof_x=0.66, rw_pow=1.1,
    pillar_mat='dlo', roof_mat='paint', bpillar=(-0.20, -0.30), z_ge=-1.08, slant=[(-1.08, 0.12)], z_ab=0.64,
    doors=4, door_cuts=[0.83, -0.25, -0.98], handles=[-0.12, -0.86], hood=(0.62, 1.70), trunk=(0.64, -2.0), fuel_z=-1.12,
    ducktail=(0.75, 0.03, 0.05), vents=[dict(box=(0.30, 0.46, 1.25, 1.45), skew=0.04, louvres=3)],
    flare=0.025, exhaust='round', ex_r=0.037, mirror_dz=0.16)

# ---- zumrut_r: zeytin yesili performans sportback (5 kapi fastback), kaput hava cikislari, buyuk petek
CARSPEC['zumrut_r'] = _std(2.24, -2.18, 1.32, -1.30, 0.34, 0.93, 1.42,
    floor=0.145, zwb=0.86, zwt=0.10, zrt=-0.70, zrb=-1.62, z_peak=-0.30, z_rr=-1.74,
    hood_wb=1.02, hood_ff=0.94, deck_rb=1.07, deck_rr=1.05, belt=1.0, wedge=0.04,
    fkit='hex', hkit='L', rkit='vent', tkit='bar', front_p=3.4, rear_p=3.8, gw=0.42,
    y_rk=0.28, y_mid=0.50, y_fl=0.72, d_sh=0.065, roof_x=0.67, rw_pow=0.8, rt_drop=0.04,
    pillar_mat='dlo', roof_mat='dlo', bpillar=(-0.18, -0.28), z_ge=-1.25, slant=[(-1.25, 0.22)], z_ab=0.72,
    doors=4, door_cuts=[0.90, -0.22, -0.95], handles=[-0.10, -0.84], hood=(0.62, 1.70), fuel_z=-1.18,
    wing=dict(span=1.30, chord=0.20, y=1.17, z=-1.55, aoa=8, up_x=0.40, base_y=1.065, base_z=-1.66, ep_h=0.12),
    vents=[dict(box=(0.18, 0.40, 1.30, 1.52), skew=0.0, louvres=4), dict(box=(0.52, 0.66, 1.15, 1.35), skew=0.04, louvres=3)],
    gills=[dict(box=(0.90, 0.98, 0.48, 0.70), n=2, slant=0.04)],
    flare=0.04, exhaust='round', ex_r=0.04, mirror_dz=0.16)

# ---- yanki_q (LR KARAYEL Q): buz beyazi kompakt performans sedan, quattro tarzi omuz, C-isik stoplar
CARSPEC['yanki_q'] = _std(2.34, -2.33, 1.40, -1.36, 0.34, 0.905, 1.38,
    floor=0.145, zwb=0.82, zwt=0.06, zrt=-1.02, zrb=-1.55, z_peak=-0.45,
    hood_wb=1.0, hood_ff=0.94, deck_rb=1.06, deck_rr=1.045, belt=0.985, wedge=0.03,
    fkit='wide', hkit='blade', rkit='diff', tkit='C', front_p=3.6, rear_p=4.2, gw=0.56,
    y_rk=0.29, y_mid=0.52, y_fl=0.73, d_sh=0.06, roof_x=0.65, flare=0.045, flare_top=0.8,
    pillar_mat='dlo', roof_mat='dlo', bpillar=(-0.18, -0.28), z_ge=-1.12, slant=[(-1.12, 0.12)], z_ab=0.68,
    doors=4, door_cuts=[0.88, -0.23, -0.99], handles=[-0.10, -0.86], hood=(0.64, 1.80), trunk=(0.64, -2.05), fuel_z=-1.15,
    ducktail=(0.76, 0.035, 0.06), vents=[dict(box=(0.32, 0.50, 1.40, 1.62), skew=0.05, louvres=3)],
    exhaust='round', ex_r=0.038, mirror_dz=0.16)

# ---- bozkurt_x: parlak siyah genis govde sokak SUV'u, tavan raylari, civatali camurluklar
CARSPEC['bozkurt_x'] = _std(2.44, -2.43, 1.48, -1.46, 0.40, 0.995, 1.68,
    floor=0.20, floor_f=0.08, floor_r=0.06, zwb=0.92, zwt=0.18, zrt=-1.70, zrb=-1.92, z_peak=-0.6, z_rr=-2.02, z_ff=2.02,
    hood_wb=1.22, hood_ff=1.16, deck_rb=1.24, deck_rr=1.22, belt=1.20, wedge=0.03, belt_f=1.10,
    fkit='suv', hkit='L', rkit='vent', tkit='C', front_p=4.2, rear_p=4.6, gw=0.48, le=1.07, hl_y=1.0,
    fprof=[(0.0, 0.0), (0.05, 0.26), (0.14, 0.38), (0.40, 0.40), (0.70, 0.39), (0.84, 0.35), (0.92, 0.24), (1.0, 0.0)],
    rprof=[(0.0, 0.0), (0.05, 0.24), (0.14, 0.33), (0.45, 0.33), (0.75, 0.30), (0.90, 0.20), (1.0, 0.0)],
    y_rk=0.36, y_mid=0.60, y_fl=0.88, d_sh=0.07, roof_x=0.76, rw_pow=1.0, rt_drop=0.02, ws_bow=0.02,
    pillar_mat='dlo', roof_mat='dlo', cpillar_mat='dlo', bpillar=(-0.20, -0.32), z_ge=-1.55, slant=[(-1.55, 0.05)], z_ab=0.78,
    doors=4, door_cuts=[0.96, -0.26, -1.06], handles=[-0.12, -0.94], hood=(0.70, 1.90), fuel_z=-1.25,
    roof_rails=True, overfender=True, rivets=True, of_out=0.03, of_w=0.07, flare=0.05, arch_e=2.6, gap=0.05,
    wing=dict(span=1.36, chord=0.16, y=1.70, z=-1.70, aoa=6, up_x=0.45, base_y=1.64, base_z=-1.72, ep_h=0.08),
    vents=[dict(box=(0.30, 0.52, 1.45, 1.70), skew=0.0, louvres=4)], skirt_out=0.03,
    exhaust='round', ex_r=0.042, mirror_dz=0.18, splitter=0.04)

# ---- tufan_k8: mat antrasit genis govde V8 coupe, cok buyuk kanat, civatali camurluklar, kaput hava cikisi
CARSPEC['tufan_k8'] = _std(2.44, -2.43, 1.40, -1.36, 0.355, 0.945, 1.32,
    floor=0.15, zwb=0.80, zwt=0.04, zrt=-0.80, zrb=-1.50, z_peak=-0.35, z_ff=1.98, z_rr=-1.98,
    hood_wb=0.985, hood_ff=0.955, deck_rb=1.06, deck_rr=1.04, belt=0.97, wedge=0.04,
    fkit='hex', hkit='blade', rkit='vent', tkit='twin', front_p=3.8, rear_p=4.2, gw=0.46,
    y_rk=0.28, y_mid=0.50, y_fl=0.72, d_sh=0.07, roof_x=0.63,
    pillar_mat='dlo', roof_mat='dlo', z_ge=-1.0, slant=[(-1.0, 0.15)], z_ab=0.66,
    door_cuts=[0.93, -0.55], handles=[-0.42], hood=(0.66, 1.96), trunk=(0.62, -1.96), fuel_z=-1.10,
    overfender=True, rivets=True, of_out=0.028, of_w=0.07, flare=0.06, flare_r=0.075, flare_k=1.4,
    wing=dict(span=1.66, chord=0.28, y=1.36, z=-1.78, aoa=11, up_x=0.42, base_y=1.04, base_z=-1.88, ep_h=0.2, swan=True),
    vents=[dict(box=(0.14, 0.44, 1.32, 1.62), skew=0.0, louvres=5)],
    gills=[dict(box=(0.92, 1.02, 0.46, 0.72), n=3, slant=0.05)], skirt_out=0.02,
    exhaust='round', ex_r=0.042, mirror_dz=0.18)

# ---- pars_400 (LR KARAKURT 400): obsidyen siyah 4 kapili spor sedan, uzun govde, krom yok, bagaj spoyleri
CARSPEC['pars_400'] = _std(2.49, -2.43, 1.40, -1.36, 0.355, 0.925, 1.39,
    floor=0.15, zwb=0.86, zwt=0.08, zrt=-1.05, zrb=-1.62, z_peak=-0.45, z_ff=2.0, z_rr=-1.94,
    hood_wb=1.0, hood_ff=0.95, deck_rb=1.07, deck_rr=1.06, belt=0.99, wedge=0.035,
    fkit='wide', hkit='L', rkit='diff', tkit='bar', front_p=3.8, rear_p=4.2, gw=0.50,
    y_rk=0.29, y_mid=0.52, y_fl=0.74, d_sh=0.06, roof_x=0.66, rw_pow=1.15,
    pillar_mat='dlo', roof_mat='paint', bpillar=(-0.20, -0.31), z_ge=-1.16, slant=[(-1.16, 0.14)], z_ab=0.72,
    doors=4, door_cuts=[0.92, -0.26, -1.05], handles=[-0.13, -0.92], hood=(0.66, 1.96), trunk=(0.64, -1.92), fuel_z=-1.2,
    ducktail=(0.78, 0.04, 0.07), vents=[dict(box=(0.34, 0.52, 1.45, 1.70), skew=0.05, louvres=3)],
    flare=0.03, exhaust='round', ex_r=0.04, mirror_dz=0.17)

# ---- ayaz_gt: inci beyazi spor liftback coupe, akici fastback, tam genislik stop bandi
CARSPEC['ayaz_gt'] = _std(2.44, -2.43, 1.40, -1.36, 0.355, 0.925, 1.30,
    floor=0.145, zwb=0.82, zwt=0.06, zrt=-0.55, zrb=-1.78, z_peak=-0.22, z_ff=1.98, z_rr=-1.92,
    hood_wb=0.95, hood_ff=0.90, deck_rb=1.0, deck_rr=0.99, belt=0.94, wedge=0.03,
    fkit='shark', hkit='slit', rkit='diff', tkit='bar', front_p=3.2, rear_p=3.6, gw=0.36, hl_x0=0.50,
    fprof=[(0.0, 0.0), (0.05, 0.30), (0.12, 0.42), (0.30, 0.45), (0.55, 0.43), (0.72, 0.38), (0.84, 0.28), (0.93, 0.14), (1.0, 0.0)],
    y_rk=0.27, y_mid=0.48, y_fl=0.68, d_sh=0.06, roof_x=0.60, rw_pow=0.75, rt_drop=0.03,
    pillar_mat='dlo', roof_mat='dlo', z_ge=-1.08, slant=[(-1.08, 0.30)], z_ab=0.68,
    door_cuts=[0.92, -0.62], handles=[-0.48], hood=(0.62, 1.94), fuel_z=-1.15,
    wing=dict(span=1.20, chord=0.14, y=1.075, z=-1.86, aoa=6, up_x=0.36, base_y=0.99, base_z=-1.90, ep_h=0.07),
    flare=0.035, exhaust='round', ex_r=0.038, mirror_dz=0.16)

# ---- ruzgar_s (LR LODOS R): ametist moru ustu acik roadster, cam cerceve + koruma kemerleri
CARSPEC['ruzgar_s'] = _std(2.24, -2.18, 1.30, -1.28, 0.355, 0.935, 1.17,
    floor=0.20, floor_f=0.04, floor_r=0.04, zwb=0.75, zwt=0.30, zrt=-0.5, zrb=-0.8, z_peak=0.30, z_cab_r=-0.70,
    hood_wb=0.90, hood_ff=0.83, deck_rb=0.94, deck_rr=0.93, belt=0.90, wedge=0.03, deck_mid=0.95,
    fkit='shark', hkit='blade', rkit='diff', tkit='split', front_p=3.2, rear_p=3.8, hl_x0=0.48,
    y_rk=0.32, y_mid=0.50, y_fl=0.66, d_sh=0.05, roof_x=0.62, roadster=True,
    pillar_mat='dlo', roof_mat='dlo', z_ab=0.75, z_ge=0.75,
    door_cuts=[0.90, -0.62], handles=[-0.50], hood=(0.60, 1.80), trunk=(0.60, -1.90), fuel_z=-1.0,
    ducktail=(0.74, 0.04, 0.06), vents=[dict(box=(0.30, 0.50, 1.20, 1.45), skew=0.0, louvres=3)],
    gills=[dict(box=(0.86, 0.95, 0.48, 0.66), n=2, slant=0.04)],
    flare=0.035, exhaust='round', ex_r=0.038, mirror_dz=0.10)

# ---- safak_v10: gunes sarisi ortadan motorlu superkar (kama), motor kapagi panjurlu, buyuk yan girisler
CARSPEC['safak_v10'] = _std(2.34, -2.28, 1.36, -1.30, 0.355, 0.965, 1.13,
    floor=0.13, floor_f=0.05, zwb=1.10, zwt=0.30, zrt=-0.30, zrb=-1.62, z_peak=-0.02, z_ff=1.82, z_rr=-1.80,
    hood_wb=0.74, hood_ff=0.66, deck_rb=0.90, deck_rr=0.885, belt=0.77, wedge=0.10, belt_f=0.62, belt_wb=0.73, belt_wf=0.76, belt_r=0.93,
    fkit='shark', hkit='slit', rkit='vent', tkit='bar', front_p=3.0, rear_p=3.6, le=0.62, hl_y=0.56, hl_x0=0.50,
    fprof=[(0.0, 0.0), (0.04, 0.40), (0.10, 0.50), (0.28, 0.52), (0.45, 0.46), (0.65, 0.33), (0.85, 0.16), (1.0, 0.0)],
    rprof=[(0.0, 0.0), (0.05, 0.28), (0.14, 0.42), (0.45, 0.46), (0.75, 0.44), (0.90, 0.32), (1.0, 0.0)],
    y_rk=0.24, y_mid=0.40, y_fl=0.56, d_sh=0.05, tuck=0.06, roof_x=0.52, rw_pow=0.9, rt_drop=0.03, ws_bow=0.02,
    scallop=0.035, pillar_mat='dlo', roof_mat='paint', cpillar_mat='paint', z_ge=-0.58, slant=[(-0.58, 0.24)], z_ab=0.95,
    door_cuts=[1.0, -0.30], handles=[], hood=None, fuel=False,
    wing=dict(span=1.56, chord=0.22, y=1.08, z=-1.74, aoa=8, up_x=0.40, base_y=0.89, base_z=-1.80, ep_h=0.14),
    vents=[dict(box=(0.16, 0.40, 1.30, 1.55), skew=-0.06, louvres=4)],
    gills=[dict(box=(-0.80, -0.36, 0.32, 0.58), n=4, slant=0.20, frame='paint', slat='trim')],
    flare=0.04, flare_r=0.06, skirt_out=0.02, splitter=0.06, exhaust='round', ex_r=0.04, mirror_dz=0.10, fins=4)

# ---- alaz_x1: seker kirmizisi genis govde performans coupe, perchinli camurluk, kanat, yan solungac
CARSPEC['alaz_x1'] = _std(2.44, -2.43, 1.40, -1.36, 0.355, 0.945, 1.31,
    floor=0.15, zwb=0.84, zwt=0.06, zrt=-0.70, zrb=-1.58, z_peak=-0.30, z_ff=1.98, z_rr=-1.96,
    hood_wb=0.97, hood_ff=0.93, deck_rb=1.04, deck_rr=1.03, belt=0.96, wedge=0.04,
    fkit='suv', hkit='twin', rkit='vent', tkit='C', front_p=3.6, rear_p=4.0, gw=0.50,
    y_rk=0.28, y_mid=0.49, y_fl=0.70, d_sh=0.07, roof_x=0.62, rw_pow=0.9,
    pillar_mat='dlo', roof_mat='dlo', z_ge=-1.05, slant=[(-1.05, 0.2)], z_ab=0.70,
    door_cuts=[0.95, -0.55], handles=[-0.42], hood=(0.64, 1.96), trunk=(0.62, -1.94), fuel_z=-1.12,
    overfender=True, rivets=False, of_out=0.03, of_w=0.06, of_mat='paint', flare=0.06, flare_r=0.07,
    wing=dict(span=1.50, chord=0.22, y=1.24, z=-1.72, aoa=10, up_x=0.40, base_y=1.03, base_z=-1.80, ep_h=0.16),
    vents=[dict(box=(0.30, 0.48, 1.35, 1.62), skew=0.06, louvres=4)],
    gills=[dict(box=(0.92, 1.0, 0.46, 0.70), n=2, slant=0.06)], skirt_out=0.02,
    exhaust='round', ex_r=0.04, mirror_dz=0.17)

# ---- kuzgun_s9: metalik gumus cift seritli super coupe, uzun kaput, fastback, karbon tavan
CARSPEC['kuzgun_s9'] = _std(2.44, -2.43, 1.40, -1.36, 0.355, 0.935, 1.29,
    floor=0.145, zwb=0.70, zwt=-0.02, zrt=-0.62, zrb=-1.62, z_peak=-0.32, z_ff=1.98, z_rr=-1.96,
    hood_wb=0.95, hood_ff=0.88, deck_rb=1.01, deck_rr=1.0, belt=0.93, wedge=0.05, belt_r=1.0,
    fkit='hex', hkit='blade', rkit='diff', tkit='split', front_p=3.2, rear_p=3.8, gw=0.38,
    fprof=[(0.0, 0.0), (0.05, 0.30), (0.12, 0.42), (0.30, 0.45), (0.56, 0.43), (0.74, 0.38), (0.85, 0.28), (0.94, 0.13), (1.0, 0.0)],
    y_rk=0.27, y_mid=0.47, y_fl=0.68, d_sh=0.07, roof_x=0.60, rw_pow=0.8, flare_r=0.06,
    pillar_mat='dlo', roof_mat='dlo', z_ge=-0.98, slant=[(-0.98, 0.26)], z_ab=0.56,
    door_cuts=[0.92, -0.62], handles=[-0.48], hood=(0.62, 1.94), trunk=(0.60, -1.94), fuel_z=-1.12,
    stripes=(0.05, 0.17), stripe_le=0.81,
    wing=dict(span=1.42, chord=0.20, y=1.18, z=-1.76, aoa=9, up_x=0.38, base_y=1.0, base_z=-1.84, ep_h=0.13),
    vents=[dict(box=(0.24, 0.44, 1.30, 1.58), skew=0.0, louvres=4)],
    gills=[dict(box=(0.92, 1.0, 0.46, 0.70), n=3, slant=0.05)],
    flare=0.04, exhaust='round', ex_r=0.04, mirror_dz=0.16)
