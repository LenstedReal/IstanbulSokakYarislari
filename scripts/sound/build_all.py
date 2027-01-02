#!/usr/bin/env python3
"""Istanbul Sokak Yarislari - butun ses setini uretir ve olcer: python3 scripts/sound/build_all.py [hedef] [motor|sfx|hepsi]

Yalnizca numpy + scipy, deterministik. Audio/Muzik klasorune dokunulmaz (menu muzigi gelistiricinin kendi parcasi).
Seviye: telefon hoparlorunun bastigi bant (250 Hz ustu) K-agirlikli olculur; donguler RMS, tek seferlikler en yuksek
100 ms. Gercek tepe tavani -3 dBFS.
"""
import os, sys, time
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from dsp import *
import engines as E, sfx as F, ambience as A, soundcheck as SC

HEDEF = os.path.normpath(os.path.join(HERE, '..', '..', 'unity-game', 'Assets', '_Project', 'Resources', 'Audio'))
TAVAN = -3.0


def duy(x, sr, dongu):
    """Telefonda duyulan duzey (dB)."""
    y = x if x.ndim == 2 else x[:, None]
    if dongu: y = np.concatenate([y[-sr // 2:], y])
    y = hpf(k_weight(y, sr).T, 250, 2, sr).T
    if dongu: return 10 * np.log10((y[sr // 2:] ** 2).mean() + 1e-20)
    e = np.cumsum(np.r_[0, (y ** 2).mean(1)]); w = min(int(.1 * sr), len(y) - 1)
    return 10 * np.log10((e[w:] - e[:-w]).max() / w + 1e-20)


def duzey(x, hedef, sr=SR, dongu=False, tavan=TAVAN):
    """Hedef duzey + 4x ust-ornekli yumusak tavan. Tavan orneksel oldugu icin dongu bozulmaz."""
    for _ in range(3):
        x = x * 10 ** ((hedef - duy(x, sr, dongu)) / 20); y = x if x.ndim == 2 else x[:, None]
        y = np.stack([signal.resample(limit(signal.resample(c, 4 * len(c)), tavan - .2, .6), len(c)) for c in y.T], 1); x = y if x.ndim == 2 else y[:, 0]
    p = true_peak_db(x)
    return x * 10 ** (min(0, tavan - p) / 20)


def motorlar(w):
    for a in E.AILE:
        print('motor', a, flush=True)
        for ad, rpm, kip, hedef, sn in [('idle', E.IDLE, 'idle', -21.5, 4.)] + \
                [('onload_' + b, r, 'on', -18.2 + 2.2 * (r - 1575) / 7245, 3.) for b, r in E.BANT] + \
                [('offload_' + b, r, 'off', -23.2 + 1.7 * (r - 1575) / 7245, 1.7) for b, r in E.BANT] + [('limiter', E.LIMIT, 'lim', -17.0, 2.6)]:
            if 'top' in ad and a in ('i4_turbo', 'v6_turbo'): continue                 # bu motorlar 7600'u gecmez
            w('Engine/%s/%s' % (a, ad), duzey(E.dongu(a, rpm, kip, rng_for(a + '/' + ad), sn), hedef, dongu=True))
        for k in range(5): w('Engine/%s/backfire_%d' % (a, k + 1), duzey(E.patlak(rng_for('%s/bf%d' % (a, k)), a), -14.5))
        if 'turbo' in a:
            f0 = 1750. if a[0] == 'i' else 1450.
            w('Engine/%s/turbo_spool' % a, duzey(E.turbo(rng_for(a + 'tur'), f0), -22, dongu=True))
            for k in range(4): w('Engine/%s/blowoff%s' % (a, '_%d' % (k + 1) if k else ''), duzey(E.tahliye(rng_for('%s/bo%d' % (a, k)), k, f0 * 1.05), -18))


TEK = dict(click=(4, -25), back=(3, -25), confirm=(2, -22), cash=(3, -20), error=(2, -22), beep=(1, -17), go=(1, -14.5), shift=(5, -15.5), shiftperfect=(3, -18),
           nitro=(3, -15), nitro_end=(1, -18), screech=(3, -17), win=(2, -15), lose=(2, -17), crate=(2, -17), upgrade=(2, -18), whoosh=(4, -20), coin=(4, -22))


def efektler(w):
    print('efektler', flush=True)
    for ad, (nv, h) in TEK.items():
        for k in range(nv): nm = ad + ('_%d' % (k + 1) if k else ''); w('Sfx/' + nm, duzey(getattr(F, ad)(rng_for('sfx/' + nm), k), h))
    for ad, h in dict(nitro_loop=-18, tire_screech=-18, tire_scrub=-20, tire_wet=-20, ruzgar=-23).items(): w('Sfx/' + ad, duzey(getattr(F, ad)(rng_for('sfx/' + ad)), h, dongu=True))
    w('Sfx/turbo_spool', duzey(E.turbo(rng_for('sfx/tur'), 1600.), -22, dongu=True))
    for k in range(4): w('Sfx/blowoff' + ('_%d' % (k + 1) if k else ''), duzey(E.tahliye(rng_for('sfx/bo%d' % k), k, 1600.), -18))
    for k in range(5): w('Sfx/backfire_%d' % (k + 1), duzey(E.patlak(rng_for('sfx/bf%d' % k), 'v8'), -14.5))
    for k in range(2): w('Sfx/tezahurat' + ('_2' if k else ''), duzey(F.tezahurat(rng_for('sfx/tz%d' % k), k), -16, F.AR), F.AR)
    w('Sfx/ambiyans_kalabalik', duzey(F.kalabalik(rng_for('amb/kalabalik')), -21, F.AR, True), F.AR)
    for ad, fn in (('ambiyans_sehir', A.city_night), ('ambiyans_yagmur', A.rain)): w('Sfx/' + ad, duzey(fn(rng_for('amb/' + ad)), -23, A.AR, True), A.AR)


if __name__ == '__main__':
    kok = sys.argv[1] if len(sys.argv) > 1 else HEDEF; ne = sys.argv[2] if len(sys.argv) > 2 else 'hepsi'; t0 = time.time()
    yaz = lambda ad, x, sr=SR: write_wav(os.path.join(kok, ad + '.wav'), x, sr)
    if ne in ('motor', 'hepsi'): motorlar(yaz)
    if ne in ('sfx', 'hepsi'): efektler(yaz)
    print('%.0f sn' % (time.time() - t0))
    SC.rapor(kok, os.path.join(HERE, 'soundcheck_report.txt'))
