"""Motor sesleri: atesleme sirasina dizilmis egzoz darbelerinden dongu uretir (numpy + scipy, deterministik).

Zincir: krank acisindaki supap darbesi (silindir ve cevrim basina degisen guc, genislik, zaman) -> silindirin kendi
borusu (kayipli dalga kilavuzu) -> kolektor -> susturucu + kuyruk borusu -> asimetrik doyma -> emme + mekanik ses ->
ton egrisi (telefon hoparloru 300-2500 Hz) -> kisa sokak yansimasi.
Her dongu tam sayida motor cevrimi ve tam sayida ornektir; butun islemler dairesel, yani ek yeri yoktur.
"""
from fractions import Fraction
import numpy as np
from dsp import *

C = 500.0      # sicak gazda ses hizi m/s
BANT = (('vlow', 1575), ('low', 2500), ('lowmid', 3500), ('mid', 4500), ('midhigh', 5600), ('high', 7000), ('top', 8820))
IDLE, LIMIT = 900, 7000
OKT = np.log2(np.array([31, 63, 125, 250, 500, 1000, 2000, 4000, 8000, 16000.]))

AILE = {
    # atesleme: (aci, kol); boru: silindir borusu (m); ton: oktav basina enerji (dB)
    'i4_turbo': dict(ates=[(0, 0), (180, 1), (360, 1), (540, 0)], boru=(.41, .47, .44, .52), kol=(.55, .62), kuyruk=1.15,
                     suz=3800, kaba=.07, emme=.34, emme_hz=760, sur=1.5, tik=.10, gen=58, sus=((430, 1.6, .9), (980, 2.2, .8), (1750, 2.5, .5)),
                     ton=(-40, -14, -6, -2, 2, 2, -1, -11, -21, -36), kam=0., son=1.8),
    'v6_turbo': dict(ates=[(0, 0), (120, 1), (240, 0), (360, 1), (480, 0), (600, 1)], boru=(.45, .49, .52, .46, .55, .50), kol=(.60, .68), kuyruk=1.35,
                     suz=4200, kaba=.05, emme=.28, emme_hz=620, sur=1.8, tik=.07, gen=54, sus=((310, 1.6, .9), (720, 2.2, .8), (1500, 2.5, .7)),
                     ton=(-40, -12, -5, -2, 2, 1, -1, -11, -22, -37), kam=0., son=2.2),
    'v8': dict(ates=[(0, 0), (90, 1), (180, 1), (270, 0), (360, 1), (450, 0), (540, 0), (630, 1)], boru=(.62, .74, .68, .80, .59, .71, .77, .65),
               kol=(.80, .95), kuyruk=1.7, suz=5200, kaba=.09, emme=.24, emme_hz=420, sur=2.3, tik=.05, gen=68,
               sus=((170, 1.3, 1.), (430, 1.8, .9), (880, 2., .7)), ton=(-36, -9, -2, -1, 2, 0, -4, -14, -25, -40), kam=.55, son=2.0),
    'v10': dict(ates=[(72 * k, k % 2) for k in range(10)], boru=(.34, .36, .38, .35, .37, .36, .39, .34, .38, .37), kol=(.48, .52), kuyruk=.80,
                suz=9000, kaba=.045, emme=.30, emme_hz=1150, sur=1.7, tik=.06, gen=46, sus=((520, 1.5, .9), (1150, 2., .9), (2100, 2.5, .6)),
                ton=(-40, -16, -7, -2, 1, 2, 0, -9, -19, -34), kam=0., son=1.6),
}


def uzunluk(rpm, sn, kat=1):
    per = Fraction(120 * SR, rpm)
    k = per.denominator * kat // np.gcd(per.denominator, kat)
    c = max(1, round(sn * rpm / 120 / k)) * k
    return int(per * c), int(c)


def oktav_ton(x, hedef, guc=.8, ust=10., alt=24.):
    """Oktav yumusatmali tayfi hedef egriye ceker: butun devir bantlari ayni arabanin sesi gibi tinlar."""
    n = len(x); X = np.fft.rfft(x); f = np.fft.rfftfreq(n, 1 / SR); P = np.r_[0, np.cumsum(abs(X) ** 2)]
    g = np.geomspace(31, 16000, 60)
    i = lambda q: np.clip(np.searchsorted(f, q), 0, len(f))
    e = 10 * np.log10(P[i(g * 2 ** .6)] - P[i(g * 2 ** -.6)] + 1e-9)
    h = np.interp(np.log2(g), OKT, hedef)
    fark = h - e; fark -= np.average(fark, weights=10 ** (h / 10))
    fark = np.clip(fark * guc, -alt, ust)
    k = np.interp(np.log2(np.maximum(f, 20)), np.log2(g), fark)
    return np.fft.irfft(X * 10 ** (k / 20), n)


def sokak(n, rng, sn=.24, duzey=.16):
    """Duvarlardan donen seyrek yansima + kisa dagilma, enerji sabit."""
    h = np.zeros(n); m = min(n, int(sn * SR)); t = t_of(m)
    k = lpf(rng.normal(0, 1, m) * np.exp(-t / (sn / 4)), 2600, 1); k[:int(.009 * SR)] = 0
    h[:m] = k / np.sqrt((k ** 2).sum()) * .6
    for d, g in ((.011, .5), (.019, -.38), (.037, .42), (.061, -.3), (.089, .22)):
        h[int(d * SR)] += g
    return h * duzey * 1.6


def dongu(aile, rpm, kip, rng, sn):
    """kip: on / off / idle / lim."""
    A = AILE[aile]; lim = kip == 'lim'; yuk = {'on': 1., 'lim': 1., 'off': .32, 'idle': .5}[kip]
    sek = 9 if aile != 'v10' else 10                                       # kesicide sekme basina cevrim
    n, cev = uzunluk(rpm, sn, sek if lim else 1); f = np.fft.rfftfreq(n, 1 / SR); w = -2j * np.pi * f
    T = n / SR; isi = np.clip((rpm - 900) / 7900, 0, 1); ns = len(A['ates'])
    # cevrim basina olaylar
    c = np.repeat(np.arange(cev), ns); s = np.tile(np.arange(ns), cev); aci = np.array([a for a, _ in A['ates']])[s]
    kol = np.array([b for _, b in A['ates']]); m = len(c)
    kaba = A['kaba'] * (1.0 if kip in ('on', 'lim') else 2.2 if kip == 'off' else 1.9)
    gez = smooth_noise(n, rng, 3.5)[(np.arange(m) * n // m)]                # yavas salinim: makine gibi duz durmaz
    faz = (c + aci / 720) + rng.normal(0, .0022 if kip == 'on' else .0045, m)
    hiz = (.0016 if kip == 'on' else .0028 if kip == 'off' else .009) * smooth_noise(n, rng, 2.2)
    if lim: hiz = hiz * .2
    faz = faz + np.interp(faz, np.linspace(0, cev, n), np.cumsum(hiz - hiz.mean()) * cev / n)
    guc = np.clip(1 + kaba * 2.2 * rng.normal(0, 1, m) + kaba * .8 * gez, .12, 1.9)
    guc *= (1 + .16 * np.cos(np.arange(ns) * 2.4 + .7))[s]                  # silindirler birbirinin ayni degil
    if kip == 'idle' and A['kam']:                                          # kam binisimi: dolu dolu - bos vuran cevrim
        guc *= np.where(rng.random(m) < .17, .3, 1) * (1 - A['kam'] * (.5 + .5 * np.cos(np.pi * (c + s / ns) )) * (s % 3 == 1))
    if kip == 'off': guc *= np.where(rng.random(m) < .10, .2, 1)
    if lim:
        q = (faz / sek) % 1; guc *= np.where(q < .40, .05, np.clip(.75 + 1.1 * (q - .40) / .25, 0, 1.15))
    gen = A['gen'] * (1 if yuk == 1 else 1.3) / (6 * rpm) * np.clip(1 + .07 * rng.normal(0, 1, m), .7, 1.4)
    t0 = (faz % cev) / cev * T
    y = np.zeros(len(f), complex); zarf = np.zeros(n)
    for j in range(ns):
        x = np.zeros(n); z = np.zeros(n)
        for e in np.nonzero(s == j)[0]:
            L = min(n, int(7 * gen[e] * SR)); i0 = int(np.ceil(t0[e] * SR)); u = (np.arange(L) + i0 - t0[e] * SR) / SR / gen[e]
            sert = np.minimum(1, u / .07)
            p = sert * np.exp(-u * 3.2) * 1.25 + u ** 2 * np.exp(2 * (1 - u)) - .55 * (np.clip(u - 1.2, 0, None) ** 2) * np.exp(2 * (1 - np.clip(u - 1.2, 0, None)))
            ix = (i0 + np.arange(L)) % n; x[ix] += guc[e] * p; z[ix] += guc[e] * np.exp(-u * 1.5) * sert
        zarf += z
        tur = cbpf(white(n, rng), 350, 5200, 1) * z ** 1.2                 # gaz hizi gurultusu darbeyle gelir
        x = x - x.mean() + tur / (tur.std() + 1e-9) * x.std() * (.20 + .16 * yuk)
        X = np.fft.rfft(x); d = 2 * A['boru'][j] / C
        kayip = 1 / (1 + (f / 2600) ** 2) ** .5
        X = X * np.exp(w * d / 2) / (1 + .62 * kayip * np.exp(w * d))
        y += X * (1 if kol[j] == 0 else .86) * np.exp(w * (.0000 if kol[j] == 0 else .0011))
    for L, g in ((A['kol'][0], .42), (A['kol'][1], .30), (A['kuyruk'], .46)):
        y = y / (1 + g / (1 + (f / 1800) ** 2) ** .5 * np.exp(w * 2 * L / C))
    y = y / (1 + (f / (A['suz'] * (.8 + .5 * isi) * (1 if yuk > .9 else .6))) ** 4) ** .5
    x = np.fft.irfft(y, n); x /= x.std() + 1e-9
    g = .45 * x
    for hz, q, k in A['sus']: g = g + cpeak(x, hz, q) * k * 1.5
    g /= g.std()
    # asimetrik doyma: cift + tek harmonikler. Kucuk hoparlor temel sesi basamaz ama harmoniklerinden duyulur.
    sur = A['sur'] * (.55 + .45 * yuk) * (.85 + .3 * isi)
    u = signal.resample(g, 4 * n); u = np.tanh(sur * .62 * u + .32) - np.tanh(.32); g = signal.resample(u, n)
    g = (g - g.mean()); g /= g.std()
    z = zarf / zarf.max()
    em = cbpf(white(n, rng), 180, 4200, 1); em = em + 2.2 * cpeak(em, A['emme_hz'] * (.85 + .4 * isi), 1.8); em *= .25 + .75 * z
    g += em / em.std() * A['emme'] * (.35 + .75 * isi) * (1 if yuk > .9 else .45)
    tk = np.zeros(n); tp = nz(200, rng, 1800, 6500, .0009, .0001); ti = (((c + (aci + 210) / 720) % cev) / cev * n).astype(int)
    for e, i in enumerate(ti): tk[(i + np.arange(200)) % n] += tp * rng.uniform(.5, 1)
    g += tk / (tk.std() + 1e-9) * A['tik'] * (1.1 if yuk < .9 else .5)
    hedef = np.array(A['ton'], float)
    hedef += (isi - .45) * np.array([0, -4, -5, -3, 0, 2, 4, 5, 5, 4]) + (0 if yuk == 1 else np.array([0, 2, 2, 1, 0, -2, -4, -6, -8, -8]))
    g = oktav_ton(g, hedef)
    if kip == 'off' and rpm > 2000 or lim:                                  # gaz kesik homurtusu: kucuk, seyrek
        pp = np.zeros(n)
        for k in range(int((4 if not lim else 5) * sn)):
            pp = wrap_mix(pp, patlak(rng, aile, True), rng.uniform(0, T), rng.uniform(.25, 1) ** 1.5)
        g += pp / abs(pp).max() * g.std() * (1.5 if not lim else 1.9)
    g = g + np.fft.irfft(np.fft.rfft(g) * np.fft.rfft(sokak(n, rng)), n)
    return chpf(clpf(g, 13000, 3), 45, 2)


def patlak(rng, aile='v8', kucuk=False):
    """Egzoz patlamasi: catlak + govde + boru cinlamasi + sokak yankisi. 300-2500 Hz agirlikli."""
    L = AILE[aile]['kuyruk'] * rng.uniform(.85, 1.15); k = rng.uniform(.8, 1.25); n = int((.16 if kucuk else .5) * SR); t = t_of(n)
    x = nz(n, rng, 700, 7500, .0035 * k, .0002) + 1.5 * nz(n, rng, 250, 1700, .017 * k, .0008) + .9 * nz(n, rng, 90, 420, .030 * k, .001)
    x += .8 * sine_fall(n, 330 * k, 120 * k, .018, .035, .0008)
    d = int(2 * L / C * SR); b = np.zeros(d + 2); b[0] = 1; b[d] = .30; b[d + 1] = .24
    x = signal.lfilter([1], b, x); x = np.tanh(1.9 * x / abs(x).max())
    if not kucuk:
        for g, dt in ((.35, .012), (.16, .047)):                            # cift vurus
            if rng.random() < .55: x = mix_at(x, x[:n // 2].copy(), dt * rng.uniform(.8, 1.6), g)
        x = reverb(x, make_ir(rng, .7, .6, 0., 3800, ((.034, .32), (.071, .24), (.118, .15))), .26)[:int(.85 * SR)]
    return fade_edges(hpf(x, 70, 2), .0002, .04 if kucuk else .3)


def turbo(rng, f0, sn=3.0):
    """Turbo: cogunlukla hava; icinde titresen, tek basina islik gibi kalmayan kanat tonu. Oyun 0.6-1.5 perdeyle surer."""
    n = int(sn * SR); q = lambda v: round(v * sn) / sn; f = f0 * (1 + .006 * smooth_noise(n, rng, 7)); f *= q(f.mean()) / f.mean()
    ph = 2 * np.pi * np.cumsum(f) / SR; y = np.sin(ph) + .25 * np.sin(2 * ph + 1); y *= 1 + .25 * smooth_noise(n, rng, 9)
    h = cbpf(white(n, rng), f0 * .55, f0 * 1.9, 1); k = cpeak(white(n, rng), f0, 9)
    return clpf(chpf(y / y.std() * .5 + h / h.std() * .75 + k / k.std() * .6, 250, 2), 6500, 2)


def tahliye(rng, k, f0):
    """Blow-off: 0 temiz bosalma, 1 kanat carpmasi (flutter), 2 kisa. Rezonans basincla iner."""
    sn = (.62, .74, .36, .52)[k % 4]; n = int(sn * SR); t = t_of(n); w = white(n, rng); p = np.exp(-t / (sn * .32))
    y = np.zeros(n); B = 256; zi = np.zeros(2); win = f0 * (.55 + .75 * p)
    for s in range(0, n, B):
        b, a = signal.iirpeak(win[s] / (SR / 2), 2.2); y[s:s + B], zi = signal.lfilter(b, a, w[s:s + B], zi=zi)
    y = y / y.std() + .35 * bpf(w, 600, 6000, 1)
    e = np.clip(t / .005, 0, 1) * np.exp(-t / (sn * .26))
    if k % 2 == 1:
        r = 2 * np.pi * np.cumsum(30 - 12 * t / sn) / SR; e = e * (.12 + .88 * np.clip(np.sin(r), 0, 1) ** .7)
    return fade_edges(lpf(room(y * e, rng, .5, .16, 3800, ((.031, .28), (.067, .18))), 7500, 2), .0005, .06)
