"""Istanbul Sokak Yarislari - ses uretimi: ortak DSP yardimcilari (numpy + scipy, deterministik).

Derby Arena 1.0.0.6 ses araclarindan uyarlandi (derbyarena/scripts/soundlib.py, soundfx.py: rng_for, gurultu
renkleri, Minnaert kabarcigi, sentetik oda yaniti, modal metal, bell). Bu surumdeki farklar:
  * Dongu (loop) sesleri icin her dogrusal islem DAIRESEL (FFT alaninda kararli durum yaniti) yapilir: c*-fonksiyonlari.
    Periyodik bir girdinin periyodik yaniti tam olarak hesaplandigi icin dongu birlesiminde hic gecis olmaz.
  * Dogrusal olmayan asamalar (tanh doyma) 4x FFT ust-ornekleme ile yapilir (aliasing yok, yine dairesel).
  * Cikis: WAV 16-bit (stdlib `wave`), ffmpeg gerekmez. Yukluluk olcumu ITU-R BS.1770 (K-agirlikli, kapili) burada.
"""
import os, wave
import numpy as np
from scipy import signal

SR = 44100


def rng_for(name, seed=0):
    """Ses adina gore deterministik ureteç (FNV-1a)."""
    h = 2166136261
    for ch in name:
        h = ((h ^ ord(ch)) * 16777619) & 0xFFFFFFFF
    return np.random.default_rng(h ^ seed)


def t_of(n, sr=SR):
    return np.arange(n) / sr


def white(n, rng):
    return rng.normal(0.0, 1.0, n)


def _shaped(n, rng, power, sr=SR):
    X = np.fft.rfft(rng.normal(0, 1, n))
    f = np.fft.rfftfreq(n, 1 / sr)
    f[0] = f[1]
    X /= f ** power
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)


def pink(n, rng, sr=SR):
    """1/f gurultu (FFT ile sekillendirilmis, dairesel)."""
    return _shaped(n, rng, 0.5, sr)


def brown(n, rng, sr=SR):
    return _shaped(n, rng, 1.0, sr)


def smooth_noise(n, rng, fc, sr=SR):
    """Yavas rastgele kontrol sinyali (birim std), dairesel."""
    X = np.fft.rfft(rng.normal(0, 1, n))
    f = np.fft.rfftfreq(n, 1 / sr)
    X *= 1.0 / (1.0 + (f / fc) ** 4)
    y = np.fft.irfft(X, n)
    return y / (np.std(y) + 1e-12)


# ------------------------------------------------------------------ nedensel filtreler (tek seferlik efektler)
def _sos(kind, fc, order, sr):
    if kind == 'band':
        lo, hi = fc
        return signal.butter(order, [lo / (sr / 2), min(hi, sr * 0.49) / (sr / 2)], 'band', output='sos')
    return signal.butter(order, min(fc, sr * 0.49) / (sr / 2), kind, output='sos')


def lpf(x, fc, order=2, sr=SR):
    return signal.sosfilt(_sos('low', fc, order, sr), x)


def hpf(x, fc, order=2, sr=SR):
    return signal.sosfilt(_sos('high', fc, order, sr), x)


def bpf(x, lo, hi, order=2, sr=SR):
    return signal.sosfilt(_sos('band', (lo, hi), order, sr), x)


def resonator(x, fc, q, sr=SR):
    b, a = signal.iirpeak(fc / (sr / 2), q)
    return signal.lfilter(b, a, x)


# ------------------------------------------------------------------ dairesel (dongu) filtreler
def capply(x, H):
    """x'i frekans yanitı H (rfft bin dizisi) ile dairesel filtrele."""
    return np.fft.irfft(np.fft.rfft(x) * H, len(x))


def _w(n):
    return 2 * np.pi * np.arange(n // 2 + 1) / n          # rad/ornek


def H_sos(n, sos):
    _, h = signal.sosfreqz(sos, worN=_w(n))
    return h


def H_ba(n, b, a):
    _, h = signal.freqz(b, a, worN=_w(n))
    return h


def clpf(x, fc, order=2, sr=SR):
    return capply(x, H_sos(len(x), _sos('low', fc, order, sr)))


def chpf(x, fc, order=2, sr=SR):
    return capply(x, H_sos(len(x), _sos('high', fc, order, sr)))


def cbpf(x, lo, hi, order=2, sr=SR):
    return capply(x, H_sos(len(x), _sos('band', (lo, hi), order, sr)))


def cpeak(x, fc, q, sr=SR):
    b, a = signal.iirpeak(fc / (sr / 2), q)
    return capply(x, H_ba(len(x), b, a))


def H_comb(n, delay_s, g, sr=SR):
    """Geri beslemeli tarak (boru gidis-donus): 1 / (1 - g e^{-jwd}); d kesirli olabilir. g<0: acik uclu boru."""
    d = delay_s * sr
    return 1.0 / (1.0 - g * np.exp(-1j * _w(n) * d))


def ccomb(x, delay_s, g, sr=SR):
    return capply(x, H_comb(len(x), delay_s, g, sr))


def cdelay(x, delay_s, sr=SR):
    """Kesirli dairesel gecikme."""
    return capply(x, np.exp(-1j * _w(len(x)) * delay_s * sr))


def csat(x, drive=1.0, os_=4):
    """tanh doyma, FFT ile os_ kat ust-ornekleme (dairesel, aliasing'siz)."""
    n = len(x)
    up = signal.resample(x, n * os_)
    y = np.tanh(up * drive) / np.tanh(drive)
    return signal.resample(y, n)


def cconv(x, ir):
    """Dairesel konvolusyon (yankı kuyrugu dongu basina sarilir)."""
    n = len(x)
    if len(ir) > n:
        ir = ir[:n]
    return np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ir, n), n)


def wrap_mix(dst, src, start_s, gain=1.0, sr=SR):
    """mix_at gibi ama kuyruk dongu basina sarilir."""
    n = len(dst)
    i = int(round(start_s * sr)) % n
    for k in range(0, len(src), n):
        seg = src[k:k + n] * gain
        j = (i + k) % n
        m = min(len(seg), n - j)
        dst[j:j + m] += seg[:m]
        if m < len(seg):
            dst[:len(seg) - m] += seg[m:]
    return dst


def mix_at(dst, src, start_s, gain=1.0, sr=SR):
    i = int(round(start_s * sr))
    if i < 0:
        src = src[-i:]
        i = 0
    if i >= len(dst):
        return dst
    m = min(len(src), len(dst) - i)
    dst[i:i + m] += src[:m] * gain
    return dst


# ------------------------------------------------------------------ zarflar, kaynaklar
def env_ad(n, attack, decay, power=1.0, sr=SR):
    t = t_of(n, sr)
    return np.clip(t / max(attack, 1e-5), 0, 1) * np.exp(-(t / max(decay, 1e-5)) ** power)


def fade_edges(x, fin=0.002, fout=0.01, sr=SR):
    x = np.copy(x)
    a, b = int(fin * sr), int(fout * sr)
    if a:
        x[:a] *= np.linspace(0, 1, a) ** 2
    if b:
        x[-b:] *= np.linspace(1, 0, b) ** 2
    return x


def soft_clip(x, drive=1.0):
    return np.tanh(x * drive) / np.tanh(drive)


def nz(n, rng, lo, hi, tau, attack=0.0, order=2, sr=SR):
    """Bant sinirli gurultu patlamasi, ustel sonumlu."""
    x = bpf(white(n, rng), lo, hi, order, sr) if lo > 20 else lpf(white(n, rng), hi, order, sr)
    e = np.exp(-t_of(n, sr) / tau)
    if attack:
        e *= np.clip(t_of(n, sr) / attack, 0, 1)
    return x * e


def sine_fall(n, f_hi, f_lo, tau_f, tau_a, attack=0.003, sr=SR):
    t = t_of(n, sr)
    f = f_lo + (f_hi - f_lo) * np.exp(-t / tau_f)
    return np.sin(2 * np.pi * np.cumsum(f) / sr) * np.exp(-t / tau_a) * np.clip(t / attack, 0, 1)


def modal(n, rng, modes, sr=SR):
    """Vurulan metal / cam: sonumlu sinuslerin toplami. modes: (frekans, tau, kazanc)."""
    t = t_of(n, sr)
    y = np.zeros(n)
    for f, tau, g in modes:
        if f < sr * 0.45:
            y += g * np.sin(2 * np.pi * f * t + rng.uniform(0, 6.283)) * np.exp(-t / tau)
    return y


def bubble(radius_mm, rng, rise=0.12, sr=SR):
    """Tek hava kabarcigi: Minnaert frekansinda (f = 3.26 / r) sonumlu, hafif yukselen sinus."""
    f0 = 3.26 / (radius_mm * 1e-3)
    tau = min(1.0 / (np.pi * f0 * 0.009) + 0.004, 0.09)
    n = int(min(0.4, tau * 8) * sr) + 8
    t = t_of(n, sr)
    f = f0 * (1.0 + rise * (1 - np.exp(-t / (tau * 0.8))))
    amp = np.exp(-t / tau) * np.clip(t / 0.0006, 0, 1)
    return np.sin(2 * np.pi * np.cumsum(f) / sr) * amp * (0.6 + 0.4 * rng.random())


def make_ir(rng, rt60, length=None, predelay=0.0, damp_hz=6000.0, early=(), density=1.0, sr=SR):
    """Sentetik oda yaniti: seyrek erken yansimalar + ustel sonumlu, bant sinirli gurultu kuyrugu."""
    length = length or min(rt60 * 1.2, 4.0)
    n = int(length * sr)
    t = t_of(n, sr)
    tail = white(n, rng) * np.exp(-6.9078 * t / rt60) * density
    tail = lpf(tail, damp_hz, 1, sr)
    ir = tail * np.clip((t - predelay) / 0.02, 0, 1)
    for (dt_s, g) in early:
        i = int(dt_s * sr)
        if i < n:
            ir[i] += g
    return ir / (np.sqrt(np.sum(ir ** 2)) + 1e-12)


def reverb(x, ir, wet=0.3):
    """Kuru + islak (tek seferlik): cikis kuyruk kadar uzar."""
    w = signal.fftconvolve(x, ir)
    out = np.zeros(len(w))
    out[:len(x)] += x
    return out + w * wet


def room(x, rng, rt60=0.35, wet=0.15, damp=6000.0, early=((0.011, 0.3), (0.023, 0.18)), length=None, sr=SR):
    return reverb(x, make_ir(rng, rt60, length or rt60 * 1.1, 0.0, damp, early, 0.6, sr), wet)


def bell(freq, dur, tau=0.2, bright=0.7, sr=SR):
    """Cam / metal can: temel + 2.76 ve 5.4 oranli inharmonik kipler."""
    n = int(dur * sr)
    t = t_of(n, sr)
    y = np.sin(2 * np.pi * freq * t) * np.exp(-t / tau)
    for r, g, d in ((2.76, 0.5, 0.45), (5.40, 0.28, 0.22), (8.93, 0.12, 0.12)):
        if freq * r < sr * 0.45:
            y += g * bright * np.sin(2 * np.pi * freq * r * t + r) * np.exp(-t / (tau * d))
    return y * np.clip(t / 0.0015, 0, 1)


def polyblep_saw(freq_hz, n, sr=SR, phase0=0.0):
    """Aliasing'i bastirilmis testere (PolyBLEP). freq_hz: skaler ya da ornek basina dizi."""
    f = np.broadcast_to(np.asarray(freq_hz, dtype=np.float64), (n,))
    dt = f / sr
    ph = (phase0 + np.cumsum(dt) - dt[0]) % 1.0
    y = 2 * ph - 1
    m = ph < dt
    tt = ph[m] / dt[m]
    y[m] -= tt + tt - tt * tt - 1
    m = ph > 1 - dt
    tt = (ph[m] - 1) / dt[m]
    y[m] -= tt * tt + tt + tt + 1
    return y


# ------------------------------------------------------------------ olcum
def _biquad(b0, b1, b2, a0, a1, a2):
    return np.array([b0, b1, b2]) / a0, np.array([a0, a1, a2]) / a0


def k_weight(x, sr=SR):
    """BS.1770 K-agirligi (raf + yuksek geciren), herhangi bir ornekleme hizi icin RBJ tasarimi."""
    f0, G, Q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    K = np.tan(np.pi * f0 / sr)
    Vh = 10 ** (G / 20)
    Vb = Vh ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b, a = _biquad(Vh + Vb * K / Q + K * K, 2 * (K * K - Vh), Vh - Vb * K / Q + K * K, a0, 2 * (K * K - 1), 1 - K / Q + K * K)
    y = signal.lfilter(b, a, x, axis=0)
    f0, Q = 38.13547087602444, 0.5003270373238773
    K = np.tan(np.pi * f0 / sr)
    b, a = _biquad(1.0, -2.0, 1.0, 1 + K / Q + K * K, 2 * (K * K - 1), 1 - K / Q + K * K)
    return signal.lfilter(b, a, y, axis=0)


def lufs(x, sr=SR, loop=False):
    """Entegre yukluluk (LUFS, BS.1770-4 kapili). x: (n,) ya da (n, kanal). Kisa sesler sifirla 1 s'ye tamamlanir;
    loop=True ise dongu iki kez arka arkaya olculur (filtre baslangic gecisi olmasin)."""
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        x = x[:, None]
    if loop:
        x = np.concatenate([x, x])
    if len(x) < sr:
        x = np.concatenate([x, np.zeros((sr - len(x), x.shape[1]))])
    y = k_weight(x, sr)
    blk, hop = int(0.4 * sr), int(0.1 * sr)
    p2 = np.cumsum(np.concatenate([np.zeros((1, y.shape[1])), y ** 2]), axis=0)
    starts = np.arange(0, len(y) - blk + 1, hop)
    z = (p2[starts + blk] - p2[starts]) / blk
    zs = z.sum(axis=1)
    l = -0.691 + 10 * np.log10(zs + 1e-20)
    g = zs[l > -70]
    if len(g) == 0:
        return -99.0
    rel = -0.691 + 10 * np.log10(g.mean()) - 10
    g2 = zs[(l > -70) & (l > rel)]
    return -0.691 + 10 * np.log10(g2.mean() + 1e-20)


def peak_db(x):
    return 20 * np.log10(np.max(np.abs(x)) + 1e-12)


def rms_db(x):
    return 20 * np.log10(np.sqrt(np.mean(np.asarray(x) ** 2)) + 1e-12)


def true_peak_db(x, os_=4):
    """Yaklasik gercek tepe: 4x ust-orneklenmis tepe (kanal basina)."""
    x = np.asarray(x, dtype=np.float64)
    if x.ndim == 1:
        x = x[:, None]
    pk = 0.0
    for c in range(x.shape[1]):
        pk = max(pk, np.max(np.abs(signal.resample_poly(x[:, c], os_, 1))))
    return 20 * np.log10(pk + 1e-12)


# ------------------------------------------------------------------ yazma
def write_wav(path, x, sr=SR):
    """16-bit PCM WAV (mono (n,) ya da stereo (n, 2)). TPDF titresimi yok: sentez sinyali zaten gurultu tabanli
    degil, deterministik kalsin diye duz yuvarlama."""
    os.makedirs(os.path.dirname(path), exist_ok=True)
    x = np.asarray(x, dtype=np.float64)
    ch = 1 if x.ndim == 1 else x.shape[1]
    pcm = np.round(np.clip(x, -1, 1) * 32767).astype('<i2')
    with wave.open(path, 'wb') as w:
        w.setnchannels(ch)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(pcm.tobytes())
    return os.path.getsize(path)


def read_wav(path):
    with wave.open(path, 'rb') as w:
        ch, sr, n = w.getnchannels(), w.getframerate(), w.getnframes()
        x = np.frombuffer(w.readframes(n), dtype='<i2').astype(np.float64) / 32767.0
    return (x if ch == 1 else x.reshape(-1, ch)), sr


def norm_peak(x, db):
    return x * (10 ** (db / 20) / (np.max(np.abs(x)) + 1e-12))


def limit(x, ceiling_db, knee=0.6):
    """Yumusak tepe sinirlayici (orneksel, tek seferlikler icin): ceiling altindaki sinyal neredeyse dogrusal."""
    c = 10 ** (ceiling_db / 20)
    a = np.abs(x)
    th = c * knee
    over = a > th
    y = np.copy(x)
    y[over] = np.sign(x[over]) * (th + (c - th) * np.tanh((a[over] - th) / (c - th)))
    return y
