#!/usr/bin/env python3
"""Oyunun ses karisimini cevrimdisi kurar (EngineVoice.Update / MixEngine ile ayni hesap, 60 kare/sn), olcer, onizleme yazar.

  python3 onizleme.py olc    [Audio]           komsu bant benzerligi (0'a yakinsa esit guclu gecis dogrudur) + rolantiden kesiciye 5 vites supurme olcumleri
  python3 onizleme.py onizle [Audio] cikti.mp3 kalkis, vitesler, nitro, bitis, arayuz
"""
import os, subprocess, sys
import numpy as np
from dsp import *
import engines as E
KOK = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity-game', 'Assets', '_Project', 'Resources', 'Audio'))
DEV = dict(idle=E.IDLE, limiter=E.LIMIT, **dict(E.BANT)); KARE = SR // 60; GAIN = .85
SES = dict(master=.9, music=.6, sfx=.85, engine=1., ui=.7)
sst = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(min(1, max(0, (x - a) / max(1e-3, b - a))))
ussel = lambda dt, k: 1 - np.exp(-dt * k)


class Katman:
    def __init__(s, x, ref=0., motor=False):
        s.x = x; s.ref = ref; s.motor = motor; s.cur = s.hedef = 0.; s.pos = 0.; s.pitch = 1.; s.v = 0.

    def kare(s, v):
        n = KARE
        if v < 1e-5 and s.v < 1e-5: s.pos = (s.pos + s.pitch * n) % len(s.x); s.v = v; return 0
        p = (s.pos + s.pitch * np.arange(n)) % len(s.x); i = p.astype(int); f = p - i
        y = (s.x[i] * (1 - f) + s.x[(i + 1) % len(s.x)] * f) * np.linspace(s.v, v, n, endpoint=False)
        s.pos = (s.pos + s.pitch * n) % len(s.x); s.v = v; return y


class Motor:
    """EngineVoice'un aynisi."""
    def __init__(s, kok, tip, red, rng):
        o = lambda a: read_wav('%s/%s.wav' % (kok, a))[0]; var = lambda a: os.path.exists('%s/%s.wav' % (kok, a)); s.rng = rng; s.red = red
        s.idle = Katman(o('Engine/%s/idle' % tip), 900, True); s.on = [s.idle]; s.off = [s.idle]
        for b, r in E.BANT:
            for l, k in ((s.on, 'on'), (s.off, 'off')):
                if var('Engine/%s/%sload_%s' % (tip, k, b)): l.append(Katman(o('Engine/%s/%sload_%s' % (tip, k, b)), r, True))
        s.lim = Katman(o('Engine/%s/limiter' % tip), 7000); d = 'Engine/%s/' % tip if var('Engine/%s/turbo_spool' % tip) else 'Sfx/'
        s.spool, s.cig, s.sur, s.islak, s.nitro, s.ruz = [Katman(o(a)) for a in (d + 'turbo_spool', 'Sfx/tire_screech', 'Sfx/tire_scrub', 'Sfx/tire_wet', 'Sfx/nitro_loop', 'Sfx/ruzgar')]
        s.hep = s.on + s.off[1:] + [s.lim, s.spool, s.cig, s.sur, s.islak, s.nitro, s.ruz]; s.efekt = {id(k) for k in s.hep[-5:]}
        for k in s.hep: k.pos = rng.random() * (len(k.x) - 1)
        s.r = s.l = s.b = s.k = s.nt = s.w = 0.

    def gecis(s, set_, rpm, g):
        if rpm <= set_[0].ref: set_[0].hedef += g * g; return
        if rpm >= set_[-1].ref: set_[-1].hedef += g * g; return
        for a, b in zip(set_, set_[1:]):
            if a.ref <= rpm <= b.ref: t = (rpm - a.ref) / (b.ref - a.ref) * np.pi / 2; a.hedef += (np.cos(t) * g) ** 2; b.hedef += (np.sin(t) * g) ** 2; return

    def kare(s, rpm, yuk, boost=0., kayma=0., nitro=False, hiz=0., islak=False, motorv=1., efektv=1., ruzgar=True):
        dt = 1 / 60; s.r = rpm if s.r <= 0 else s.r + (rpm - s.r) * ussel(dt, 30); s.l += (yuk - s.l) * ussel(dt, 14); r = s.r
        for k in s.hep: k.hedef = 0.
        s.gecis(s.on, r, np.sin(s.l * np.pi / 2)); s.gecis(s.off, r, np.cos(s.l * np.pi / 2)); m = [k for k in s.hep if k.motor]
        for k in m: k.pitch = np.clip(r / k.ref, .3, 2.8)
        lim = sst(s.red * .965, s.red * .995, r) * s.l; s.lim.hedef = lim ** 2; s.lim.pitch = np.clip(r / 7000, .7, 1.4); duck = 1 - .85 * lim
        s.b += (boost - s.b) * ussel(dt, 8); s.spool.hedef = (s.b * (.3 + .7 * s.l) * .8) ** 2; s.spool.pitch = .55 + .85 * s.b
        s.k += (kayma - s.k) * ussel(dt, 10); q = 0 if islak else sst(.22, .75, s.k) * .75
        s.cig.hedef = q * q; s.cig.pitch = .8 + .36 * s.k; s.sur.hedef = (sst(.02, .4, s.k) * .3 if islak else sst(.02, .3, s.k) * .6 * (1 - .5 * q)) ** 2; s.sur.pitch = .75 + .5 * s.k
        s.islak.hedef = (sst(.02, .5, s.k) * .85) ** 2 if islak else 0; s.islak.pitch = .85 + .3 * s.k
        s.nt = min(1, s.nt + dt / .3) if nitro else max(0, s.nt - dt / .09); s.nitro.hedef = (s.nt * .8) ** 2; s.nitro.pitch = .9 + .15 * s.nt
        v = np.clip((hiz - 10) / 75, 0, 1); s.w += (v - s.w) * ussel(dt, 5 if v > s.w else 1.6); s.ruz.hedef = (s.w ** 1.3 * .8) ** 2 if ruzgar else 0; s.ruz.pitch = .75 + .55 * s.w
        y = np.zeros(KARE)
        for k in s.hep:
            g = k.hedef ** .5 * (duck if k.motor else 1)
            k.cur += (g - k.cur) * ussel(dt, 35)
            if g <= 0 and k.cur < .0015: k.cur = 0.
            y = y + k.kare(min(1, k.cur * (efektv if id(k) in s.efekt else motorv) * GAIN))
        return y


def benzerlik(kok):
    t = []
    for a in E.AILE:
        for kip in ('on', 'off'):
            B = [('idle', 900)] + [('%sload_%s' % (kip, b), r) for b, r in E.BANT if os.path.exists('%s/Engine/%s/%sload_%s.wav' % (kok, a, kip, b))]; c = []
            for (p, rp), (q, rq) in zip(B, B[1:]):
                x, y = [read_wav('%s/Engine/%s/%s.wav' % (kok, a, k))[0] for k in (p, q)]; M = int(min(len(x) * rp, len(y) * rq) / 120 / SR); r = (rp * rq) ** .5; n = int(M * 120 * SR / r)
                X, Y = [np.interp(np.arange(n) * r / w, np.arange(len(u)), u) for u, w in ((x, rp), (y, rq))]; c.append(np.corrcoef(X, Y)[0, 1])
            t += c; print('%-9s %-3s' % (a, kip), ' '.join('%5.2f' % v for v in c))
    print('ortalama benzerlik %.2f' % np.mean(t))


def yol(red, bas=1000., vites=5, hizlan=(1.5, 1.9, 2.4, 3.0, 3.6)):
    """Basit cekis: viteste devir yukselir, degisimde duser. (rpm, yuk, vites_ani) kare kare."""
    o = []; oran = (.64, .70, .75, .79); lo = red * .42
    for g in range(vites):
        n = int(hizlan[g] * 60)
        for i in range(n): u = i / n; o.append((lo + (red * .985 - lo) * (1 - (1 - u) ** 1.35) / 1, 1., 0))
        if g < vites - 1:
            yeni = red * .985 * oran[g]
            for i in range(9): o.append((red * .985 + (yeni - red * .985) * (i + 1) / 9, .1, 1 if i == 0 else 0))
            lo = yeni
    return o


def olc(kok):
    benzerlik(kok); w = int(.1 * SR)
    for a, red in (('i4_turbo', 7200), ('v6_turbo', 7280), ('v8', 7200), ('v10', 8900)):
        for ad in ('karisim',):
            m = Motor(kok, a, red, np.random.default_rng(3))
            f = [(950 + (red - 950) * i / 540, 1.) for i in range(540)] + [(red, 1.)] * 50          # duz supurme + kesici
            y = np.concatenate([m.kare(r, l, ruzgar=False) for r, l in f]); sup = y[30 * KARE:535 * KARE]
            e = np.array([10 * np.log10((hpf(sup, 250)[i:i + w] ** 2).mean()) for i in range(0, len(sup) - w, w // 2)]); tr = np.polyval(np.polyfit(np.arange(len(e)), e, 2), np.arange(len(e)))
            m = Motor(kok, a, red, np.random.default_rng(3)); z = np.concatenate([m.kare(r, l, ruzgar=False) for r, l, _ in yol(red)])
            s1 = abs(np.diff(z)); kn = np.arange(KARE, len(z) - 1, KARE); sin = np.percentile(s1, 99.9)
            print('%-9s %s: supurmede duzey sapmasi std %.1f dB, en cok %.1f dB; 5 vites tepe %.1f dB; kare sinirinda en buyuk adim %.2f (dosya ici %%99.9=1)' %
                  (a, ad, (e - tr).std(), abs(e - tr).max(), 20 * np.log10(abs(z).max()), s1[kn - 1].max() / sin))


class Masa:
    def __init__(s, sn): s.x = np.zeros((int(sn * SR), 2)); s.n = {}
    def koy(s, y, t, g=1., pan=0.):
        y = np.asarray(y); y = y if y.ndim == 2 else np.stack([y * (1 - max(0, pan)), y * (1 + min(0, pan))], 1)
        i = int(t * SR); k = min(len(y), len(s.x) - i); s.x[i:i + k] += y[:k] * g
    def cal(s, kok, ad, t, g=1., p=1., grup='sfx', klasor='Sfx/', pan=0.):
        v = [a for a in [ad] + ['%s_%d' % (ad, i) for i in range(2, 9)] if os.path.exists(kok + '/' + klasor + a + '.wav')]
        if ad.endswith('_'): v = [ad + str(i) for i in range(1, 6)]
        i = s.n.get(ad, -1) + 1; s.n[ad] = i; y, sr = read_wav(kok + '/' + klasor + v[i % len(v)] + '.wav'); y = y if y.ndim == 2 else y[:, None]
        n = int(len(y) * SR / sr / p); y = np.stack([np.interp(np.arange(n) * sr * p / SR, np.arange(len(c)), c) for c in y.T], 1)
        s.koy(y if y.shape[1] == 2 else y[:, 0], t, g * SES[grup], pan)


def onizle(kok, cikti):
    rng = np.random.default_rng(11); M = Masa(58); A = {}
    # --- yaris: V8 oyuncu, V10 rakip
    def yaris(t0, tip, red, rakip, rred, vites, nitrolu, rolanti):
        f = [(1000 + 30 * np.sin(i / 9), 0., 0) for i in range(int(rolanti * 60))]
        for i in range(150): f.append((1000 + (red * .56 - 1000) * min(1, i / 26), .75 if i < 30 else .55, 0))    # cizgide gaz
        go = len(f) / 60 + t0; f += yol(red, vites=vites, hizlan=(1.6, 1.8, 2.1, 2.5, 2.9)); bit = len(f) / 60 + t0
        f += [(red * .9 - (red * .9 - 1500) * (i / 170), .15, 0) for i in range(170)]
        duck = np.ones(len(f) + 600); T = lambda t: int((t - t0) * 60)
        for k in range(3): M.cal(kok, 'beep', go - 3 + k + .5 if k < 0 else go - 2.4 + .8 * k); duck[T(go - 2.4 + .8 * k):T(go - 2.4 + .8 * k) + 18] = .62
        M.cal(kok, 'go', go); duck[T(go):T(go) + 22] = .55
        duck[T(bit + .6):] = .4; duck = np.minimum(duck, np.r_[duck[:1], duck[:-1]]); duck = np.array([duck[max(0, i - 8):i + 1].mean() for i in range(len(duck))])
        m = Motor(kok, tip, red, rng); y = []; rk = Motor(kok, rakip, rred, rng); yr = []; fr = [(1000., 0., 0)] * int(rolanti * 60) + [(rred * .5, .6, 0)] * 156 + yol(rred, vites=5, hizlan=(1.55, 1.9, 2.2, 2.6, 3.))
        tl = lambda i: i / 60 + t0; nb = go + 4.2; ne = nb + 2.6
        for i, (r, l, s) in enumerate(f):
            t = tl(i); g = t - go; hiz = 0 if g < 0 else 78 * (1 - np.exp(-g / 5.5)) if t < bit else 60; nt = nitrolu and nb < t < ne
            y.append(m.kare(r, l, boost=0 if tip == 'v8' else (.9 * l if g > .5 else .3 * l), kayma=max(0, .95 - g * .75) if g > 0 else 0, nitro=nt, hiz=hiz if t < bit else 0, motorv=duck[i] * SES['engine'], efektv=SES['sfx']))
            R, L, _ = fr[min(i, len(fr) - 1)]; L = L if i < len(fr) else .1; uz = np.clip(g / 9, 0, 1) if g > 0 else 0
            yr.append(rk.kare(R, L, kayma=max(0, .5 - g) if g > 0 else 0, motorv=.35 * duck[i] * (1 - .6 * uz), efektv=.35 * SES['sfx'] * (1 - .6 * uz), ruzgar=False))
            if s:
                M.cal(kok, 'shift', t, .6 * rng.uniform(.86, 1), rng.uniform(.95, 1.05)); M.cal(kok, 'shiftperfect', t, .8) if rng.random() < .5 else None
                for j in range(rng.integers(1, 4)): M.cal(kok, 'backfire_', t + .04 + .08 * j, GAIN * rng.uniform(.5, 1) * (1 if j == 0 else .5), rng.uniform(.88, 1.14), 'engine', 'Engine/%s/' % tip)
                if 'turbo' in tip: M.cal(kok, 'blowoff', t + .02, GAIN * .8, rng.uniform(.93, 1.07), 'engine', 'Engine/%s/' % tip)
        M.koy(np.concatenate(y), t0); M.koy(np.concatenate(yr), t0, 1., .5); M.cal(kok, 'screech', go + .05, .8)
        if nitrolu: M.cal(kok, 'nitro', nb, .9); M.cal(kok, 'nitro_end', ne, .76)
        M.cal(kok, 'win', bit + .6); M.cal(kok, 'tezahurat', bit + .6, .8); k, sr = read_wav(kok + '/Sfx/ambiyans_kalabalik.wav'); n = int((bit + 2.5 - t0) * SR)
        k = np.stack([np.interp(np.arange(n) * sr / SR % len(c), np.arange(len(c)), c) for c in k.T], 1); z = np.clip(np.arange(n) / SR, 0, 1) * np.clip((n - np.arange(n)) / SR, 0, 1)
        M.koy(k * z[:, None], t0, .38 * SES['sfx']); A['kalkis'] = go; return bit + 4.4
    u = subprocess.run(['ffmpeg', '-v', 'error', '-threads', '1', '-i', kok + '/Muzik/yaris_muzik_2.ogg', '-t', '36', '-f', 's16le', '-ar', str(SR), '-ac', '2', '-'], capture_output=True).stdout
    u = np.frombuffer(u, '<i2').reshape(-1, 2) / 32768.; u = u * np.clip(np.arange(len(u)) / SR / 1.2, 0, 1)[:, None] * np.clip((len(u) - np.arange(len(u))) / SR / .9, 0, 1)[:, None]
    M.koy(u, 0, .33 * SES['music'])                                          # oyundaki duzeyiyle yaris muzigi
    t = yaris(0, 'v8', 7200, 'v10', 8900, 5, True, 3.0); print('V8 bitti %.1f sn' % t)
    t2 = yaris(t, 'i4_turbo', 7200, 'v6_turbo', 7280, 3, False, 1.6); print('I4 bitti %.1f sn' % t2); t = t2
    for ad, d in (('click', .30), ('click', .30), ('click', .32), ('back', .4), ('whoosh', .7), ('confirm', .6), ('coin', .3), ('coin', .3), ('coin', .45), ('cash', .9), ('error', .5), ('upgrade', 1.15), ('whoosh', .55), ('crate', 2.0)):
        M.cal(kok, ad, t, .6 if ad == 'whoosh' else .45 if ad == 'coin' else 1, 1, 'ui' if ad in ('click', 'back', 'confirm', 'error') else 'sfx'); t += d
    x = M.x[:int(min(58, t) * SR)] * SES['master']
    print('sure %.1f sn, kirpma oncesi tepe %.1f dBFS, LUFS %.1f' % (len(x) / SR, true_peak_db(x), lufs(x)))
    print('-1 dBFS ustu ornek sayisi %d' % (abs(x) > 10 ** (-1 / 20)).sum())
    if true_peak_db(x) > -1.5: x = x * 10 ** ((-1.5 - true_peak_db(x)) / 20)
    write_wav('/tmp/lr_onizleme.wav', x); subprocess.run(['ffmpeg', '-v', 'error', '-y', '-threads', '1', '-i', '/tmp/lr_onizleme.wav', '-b:a', '192k', cikti], check=True); os.remove('/tmp/lr_onizleme.wav')


if __name__ == '__main__':
    k = [a for a in sys.argv[2:] if os.path.isdir(a)]; k = k[0] if k else KOK
    olc(k) if sys.argv[1:2] != ['onizle'] else onizle(k, sys.argv[-1])
