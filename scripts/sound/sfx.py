"""Efektler: arayuz, yaris, odul, lastik, nitro, ruzgar, tezahurat (numpy + scipy, deterministik).

Kurallar: arayuz kisa ve yumusak (keskin 3-6 kHz tepe yok); yaris sesleri gurultu + govde agirlikli, tek basina cinlayan
sinus yok; her ses ayni sokakta gecer (kuyruga islenmis hafif yansima). Her fonksiyon (rng, k) alir, k varyanttir.
"""
import numpy as np
from dsp import *

SOKAK = ((.029, .30), (.053, .20), (.091, .15))


def _son(x, n=None, fout=.03, ust=11000):
    if n: x = x[:n] if len(x) >= n else np.r_[x, np.zeros(n - len(x))]
    return fade_edges(lpf(hpf(x, 60, 2), ust, 2), .0004, fout)


def _tok(rng, f, tau, n, temas=.25):
    """Yumusak tus: tahta / kalin plastik vurus."""
    y = modal(n, rng, [(f, tau, 1.), (f * 1.93, tau * .5, .35), (f * 3.1, tau * .25, .12)]); t = t_of(n)
    return (y + nz(n, rng, 900, 4200, .0016) * temas + .5 * np.sin(2 * np.pi * f * .42 * t) * np.exp(-t / (tau * .6))) * np.clip(t / .0008, 0, 1)


def _metal(rng, f, tau, n, sertlik=.5):
    k = [(f * r * rng.uniform(.985, 1.015), tau * d, g) for r, d, g in ((1, 1, 1), (1.52, .8, .7), (2.37, .55, .55), (3.11, .4, .4 * sertlik), (4.6, .25, .3 * sertlik))]
    return modal(n, rng, k) * np.clip(t_of(n) / .0004, 0, 1)


def _tel(f, sn, tau, par=.5):
    """Yumusak tel/tus: harmonikler yukari dogru hizli soner (odul melodileri)."""
    n = int(sn * SR); t = t_of(n); y = np.zeros(n)
    for h in range(1, 8):
        if f * h < 7000:
            for d in (-.0011, .0013): y += np.sin(2 * np.pi * f * h * (1 + d) * t + h) * par ** (h - 1) / h ** .3 * np.exp(-t / (tau / (1 + .55 * (h - 1))))
    return y * np.clip(t / .004, 0, 1)


def _supur(w, fc, q):
    """Zamanla kayan bant geciren (blok blok, durum korunur)."""
    y = np.zeros(len(w)); zi = np.zeros(2); B = 128
    for s in range(0, len(w), B):
        b, a = signal.iirpeak(np.clip(fc[s], 60, 15000) / (SR / 2), q); y[s:s + B], zi = signal.lfilter(b, a, w[s:s + B], zi=zi)
    return y


# ---------------------------------------------------------------- arayuz
def click(rng, k=0):
    f = (980, 1120, 890, 1040)[k % 4]; n = int(.06 * SR)
    return _son(_tok(rng, f, (.010, .009, .012, .010)[k % 4], n, .22 + .05 * k), n, .02, 7000)


def back(rng, k=0):
    n = int(.12 * SR); x = np.zeros(n); f = (820, 880, 770)[k % 3]
    mix_at(x, _tok(rng, f, .011, int(.06 * SR)), 0, .8); mix_at(x, _tok(rng, f * .72, .016, int(.07 * SR)), .042, 1.)
    return _son(x, n, .03, 6000)


def confirm(rng, k=0):
    n = int(.45 * SR); x = np.zeros(n); a = (523.3, 587.3)[k % 2]
    mix_at(x, _tok(rng, 950, .01, int(.06 * SR)), 0, .5); mix_at(x, _tel(a, .3, .10, .42), 0, .7); mix_at(x, _tel(a * 1.5, .38, .15, .42), .075, 1.)
    return _son(room(x, rng, .3, .10, 4500, SOKAK[:2]), n, .08, 8000)


def error(rng, k=0):
    n = int(.34 * SR); x = np.zeros(n)
    for i, f in enumerate(((311, 262), (294, 247))[k % 2]):
        m = int(.15 * SR); t = t_of(m); y = np.tanh(2.2 * (np.sin(2 * np.pi * f * t) + .5 * np.sin(2 * np.pi * f * 1.06 * t))) * np.exp(-t / .05) * np.clip(t / .004, 0, 1)
        mix_at(x, lpf(y, 1700, 2) + .3 * nz(m, rng, 300, 1500, .01), .11 * i)
    return _son(x, n, .05, 5000)


def coin(rng, k=0):
    n = int(.42 * SR); x = np.zeros(n); f = (1750, 1910, 1640, 2040)[k % 4]
    for st, g, r in ((0, .7, 1), (.055 + .012 * k, 1, 1.19), (.13 + .01 * k, .35, 1.07)):
        mix_at(x, _metal(rng, f * r, .055, int(.25 * SR), .35), st, g); mix_at(x, _tok(rng, 620, .008, int(.04 * SR)), st, g * .5)
    return _son(room(x, rng, .25, .08, 4500, SOKAK[:2]), n, .1, 8500)


def cash(rng, k=0):
    n = int(.85 * SR); x = np.zeros(n); m = int(.1 * SR)
    mix_at(x, nz(m, rng, 250, 2600, .012) * 1.2 + _tok(rng, 420, .02, m), 0, .9)                       # cekmece
    mix_at(x, nz(m, rng, 400, 3000, .010) + _tok(rng, 560, .015, m), .07, .6)
    for i in range(11): mix_at(x, _metal(rng, rng.uniform(1350, 2700), rng.uniform(.03, .07), int(.3 * SR), .3), .10 + .30 * rng.random() ** 1.3, rng.uniform(.12, .32))
    mix_at(x, _metal(rng, (1568, 1661, 1480)[k % 3], .22, int(.7 * SR), .25), .12, .55)
    return _son(room(x, rng, .4, .12, 4200, SOKAK), n, .2, 8500)


def upgrade(rng, k=0):
    n = int(1.05 * SR); x = np.zeros(n)
    for i in range(7 + k): mix_at(x, nz(900, rng, 500, 3800, .004) + _metal(rng, 740 * rng.uniform(.97, 1.03), .012, 900, .4), .028 * i * (1 + .02 * i), .5 + .04 * i)     # citcit
    m = int(.5 * SR); mix_at(x, nz(m, rng, 180, 2200, .03) * 1.6 + _metal(rng, 510, .07, m, .5) + .8 * sine_fall(m, 260, 110, .03, .09), .27)
    for i, f in enumerate((293.7, 440, 587.3)): mix_at(x, _tel(f * (1, 1.122)[k % 2], .7, .24, .5), .30 + .035 * i, .55)
    return _son(room(x, rng, .5, .15, 4200, SOKAK), n, .2, 9000)


def crate(rng, k=0):
    n = int(1.9 * SR); x = np.zeros(n); t = t_of(n); m = int(.3 * SR)
    for st, g in ((0, .9), (.09, 1.)): mix_at(x, nz(m, rng, 250, 3200, .012) * 1.4 + _metal(rng, 640 - 2000 * st, .035, m, .5) + .7 * sine_fall(m, 300, 130, .02, .05), st, g)   # kilit
    w = white(n, rng); u = np.clip((t - .18) / .42, 0, 1); e = u ** 2 * np.where(t < .6, 1, np.exp(-(t - .6) / .10))
    y = _supur(w, 350 + 2600 * u ** 1.5, 1.2); x += y / y.std() * e * .45                                # hava emilir
    mix_at(x, nz(m, rng, 120, 2400, .05) * 2 + sine_fall(m, 240, 90, .04, .12), .60)
    for i, f in enumerate(((392, 493.9, 587.3, 784, 987.8), (349.2, 440, 523.3, 698.5, 880))[k % 2]): mix_at(x, _tel(f, 1.2, .42, .48), .60 + .055 * i, .55)
    for i in range(14): mix_at(x, _metal(rng, rng.uniform(1900, 3400), .05, 6000, .1), .66 + .7 * rng.random(), rng.uniform(.03, .10))
    return _son(room(x, rng, .9, .2, 4200, SOKAK), n, .5, 9000)


# ---------------------------------------------------------------- yaris
def beep(rng, k=0):
    n = int(.42 * SR); t = t_of(n); f = 587.3
    y = sum(g * np.sin(2 * np.pi * f * h * t + h) for h, g in ((1, 1), (2, .5), (3, .28), (4, .10))) * np.clip(t / .004, 0, 1) * np.clip((.17 - t) / .03, 0, 1)
    y += .5 * nz(n, rng, 300, 1800, .012) + .5 * sine_fall(n, 300, 150, .02, .05)
    return _son(room(y, rng, .45, .13, 3600, SOKAK), n, .12, 7000)


def go(rng, k=0):
    n = int(1.1 * SR); t = t_of(n); y = np.zeros(n)
    for f, g in ((587.3, .7), (880, .8), (1174.7, .6)):
        for h, a in ((1, 1), (2, .4), (3, .18)): y += g * a * np.sin(2 * np.pi * f * h * t + f)
    y *= np.clip(t / .003, 0, 1) * np.where(t < .32, 1, np.exp(-(t - .32) / .09)); y = np.tanh(y * .9)
    y += 1.3 * nz(n, rng, 150, 2000, .05) + 1.2 * sine_fall(n, 360, 110, .05, .16)
    return _son(room(y, rng, .8, .18, 3800, SOKAK), n, .3, 8000)


def shift(rng, k=0):
    """Vites: kol carpar, disli oturur, sanziman govdesi kisa bir tok verir."""
    n = int(.34 * SR); x = np.zeros(n); m = int(.2 * SR); a = (.034, .042, .029, .038, .047)[k % 5]; p = rng.uniform(.9, 1.12)
    mix_at(x, nz(m, rng, 700, 4200, .004) + .7 * _metal(rng, 1180 * p, .010, m, .4), 0, .6)
    mix_at(x, nz(m, rng, 260, 2600, .011) * 1.6 + .8 * _metal(rng, 610 * p, .022, m, .5) + 1.1 * sine_fall(m, 330 * p, 125 * p, .014, .035), a, 1.)
    mix_at(x, nz(m, rng, 500, 3000, .006), a + .045, .22)
    return _son(room(np.tanh(1.4 * x / abs(x).max()), rng, .35, .13, 3600, SOKAK), n, .1, 9000)


def shiftperfect(rng, k=0):
    n = int(.75 * SR); x = np.zeros(n); mix_at(x, shift(rng, k), 0, .8); r = (1, 1.122, .944)[k % 3]
    w = white(n, rng); t = t_of(n); y = _supur(w, 700 + 2400 * np.clip(t / .16, 0, 1), 1.1); x += y / y.std() * np.clip(t / .05, 0, 1) * np.exp(-t / .07) * .22
    for i, f in enumerate((587.3, 880, 1174.7)): mix_at(x, _tel(f * r, .5, .16, .42), .035 + .045 * i, .42)
    return _son(room(x, rng, .5, .16, 4200, SOKAK), n, .2, 9000)


def _puskur(n, rng, dairesel=False):
    """Nitro jeti: turbulansli puruzlu gurleme + tislama; genlik hizli ve duzensiz titrer."""
    bp = cbpf; a = bp(white(n, rng), 160, 900, 1); b = bp(white(n, rng), 700, 2600, 1); c = bp(white(n, rng), 2400, 8500, 1)
    t = np.clip(1 + .38 * smooth_noise(n, rng, 42) + .18 * smooth_noise(n, rng, 9), .15, 2.4); q = np.clip(1 + .25 * smooth_noise(n, rng, 70), .2, 2)
    y = a / a.std() * t + b / b.std() * .75 * t * q + c / c.std() * .30 * q
    return np.tanh(.75 * y)


def nitro(rng, k=0):
    sn = (1.35, 1.2, 1.45)[k % 3]; n = int(sn * SR); t = t_of(n); m = int(.25 * SR); x = np.zeros(n)
    mix_at(x, nz(m, rng, 600, 4000, .006) + _metal(rng, 880, .015, m, .4), 0, 1.1)                       # solenoid
    h = _supur(white(n, rng), 3200 - 2100 * np.clip(t / .22, 0, 1), 1.0); x += h / h.std() * np.clip(t / .012, 0, 1) * np.exp(-t / .12) * .6
    y = _puskur(n, rng); x += y * np.clip((t - .04) / .10, 0, 1) ** 1.5 * np.where(t < .35, 1, np.exp(-(t - .35) / (sn * .27))) * 1.1
    mix_at(x, nz(m, rng, 120, 1300, .05) * 2.2 + 1.2 * sine_fall(m, 300, 95, .03, .09), .06)              # tutusma
    return _son(room(np.tanh(.9 * x), rng, .5, .13, 3800, SOKAK), n, .35, 9500)


def nitro_loop(rng, k=0):
    n = int(3 * SR); y = _puskur(n, rng); return clpf(chpf(y, 120, 2), 8500, 2)


def nitro_end(rng, k=0):
    n = int(.6 * SR); t = t_of(n); y = _puskur(n, rng) * np.exp(-t / .05)
    h = _supur(white(n, rng), 900 + 2300 * np.exp(-t / .1), 1.3); y += h / h.std() * np.exp(-t / .11) * .5; m = int(.1 * SR)
    mix_at(y, nz(m, rng, 500, 3200, .005) + _metal(rng, 760, .014, m, .4), .05, .9)
    return _son(room(y, rng, .5, .18, 3600, SOKAK), n, .2, 8500)


def _ciglik(n, rng, f0, f_ek=None, dairesel=True):
    """Lastik cigligi: yapis-birak. Tek sinus degil; dort lastik blogu, her biri surekli kayan dar bantli, puruzlu."""
    y = np.zeros(n); ek = np.ones(n) if f_ek is None else f_ek
    for r, g in ((1, 1), (1.13, .7), (.89, .6), (1.47, .35)):
        fm = ek * f0 * r * (1 + .022 * smooth_noise(n, rng, 11) + .016 * smooth_noise(n, rng, 60)); c = np.cumsum(fm) / SR
        if dairesel: c *= round(c[-1]) / c[-1]
        u = np.sin(2 * np.pi * c); u = np.tanh(1.6 * u + .4); am = np.clip(1 + .45 * smooth_noise(n, rng, 38) + .3 * smooth_noise(n, rng, 5), 0, 2.4)
        y += g * (u - u.mean()) * am
    h = cbpf(white(n, rng), 500, 3600, 1) * np.clip(1 + .4 * smooth_noise(n, rng, 55), .1, 2.5)
    return y / y.std() + .75 * h / h.std()


def screech(rng, k=0):
    sn = (.95, .8, 1.1)[k % 3]; n = int(sn * SR); t = t_of(n)
    ek = .80 + .28 * np.clip(t / .09, 0, 1) - .22 * np.clip(t / sn, 0, 1) ** 1.5
    x = _ciglik(n, rng, (860, 930, 800)[k % 3], ek, False) * np.clip(t / .018, 0, 1) * np.clip((sn - t) / (sn * .6), 0, 1) ** 1.2
    return _son(room(x, rng, .55, .17, 3600, SOKAK), int((sn + .25) * SR), .25, 6500)


def tire_screech(rng, k=0):
    return clpf(chpf(_ciglik(int(3 * SR), rng, 880), 250, 2), 6000, 2)


def tire_scrub(rng, k=0):
    """Dusuk kayma: lastik yere surtunur, blok blok ziplar; ton yok."""
    n = int(3 * SR); a = cbpf(white(n, rng), 200, 1500, 1); b = cbpf(white(n, rng), 1200, 4200, 1)
    return (a / a.std() + .4 * b / b.std()) * np.clip(1 + .55 * smooth_noise(n, rng, 34) + .2 * smooth_noise(n, rng, 6), .1, 2.6)


def tire_wet(rng, k=0):
    """Islak zemin: su perdesi hisirtisi + damla carpintisi, ciglik yok."""
    n = int(3 * SR); a = cbpf(white(n, rng), 700, 5200, 1) * np.clip(1 + .3 * smooth_noise(n, rng, 24), .1, 2); b = cbpf(white(n, rng), 180, 900, 1) * np.clip(1 + .5 * smooth_noise(n, rng, 12), .1, 2.4)
    d = np.zeros(n)
    for i in range(420): d = wrap_mix(d, nz(700, rng, 600 * rng.uniform(.7, 2), 4500, .0025), 3 * rng.random(), rng.uniform(.2, 1) ** 2)
    return a / a.std() + .7 * b / b.std() + .5 * d / d.std()


def ruzgar(rng, k=0):
    n = int(5 * SR); a = cbpf(white(n, rng), 180, 700, 1); b = cbpf(white(n, rng), 600, 2600, 1); g = smooth_noise(n, rng, 1.1)
    return a / a.std() * (1 + .2 * g) + .6 * b / b.std() * np.clip(1 + .32 * g + .1 * smooth_noise(n, rng, 7), .2, 2)


def whoosh(rng, k=0):
    sn = (.55, .7, .42, .6)[k % 4]; n = int(sn * SR); t = t_of(n); p = (.50, .55, .45, .6)[k % 4] * sn; u = (t - p) / (sn * .19)
    e = np.exp(-.5 * u ** 2); f = 380 + 1500 * np.exp(-.5 * (u * .8) ** 2) * (1, .8, 1.25, .95)[k % 4]
    w = pink(n, rng) + .5 * white(n, rng); y = _supur(w, f, .9); z = _supur(w, f * 2.1, 1.3)
    return _son((y / y.std() + .35 * z / z.std()) * e, n, .06, 6500)


# ---------------------------------------------------------------- sonuc
def _pirinc(f, sn, rng, par):
    """Bakir nefesli benzeri akor sesi: ucu uc testere, parlaklik zarfla acilir."""
    n = int(sn * SR); t = t_of(n); y = sum(polyblep_saw(f * (1 + d), n, SR, rng.random()) for d in (-.004, 0, .0045))
    e = np.clip(t / .025, 0, 1) * np.exp(-t / (sn * .42)); a = lpf(y, 700, 2); b = lpf(y, par, 2); return (a * (1 - e) + b * e) * e


def win(rng, k=0):
    n = int(2.6 * SR); x = np.zeros(n); r = (1, .944)[k % 2]; m = int(.6 * SR)
    for st, notlar, sn in ((0, (293.7, 440), .28), (.15, (293.7, 440, 587.3), .28), (.30, (392, 493.9, 587.3), .36), (.52, (293.7, 440, 587.3, 740, 880), 1.9)):
        for f in notlar: mix_at(x, _pirinc(f * r, sn, rng, 2600), st, .26); mix_at(x, _tel(f * 2 * r, sn, .3, .4), st, .10)
        mix_at(x, nz(m, rng, 140, 2200, .03) * 1.0 + sine_fall(m, 260, 92, .03, .11) * 1.0, st, 1. if st > .5 else .55)
    for i in range(18): mix_at(x, _metal(rng, rng.uniform(1700, 3300), .06, 7000, .1), .55 + .9 * rng.random(), rng.uniform(.02, .06))
    return _son(room(np.tanh(.8 * x), rng, 1.1, .2, 3800, SOKAK), n, .7, 8500)


def lose(rng, k=0):
    n = int(2.2 * SR); x = np.zeros(n); r = (1, .944)[k % 2]; m = int(.6 * SR)
    for st, notlar, sn in ((0, (349.2, 440), .42), (.27, (329.6, 392), .42), (.56, (220, 293.7, 349.2), 1.5)):
        for f in notlar: mix_at(x, _pirinc(f * r, sn, rng, 1300), st, .3); mix_at(x, _tel(f * r, sn, .35, .4), st, .25)
        mix_at(x, nz(m, rng, 120, 900, .04) + sine_fall(m, 200, 80, .04, .14), st, .6)
    return _son(room(np.tanh(.8 * x), rng, 1.1, .22, 3000, SOKAK), n, .6, 6000)


# ---------------------------------------------------------------- kalabalik (22.05 kHz stereo)
AR = 22050
UNLU = ((760, 1250, 2600), (560, 1800, 2500), (480, 900, 2400), (640, 1080, 2450), (690, 1500, 2550))


def _insan(rng, sn, cosku):
    """Tek insan: titreyen girtlak darbesi + nefes, uc formant. Perde surekli kayar, hic biri nota tutmaz."""
    m = int(sn * AR); t = t_of(m, AR); kad = rng.random() < .4; f = (rng.uniform(210, 330) if kad else rng.uniform(115, 200)) * (1 + .55 * cosku)
    yol = np.interp(t / sn, (0, .25, .7, 1), (rng.uniform(.75, .95), 1.08, rng.uniform(.95, 1.1), rng.uniform(.6, .8)))
    f = f * yol * (1 + .03 * smooth_noise(m, rng, 9, AR) + .022 * smooth_noise(m, rng, 45, AR)); y = polyblep_saw(f, m, AR, rng.random()) + .55 * white(m, rng)
    o = np.zeros(m)
    for fo, q, g in zip(UNLU[rng.integers(5)], (4, 6, 7), (1, .75, .3)): o += g * resonator(y, fo * (1.14 if kad else 1) * rng.uniform(.93, 1.07), q, AR)
    return o / o.std() * np.sin(np.pi * np.clip(t / sn, 0, 1) ** .6) ** 1.1


def _koy(x, y, p, st, g, sar):
    for c, gc in enumerate((np.cos((p + 1) * np.pi / 4), np.sin((p + 1) * np.pi / 4))): (wrap_mix if sar else mix_at)(x[:, c], y, st, g * gc, AR)


def _alkis(x, rng, sn, kisi, sar, bas=0.):
    for i in range(kisi):
        hz = rng.uniform(2.6, 4.6); fo = rng.uniform(750, 1900); p = rng.uniform(-.95, .95); g = rng.uniform(.25, 1); st = bas + rng.random() * .5
        L = 500; ses = bpf(white(L, rng), fo * .6, fo * 1.9, 1, AR) * np.exp(-t_of(L, AR) / rng.uniform(.004, .008))
        while st < sn:
            _koy(x, ses, p, st, g * rng.uniform(.6, 1.1), sar); st += rng.normal(1, .07) / hz


def tezahurat(rng, k=0):
    """Bitis cosmasi: 90 ses, alkis, tek tek bagiranlar; ~3.6 s."""
    sn = (3.7, 3.3)[k % 2]; n = int(sn * AR); t = t_of(n, AR); x = np.zeros((n, 2)); al = np.zeros((n, 2))
    for i in range(90): _koy(x, _insan(rng, rng.uniform(.7, 2.0), rng.uniform(.3, 1)), rng.uniform(-.95, .95), 1.9 * rng.random() ** 1.6, rng.uniform(.2, 1) ** 1.5, False)
    _alkis(al, rng, sn, 34, False, .25); x = x / x.std() + .8 * al / al.std()
    for c in range(2): b = bpf(white(n, rng), 450, 2600, 1, AR); x[:, c] += b / b.std() * .55
    e = np.clip(t / .22, 0, 1) ** .8 * np.clip((sn - t) / (sn * .55), 0, 1) ** 1.3; x *= e[:, None]
    ir = make_ir(rng, .9, .8, 0., 3000, ((.045, .3), (.1, .2)), 1., AR)
    return np.stack([fade_edges(lpf(hpf(reverb(x[:, c], ir, .22)[:n], 150, 2, AR), 6500, 2, AR), .004, .3, AR) for c in range(2)], 1)


def kalabalik(rng, sn=14.):
    """Yaris basi dongusu: konusma ugultusu + seyrek bagiris + dagınik alkis. Saf ton (islik) yok."""
    n = int(sn * AR); x = np.zeros((n, 2)); al = np.zeros((n, 2))
    for i in range(330): _koy(x, _insan(rng, rng.uniform(.25, .9), 0.), rng.uniform(-.9, .9), sn * rng.random(), rng.uniform(.2, .8), True)
    for i in range(26): _koy(x, _insan(rng, rng.uniform(.6, 1.3), rng.uniform(.4, .9)), rng.uniform(-.9, .9), sn * rng.random(), rng.uniform(.5, 1.1), True)
    _alkis(al, rng, sn, 7, True); x = x / x.std() + .33 * al / al.std()
    ir = make_ir(rng, .9, .9, 0., 2800, ((.05, .3), (.12, .2)), 1., AR); o = []
    for c in range(2): b = cbpf(pink(n, rng, AR), 220, 2200, 1, AR); y = x[:, c] + .6 * b / b.std(); o.append(clpf(chpf(y + .3 * cconv(y, ir), 130, 2, AR), 6000, 2, AR))
    return np.stack(o, 1)
