"""Iki yeni yaris parcasi, tumu sentez (numpy + scipy), dikissiz dongu.
  kopru:  "Kopru Alti"  148 BPM, 808 bas, cowbell ezgi, saz
  vites:  "Son Vites"   130 BPM, dort vurus, darbuka, asit bas, hicaz yayli
python3 yaris_muzik_2.py kopru|vites cikis.wav"""
import sys, os, wave
import numpy as np
from scipy import signal
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import dsp
R = 48000
f = lambda m: 440 * 2 ** ((m - 69) / 12)
T = lambda s: np.arange(int(s * R)) / R


def flt(x, kind, fc, o=2):
    return signal.sosfilt(signal.butter(o, np.minimum(np.array(fc) / (R / 2), .98), kind, output='sos'), x)


def saw(fr, t, ph=0.):
    y = np.zeros_like(t)
    for n in range(1, min(70, int(17000 / fr)) + 1): y += np.sin(2 * np.pi * fr * n * t + ph * n) / n
    return y * .6


def kare(fr, t):
    y = np.zeros_like(t)
    for n in range(1, min(60, int(17000 / fr)) + 1, 2): y += np.sin(2 * np.pi * fr * n * t) / n
    return y


class Parca:
    def __init__(s, bpm, bar, tohum):
        s.b = 60 / bpm; s.S = s.b / 4; s.bar = bar; s.N = int(round(bar * 4 * s.b * R)); s.g = np.random.default_rng(tohum); s.k = {}; s.gate = np.ones(s.N)

    def koy(s, kanal, a, t, k=1., p=0.):
        h = s.k.setdefault(kanal, np.zeros((s.N, 2))); i = int(t * R) % s.N; ix = (i + np.arange(len(a))) % s.N
        if a.ndim == 1: a = np.stack([a * np.sqrt(.5 * (1 - p)) * 1.414, a * np.sqrt(.5 * (1 + p)) * 1.414], 1)
        np.add.at(h, ix, a * k)

    def pompa(s, t, derin=.78, hiz=11., sn=None):
        i = int(t * R); n = int((sn or s.b * .92) * R); ix = (i + np.arange(n)) % s.N; s.gate[ix] = np.minimum(s.gate[ix], 1 - derin * np.exp(-np.arange(n) / R * hiz))

    # --- sesler
    def kick(s, sert=1.): t = T(.38); return np.tanh((np.sin(2 * np.pi * (47 * t + 4.2 * (1 - np.exp(-t * 42)))) * np.exp(-t * 7.5) + flt(s.g.normal(0, 1, len(t)), 'high', 2600) * np.exp(-t * 240) * .3) * 2.1 * sert) * .95

    def clap(s, uzun=.2):
        t = T(uzun + .1); x = np.zeros(len(t))
        for d in (0, .010, .019, .027): i = int(d * R); x[i:] += s.g.normal(0, 1, len(t) - i) * np.exp(-t[:len(t) - i] * (110 if d < .025 else 3.2 / uzun))
        y = flt(x, 'band', [850, 7500]) * .5; y[:int(.12 * R)] += (np.sin(2 * np.pi * 190 * t) * np.exp(-t * 34))[:int(.12 * R)] * .55; return y

    def hat(s, d): t = T(d * 3 + .01); m = sum(np.sign(np.sin(2 * np.pi * q * t)) for q in (4100, 5230, 6170, 7930, 9410)) * .12; return flt(m + s.g.normal(0, .8, len(t)), 'high', 7800, 4) * np.exp(-t / d * 2.4) * .34

    def sekizyuz(s, m0, m1, sn, kay=.08):
        t = T(sn); fr = f(m0) + (f(m1) - f(m0)) * np.clip((t - (sn - kay)) / kay, 0, 1); ph = np.cumsum(fr * (1 + 1.6 * np.exp(-t * 46))) / R; x = np.sin(2 * np.pi * ph) * np.exp(-t * 1.15)
        y = np.tanh(x * 3.0) * .62 + flt(np.tanh(x * 9), 'band', [140, 1500]) * .22; return y * np.minimum(1, t / .002) * np.minimum(1, (t[-1] - t) / .02)

    def cowbell(s, m, sn=.32): t = T(sn); x = kare(f(m), t) + kare(f(m) * 1.483, t) * .75; return np.tanh(flt(x, 'band', [f(m) * .8, 6800]) * 1.5) * (np.exp(-t * 26) * .7 + np.exp(-t * 7.5) * .45) * np.minimum(1, (t[-1] - t) / .02) * .5

    def saz(s, m, sn=.7, k=1.):
        """Tezeneli cift tel: Karplus-Strong + govde rezonanslari"""
        n = int(sn * R); o = np.zeros(n)
        for dt, gec in ((0, 0), (.06, .004), (12.03, .002)):
            P = R / f(m + dt); D = int(P); fr = P - D; ex = np.zeros(n); u = s.g.uniform(-1, 1, D); u = np.convolve(u, [.5, .5], 'same'); i0 = int(gec * R); ex[i0:i0 + D] = u[:max(0, n - i0)]
            q = .9965 if dt < 1 else .990; a = np.zeros(D + 3); a[0] = 1; a[D] -= q * .5 * (1 - fr); a[D + 1] -= q * .5; a[D + 2] -= q * .5 * fr; o += signal.lfilter([1.], a, ex) * (1 if dt < 1 else .35)
        o = o + .5 * sum(flt(o, 'band', [c * .88, c * 1.12]) for c in (230, 420, 980)) ; t = np.arange(n) / R
        return flt(np.tanh(o * .9), 'high', 140) * np.minimum(1, (t[-1] - t) / .03) * .5 * k

    def dum(s): t = T(.34); return np.tanh((np.sin(2 * np.pi * (92 * t + 1.5 * (1 - np.exp(-t * 60)))) * np.exp(-t * 11) + .4 * np.sin(2 * np.pi * 168 * t) * np.exp(-t * 20) + flt(s.g.normal(0, 1, len(t)), 'band', [500, 2500]) * np.exp(-t * 150) * .4) * 1.5) * .8

    def tek(s, y=0): t = T(.16); c = (1450, 1720, 1230)[y]; return (np.sin(2 * np.pi * c * t) * np.exp(-t * 62) * .5 + np.sin(2 * np.pi * c * 1.59 * t) * np.exp(-t * 80) * .3 + flt(s.g.normal(0, 1, len(t)), 'band', [2000, 9000]) * np.exp(-t * 85) * .65) * .8

    def yukselis(s, bitis, bar=2, k=.2):
        n = int(bar * 4 * s.b * R); u = np.arange(n) / n; x = s.g.normal(0, 1, n); y = np.zeros(n); B = 32
        for j in range(B): a, b = j * n // B, (j + 1) * n // B; y[a:b] = flt(x[max(0, a - 2000):b], 'band', [300 + 3500 * j / B, 1500 + 11000 * j / B])[-(b - a):]
        s.koy('fx', y * u ** 2.2 * k * np.minimum(1, (1 - u) * 50), bitis * 4 * s.b - bar * 4 * s.b)

    def zil(s, bar, k=.24): t = T(2.6); s.koy('fx', np.stack([flt(s.g.normal(0, 1, len(t)), 'high', 3800) * np.exp(-t * 2) for _ in (0, 1)], 1), bar * 4 * s.b, k)

    # --- karisim
    def bitir(s, yankili, oda_, hedef=-13.6, sn_eko=3):
        for a, k in {'bas': .60, 'zilli': 1.55, 'saz': 1.6, 'yayli': 1.6, 'ziller': 1.9, 'darbuka': 1.35, 'ped': 1.25, 'davul': .88}.items():
            if a in s.k: s.k[a] = s.k[a] * k
        def eko(h, k, n):
            o = h.copy()
            for i in range(1, n + 1): y = np.roll(h, int(i * sn_eko * s.S * R), 0) * k ** i; o += y[:, ::-1] if i % 2 else y
            return o
        for a, k in yankili.items(): s.k[a] = eko(s.k[a], k, 3)
        n = int(1.9 * R); ir = s.g.normal(0, 1, (n, 2)) * np.exp(-np.arange(n) / R * 3.9)[:, None]; ir = np.stack([flt(flt(ir[:, c], 'low', 6500), 'high', 320) for c in (0, 1)], 1); ir = np.roll(ir, int(.018 * R), 0); ir[:int(.018 * R)] = 0; ir /= np.sqrt((ir ** 2).sum(0))
        F = np.fft; oda = lambda h: np.stack([F.irfft(F.rfft(h[:, c]) * F.rfft(ir[:, c], s.N), s.N) for c in (0, 1)], 1)
        g = s.gate[:, None]; kuru = ('davul', 'fx', 'ziller'); m = sum(h if a in kuru else h * g for a, h in s.k.items()) + oda(sum(s.k[a] * k for a, k in oda_.items())) * (.35 + .65 * g)
        # ana kanal: 32 Hz alti kesik, 110 Hz alti tek kanal, ustler genis, bant doymasi, sinir
        w = 2 * np.pi * np.arange(s.N // 2 + 1) / s.N; H = lambda k, c, o=2: signal.sosfreqz(signal.butter(o, c / (R / 2), k, output='sos'), worN=w)[1]
        sz = lambda x, h: F.irfft(F.rfft(x) * h, s.N); mid, sd = (m[:, 0] + m[:, 1]) / 2, (m[:, 0] - m[:, 1]) / 2; hp = H('high', 32); mid = sz(mid, hp); sd = sz(sd, H('high', 130)) * 1.22
        alt = sz(mid, H('low', 130)); ust = sz(mid, H('high', 5200)); mid = mid + alt * .04 + ust * .42 + sz(mid, H('band', np.array([1600, 4200]), 1)) * .30; m = np.stack([mid + sd, mid - sd], 1)
        for _ in range(5):
            m *= 10 ** ((hedef - dsp.lufs(m, R, loop=True)) / 20); u = signal.resample(m, s.N * 2); a = np.abs(u); e = .72; u = np.where(a > e, np.sign(u) * (e + (.89 - e) * np.tanh((a - e) / (.89 - e))), u); m = signal.resample(u, s.N)
        return m * min(1, .92 / np.abs(m).max())


def kopru():
    p = Parca(148., 32, 11); b, S = p.b, p.S; K = p.kick(); C = [p.clap(.24) for _ in range(3)]; H = [p.hat(.028) for _ in range(6)]; O = p.hat(.14)
    kok = [38, 38, 34, 37, 38, 38, 41, 37]; r8 = [(0, 6), (6, 4), (10, 6)]
    ez = [(0, 74), (3, 74), (4, 75), (6, 74), (8, 78), (11, 75), (12, 74), (14, 72)], [(0, 74), (3, 74), (4, 72), (6, 74), (8, 70), (10, 72), (12, 73), (14, 69)]
    sz = [(0, 62), (1, 62), (2, 63), (3, 66), (4, 67), (6, 66), (7, 63), (8, 62), (10, 69), (11, 67), (12, 66), (13, 63), (14, 62), (15, 60)]
    for bar in range(32):
        t0 = bar * 4 * b; ara = 16 <= bar < 20; r = kok[bar % 8]
        if not ara:
            for s in ((0, 6, 10) if bar % 2 == 0 else (0, 6, 10, 13)): p.koy('davul', K, t0 + s * S, .92); p.pompa(t0 + s * S, .74, 10, S * 3.6)
            for j, (s, l) in enumerate(r8): n2 = kok[(bar + 1) % 8] if j == 2 else r; p.koy('bas', p.sekizyuz(r - (2 if r > 40 else 0) , n2 - (2 if n2 > 40 else 0), l * S), t0 + s * S, .80)
        p.koy('davul', C[bar % 3], t0 + 8 * S, .85); p.koy('davul', C[0], t0 + 8 * S + .008, .25, .7)
        if bar % 4 == 3: [p.koy('davul', C[1], t0 + s * S, .35 + .1 * i) for i, s in enumerate((13, 14, 15))]
        for s in range(16):
            if s % 2 == 0 or (bar % 2 and s > 10): p.koy('ziller', H[(s * 5 + bar) % 6], t0 + s * S, .34 + .16 * (s % 4 == 0), .35 * (-1) ** (s // 2))
            if bar % 4 == 2 and s in (6, 7): [p.koy('ziller', H[k % 6], t0 + s * S + k * S / 3, .26, -.4 + .2 * k) for k in range(3)]
        p.koy('ziller', O, t0 + 14 * S, .30, .2)
        if not ara:
            for s, m in ez[bar % 2]:
                p.koy('zilli', p.cowbell(m + (3 if bar % 8 == 6 else 0) * 0), t0 + s * S, .50, .25 * np.sin(s))
                if bar >= 24: p.koy('zilli', p.cowbell(m + 12, .2), t0 + s * S, .16, -.5)
        if ara or 8 <= bar < 16 or bar >= 28:
            for s, m in sz: p.koy('saz', p.saz(m + (0 if bar % 4 < 2 else (-2 if bar % 4 == 2 else -1) * 0), .55 if s % 2 else .8), t0 + s * S + .003 * (s % 3), (.62 if ara else .34) * (1 if s % 4 == 0 else .72), .45 if s % 2 else -.35)
        if bar % 2 == 0:
            t = T(8 * b + .3)
            for j, a in enumerate((0, 7, 12, 16 if r == 34 else (16 if r == 37 else 15))):
                for d in (-.08, .08): p.koy('ped', flt(saw(f(r + 24 + a + d), t, j), 'low', 1100 if not ara else 1900) * np.minimum(1, t / .4) * np.minimum(1, (t[-1] - t) / .4), t0, .040, d * 11)
    for e in (8, 20, 32): p.yukselis(e, 2, .15); p.zil(e % 32, .20)
    p.zil(16, .16); return p.bitir({'zilli': .34, 'saz': .30}, {'zilli': .20, 'saz': .34, 'ped': .5, 'davul': .035})


def vites():
    p = Parca(130., 32, 23); b, S = p.b, p.S; K = p.kick(1.1); C = [p.clap(.16) for _ in range(3)]; H = [p.hat(.03) for _ in range(6)]; O = [p.hat(.11) for _ in range(3)]
    dm = p.dum(); tk = [p.tek(i) for i in range(3)]; kok = [40, 40, 40, 41, 40, 40, 38, 41]
    ac = [0, 0, 12, 0, 1, 0, 0, 12, 0, 4, 0, 1, 0, 12, 1, 0]; dar = 'D.TkD.TkTkD.T.tk'
    mel = [(0, 76, 6), (6, 77, 2), (8, 80, 4), (12, 77, 2), (14, 76, 2), (16, 77, 3), (19, 76, 1), (20, 74, 4), (24, 76, 8), (32, 81, 4), (36, 80, 2), (38, 77, 2), (40, 80, 6), (46, 77, 2), (48, 76, 3), (51, 77, 1), (52, 76, 2), (54, 74, 2), (56, 71, 2), (58, 72, 2), (60, 76, 4)]
    for bar in range(32):
        t0 = bar * 4 * b; ara = 16 <= bar < 20; r = kok[bar % 8] - 12
        for q in range(4):
            if not ara: p.koy('davul', K, t0 + q * b, .95)
            p.pompa(t0 + q * b, .30 if ara else .80, 12)
        for q in (1, 3): p.koy('davul', C[(bar + q) % 3], t0 + q * b, .62)
        for s in range(16):
            if s % 4 == 2: p.koy('ziller', O[(bar + s) % 3], t0 + s * S, .42, .2)
            p.koy('ziller', H[(s * 7 + bar) % 6], t0 + s * S + (.005 if s % 2 else 0), .24 + .10 * (s % 4 == 0), -.35 if s % 2 else .3)
            c = dar[s]; k = 1.35 if ara else .95
            if c == 'D': p.koy('darbuka', dm, t0 + s * S, .55 * k, -.1)
            elif c != '.': p.koy('darbuka', tk[(s + bar) % 3], t0 + s * S, (.46 if c == 'T' else .28) * k, .35 if c == 'T' else -.3)
            if bar % 4 == 3 and s >= 12: p.koy('darbuka', tk[s % 3], t0 + s * S + S / 2, .30 * k, .1)
            # asit bas: acilan suzgec
            n = r + ac[(s + (bar // 4) * 0) % 16]; t = T(S * .95); u = (bar + s / 16) / 32; ce = 320 + 2100 * (.5 - .5 * np.cos(2 * np.pi * u * 4)) * (.6 if ara else 1); x = saw(f(n + 12), t) + .5 * kare(f(n + 12), t)
            y = flt(x, 'low', ce, 4) ; pk = signal.lfilter(*signal.iirpeak(min(ce * 1.05, 9000) / (R / 2), 4.5), x) * 1.1; x = np.tanh((y + pk) * 1.7) * .5 * np.exp(-t * 5) + np.sin(2 * np.pi * f(n) * t) * .75 * np.exp(-t * 3)
            p.koy('bas', x * np.minimum(1, t / .002) * np.minimum(1, (t[-1] - t) / .006), t0 + s * S, .52 if not ara else .30)
        if bar % 2 == 0:
            t = T(8 * b + .3)
            for j, a in enumerate((0, 7, 12, 16)):
                for d in (-.07, .07): p.koy('ped', flt(saw(f(r + 24 + a + d), t, j), 'low', 1300) * np.minimum(1, t / .3) * np.minimum(1, (t[-1] - t) / .4), t0, .042, d * 12)
    for of, k, okt in ((4, .23, 0), (8, .25, 0), (16, .22, 0), (20, .27, 0), (24, .27, 0), (28, .29, 0)):
        for s, m, l in mel:
            t = T(l * S + .14); v = 1 + .0045 * np.sin(2 * np.pi * 5.6 * t) * np.minimum(1, t / .3); o = 0
            for d in (-.10, 0, .10): ph = np.cumsum(f(m + d) * v) / R + d; o = o + sum(np.sin(2 * np.pi * n * ph) / n for n in range(1, 16))
            o = flt(o, 'band', [260, 5200]) * np.minimum(1, t / .035) * np.minimum(1, (t[-1] - t) / .13) * .32; p.koy('yayli', o, of * 4 * b + s * S, k * 1.25)
            if of >= 24: p.koy('yayli', o, of * 4 * b + s * S + .012, k * .3, .8)
    for bar in list(range(12, 16)) + list(range(16, 20)):
        for i, s in enumerate((0, 3, 6, 8, 11, 14)): p.koy('saz', p.saz((64, 65, 68, 69, 68, 65)[i], .6), bar * 4 * b + s * S, .48, .4 * (-1) ** i)
    for e in (8, 20, 32): p.yukselis(e, 2, .17); p.zil(e % 32, .20)
    return p.bitir({'yayli': .30, 'saz': .32}, {'yayli': .42, 'saz': .34, 'ped': .45, 'darbuka': .11, 'davul': .03})


if __name__ == '__main__':
    m = {'kopru': kopru, 'vites': vites}[sys.argv[1]]()
    w = wave.open(sys.argv[2], 'wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((np.clip(m, -1, 1) * 32767).astype('<i2').tobytes()); w.close()
    print(sys.argv[1], round(len(m) / R, 2), 'sn, dongu eki', float(np.abs(m[0] - m[-1]).max().round(3)))
