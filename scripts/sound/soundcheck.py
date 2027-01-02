#!/usr/bin/env python3
"""Ses dosyalarinin nesnel kontrolu: python3 soundcheck.py [Audio klasoru] [rapor.txt]

Sutunlar: sure, gercek tepe, RMS, bant enerjisi (%), sesin tepe/rms orani, dongu dosyalarinda ek yeri.
ek: ek yerindeki ikinci fark / dosya icindeki ikinci farklarin %99.9'u (<=1: ayirt edilemez);
ekdB: ek yerini ortalayan 100 ms'nin dosya ortancasina farki; -9'dan dusukse donguye sessizlik girmis demektir."""
import glob, os, sys
import numpy as np
from dsp import read_wav, true_peak_db, rms_db
DONGU = ('idle', 'onload_', 'offload_', 'limiter', 'turbo_spool', 'tire_', 'ambiyans_', 'nitro_loop', 'ruzgar')
BANT = ((0, 150), (150, 300), (300, 2500), (2500, 6000), (6000, 3e4))


def olc(p):
    x, sr = read_wav(p); m = x if x.ndim == 1 else x.mean(1); P = abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / sr); P /= P.sum() + 1e-20
    r = dict(sn=len(m) / sr, tp=true_peak_db(x), rms=rms_db(x), bant=[100 * P[(f >= a) & (f < b)].sum() for a, b in BANT], ek=None, dk=None)
    if os.path.basename(p).startswith(DONGU):
        d = abs(np.diff(m, 2)); r['ek'] = abs(np.diff(np.r_[m[-3:], m[:3]], 2)).max() / (np.percentile(d, 99.9) + 1e-12)
        w = int(.05 * sr); lv = lambda i: rms_db(m[np.arange(i - w, i + w) % len(m)]); ic = [lv(i) for i in range(w, len(m) - w, w)]; r['dk'] = min(lv(0), lv(-w), lv(w)) - np.median(ic)
    return r


def rapor(kok, yol=None):
    L = ['%-32s %5s %6s %6s  %s   %5s %5s' % ('dosya', 'sn', 'tepe', 'rms', '<150 -300 -2.5k -6k  >6k', 'ek', 'ekdB')]; hata = 0
    for p in sorted(glob.glob(kok + '/Engine/*/*.wav') + glob.glob(kok + '/Sfx/*.wav')):
        r = olc(p); k = r['tp'] > -1 or (r['ek'] is not None and (r['ek'] > 1.5 or r['dk'] < -9)); hata += k
        L.append('%-32s %5.2f %6.1f %6.1f  %s   %s%s' % (os.path.relpath(p, kok)[:-4], r['sn'], r['tp'], r['rms'], ' '.join('%4.0f' % b for b in r['bant']),
                 '' if r['ek'] is None else '%5.2f %5.1f' % (r['ek'], r['dk']), '  <-- HATA' if k else ''))
    L.append('%d dosya, %d hata' % (len(L) - 1, hata)); s = '\n'.join(L)
    if yol: open(yol, 'w').write(s + '\n')
    print(s); return hata


if __name__ == '__main__':
    k = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity-game', 'Assets', '_Project', 'Resources', 'Audio')
    sys.exit(int(rapor(sys.argv[1] if len(sys.argv) > 1 else os.path.normpath(k), sys.argv[2] if len(sys.argv) > 2 else None) > 0))
