#!/usr/bin/env python3
"""Istanbul Sokak Yarislari - ses dosyalarinin nesnel kontrolu (Derby Arena scripts/soundcheck.py'den uyarlandi).

Kimse dinleyemedigi icin her dosya olculur: sure, kanal, ornekleme hizi, tepe / gercek tepe (dBFS), RMS, yukluluk
(LUFS, BS.1770), ust bant enerjisi (aliasing gostergesi), dongu dosyalarinda birlesim (seam) hatasi; motor
dongulerinde dongunun tam sayida motor cevrimi icerip icermedigi ve baskin atesleme harmonigi.

  python3 soundcheck.py <Audio klasoru> [rapor.txt] [spektrogram.png]
"""
import os, sys
import numpy as np
from scipy import signal
from dsp import read_wav, lufs, peak_db, rms_db, true_peak_db

LOOPS = ('idle', 'onload_', 'offload_', 'limiter', 'turbo_spool', 'tire_screech', 'ambiyans_')
ENGINE_RPM = {'idle': 900, 'onload_low': 2500, 'offload_low': 2500, 'onload_mid': 4500, 'offload_mid': 4500,
              'onload_high': 7000, 'offload_high': 7000}
LIMITER_RPM = {'i4_turbo': 7000, 'v6_turbo': 7000, 'v8': 7350, 'v10': 8820}
CYL = {'i4_turbo': 4, 'v6_turbo': 6, 'v8': 8, 'v10': 10}


def is_loop(name):
    return any(name.startswith(p) for p in LOOPS)


def seam(x):
    """Birlesim hatasi: dongu arka arkaya calinirken birlesimdeki ikinci fark (egrilik) / dosyadaki ikinci farklarin
    %99.9 yuzdeligi. <= 1: birlesim, dosyanin icindeki herhangi bir noktadan ayirt edilemez. Ayrica birlesimin iki
    yanindaki 20 ms RMS farki (dB)."""
    if x.ndim > 1:
        return max(seam(x[:, c]) for c in range(x.shape[1]))
    y = np.concatenate([x[-3:], x[:3]])
    e_seam = np.max(np.abs(np.diff(y, 2)))
    e = np.abs(np.diff(x, 2))
    ref = np.percentile(e, 99.9) + 1e-12
    return e_seam / ref


def level_jump(x, sr):
    """Birlesimi ortalayan 100 ms pencerenin RMS'i ile tum dosyanin RMS'i arasindaki fark (dB; Derby soundcheck olcusu).
    Ayrica ayni olcunun dosya icindeki 200 noktadaki dagilimina gore konumu (0..1 yuzdelik; asiri ucta degilse olagan)."""
    w = int(0.05 * sr)
    tot = rms_db(x)
    lv = lambda p: rms_db(np.concatenate([x[p - w:], x[:p + w]]) if p < w else x[p - w:p + w]) - tot
    js = lv(0)
    pos = np.linspace(w, len(x) - w - 1, 200).astype(int)
    ref = np.array([lv(p) for p in pos])
    return js, float(np.mean(ref <= js))


def hf_ratio(x, sr):
    """Ust bant (>=15 kHz, 22 kHz dosyalarda >=9.5 kHz) enerjisinin toplama orani (dB): aliasing / sert ust uc gostergesi."""
    m = x if x.ndim == 1 else x.mean(1)
    f, p = signal.welch(m, sr, nperseg=4096)
    cut = 15000 if sr > 30000 else 9500
    return 10 * np.log10(p[f >= cut].sum() / (p.sum() + 1e-20) + 1e-12)


def engine_check(fam, band, x, sr):
    rpm = LIMITER_RPM[fam] if band == 'limiter' else ENGINE_RPM[band]
    cycles = len(x) * rpm / (120.0 * sr)
    # periyodik kismin harmonikleri cevrim frekansinin katlarinda: dongu = N cevrim -> FFT kutusu k*N
    N = int(round(cycles))
    X = np.abs(np.fft.rfft(x)) ** 2
    orders = np.arange(1, 60)                                   # cevrim harmonigi (0.5 krank devri basina)
    bins = orders * N
    bins = bins[bins < len(X)]
    e = X[bins]
    lo = int(np.searchsorted(bins, 20 * len(x) / sr))
    best = int(orders[lo + np.argmax(e[lo:int(np.searchsorted(bins, 2000 * len(x) / sr))])])
    harm = e.sum() / (X[1:].sum() + 1e-20)
    fire_order = CYL[fam]                                       # cevrim basina atesleme sayisi = silindir
    f_fire = rpm / 120.0 * fire_order
    return dict(rpm=rpm, cycles=cycles, int_cycles=abs(cycles - N) < 1e-6, peak_order=best, f_fire=f_fire,
                harm_frac=harm, fire_ok=(best % (fire_order // 2) == 0) or best == fire_order)


def scan(root):
    rows = []
    for d, _, files in sorted(os.walk(root)):
        for fn in sorted(files):
            if not fn.endswith('.wav'):
                continue
            p = os.path.join(d, fn)
            x, sr = read_wav(p)
            name = fn[:-4]
            rel = os.path.relpath(p, root)
            r = dict(rel=rel, name=name, sr=sr, ch=1 if x.ndim == 1 else x.shape[1], dur=len(x) / sr,
                     size=os.path.getsize(p), peak=peak_db(x), tp=true_peak_db(x), rms=rms_db(x),
                     lufs=lufs(x, sr, loop=is_loop(name)), hf=hf_ratio(x, sr), clip=int(np.sum(np.abs(x) >= 0.9999)))
            if is_loop(name):
                r['seam'] = seam(x)
                m = x if x.ndim == 1 else x.mean(1)
                r['jump'] = level_jump(m, sr)
            fam = os.path.basename(d)
            if fam in CYL and (name in ENGINE_RPM or name == 'limiter'):
                r['eng'] = engine_check(fam, name, x, sr)
            rows.append(r)
    return rows


def report(rows, path=None):
    L = []
    L.append('Istanbul Sokak Yarislari - ses kontrol raporu (scripts/sound/soundcheck.py)')
    L.append('peak/tp: ornek ve 4x gercek tepe dBFS; LUFS: BS.1770 entegre; hf: >=15 kHz (22k dosyada >=9.5 kHz) enerji payi dB;')
    L.append('seam: birlesim egriligi / dosya ici %99.9 egrilik (<=1 = gorunmez birlesim); level: birlesimi ortalayan 100 ms RMS - dosya RMS (parantezde dosya ici dagilimdaki yuzdeligi)')
    L.append('motor: cyc = donguideki motor cevrimi (tam sayi olmali), ord = 20 Hz-2 kHz arasi en guclu cevrim harmonigi '
             '(cevrim basina atesleme = silindir sayisi; onun ya da bank yarisinin kati beklenir; V8 icin 1-5. dereceler cross-plane burble), harm = periyodik enerji payi')
    L.append('')
    hdr = '%-34s %5s %2s %6s %7s %6s %6s %6s %7s %6s  %s' % ('dosya', 'sr', 'ch', 'sure', 'KB', 'peak', 'tp', 'rms', 'LUFS', 'hf', 'dongu / motor')
    L.append(hdr)
    L.append('-' * len(hdr))
    tot = 0
    worst = 0.0
    for r in rows:
        tot += r['size']
        extra = ''
        if 'seam' in r:
            worst = max(worst, r['seam'])
            extra += 'seam %.2f level %+.1f dB (p%.0f)' % (r['seam'], r['jump'][0], 100 * r['jump'][1])
        if 'eng' in r:
            e = r['eng']
            extra += ' | %d rpm cyc %.3f%s ord %d (ates %0.f Hz) harm %.0f%%' % (e['rpm'], e['cycles'], '' if e['int_cycles'] else ' !!',
                                                                             e['peak_order'], e['f_fire'], 100 * e['harm_frac'])
        if r['clip']:
            extra += ' CLIP %d' % r['clip']
        L.append('%-34s %5d %2d %6.2f %7d %6.1f %6.1f %6.1f %7.1f %6.1f  %s' % (r['rel'], r['sr'], r['ch'], r['dur'], r['size'] // 1024,
                                                                             r['peak'], r['tp'], r['rms'], r['lufs'], r['hf'], extra))
    L.append('')
    L.append('dosya sayisi %d, toplam %.2f MB, en kotu dongu birlesimi %.2f, kirpilan ornek: %d' % (
        len(rows), tot / 1048576, worst, sum(r['clip'] for r in rows)))
    txt = '\n'.join(L)
    if path:
        with open(path, 'w', encoding='utf-8') as f:
            f.write(txt + '\n')
    return txt


def sheet(root, rows, out, pick):
    import matplotlib
    matplotlib.use('Agg')
    import matplotlib.pyplot as plt
    sel = [r for r in rows if any(r['rel'].startswith(p) or r['rel'] == p for p in pick)]
    fig, axes = plt.subplots(len(sel), 1, figsize=(11, 1.7 * len(sel)), squeeze=False)
    for ax, r in zip(axes[:, 0], sel):
        x, sr = read_wav(os.path.join(root, r['rel']))
        if x.ndim > 1:
            x = x.mean(1)
        x = x[:int(2.5 * sr)]
        f, t, S = signal.spectrogram(x, sr, nperseg=1024, noverlap=768)
        ax.pcolormesh(t, f, 10 * np.log10(S + 1e-12), vmin=-120, vmax=-30, shading='auto', cmap='magma')
        ax.set_yscale('symlog', linthresh=500)
        ax.set_ylim(30, sr / 2)
        ax.set_ylabel(r['rel'].replace('.wav', ''), fontsize=7)
    plt.tight_layout()
    plt.savefig(out, dpi=70)


if __name__ == '__main__':
    root = sys.argv[1]
    rows = scan(root)
    print(report(rows, sys.argv[2] if len(sys.argv) > 2 else None))
