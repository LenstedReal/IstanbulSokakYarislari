#!/usr/bin/env python3
"""Istanbul Sokak Yarislari - tum ses setini uretir (motorlar, efektler, ambiyanslar) ve kontrol raporunu yazar.

  python3 scripts/sound/build_all.py [hedef_klasor]
  varsayilan hedef: Assets/_Project/Resources/Audio/

Yalnizca numpy + scipy (internet, ffmpeg, kurulum yok). Deterministik: ayni betik her seferinde ayni dosyalari uretir.
Menu muzigi (Audio/Muzik/) bu betikle URETILMEZ ve bu klasore dokunulmaz (gelistiricinin kendi parcasi).

Yaklasim ve kutuphane kodu Derby Arena 1.0.0.6 ses araclarindan uyarlandi (derbyarena/scripts/soundlib.py,
soundengines.py, soundfx.py, soundforge.py, soundcheck.py): atesleme darbesi motor modeli, egzoz taragi, susturucu
rezonanslari, dongu filtre zincirleri, modal metal / cam, sentetik oda yanitlari.

Seviye standardi (soundcheck raporunda dogrulanir):
  motor donguleri     gaz acik -12 LUFS, rolanti -14, gaz kapali -15, kesici -12; tavan -3 dBFS (4x ust-ornekli yumusak sinir)
  turbo islik dongusu tepe -6 dBFS;  blow-off tepe -6 dBFS;  egzoz patlamasi tepe -3 dBFS
  efektler (Sfx)      tepe -6 dBFS (arayuz tiklari -8 dBFS)
  ambiyanslar         -18 LUFS, tavan -3 dBFS, stereo 22.05 kHz
"""
import os, sys, time
import numpy as np
from scipy import signal

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from dsp import *
import engines as E
import sfx as F
import ambience as A
import soundcheck as SC

ROOT = os.path.normpath(os.path.join(HERE, '..', '..'))
DEFAULT_OUT = os.path.join(ROOT, 'Assets', '_Project', 'Resources', 'Audio')

ENGINE_LUFS = {'on': -12.0, 'idle': -14.0, 'off': -15.0, 'lim': -12.0}
ENGINE_CEIL = -3.0


def loop_level(x, target_lufs, ceil_db, sr=SR):
    """Dongu seviyesi: hedef LUFS'a olcekle, sonra 4x ust-orneklenmis yumusak sinirlayici ile tavanin altinda tut.
    Sinirlayici bellek tutmayan (orneksel) bir egri oldugu icin dairesellik bozulmaz. Birkac tur: sinir LUFS'u dusurur."""
    for _ in range(4):
        cur = lufs(x, sr, loop=True)
        x = x * 10 ** ((target_lufs - cur) / 20)
        if x.ndim == 1:
            up = signal.resample(x, len(x) * 4)
            up = limit(up, ceil_db - 0.25, 0.55)
            x = signal.resample(up, len(x))
        else:
            x = np.stack([signal.resample(limit(signal.resample(x[:, c], len(x) * 4), ceil_db - 0.25, 0.55), len(x)) for c in range(x.shape[1])], 1)
        if abs(lufs(x, sr, loop=True) - target_lufs) < 0.3:
            break
    pk = np.max(np.abs(x))
    if pk > 10 ** (ceil_db / 20):
        x = x * 10 ** (ceil_db / 20) / pk
    return x


def quiet_start(x, sr=SR):
    """Donguyu dairesel olarak dondur: dosya, 5 ms'lik zarfin en sessiz noktasinda (sifira yakin) baslasin. Dongu
    icerigi ve kesintisizlik degismez; yalnizca birlesim, atesleme darbelerinin arasindaki sessiz ana denk gelir."""
    k = int(0.005 * sr)
    env = np.convolve(np.concatenate([x[-k:], x, x[:k]]) ** 2, np.ones(k) / k, 'same')[k:-k]
    i = int(np.argmin(env))
    return np.roll(x, -i)


def shot_level(x, peak):
    """Tek seferlik: tepe normalize (gercek tepe 4x olculur ve tavani asarsa kisilir)."""
    x = norm_peak(x, peak)
    tp = true_peak_db(x)
    if tp > peak + 0.3:
        x = x * 10 ** ((peak - tp) / 20)
    return x


class Out:
    def __init__(self, root):
        self.root = root
        self.files = []

    def w(self, rel, x, sr=SR):
        p = os.path.join(self.root, rel + '.wav')
        write_wav(p, x, sr)
        self.files.append(p)


def build_engines(o):
    bands = [('idle', 900, 'idle'), ('onload_low', 2500, 'on'), ('onload_mid', 4500, 'on'), ('onload_high', 7000, 'on'),
             ('offload_low', 2500, 'off'), ('offload_mid', 4500, 'off'), ('offload_high', 7000, 'off')]
    for fam, spec in E.FAMILIES.items():
        print('motor', fam)
        for name, rpm, mode in bands + [('limiter', spec['limiter_rpm'], 'lim')]:
            rng = rng_for('%s/%s' % (fam, name))
            x, _ = E.engine_loop(fam, rpm, mode, rng)
            x = loop_level(x, ENGINE_LUFS[mode], ENGINE_CEIL)
            x = quiet_start(x)
            o.w('Engine/%s/%s' % (fam, name), x)
        # tipe ozel turbo / blow-off / patlama
        if fam == 'i4_turbo':
            o.w('Engine/%s/turbo_spool' % fam, shot_level(E.turbo_spool(rng_for(fam + 'spool'), 2900.0, False), -6.0))
            for k, nm in enumerate(('blowoff', 'blowoff_2', 'blowoff_3')):
                o.w('Engine/%s/%s' % (fam, nm), shot_level(E.blowoff(rng_for(fam + nm), k, 2100.0), -6.0))
        if fam == 'v6_turbo':
            o.w('Engine/%s/turbo_spool' % fam, shot_level(E.turbo_spool(rng_for(fam + 'spool'), 2300.0, True), -6.0))
            for k, nm in enumerate(('blowoff', 'blowoff_2', 'blowoff_3')):
                o.w('Engine/%s/%s' % (fam, nm), shot_level(E.blowoff(rng_for(fam + nm), (1, 0, 2)[k], 1650.0), -6.0))
        for k in range(1, 4):
            nm = 'backfire_%d' % k
            o.w('Engine/%s/%s' % (fam, nm), shot_level(E.pop_shot(rng_for(fam + nm), spec['pop_kind']), -3.0))


def build_sfx(o):
    print('efektler')
    table = [('click', F.click, 3, -8.0), ('back', F.back, 2, -8.0), ('confirm', F.confirm, 2, -6.0), ('cash', F.cash, 2, -6.0),
             ('error', F.error, 2, -6.0), ('beep', F.beep, 1, -6.0), ('go', F.go, 1, -6.0), ('shift', F.shift, 3, -6.0),
             ('shiftperfect', F.shiftperfect, 2, -6.0), ('nitro', F.nitro, 2, -6.0), ('screech', F.screech, 2, -6.0),
             ('win', F.win, 1, -6.0), ('lose', F.lose, 1, -6.0), ('crate', F.crate, 2, -6.0), ('upgrade', F.upgrade, 2, -6.0),
             ('whoosh', F.whoosh, 3, -6.0), ('coin', F.coin, 3, -6.0)]
    for name, fn, nv, pk in table:
        for k in range(nv):
            nm = name if k == 0 else '%s_%d' % (name, k + 1)
            o.w('Sfx/' + nm, shot_level(fn(rng_for('sfx/' + nm), k), pk))
    # ortak arac sesleri (motor tipi klasorunde yoksa kullanilir; v8 / v10 turbo islik ve blow-off icin bunlari alir)
    o.w('Sfx/turbo_spool', shot_level(E.turbo_spool(rng_for('sfx/turbo_spool'), 2500.0, False), -6.0))
    for k, nm in enumerate(('blowoff', 'blowoff_2', 'blowoff_3')):
        o.w('Sfx/' + nm, shot_level(E.blowoff(rng_for('sfx/' + nm), k, 1850.0), -6.0))
    for k in range(1, 4):
        o.w('Sfx/backfire_%d' % k, shot_level(E.pop_shot(rng_for('sfx/backfire_%d' % k), ('mid', 'pop', 'deep')[k - 1]), -3.0))
    x = E.tire_screech_loop(rng_for('sfx/tire_screech'))
    o.w('Sfx/tire_screech', loop_level(x, -16.0, -3.0))


def build_amb(o):
    print('ambiyans')
    for nm, fn in (('ambiyans_sehir', A.city_night), ('ambiyans_yagmur', A.rain), ('ambiyans_kalabalik', A.crowd)):
        x = fn(rng_for('amb/' + nm))
        o.w('Sfx/' + nm, loop_level(x, -18.0, -3.0, A.AR), A.AR)


if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_OUT
    t0 = time.time()
    o = Out(out)
    build_engines(o)
    build_sfx(o)
    build_amb(o)
    print('%d dosya, %.1f s' % (len(o.files), time.time() - t0))
    rows = [r for r in SC.scan(out)]
    rep = os.path.join(HERE, 'soundcheck_report.txt')
    print(SC.report(rows, rep))
