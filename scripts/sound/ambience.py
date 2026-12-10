"""Istanbul Sokak Yarislari - ambiyans donguleri (stereo, 22.05 kHz, kesintisiz), numpy + scipy, deterministik.

Derby Arena 1.0.0.6 wind_loop / arena_ambience / cheer / wake_loop modellerinden uyarlandi. Her katman dairesel
uretilir (gurultu FFT alaninda, filtreler dairesel, olaylar dongu sonundan basa sarilir); iki kanal farkli tohumlarla
ve kucuk gecikmelerle genis bir stereo resim verir.
"""
import numpy as np
from dsp import *

AR = 22050


def _stereo(fn, n, rng, width=0.7):
    """fn(rng) -> mono katman; ortak (M) + kanal basina (S) bilesen ile genis ama tutarli stereo."""
    m = fn(rng)
    l, r = fn(rng), fn(rng)
    a = np.sqrt(1 - width * 0.5)
    b = np.sqrt(width * 0.5)
    return np.stack([a * m + b * l, a * m + b * r], 1)


def _pan(x, p):
    """p: -1 sol .. +1 sag (sabit ya da dizi), esit guc."""
    th = (np.asarray(p) + 1) * np.pi / 4
    return np.stack([x * np.cos(th), x * np.sin(th)], 1)


def city_night(rng, dur=24.0):
    """Gece Istanbul: uzak trafik ugultusu (otoyol yatagi), arada yaklasip uzaklasan araclar (Doppler ve pan),
    hafif ruzgar, uzak liman: vapur dudugu (bir kez, cok uzak, yankili) ve iskele suyu. ~24 s dongu."""
    n = int(dur * AR)
    t = t_of(n, AR)
    sr = AR
    bed = _stereo(lambda r: cbpf(pink(n, r, sr), 40, 900, 2, sr) * np.clip(1 + 0.25 * smooth_noise(n, r, 0.15, sr), 0.4, 1.8), n, rng, 0.8)
    rumble = clpf(brown(n, rng, sr), 90, 2, sr)
    bed += 0.6 * rumble[:, None] / np.std(rumble)
    bed /= np.std(bed)
    wind = _stereo(lambda r: cbpf(pink(n, r, sr), 150, 2500, 2, sr) * np.clip(0.5 + 0.6 * smooth_noise(n, r, 0.12, sr), 0.05, 2.0), n, rng, 0.9)
    wind /= np.std(wind)
    x = bed * 1.0 + wind * 0.35
    # gecen araclar: lastik hisirtisi + motor tonu, Doppler (perde dusmesi) ve soldan saga gecis
    pass_ = np.zeros((n, 2))
    for k in range(7):
        L = rng.uniform(4.0, 7.0)
        m = int(L * sr)
        tt = t_of(m, sr)
        u = (tt - L / 2) / (L * 0.16)
        g = 1.0 / (1 + u * u)
        f_eng = rng.uniform(55, 120) * (1 + 0.05 * np.tanh(-u))
        eng = np.sin(2 * np.pi * np.cumsum(f_eng) / sr) + 0.5 * np.sin(4 * np.pi * np.cumsum(f_eng) / sr + 0.5)
        tyre = bpf(white(m, rng), 300, 3000, 2, sr)
        tyre = tyre / np.std(tyre)
        v = (tyre * 0.7 + eng * 0.35) * g * rng.uniform(0.3, 0.8)
        v = lpf(v, 1500 + 1500 * rng.random(), 2, sr)
        side = rng.choice([-1, 1])
        st = _pan(v, side * np.tanh(u * 0.9) * 0.8)
        for c in range(2):
            wrap_mix(pass_[:, c], st[:, c], rng.uniform(0, dur), 1.0, sr)
    x += pass_ * 0.8
    # uzak motosiklet / araba (ivmelenme), cok kisik
    m = int(3.0 * sr)
    tt = t_of(m, sr)
    f = 70 + 110 * np.clip(tt / 2.2, 0, 1) ** 0.8
    moto = (polyblep_saw(f, m, sr) * np.sin(np.pi * tt / tt[-1]) ** 2)
    moto = lpf(moto, 900, 2, sr) * 0.12
    for c, g in ((0, 0.9), (1, 0.5)):
        wrap_mix(x[:, c], moto * g, 8.5, 1.0, sr)
    # liman: iskele suyu (kucuk dalgalar) ve vapur dudugu (iki ton, uzak)
    lap = np.zeros(n)
    for k in range(int(dur * 1.4)):
        mm = int(0.4 * sr)
        s = bpf(white(mm, rng), 200, 1500, 2, sr) * np.sin(np.pi * t_of(mm, sr) / 0.4) ** 2
        wrap_mix(lap, s * rng.uniform(0.1, 0.3), rng.uniform(0, dur), 1.0, sr)
    x += _pan(lap, 0.5) * 0.35
    mm = int(3.2 * sr)
    tt = t_of(mm, sr)
    horn = sum(g * np.sin(2 * np.pi * f * tt + ph) for f, g, ph in ((131.0, 1.0, 0), (262.0, 0.5, 1), (393.0, 0.3, 2), (155.5, 0.6, 0.5), (311.0, 0.25, 1.4)))
    horn *= np.clip(tt / 0.25, 0, 1) * np.clip((2.6 - tt) / 0.5, 0, 1)
    horn = lpf(horn, 700, 2, sr)
    ir = make_ir(rng, 2.5, 3.0, 0.05, 1500, ((0.3, 0.3), (0.7, 0.2)), 1.0, sr)
    L6 = int(6.5 * sr)
    hc = signal.fftconvolve(horn, ir)[:L6]
    horn = np.pad(hc, (0, L6 - len(hc))) * 0.8 + np.pad(horn, (0, L6 - mm)) * 0.2
    hs = _pan(horn / np.max(np.abs(horn)), 0.35) * 0.22
    for c in range(2):
        wrap_mix(x[:, c], hs[:, c], 14.0, 1.0, sr)
    x = np.stack([clpf(chpf(x[:, c], 30, 2, sr), 6000, 2, sr) for c in range(2)], 1)
    return x


def rain(rng, dur=16.0):
    """Yagmur: genis bant yagis hisirtisi, binlerce damla (kucuk Minnaert kabarciklari ve tiklar), oluk / metal
    sacaktan duzensiz damlamalar, uzak yol islakligi. ~16 s dongu."""
    n = int(dur * AR)
    sr = AR
    hiss = _stereo(lambda r: cbpf(pink(n, r, sr) * 0.5 + white(n, r) * 0.5, 400, 9000, 2, sr) * np.clip(1 + 0.12 * smooth_noise(n, r, 0.3, sr), 0.6, 1.4), n, rng, 0.9)
    hiss /= np.std(hiss)
    low = _stereo(lambda r: cbpf(pink(n, r, sr), 60, 500, 2, sr), n, rng, 0.6)
    low /= np.std(low)
    x = hiss * 1.0 + low * 0.45
    drops = np.zeros((n, 2))
    for k in range(int(dur * 120)):
        if rng.random() < 0.55:
            d = bubble(rng.uniform(1.2, 3.2), rng, rise=rng.uniform(0.05, 0.2), sr=sr)
        else:
            mm = int(0.006 * sr)
            d = bpf(white(mm * 4, rng), 2000, 8000, 1, sr)[:mm] * np.exp(-t_of(mm, sr) / 0.0012)
        p = rng.uniform(-1, 1)
        g = rng.uniform(0.05, 0.4)
        st = rng.uniform(0, dur)
        for c, gc in enumerate((np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4))):
            wrap_mix(drops[:, c], d * g * gc, st, 1.0, sr)
    x += drops / (np.std(drops) + 1e-9) * 0.35
    # oluk / sacak damlamasi: tekrarli ama duzensiz metal tikirti
    gut = np.zeros(n)
    tt = 0.0
    while tt < dur:
        tt += rng.uniform(0.35, 1.1)
        mm = int(0.15 * sr)
        tk = modal(mm, rng, [(rng.uniform(1700, 2400), 0.02, 1.0), (rng.uniform(3800, 5200), 0.01, 0.5)], sr)
        wrap_mix(gut, tk * rng.uniform(0.2, 0.5), tt % dur, 1.0, sr)
    x += _pan(gut, -0.55) * 0.12
    x = np.stack([clpf(chpf(x[:, c], 40, 2, sr), 9500, 2, sr) for c in range(2)], 1)
    return x


def crowd(rng, dur=14.0):
    """Yaris basi kalabalik: onlarca formant 'ses' (gırtlak testeresi + iki unlu rezonatoru, rastgele hece
    gecisleri), genis bant ugultu, arada islik, alkis, uzak tezahurat dalgasi. ~14 s dongu."""
    n = int(dur * AR)
    sr = AR
    x = np.zeros((n, 2))
    vowels = [(730, 1090), (530, 1840), (270, 2290), (570, 840), (440, 1020), (660, 1720)]
    for k in range(90):
        L = rng.uniform(0.6, 2.2)
        m = int(L * sr)
        tt = t_of(m, sr)
        f0 = rng.uniform(95, 260) * (1 + 0.06 * np.sin(2 * np.pi * rng.uniform(3, 6) * tt) + 0.05 * lpf(white(m, rng), 6, 1, sr) * 25)
        v = polyblep_saw(f0, m, sr)
        # hece zarfi: 4-6 hece/s
        syl = np.clip(np.sin(2 * np.pi * np.cumsum(rng.uniform(3.5, 6.0) + 0 * tt) / sr + rng.uniform(0, 6)), 0, 1) ** 0.7
        a, b = vowels[rng.integers(len(vowels))]
        y = resonator(v, a, 5, sr) + 0.6 * resonator(v, b, 7, sr)
        y = y * syl * np.sin(np.pi * tt / L) ** 1.2
        y = lpf(y, 2500, 2, sr) * rng.uniform(0.2, 1.0)
        p = rng.uniform(-0.9, 0.9)
        st = rng.uniform(0, dur)
        for c, gc in enumerate((np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4))):
            wrap_mix(x[:, c], y * gc, st, 1.0, sr)
    x /= np.std(x) + 1e-9
    bed = _stereo(lambda r: cbpf(pink(n, r, sr), 250, 3500, 2, sr) * np.clip(0.8 + 0.25 * smooth_noise(n, r, 0.25, sr), 0.4, 1.5), n, rng, 0.8)
    x += bed / np.std(bed) * 0.8
    # alkis gruplari
    for k in range(10):
        st0 = rng.uniform(0, dur)
        p = rng.uniform(-0.8, 0.8)
        for j in range(rng.integers(4, 10)):
            mm = int(0.03 * sr)
            cl = bpf(white(mm, rng), 900, 6000, 2, sr) * np.exp(-t_of(mm, sr) / 0.006)
            for c, gc in enumerate((np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4))):
                wrap_mix(x[:, c], cl * 2.5 * gc, st0 + j * rng.uniform(0.18, 0.26), 1.0, sr)
    # islik (parmak islik): yukselip inen saf ton
    for k in range(3):
        mm = int(0.9 * sr)
        tt = t_of(mm, sr)
        f = 2200 + 700 * np.sin(np.pi * tt / 0.9) - 300 * (tt > 0.5)
        w = np.sin(2 * np.pi * np.cumsum(f) / sr) * np.sin(np.pi * tt / 0.9) ** 2 * 0.5
        p = rng.uniform(-0.7, 0.7)
        for c, gc in enumerate((np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4))):
            wrap_mix(x[:, c], w * gc, rng.uniform(0, dur), 1.0, sr)
    # alan yankisi (dairesel)
    ir = make_ir(rng, 1.1, 1.3, 0.0, 3500, ((0.05, 0.25), (0.12, 0.15)), 1.0, sr)
    x = np.stack([x[:, c] + 0.35 * cconv(x[:, c], ir) for c in range(2)], 1)
    x = np.stack([clpf(chpf(x[:, c], 60, 2, sr), 8000, 2, sr) for c in range(2)], 1)
    return x
