"""Istanbul Sokak Yarislari - fiziksel tabanli motor donguleri (numpy + scipy, deterministik).

Derby Arena 1.0.0.6 motor modelinden uyarlandi (derbyarena/scripts/soundengines.py: atesleme darbesi -> egzoz borusu
taragi -> susturucu rezonanslari -> yumusak doyma -> isinim alcak geciren; emme ugultusu, supap tiki).
Bu surumde:
  * Darbeler gercek krank acilarinda ve silindir/bank sirasina gore yerlestirilir (V8 cross-plane 1-8-4-3-6-5-7-2,
    bank sirasi L R R L R L L R -> bank basina esit olmayan araliklar = "burble/lope").
  * Her bankin kendi manifold borusu (tarak) ve kendi basinc doymasi vardir; bankalar kolektorde birlesir.
  * Dongu = tam sayida motor cevrimi (2 devir) ve tam sayida ornek: 120*44100/RPM ornek/cevrim. Tum dogrusal islemler
    dairesel, doyma 4x ust-ornekli ve dairesel: dongu birlesimi matematiksel olarak sureklidir.
  * Kayit devri tam: 900 / 2500 / 4500 / 7000 RPM (oyun pitch = devir / kayit devri).
"""
from fractions import Fraction
import numpy as np
from dsp import *

C_GAS = 480.0                      # sicak egzoz gazinda ses hizi (m/s)
REF = {'idle': 900, 'low': 2500, 'mid': 4500, 'high': 7000}

# ------------------------------------------------------------------------------------------ aileler
# fire: (krank acisi derece, bank) atesleme sirasina gore; amp: silindir basina yanma farki
FAMILIES = {
    'i4_turbo': dict(
        desc='2.0 sirali 4 turbo: 180 derece esit atesleme, 4-2-1 manifold (1-4 / 2-3 ciftleri), turbin darbeleri yumusatir; '
             'yuksek devirde vizildayan, emme hisirtili, ince sesli.',
        fire=[(0, 0), (180, 1), (360, 1), (540, 0)],          # 1-3-4-2: 1&4 -> kol 0, 3&2 -> kol 1
        amp=(1.0, 0.93, 0.97, 0.9), blow=52, sharp=0.38, header=(0.42, 0.47), hdr_g=-0.55, bank_sat=0.0,
        turbo_lp=2600, muffler=((380, 2.2, 0.75), (930, 3.0, 0.65), (2300, 4.0, 0.35)), tail=(0.75, -0.35),
        radiate=5200, drive=2.0, intake=0.55, ind=(620, 2.0), hiss=0.10, rasp=0.10, tick=0.16, rough=0.05,
        sub=0.0, idle_rough=0.07, crackle=2, limiter_rpm=7000, bounce_cyc=8, pop_kind='pop'),
    'v6_turbo': dict(
        desc='3.0 V6 cift turbo: 120 derece esit atesleme, bankalar sirayla; turbinler darbeleri yuvarlar, '
             'ust orta bantta pruzlu (raspy) gren; puruzsuz, dolgun.',
        fire=[(0, 0), (120, 1), (240, 0), (360, 1), (480, 0), (600, 1)],
        amp=(1.0, 0.96, 0.98, 0.95, 0.99, 0.96), blow=50, sharp=0.5, header=(0.50, 0.53), hdr_g=-0.5, bank_sat=0.6,
        turbo_lp=3300, muffler=((210, 2.4, 0.8), (640, 3.0, 0.6), (1500, 3.2, 0.55)), tail=(0.9, -0.3),
        radiate=6000, drive=2.3, intake=0.35, ind=(480, 2.0), hiss=0.08, rasp=0.45, tick=0.10, rough=0.03,
        sub=0.0, idle_rough=0.04, crackle=1, limiter_rpm=7000, bounce_cyc=9, pop_kind='mid'),
    'v8': dict(
        desc='6.4 V8 cross-plane: 90 derece atesleme 1-8-4-3-6-5-7-2, bank basina esit olmayan araliklar (L R R L R L L R) '
             've farkli boru boylari -> burble; rolantide kam binisimi (lope), derin susturucu.',
        fire=[(0, 0), (90, 1), (180, 1), (270, 0), (360, 1), (450, 0), (540, 0), (630, 1)],
        amp=(1.0, 0.92, 0.97, 0.88, 1.0, 0.9, 0.95, 0.86), blow=66, sharp=0.22, header=(0.60, 0.74), hdr_g=-0.5, bank_sat=1.2, burble=0.9,
        turbo_lp=0, muffler=((92, 2.0, 1.0), (240, 2.8, 0.7), (520, 3.0, 0.4)), tail=(1.3, -0.4),
        radiate=3000, drive=2.5, intake=0.3, ind=(300, 1.8), hiss=0.0, rasp=0.12, tick=0.08, rough=0.07,
        sub=0.3, idle_rough=0.22, lope=6, crackle=5, limiter_rpm=7350, bounce_cyc=6, pop_kind='deep'),
    'v10': dict(
        desc='5.2 V10 atmosferik: 72 derece esit atesleme (1-6-5-10-2-7-3-8-4-9), esit boylu kisa manifoldlar, '
             'acik susturucu, 2.4 kHz emme ulumasi; yuksek devirde cig "ciglik".',
        fire=[(72 * k, k % 2) for k in range(10)],
        amp=(1.0, 0.97, 0.99, 0.96, 1.0, 0.97, 0.98, 0.95, 0.99, 0.97), blow=44, sharp=0.75, header=(0.36, 0.38), hdr_g=-0.5,
        bank_sat=0.4, turbo_lp=0, muffler=((460, 2.0, 0.6), (1300, 3.0, 0.6), (2700, 3.0, 0.55)), tail=(0.55, -0.3),
        radiate=9000, drive=2.1, intake=0.32, ind=(2400, 3.0), hiss=0.0, rasp=0.12, tick=0.12, rough=0.03,
        sub=0.0, idle_rough=0.06, crackle=4, limiter_rpm=8820, bounce_cyc=4, pop_kind='crack'),
}


def loop_samples(rpm, target=2.0):
    """Hedef sureye en yakin, hem tam sayida cevrim hem tam sayida ornek iceren dongu uzunlugu."""
    per = Fraction(120 * SR, rpm)                 # ornek / cevrim
    step = per.denominator                         # cevrim sayisi bunun kati olmali
    cyc_t = 120.0 / rpm
    k = max(1, int(round(target / cyc_t / step)))
    ncyc = k * step
    return int(per * ncyc), ncyc


def _pulse(tau, w):
    """Egzoz supabi acilis darbesi (gamma-2 bicimi, tepe w'de)."""
    u = np.clip(tau / w, 0, None)
    return u * u * np.exp(2.0 * (1.0 - u))


def _render(n, times, amps, w, sharp, w_sharp):
    """Darbeleri dairesel olarak, ornek alti hassasiyetle yerlestir."""
    x = np.zeros(n)
    L = int(min(n - 1, 9 * w * SR + 8))
    k = np.arange(L)
    for t0, a in zip(times, amps):
        c = t0 * SR
        i0 = int(np.floor(c))
        tau = (i0 + k - c) / SR
        p = _pulse(tau, w) + sharp * _pulse(tau, w_sharp)
        np.add.at(x, (i0 + k) % n, a * p)
    return x


def _template_at(n, times, amps, tpl):
    x = np.zeros(n)
    L = len(tpl)
    k = np.arange(L)
    for t0, a in zip(times, amps):
        np.add.at(x, (int(round(t0 * SR)) + k) % n, a * tpl)
    return x


def _events(fam, n, ncyc, rpm_mod, rng, jitter=0.004):
    """Faz fonksiyonundan atesleme zamanlari. rpm_mod: ornek basina goreli devir carpani (ortalama ~1)."""
    phi = np.concatenate([[0.0], np.cumsum(rpm_mod)])
    phi = phi / phi[-1] * ncyc                               # tam ncyc cevrim
    tgrid = np.arange(n + 1) / SR
    fire = fam['fire']
    tgt, bank, cyl = [], [], []
    for c in range(ncyc):
        for j, (ang, b) in enumerate(fire):
            tgt.append(c + ang / 720.0 + jitter * rng.normal() / len(fire))
            bank.append(b)
            cyl.append(j)
    tgt = np.mod(np.array(tgt), ncyc)
    times = np.interp(tgt, phi, tgrid)
    return times, np.array(bank), np.array(cyl)


def engine_loop(family, rpm, mode, rng, target=2.0):
    """mode: idle | on | off | lim. Dongu (float, std ~1) ve gercek RPM doner."""
    fam = FAMILIES[family]
    heat = np.clip((rpm - 900) / 7000.0, 0, 1.2)
    lim = mode == 'lim'
    if lim:
        per = Fraction(120 * SR, rpm)
        bc = fam['bounce_cyc']
        nb = max(1, int(round(target / (bc * 120.0 / rpm))))
        ncyc = nb * bc
        while (per * ncyc).denominator != 1:
            nb += 1
            ncyc = nb * bc
        n = int(per * ncyc)
    else:
        n, ncyc = loop_samples(rpm, target)
    T = n / SR
    t = t_of(n)

    # devir dalgalanmasi (dongu icinde tam periyot: ortalama faz degismez)
    rmod = np.ones(n)
    if mode == 'idle':
        rmod += 0.012 * np.sin(2 * np.pi * 1 * t / T + 0.3) + 0.006 * smooth_noise(n, rng, 3.0)
    elif lim:
        rmod += 0.018 * np.sin(2 * np.pi * nb * t / T - 1.2)
    else:
        rmod += 0.002 * smooth_noise(n, rng, 2.0)
    times, bank, cyl = _events(fam, n, ncyc, rmod, rng)
    nev = len(times)
    amp_pat = np.array(fam['amp'])[cyl]
    if mode == 'idle' and fam.get('lope'):
        # kam bindirmesi: rolantide bazi silindirler belirgin zayif yanar -> cevrim basina 'lump' ritmi
        amp_pat = amp_pat ** (1.0 + fam['lope'])

    # yuk durumuna gore yanma
    if mode == 'on' or lim:
        a_load, blow, sharp, rough, drive = 1.0, fam['blow'], fam['sharp'] * (0.7 + 0.5 * heat), fam['rough'], fam['drive'] * (0.9 + 0.25 * heat)
    elif mode == 'off':
        a_load, blow, sharp, rough, drive = 0.3, fam['blow'] * 1.35, fam['sharp'] * 0.25, 0.22 + fam['rough'], 1.3
    else:
        a_load, blow, sharp, rough, drive = 0.45, fam['blow'] * 1.15, fam['sharp'] * 0.4, fam['idle_rough'], 1.5
    amps = a_load * amp_pat * np.clip(1.0 + rough * rng.normal(0, 1, nev), 0.15, 2.0)
    if mode == 'off':
        # gaz kapali: bazi cevrimler neredeyse hic yanmaz
        weak = rng.random(nev) < 0.12
        amps[weak] *= 0.25
    if lim:
        # ates kesme: her sekmenin ilk ~%40'inda darbeler yok (kalan cok zayif, duzensiz)
        ph = (np.interp(times, t, np.arange(n)) / n * nb) % 1.0
        cut = ph < 0.42
        amps[cut] *= rng.uniform(0.0, 0.12, cut.sum())

    w = blow / (6.0 * rpm)                                   # darbe genisligi: krank acisi -> saniye
    w_sh = max(0.00012, w * 0.18)
    banks = int(bank.max()) + 1
    y = np.zeros(n)
    for b in range(banks):
        m = bank == b
        xb = _render(n, times[m], amps[m], w, sharp, w_sh)
        if fam['turbo_lp']:                                   # turbin carki darbeleri yumusatir
            xb = clpf(xb, fam['turbo_lp'] * (0.85 + 0.3 * heat), 2)
        xb = xb - xb.mean()
        L = fam['header'][b % len(fam['header'])]
        xb = ccomb(xb, 2 * L / C_GAS, fam['hdr_g'])
        if fam['bank_sat'] > 0:                               # bank icindeki basinc birikimi (esit olmayan aralik)
            s = np.std(xb) + 1e-9
            xb = csat(xb / s * fam['bank_sat'], 1.0) * s / fam['bank_sat']
        y += xb * (1.0 if b == 0 else 0.86)
    y /= np.std(y) + 1e-9
    if fam.get('burble'):
        # cross-plane: bank asimetrisi (burble) dusuk devirde baskin, yuksek devirde kolektor dalgalari
        # birbirine karisir ve atesleme frekansi one cikar -> simetrik yol ile karisim
        xs = _render(n, times, amps, w, sharp, w_sh)
        xs = ccomb(xs - xs.mean(), 2 * np.mean(fam['header']) / C_GAS, fam['hdr_g'])
        xs /= np.std(xs) + 1e-9
        a = fam['burble'] * (1.0 - 0.75 * min(1.0, heat))
        y = a * y + (1 - a) * xs
        y /= np.std(y) + 1e-9
    # susturucu ve kuyruk borusu
    acc = 0.5 * y
    for fc, q, g in fam['muffler']:
        acc = acc + cpeak(y, fc, q) * g * 1.4
    Lt, gt = fam['tail']
    acc = ccomb(acc, 2 * Lt / C_GAS, gt)
    acc /= np.std(acc) + 1e-9
    if fam['sub'] and mode != 'off':                          # govdeye gecen bank-cifti basinc dalgasi (V8 gogus vurusu)
        f_fire = ncyc / T * len(fam['fire'])                   # atesleme temel frekansi (V8: 4. cevrim harmonigi)
        acc += fam['sub'] * (1.0 - 0.4 * heat) * np.sin(2 * np.pi * f_fire * t) * (0.8 + 0.2 * np.sin(2 * np.pi * ncyc / T * t + 0.5))
    body = csat(acc, drive)

    # atesleme zarfi (emme, gren icin)
    imp = _render(n, times, amps, max(w, 0.0006), 0.0, w_sh)
    env = clpf(imp, min(400.0, rpm / 60 * len(fam['fire']) / 2 * 1.5), 1)
    env = np.clip(env / (np.max(env) + 1e-9), 0, 1)

    out = body / (np.std(body) + 1e-9)
    # emme ugultusu (gaz acikken baskin) / kapali gazda kelebek islik-hisirtisi
    if mode in ('on',) or lim:
        roar = cbpf(white(n, rng), 120, 3500, 2)
        roar = roar + 2.0 * cpeak(roar, fam['ind'][0] * (0.9 + 0.3 * heat), fam['ind'][1])
        roar *= 0.3 + 0.7 * env ** 1.3
        out += fam['intake'] * (0.6 + 0.6 * heat) * roar / (np.std(roar) + 1e-9) * 0.5
    else:
        th = cbpf(white(n, rng), 1400, 4200, 2) * (0.6 + 0.4 * env)
        out += 0.06 * th / (np.std(th) + 1e-9)
    if fam['hiss'] and (mode == 'on' or lim):    # kompresor hava hisirtisi (islik ayri katmanda)
        hs = cbpf(white(n, rng), 2500, 9000, 2) * (0.8 + 0.2 * smooth_noise(n, rng, 4.0))
        out += fam['hiss'] * (0.5 + heat) * hs / (np.std(hs) + 1e-9)
    if fam['rasp']:                                           # egzoz pruzu: atesleme ile kapili ust orta bant gren
        rp = cbpf(white(n, rng), 1200, 5500, 2) * env ** 2.5
        out += fam['rasp'] * (0.4 + 0.9 * heat) * (1.0 if mode != 'off' else 0.35) * rp / (np.std(rp) + 1e-9)
    # supap / enjektor tiki
    m = int(0.004 * SR)
    tpl = cbpf(white(m * 8, rng), 2500, 9000, 1)[:m] * np.exp(-t_of(m) / 0.0008)
    tk = _template_at(n, times + 0.0005, amp_pat, tpl)
    out += fam['tick'] * (1.3 if mode in ('idle', 'off') else 0.7) * tk / (np.std(tk) + 1e-9)

    # gaz kapali patlamalar (overrun crackle) ve devir kesici patlamalari
    pops = np.zeros(n)
    npop = fam['crackle'] if mode == 'off' else (fam['crackle'] + 3 if lim else 0)
    if npop:
        for k in range(npop):
            if lim:
                st = (k % nb + rng.uniform(0.05, 0.35)) / nb * T
            else:
                st = rng.uniform(0.08, 0.85) * T
            pops = wrap_mix(pops, pop_shot(rng, fam['pop_kind'], small=True), st, rng.uniform(0.4, 1.0))
        pops = pops / (np.max(np.abs(pops)) + 1e-9) * np.max(np.abs(out)) * (0.55 if lim else 0.75)
        out += pops
    rad = fam['radiate'] * (0.7 + 0.45 * heat) * (0.7 if mode == 'off' else 1.0)
    out = clpf(chpf(out, 38, 2), rad, 2)
    out = clpf(out, 15000, 4)                                 # ust bant temizligi
    return out / (np.std(out) + 1e-9), ncyc * 120.0 / T


# ------------------------------------------------------------------------------------------ tek seferlikler
def pop_shot(rng, kind='mid', small=False):
    """Egzoz patlamasi: yanmamis yakit susturucuda patlar. Catlak (genis bant) + govde (alcak geciren gurultu +
    dusen sinus) + boru rezonansi (tarak) + kisa dis mekan yansimasi."""
    p = dict(pop=(0.75, 140, 2600, 0.012, 1.0), mid=(1.0, 105, 2000, 0.016, 1.3), deep=(1.4, 72, 1300, 0.024, 1.8),
             crack=(0.6, 160, 3600, 0.009, 0.8))[kind]
    pipe, f0, cut, tau, size = p
    dur = 0.18 if small else 0.55
    n = int(dur * SR)
    t = t_of(n)
    crack = nz(n, rng, 900, 12000, 0.0025 * size, 0.0001) * 1.2
    body = lpf(white(n, rng), cut, 2) * np.exp(-t / tau) * 1.4
    thump = sine_fall(n, f0 * 1.8, f0, 0.012, tau * 2.2, 0.0008) * 1.1
    x = crack + body + thump
    x = signal.lfilter([1.0], np.r_[1.0, np.zeros(max(1, int(2 * pipe / C_GAS * SR)) - 1), 0.45], x)   # boru (acik uc)
    x = soft_clip(x / (np.max(np.abs(x)) + 1e-9), 1.8)
    if not small:
        x = reverb(x, make_ir(rng, 0.45, 0.4, 0.0, 4500, ((0.032, 0.3), (0.071, 0.18))), 0.18)[:n]
    return fade_edges(x, 0.0, 0.03)


def turbo_spool(rng, f0=2400.0, twin=False, dur=2.0):
    """Turbo islik dongusu: kompresor kanat gecis tonu + harmonikleri, mil titresimi (yavas FM), etrafinda bant
    gurultusu. Tum frekanslar tam sayida periyot: dongu sureklidir. Oyun pitch'i 0.6..1.5 arasi surer."""
    n = int(dur * SR)
    t = t_of(n)
    q = lambda f: round(f * dur) / dur
    x = np.zeros(n)
    voices = [(f0, 1.0)] + ([(f0 * 1.031, 0.7)] if twin else [])
    for i, (fv, g) in enumerate(voices):
        fv = q(fv)
        fm = 1.0 + 0.0025 * np.sin(2 * np.pi * q(5.0 + i) * t + i) + 0.0012 * smooth_noise(n, rng, 6.0)
        ph = 2 * np.pi * np.cumsum(fv * fm) / SR
        # tam faz kapanisi: toplam fazi en yakin tam devire olcekle
        cyc = ph[-1] / (2 * np.pi)
        ph *= round(cyc) / cyc
        x += g * (np.sin(ph) + 0.22 * np.sin(2 * ph + 0.6) + 0.06 * np.sin(3 * ph + 1.1))
    air = cbpf(white(n, rng), f0 * 0.6, min(f0 * 2.8, 16000), 2) * (0.8 + 0.2 * smooth_noise(n, rng, 8.0))
    hiss = cbpf(white(n, rng), 3000, 12000, 2)
    y = x / np.std(x) * 0.6 + air / np.std(air) * 0.35 + hiss / np.std(hiss) * 0.12
    return clpf(chpf(y, 300, 2), 14000, 2)


def blowoff(rng, kind=0, f_res=1800.0):
    """Blow-off valfi: basincli havanin bosalmasi. kind 0 temiz 'psssh', 1 kompresor carpinti (flutter), 2 kisa."""
    dur = (0.75, 0.9, 0.45)[kind]
    n = int(dur * SR)
    t = t_of(n)
    w = white(n, rng)
    env = np.clip(t / 0.006, 0, 1) * np.exp(-t / (dur * 0.33))
    press = np.exp(-t / (dur * 0.4))                           # basinc duserken rezonans asagi kayar
    y = bpf(w, 900, 11000, 2) * 0.6
    # zamanla degisen rezonans: kisa bloklarda tepe filtresi
    blk = 512
    res = np.zeros(n)
    for s in range(0, n, blk):
        fc = f_res * (0.55 + 0.45 * press[s])
        b, a = signal.iirpeak(fc / (SR / 2), 4.0)
        seg = w[max(0, s - 2048):s + blk]
        res[s:s + blk] = signal.lfilter(b, a, seg)[-min(blk, n - s):]
    y = y + res * 1.8
    if kind == 1:                                              # kompresor dalgalanmasi: 18-24 Hz pir pir
        fl = 0.45 + 0.55 * (0.5 + 0.5 * np.sign(np.sin(2 * np.pi * np.cumsum(24 - 8 * t / dur) / SR)))
        fl = lpf(fl, 140, 1)
        y *= np.where(t < 0.08, 1.0, fl)
        y += lpf(white(n, rng), 300, 2) * fl * 0.5 * np.exp(-t / 0.3)
    y *= env
    click = nz(n, rng, 2000, 9000, 0.0015) * 0.8               # valf pistonu tik
    y = y + click
    y = reverb(y, make_ir(rng, 0.25, 0.3, 0.0, 6000, ((0.009, 0.3),)), 0.12)[:n]
    y = lpf(y, 10500, 4)
    return fade_edges(y, 0.0005, 0.08)


def tire_screech_loop(rng, dur=2.0):
    """Surekli lastik kaymasi: yapis-kay (stick-slip) rezonansi (1.3-2.4 kHz, modulasyonlu) + kaucuk surtunme gurultusu.
    Dairesel: tum frekans izleri ve gurultu dongude kapanir."""
    n = int(dur * SR)
    t = t_of(n)
    f0 = 1650 + 230 * smooth_noise(n, rng, 1.5) + 80 * smooth_noise(n, rng, 9.0)
    ph = 2 * np.pi * np.cumsum(f0) / SR
    ph *= round(ph[-1] / (2 * np.pi)) / (ph[-1] / (2 * np.pi))
    sq = np.sin(ph) + 0.5 * np.sin(2 * ph + 0.7) + 0.22 * np.sin(3 * ph + 1.5)
    sq *= np.clip(0.7 + 0.18 * smooth_noise(n, rng, 12), 0.25, 1.5)
    scrub = cbpf(white(n, rng), 600, 7000, 2) * np.clip(0.7 + 0.3 * smooth_noise(n, rng, 8), 0.2, 1.6)
    rumble = clpf(white(n, rng), 280, 2)
    y = sq / np.std(sq) * 1.2 + scrub / np.std(scrub) * 0.5 + rumble / np.std(rumble) * 0.25
    return clpf(chpf(y, 120, 2), 10000, 2)
