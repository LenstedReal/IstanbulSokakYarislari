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


def govde(x, mode):
    """Motor dongusu son islemi (dairesel): alt govde, ust-orta isirik, camur kesigi, hafif doyma. Dongu bozulmaz."""
    k = {'on': 1.0, 'lim': 0.8, 'idle': 0.7, 'off': 0.6}[mode]
    y = x + clpf(x, 120, 2) * 0.42 * k + cbpf(x, 1900, 4200, 1) * 0.34 * k - cpeak(x, 380, 1.1) * 0.20
    y = y / (np.max(np.abs(y)) + 1e-9)
    y = chpf(csat(y, 1.0 + 0.7 * k), 38, 2)
    # tup / tunel yansimasi: cok kisa, dusuk seviyeli iki gecikme (genislik hissi, tek kanal uyumlu)
    return y + 0.13 * k * clpf(cdelay(y, 0.0173), 3200, 1) + 0.09 * k * clpf(cdelay(y, 0.0311), 2400, 1)


# efekt basina: (alt vurus seviyesi, vurus Hz, parlaklik, oda sn, oda karisimi, doyma)
CILA = {
    'click': (0.10, 150, 0.10, 0.10, 0.05, 1.1), 'back': (0.10, 120, 0.05, 0.10, 0.05, 1.1), 'confirm': (0.28, 82, 0.15, 0.45, 0.14, 1.2),
    'cash': (0.18, 95, 0.18, 0.40, 0.12, 1.1), 'coin': (0.0, 0, 0.12, 0.35, 0.11, 1.0), 'error': (0.25, 70, 0.0, 0.25, 0.10, 1.3),
    'beep': (0.20, 98, 0.08, 0.60, 0.16, 1.2), 'go': (0.42, 62, 0.15, 0.90, 0.20, 1.4), 'shift': (0.50, 68, 0.12, 0.22, 0.10, 1.6),
    'shiftperfect': (0.45, 64, 0.20, 0.50, 0.16, 1.4), 'nitro': (0.55, 52, 0.12, 0.60, 0.14, 1.5), 'screech': (0.0, 0, 0.0, 0.45, 0.12, 1.2),
    'win': (0.50, 58, 0.16, 1.30, 0.24, 1.2), 'lose': (0.45, 50, 0.0, 1.30, 0.26, 1.2), 'crate': (0.60, 54, 0.16, 0.90, 0.20, 1.4),
    'upgrade': (0.45, 60, 0.15, 0.55, 0.16, 1.3), 'whoosh': (0.18, 46, 0.05, 0.40, 0.12, 1.1)}


def cila(name, x, rng):
    """Efekt son islemi: alt vurus katmani + parlaklik + ortak gece/sokak odasi + doyma. Ayni oda hepsini tek dunyada toplar."""
    v, hz, par, rt, wet, dr = CILA[name]
    x = np.asarray(x, dtype=np.float64)
    x = x / (np.max(np.abs(x)) + 1e-9)
    if v > 0:
        n = min(len(x), int(0.34 * SR))
        t = np.arange(n) / SR
        vur = np.sin(2 * np.pi * (hz * t + hz * 0.035 * (1 - np.exp(-t * 38)))) * np.exp(-t * (9 if v >= 0.4 else 20)) * np.clip(t / 0.003, 0, 1) * np.clip((n / SR - t) / 0.03, 0, 1)
        ilk = int(np.argmax(np.abs(x) > 0.25 * np.max(np.abs(x))))
        ilk = min(ilk, max(0, len(x) - n))
        x[ilk:ilk + n] += vur * v
    if par > 0:
        x = x + hpf(x, 5200, 1) * par
    x = np.tanh(x * dr) / np.tanh(dr)
    y = room(x, rng, rt, wet, 5200.0, ((0.013, 0.30), (0.027, 0.20), (0.041, 0.12)))
    e = np.sqrt(np.convolve(y ** 2, np.ones(441) / 441, 'same'))                 # duyulmayan kuyrugu kes
    son = int(np.max(np.nonzero(e > 0.0025 * np.max(e))[0])) + 1
    return fade_edges(y[:son], 0.0005, min(0.05, son / SR * 0.2))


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
            x = loop_level(govde(x, mode), ENGINE_LUFS[mode], ENGINE_CEIL)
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
            o.w('Sfx/' + nm, shot_level(cila(name, fn(rng_for('sfx/' + nm), k), rng_for('cila/' + nm)), pk))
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
