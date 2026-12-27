def design(factory):
    return factory(2.29, -2.23, 1.32, -1.28, 0.33, 0.895, 1.385,
        floor=0.14, rdepth=1.78, zwb=0.65, zwt=0.06, zrt=-1.03, zrb=-1.45, z_peak=-0.45,
        hood_wb=0.93, hood_ff=0.84, deck_rb=1.02, deck_rr=1.005, belt=0.95, wedge=0.04, belt_f=0.78, belt_wb=0.90, belt_wf=0.85,
        le=0.76, hood_dome=-0.01, fkit='retro', hkit='visor', rkit='diff', tkit='retro', tl_y=0.90,
        fprof=[(0.0, 0.0), (0.06, 0.26), (0.15, 0.35), (0.40, 0.37), (0.62, 0.36), (0.80, 0.31), (0.92, 0.17), (1.0, 0.0)],
        rprof=[(0.0, 0.0), (0.06, 0.2), (0.15, 0.26), (0.40, 0.27), (0.70, 0.27), (0.88, 0.24), (0.96, 0.12), (1.0, 0.0)],
        front_p=4.5, rear_p=4.5, y_rk=0.26, y_mid=0.44, y_fl=0.62, d_sh=0.04, tumble=0.03, bt_in=0.035, crown=0.02, scallop=0.012,
        hard=(1, 2, 3, 4, 5, 7, 8, 9), roof_x=0.695, rw_pow=1.0, rt_drop=0.02, ws_bow=0.01,
        pillar_mat='paint', roof_mat='paint', z_ge=-1.14, slant=[(-1.14, 0.08)], z_ab=0.50, door_cuts=[0.80, -0.62], handles=[-0.50],
        hood=(0.62, 1.70), trunk=(0.62, -2.0), fuel_z=-0.95, ducktail=(0.78, 0.075, 0.085),
        flare=0.02, splitter=0.03, exhaust='round', ex_r=0.042, mirror_dz=0.16, fins=2)
