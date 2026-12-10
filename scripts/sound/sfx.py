"""Istanbul Sokak Yarislari - efekt modelleri (arayuz, yaris, odul), numpy + scipy, deterministik.

Derby Arena 1.0.0.6 soundfx.py yaklasimindan uyarlandi (modal metal/cam, bant gurultu patlamalari, sentetik oda,
Minnaert kabarciklari). Amac "premium": arayuz sesleri kisa, yumusak, dokunsal (cam/metal vurus), 8-bit bip yok.
Her fonksiyon (rng, k) alir; k varyant numarasidir (0, 1, 2 ...).
"""
import numpy as np
from dsp import *


def _out(x, n=None, fout=0.02):
    if n is not None:
        x = x[:n] if len(x) >= n else np.concatenate([x, np.zeros(n - len(x))])
    x = hpf(x, 35, 2)
    return fade_edges(x, 0.0003, fout)


def _glass_tap(rng, f, tau, bright=0.6, n=None):
    """Kucuk cam / ince metal plakaya parmak ucu vurusu: inharmonik kipler + yumusak temas gurultusu."""
    n = n or int(0.12 * SR)
    modes = [(f, tau, 1.0), (f * 2.32, tau * 0.55, 0.45 * bright), (f * 4.25, tau * 0.3, 0.25 * bright), (f * 6.6, tau * 0.18, 0.12 * bright)]
    y = modal(n, rng, modes)
    t = t_of(n)
    contact = nz(n, rng, 1500, 9000, 0.0009) * 0.35          # parmak ucu / tirnak temasi
    body = np.sin(2 * np.pi * f * 0.31 * t) * np.exp(-t / 0.006) * 0.35   # tasiyici yuzeyin yumusak gumbu
    return (y + contact + body) * np.clip(t / 0.0004, 0, 1)


# ----------------------------------------------------------------------------- arayuz
def click(rng, k=0):
    f = (2350, 2780, 2120)[k % 3] * rng.uniform(0.99, 1.01)
    x = _glass_tap(rng, f, 0.022, 0.5, int(0.09 * SR))
    x = room(x, rng, 0.18, 0.08, 7000, ((0.006, 0.2),))
    return _out(x, int(0.1 * SR), 0.03)


def back(rng, k=0):
    """Geri: daha alcak, yumusak cift vurus (ikinci vurus biraz asagida)."""
    n = int(0.16 * SR)
    f = (1480, 1320)[k % 2]
    x = np.zeros(n)
    mix_at(x, _glass_tap(rng, f, 0.02, 0.35, int(0.1 * SR)), 0.0, 0.8)
    mix_at(x, _glass_tap(rng, f * 0.84, 0.024, 0.3, int(0.1 * SR)), 0.045, 0.65)
    x = lpf(x, 7000, 1)
    x = room(x, rng, 0.2, 0.08, 6000, ((0.006, 0.2),))
    return _out(x, n, 0.03)


def confirm(rng, k=0):
    """Onay: iki yukselen cam notasi (tam dorduncu / besinci), yumusak sonum."""
    n = int(0.42 * SR)
    a, b = ((1568.0, 2093.0), (1760.0, 2637.0))[k % 2]
    x = np.zeros(n)
    mix_at(x, bell(a, 0.35, 0.09, 0.45), 0.0, 0.8)
    mix_at(x, bell(b, 0.35, 0.12, 0.45), 0.06, 0.75)
    mix_at(x, _glass_tap(rng, a * 1.5, 0.015, 0.3), 0.0, 0.25)
    x = room(x, rng, 0.45, 0.14, 6500, ((0.011, 0.2), (0.023, 0.12)))
    return _out(x, n, 0.1)


def error(rng, k=0):
    """Hata: buzzer yok; iki kisa, bogucu, asagi inen tahta/cam vurusu (kucuk ikili arasi)."""
    n = int(0.36 * SR)
    f = (392.0, 370.0)[k % 2]
    x = np.zeros(n)
    for i, (ff, st) in enumerate(((f, 0.0), (f * 0.94, 0.1))):
        m = int(0.2 * SR)
        t = t_of(m)
        v = (np.sin(2 * np.pi * ff * t) + 0.35 * np.sin(2 * np.pi * ff * 2.01 * t) + 0.15 * np.sin(2 * np.pi * ff * 3.9 * t)) * np.exp(-t / 0.05)
        v += nz(m, rng, 200, 2500, 0.004) * 0.4
        v *= np.clip(t / 0.002, 0, 1)
        mix_at(x, v, st, 1.0 - 0.15 * i)
    x = lpf(x, 3000, 2)
    x = room(x, rng, 0.25, 0.1, 4000, ((0.008, 0.2),))
    return _out(x, n, 0.06)


def coin(rng, k=0):
    """Jeton: tek metal disk masaya / digerine degiyor; yuksek inharmonik kipler + kisa ikinci sekme."""
    n = int(0.45 * SR)
    base = (3150, 3620, 2870)[k % 3] * rng.uniform(0.99, 1.01)
    ratios = (1.0, 1.43, 2.18, 2.95, 3.9)
    def hit(g, tau):
        return modal(int(0.4 * SR), rng, [(base * r, tau / (1 + 0.6 * i), g / (1 + 0.5 * i)) for i, r in enumerate(ratios)])
    x = np.zeros(n)
    mix_at(x, hit(1.0, 0.16) + nz(int(0.4 * SR), rng, 3000, 12000, 0.001) * 0.5, 0.0)
    mix_at(x, hit(0.45, 0.09), 0.055 + 0.01 * k, 1.0)
    if k == 2:
        mix_at(x, hit(0.25, 0.06), 0.095, 1.0)
    x = room(x, rng, 0.35, 0.12, 9000, ((0.009, 0.2),))
    return _out(x, n, 0.08)


def cash(rng, k=0):
    """Kasa: mekanik cekmece 'ka' (tahta/metal klak + kayma) ve ardindan sicak metal zil 'ching' + bozuk para."""
    n = int(0.75 * SR)
    x = np.zeros(n)
    m = int(0.12 * SR)
    clack = modal(m, rng, [(820, 0.03, 0.8), (1930, 0.02, 0.5), (3300, 0.012, 0.3)]) + nz(m, rng, 300, 4000, 0.01) * 0.8
    slide = bpf(white(int(0.08 * SR), rng), 1200, 5000, 2) * np.hanning(int(0.08 * SR)) * 0.25
    mix_at(x, slide, 0.0)
    mix_at(x, clack * np.clip(t_of(m) / 0.0006, 0, 1), 0.05, 0.9)
    f = (2093.0, 2349.0)[k % 2]
    mix_at(x, bell(f, 0.6, 0.22, 0.55) + bell(f * 1.5, 0.6, 0.18, 0.4) * 0.5, 0.11, 0.8)
    for j in range(3 + k):
        st = 0.13 + 0.035 * j + rng.uniform(0, 0.015)
        mix_at(x, coin(rng, j) * 0.35, st)
    x = room(x, rng, 0.5, 0.14, 7000, ((0.011, 0.2), (0.025, 0.12)))
    return _out(x, n, 0.15)


def upgrade(rng, k=0):
    """Parca yukseltme: cirt-cirt anahtar (ratchet) tikleri, somun oturma klonku, yukselen hafif parlama."""
    n = int(0.85 * SR)
    x = np.zeros(n)
    nt = (4, 3)[k % 2]
    for j in range(nt):
        m = int(0.05 * SR)
        tk = modal(m, rng, [(3400 + 200 * j, 0.008, 0.6), (5200, 0.005, 0.4), (1900, 0.012, 0.3)]) + nz(m, rng, 2000, 9000, 0.0012) * 0.6
        mix_at(x, tk * np.clip(t_of(m) / 0.0003, 0, 1), 0.06 * j, 0.55)
    st = 0.06 * nt + 0.02
    m = int(0.3 * SR)
    clunk = modal(m, rng, [(310, 0.05, 1.0), (760, 0.035, 0.6), (1650, 0.02, 0.35)]) + nz(m, rng, 80, 900, 0.02) * 0.7
    mix_at(x, clunk * np.clip(t_of(m) / 0.0008, 0, 1), st, 0.9)
    notes = ((1175.0, 1568.0, 2349.0), (1319.0, 1760.0, 2637.0))[k % 2]
    for i, f in enumerate(notes):
        mix_at(x, bell(f, 0.5, 0.16, 0.4), st + 0.05 + 0.06 * i, 0.38 - 0.06 * i)
    m = int(0.35 * SR)
    t = t_of(m)
    sw = bpf(white(m, rng), 2500, 9000, 2) * np.sin(np.pi * t / t[-1]) ** 2 * 0.12
    mix_at(x, sw, st + 0.03)
    x = room(x, rng, 0.5, 0.15, 7000, ((0.012, 0.2), (0.027, 0.12)))
    return _out(x, n, 0.15)


def crate(rng, k=0):
    """Sandik acma: mandal klaki, kapak mentese gicirtisi (yapis-kay), agir kapak dusmesi, parlak 'acilis' isiltisi."""
    n = int(1.25 * SR)
    x = np.zeros(n)
    m = int(0.1 * SR)
    latch = modal(m, rng, [(2100, 0.012, 0.8), (4300, 0.007, 0.5), (980, 0.02, 0.4)]) + nz(m, rng, 1500, 8000, 0.002) * 0.6
    mix_at(x, latch, 0.0, 0.7)
    mix_at(x, latch * 0.8, 0.07 + 0.02 * k, 0.6)
    # mentese gicirtisi: yapis-kay ile surulen rezonator
    m = int(0.32 * SR)
    t = t_of(m)
    f = 520 + 260 * t / t[-1] + 40 * np.sin(2 * np.pi * 9 * t)
    stick = (np.sin(2 * np.pi * np.cumsum(f) / SR) > 0.6).astype(float)
    cr = resonator(stick - stick.mean(), 1400 + 300 * k, 12) + 0.5 * resonator(stick - stick.mean(), 2600, 14)
    cr *= np.sin(np.pi * t / t[-1]) ** 1.5
    mix_at(x, cr / (np.max(np.abs(cr)) + 1e-9) * 0.25, 0.16)
    m = int(0.35 * SR)
    lid = nz(m, rng, 60, 700, 0.05) * 1.1 + sine_fall(m, 140, 70, 0.03, 0.09) * 0.8 + modal(m, rng, [(420, 0.06, 0.4), (1050, 0.03, 0.25)])
    mix_at(x, lid, 0.48, 0.85)
    # isilti: hizli yukselen cam notalari + hava
    for i, f in enumerate((1568, 1976, 2349, 3136) if k == 0 else (1397, 1760, 2093, 2794)):
        mix_at(x, bell(f, 0.6, 0.2, 0.5), 0.55 + 0.045 * i, 0.32)
    m = int(0.7 * SR)
    t = t_of(m)
    air = bpf(white(m, rng), 3000, 11000, 2) * np.clip(t / 0.08, 0, 1) * np.exp(-t / 0.22) * 0.12
    mix_at(x, air, 0.52)
    x = room(x, rng, 0.7, 0.18, 6500, ((0.013, 0.2), (0.029, 0.14)))
    return _out(x, n, 0.25)


# ----------------------------------------------------------------------------- yaris
def drag_beep(rng, freq=1046.5, dur=0.2):
    """Agac (christmas tree) sinyali: hoparlorden kisa, saf ama 'fiziksel' ton: kucuk horn rezonansi,
    yumusak atak, acik alan geri yansimasi."""
    n = int(dur * SR)
    t = t_of(n)
    x = np.sin(2 * np.pi * freq * t) + 0.22 * np.sin(2 * np.pi * 2 * freq * t + 0.4) + 0.08 * np.sin(2 * np.pi * 3 * freq * t + 1.0)
    x *= np.clip(t / 0.006, 0, 1) * np.clip((dur - t) / 0.03, 0, 1)
    x = resonator(x, 1800, 1.2) * 0.6 + x * 0.6                 # horn
    x = reverb(x, make_ir(rng, 0.6, 0.8, 0.0, 4500, ((0.07, 0.25), (0.16, 0.14))), 0.18)
    return _out(x, int((dur + 0.35) * SR), 0.2)


def beep(rng, k=0):
    return drag_beep(rng, 1046.5, 0.17)


def go(rng, k=0):
    """Yesil: bir oktav yukari, daha uzun ve parlak; altta yumusak alt-oktav destek."""
    n = int(0.7 * SR)
    x = drag_beep(rng, 2093.0, 0.42)
    t = t_of(len(x))
    x = x + 0.35 * np.sin(2 * np.pi * 1046.5 * t) * np.clip(t / 0.01, 0, 1) * np.clip((0.42 - t) / 0.06, 0, 1)
    return _out(x, n, 0.2)


def shift(rng, k=0):
    """Vites: debriyaj/kutu mekanik klonk (dislinin oturmasi) + kisa emme nefesi (gaz kesilip acilir)."""
    n = int(0.42 * SR)
    x = np.zeros(n)
    m = int(0.25 * SR)
    base = (240, 275, 215)[k % 3]
    clunk = modal(m, rng, [(base, 0.04, 1.0), (base * 2.7, 0.025, 0.55), (base * 5.1, 0.012, 0.35), (base * 8.3, 0.006, 0.2)])
    clunk += nz(m, rng, 60, 1200, 0.018) * 0.9 + nz(m, rng, 2000, 8000, 0.002) * 0.4
    clunk *= np.clip(t_of(m) / 0.0006, 0, 1)
    mix_at(x, clunk, 0.0)
    m = int(0.06 * SR)
    mix_at(x, modal(m, rng, [(1900 + 150 * k, 0.008, 0.5), (3700, 0.004, 0.3)]), 0.035, 0.4)   # senkromec tiki
    m = int(0.3 * SR)
    t = t_of(m)
    breath = bpf(white(m, rng), 300, 3500, 2)
    breath = (breath + 1.5 * resonator(breath, 520 + 60 * k, 3)) * np.clip(t / 0.03, 0, 1) * np.exp(-t / 0.07)
    mix_at(x, breath * 0.35, 0.06)
    x = soft_clip(x / (np.max(np.abs(x)) + 1e-9), 1.3)
    x = room(x, rng, 0.25, 0.1, 5000, ((0.007, 0.2),))
    return _out(x, n, 0.08)


def shiftperfect(rng, k=0):
    """Kusursuz vites: vites klonku + iki parlak cam notasi (besli) ve hafif hava parlamasi."""
    n = int(0.8 * SR)
    x = np.zeros(n)
    mix_at(x, shift(rng, k) * 0.6, 0.0)
    notes = ((1760.0, 2637.0), (1975.5, 2960.0))[k % 2]
    for i, f in enumerate(notes):
        mix_at(x, bell(f, 0.6, 0.2, 0.55), 0.02 + 0.07 * i, 0.55)
    m = int(0.5 * SR)
    t = t_of(m)
    mix_at(x, bpf(white(m, rng), 4000, 12000, 2) * np.clip(t / 0.02, 0, 1) * np.exp(-t / 0.12) * 0.08, 0.02)
    x = room(x, rng, 0.6, 0.16, 7000, ((0.012, 0.2), (0.026, 0.12)))
    return _out(x, n, 0.2)


def nitro(rng, k=0):
    """Nitro: selenoid klaki, basincli gaz tislamasi (bant yukari supurur), ardindan egzozdan gelen derin ugultu."""
    dur = (1.4, 1.2)[k % 2]
    n = int(dur * SR)
    t = t_of(n)
    sol = modal(int(0.05 * SR), rng, [(2600, 0.006, 0.7), (5100, 0.004, 0.4)])
    w = white(n, rng)
    att = np.clip(t / 0.02, 0, 1)
    sweep = np.zeros(n)
    blk = 1024
    for s in range(0, n, blk):
        fc = 1200 + 3300 * min(1.0, t[s] / 0.35) ** 0.7 - 900 * max(0.0, t[s] - 0.5) / dur
        b, a = signal.iirpeak(fc / (SR / 2), 1.6)
        seg = w[max(0, s - 2048):s + blk]
        sweep[s:s + blk] = signal.lfilter(b, a, seg)[-min(blk, n - s):]
    hiss = bpf(w, 2500, 12000, 2) * 0.6 + sweep
    hiss *= att * np.exp(-np.clip(t - 0.15, 0, None) / (dur * 0.35))
    roar = lpf(white(n, rng), 420, 2) * 1.6 + 0.6 * np.sin(2 * np.pi * np.cumsum(62 + 18 * t / dur) / SR)
    roar *= np.clip((t - 0.05) / 0.25, 0, 1) * np.exp(-np.clip(t - 0.4, 0, None) / (dur * 0.35))
    x = hiss + roar * 0.8
    mix_at(x, sol, 0.0, 0.6)
    x = soft_clip(x / (np.max(np.abs(x)) + 1e-9), 1.4)
    x = room(x, rng, 0.5, 0.15, 5000, ((0.03, 0.2), (0.07, 0.12)))
    x = lpf(x, 10000, 4)
    return _out(x, n, 0.3)


def screech(rng, k=0):
    """Kalkis patinaji: yapis-kay ciglik, ilk anda keskin 'chirp', perde yukselip duser, duman/surtunme hisirtisi."""
    dur = (0.95, 0.75)[k % 2]
    n = int(dur * SR)
    t = t_of(n)
    f0 = (1500 + 500 * np.exp(-t / 0.06) + 180 * np.sin(np.pi * t / dur) + 90 * lpf(white(n, rng), 8, 1) * 30) * (1.0 + 0.06 * k)
    ph = 2 * np.pi * np.cumsum(f0) / SR
    sq = np.sin(ph) + 0.5 * np.sin(2 * ph + 0.7) + 0.2 * np.sin(3 * ph + 1.4)
    sq *= np.clip(0.7 + 0.3 * lpf(white(n, rng), 15, 1) * 20, 0.2, 1.4)
    scrub = bpf(white(n, rng), 600, 7000, 2)
    env = np.clip(t / 0.01, 0, 1) * np.clip((dur - t) / (dur * 0.6), 0, 1) ** 1.3
    x = (sq / np.std(sq) * 1.3 + scrub / np.std(scrub) * 0.45 + lpf(white(n, rng), 250, 2) * 3) * env
    x = hpf(x, 120, 2)
    x = room(x, rng, 0.6, 0.18, 5000, ((0.05, 0.2), (0.11, 0.12)))
    return _out(x, n, 0.2)


def whoosh(rng, k=0):
    """Gecis / hiz 'vuus': yaklasip uzaklasan hava kutlesi; bant merkezi Doppler gibi yukselip duser."""
    dur = (0.6, 0.85, 0.45)[k % 3]
    n = int(dur * SR)
    t = t_of(n)
    w = pink(n, rng) * 0.6 + white(n, rng) * 0.4
    pk = (0.55, 0.5, 0.6)[k % 3] * dur
    u = (t - pk) / (dur * 0.22)
    env = 1.0 / (1.0 + u * u) ** 1.2
    out = np.zeros(n)
    blk = 512
    for s in range(0, n, blk):
        fc = 500 + 2600 * float(env[s]) + (300 if t[s] < pk else -150)
        b, a = signal.iirpeak(max(150, fc) / (SR / 2), 1.1)
        seg = w[max(0, s - 2048):s + blk]
        out[s:s + blk] = signal.lfilter(b, a, seg)[-min(blk, n - s):]
    x = out * env + lpf(w, 300, 2) * env * 0.6
    x = room(x, rng, 0.3, 0.1, 6000, ((0.02, 0.15),))
    x = lpf(x, 9000, 4)
    return _out(x, n, 0.08)


# ----------------------------------------------------------------------------- sonuc
def _ep(f, dur, tau=0.9):
    """Elektrik piyano / FM benzeri yumusak tusu: tasiyici + 1:1 modulator (sonumlu indeks) + hafif tremolo."""
    n = int(dur * SR)
    t = t_of(n)
    idx = 1.6 * np.exp(-t / 0.12) + 0.25
    y = np.sin(2 * np.pi * f * t + idx * np.sin(2 * np.pi * f * t))
    y += 0.2 * np.sin(2 * np.pi * 2 * f * t) * np.exp(-t / 0.2)
    return y * np.exp(-t / tau) * np.clip(t / 0.004, 0, 1)


def _pad(freqs, dur, rng, cutoff=1800):
    n = int(dur * SR)
    t = t_of(n)
    y = np.zeros(n)
    for f in freqs:
        for d in (-0.006, 0.0, 0.007):
            y += polyblep_saw(f * (1 + d), n, SR, rng.random())
    y = lpf(y, cutoff, 2)
    return y / (np.max(np.abs(y)) + 1e-9)


def win(rng, k=0):
    """Kazandin: koyu tonlardan aydinliga; minorden majora cozulen kisa kalip, alt vurus, cam isilti. ~2 s."""
    n = int(2.2 * SR)
    x = np.zeros(n)
    t = t_of(n)
    pad = _pad((220.0, 277.2, 329.6, 440.0), 2.2, rng, 2200)
    pad *= np.clip(t / 0.06, 0, 1) * np.exp(-t / 0.9)
    x += pad * 0.35
    for i, f in enumerate((440.0, 554.4, 659.3, 880.0)):
        mix_at(x, _ep(f, 1.6, 0.7), 0.0 + 0.085 * i, 0.4)
    mix_at(x, bell(1760.0, 1.2, 0.5, 0.5) + bell(2637.0, 1.2, 0.4, 0.4) * 0.6, 0.34, 0.3)
    m = int(0.6 * SR)
    mix_at(x, sine_fall(m, 110, 55, 0.05, 0.25) * 0.9 + nz(m, rng, 40, 400, 0.08) * 0.4, 0.0, 0.8)
    x = room(x, rng, 1.4, 0.28, 5000, ((0.02, 0.2), (0.045, 0.14)), 1.5)
    return _out(x, n, 0.5)


def lose(rng, k=0):
    """Kaybettin: dusuk, karanlik iki akor (minor iv -> i), bogucu filtre kapanir. ~1.8 s."""
    n = int(1.9 * SR)
    x = np.zeros(n)
    for i, (ch, st) in enumerate((((174.6, 207.7, 261.6), 0.0), ((146.8, 174.6, 220.0), 0.34))):
        m = int(1.5 * SR)
        t = t_of(m)
        p = _pad(ch, 1.5, rng, 1100 - 300 * i)
        p *= np.clip(t / 0.02, 0, 1) * np.exp(-t / (0.35 if i == 0 else 0.8))
        mix_at(x, p, st, 0.5)
        mix_at(x, _ep(ch[0] * 2, 1.2, 0.5) * 0.35, st, 1.0)
    m = int(1.2 * SR)
    t = t_of(m)
    mix_at(x, np.sin(2 * np.pi * 73.4 * t) * np.clip(t / 0.03, 0, 1) * np.exp(-t / 0.5) * 0.5, 0.34)
    x = lpf(x, 3000, 2)
    x = room(x, rng, 1.3, 0.25, 3500, ((0.02, 0.2), (0.05, 0.14)), 1.4)
    return _out(x, n, 0.5)
