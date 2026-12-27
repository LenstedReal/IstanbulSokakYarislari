def design(factory):
    return factory(2.44, -2.43, 1.40, -1.36, 0.355, 0.978, 1.265,
        floor=0.15, rdepth=1.40, zwb=0.94, zwt=0.14, zrt=-0.51, zrb=-1.83, z_peak=-0.30, z_ff=1.98, z_rr=-1.96,
        hood_wb=0.97, hood_ff=0.835, deck_rb=1.04, deck_rr=1.03, belt=0.96, wedge=0.04,
        fkit='shark', hkit='blade', rkit='vent', tkit='split', front_p=3.6, rear_p=4.0, gw=0.50,
        y_rk=0.28, y_mid=0.49, y_fl=0.70, d_sh=0.07, roof_x=0.585, rw_pow=0.9,
        pillar_mat='dlo', roof_mat='dlo', z_ge=-1.25, slant=[(-1.25, 0.13)], z_ab=0.70,
        door_cuts=[0.95, -0.55], handles=[-0.42], hood=(0.64, 1.96), trunk=(0.62, -1.94), fuel_z=-1.12,
        overfender=True, rivets=True, of_out=0.017, of_w=0.06, of_mat='paint', flare=0.06, flare_r=0.07,
        wing=dict(span=1.68, chord=0.22, y=1.205, z=-1.72, aoa=10, up_x=0.40, base_y=1.03, base_z=-1.80, ep_h=0.16),
        vents=[dict(box=(0.30, 0.48, 1.35, 1.62), skew=0.06, louvres=4)],
        gills=[dict(box=(0.92, 1.0, 0.46, 0.70), n=2, slant=0.06)], skirt_out=0.02,
        exhaust='round', ex_r=0.04, mirror_dz=0.17)
