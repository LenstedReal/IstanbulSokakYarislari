# Insan oyuncu modelleri ve yaris kosucusu.
# Girdi modeli (RaceController.StepAll L319-L338, HoldButton UIKit.cs L210):
#   - Sag buton basili = gaz (yalnizca kalkis oncesi devir); sag buton yeni basis = vites (yaris sirasinda)
#   - Sol buton: kalkis (staging) / fren (kalkis..CIK) / nitro (CIK sonrasi)
# Insan zamanlamasi: gosterge ibresi (sim.rpm = patinajla sisirilmis "gorunen" devir, ScreenRace L251)
# izlenir; hedef devre varis ani tahmin edilir, basis ani = varis + N(bias, sd) hatasi.
# Kalkis devri: gecikmeli algiyla ac-kapa (bang-bang) gaz kontrolu -> devir hedef etrafinda salinir.
import math
import random
import drag_core as dc

GO_AT = 4.2  # RaceController.cs L22

PROFILES = {
    #            tepki ort/sd    algi gecikmesi  vites hata sd / bias   nitro gecikme   devir baslangici
    "perfect": dict(rt=0.17, rt_sd=0.02, delay=0.04, shift_sd=0.025, shift_bias=0.0, nitro=0.25, hyst=0.015),
    "good":    dict(rt=0.22, rt_sd=0.04, delay=0.08, shift_sd=0.060, shift_bias=0.015, nitro=0.5, hyst=0.02),
    "average": dict(rt=0.28, rt_sd=0.06, delay=0.12, shift_sd=0.100, shift_bias=0.035, nitro=0.9, hyst=0.025),
    "bad":     dict(rt=0.36, rt_sd=0.09, delay=0.18, shift_sd=0.150, shift_bias=0.06, nitro=1.5, hyst=0.03),
}


class HumanDriver:
    def __init__(self, profile, rng, anticipate=None, aim_shift=None, aim_launch=None):
        self.p = PROFILES[profile] if isinstance(profile, str) else profile
        self.rng = rng
        self.t = 0.0
        self.go_t = None
        self.rt = max(0.10, rng.gauss(self.p["rt"], self.p["rt_sd"]))
        self.anticipate = anticipate      # saniye: CIK'tan bu kadar once kalkis (istismar testi)
        self.hist = []                    # (t, rpm_n gorunen)
        self.thr = False
        self.launched = False
        self.aim_shift = aim_shift
        self.aim_launch = aim_launch
        self.err = None
        self.cross_t = None
        self.nitro_wait = None
        self.last_gear = 1

    def _perceived(self, delay):
        target = self.t - delay
        v = None
        for (tt, r) in reversed(self.hist):
            if tt <= target:
                v = r
                break
        return v if v is not None else (self.hist[0][1] if self.hist else 0.0)

    def step(self, sim):
        s = sim.s
        self.t += dc.FIXED_DT
        if sim.go and self.go_t is None:
            self.go_t = self.t
        self.hist.append((self.t, sim.rpm_n))
        if len(self.hist) > 40:
            self.hist.pop(0)
        thr = lp = held = sp = False
        if sim.phase == dc.STAGING:
            aim = self.aim_launch if self.aim_launch is not None else (s.LaunchPerfectMin + s.LaunchPerfectMax) * 0.5
            if self.t > 1.5:   # "3" gorununce devri hazirla
                per = self._perceived(self.p["delay"])
                h = self.p["hyst"]
                if per < aim - h:
                    self.thr = True
                elif per > aim + h:
                    self.thr = False
            thr = self.thr
            if not self.launched:
                if self.anticipate is not None and self.t >= GO_AT - self.anticipate:
                    lp = True
                    self.launched = True
                elif self.go_t is not None and self.t - self.go_t >= self.rt:
                    lp = True
                    self.launched = True
        else:
            thr = True
            # istismar profili: CIK'tan once cizgiye yaklasinca frenle bekle
            if self.anticipate is not None and not sim.go and sim.dist > s.StageGapM - 0.6:
                held = True
            if sim.gear != self.last_gear:
                self.last_gear = sim.gear
                self.err = None
                self.cross_t = None
            if not sim.shifting and sim.gear < sim.gear_count:
                aim = self.aim_shift if self.aim_shift is not None else (s.ShiftPerfectMin + s.ShiftPerfectMax) * 0.5
                if self.err is None:
                    self.err = self.rng.gauss(self.p["shift_bias"], self.p["shift_sd"])
                r = sim.rpm_n
                rate = 0.0
                if len(self.hist) >= 2:
                    rate = (self.hist[-1][1] - self.hist[-2][1]) / dc.FIXED_DT
                if r >= aim and self.cross_t is None:
                    # gecis ani (dogrusal ara degerleme)
                    prev = self.hist[-2][1] if len(self.hist) >= 2 else r
                    f = (aim - prev) / (r - prev) if r > prev else 1.0
                    self.cross_t = self.t - dc.FIXED_DT + f * dc.FIXED_DT
                if self.cross_t is not None:
                    t_cross = self.cross_t
                elif rate > 0.05:
                    t_cross = self.t + (aim - r) / rate
                else:
                    t_cross = 1e9
                if self.t >= t_cross + self.err:
                    sp = True
            if sim.nitro_charge >= 1.0 and not sim.nitro_active and sim.go:
                if self.nitro_wait is None:
                    self.nitro_wait = self.t + self.rng.uniform(0.1, self.p["nitro"])
                if self.t >= self.nitro_wait:
                    lp = True
                    self.nitro_wait = None
        return thr, lp, held, sp


class PerfectBot:
    """ReferenceDriver mantigi (DragPhysicsCore.cs L485): CIK aninda kalkis, orta noktada vites."""

    def __init__(self):
        self.launched = False

    def step(self, sim):
        s = sim.s
        ln = (s.LaunchPerfectMin + s.LaunchPerfectMax) * 0.5
        sn = (s.ShiftPerfectMin + s.ShiftPerfectMax) * 0.5
        if sim.phase == dc.STAGING:
            lp = False
            if sim.go and not self.launched and s.LaunchPerfectMin <= sim.rpm_n <= s.LaunchPerfectMax:
                lp = True
                self.launched = True
            return sim.rpm_n < ln, lp, False, False
        sp = (not sim.shifting) and sim.rpm_n >= sn and sim.gear < sim.gear_count
        lp = sim.nitro_charge >= 1.0 and not sim.nitro_active
        return True, lp, False, sp


def run_race(entries, grip, distance, max_sec=60.0, trace=False, go_at=GO_AT):
    """entries: [(spec, driver)] -> sims listesi. RaceController.RaceCo L271-L304 sirasi:
    Clock >= GoAt -> tum araclara SignalGo, sonra sabit adim."""
    sims = []
    for spec, drv in entries:
        sp = spec.clone()
        sp.TrackLengthM = distance
        sim = dc.DragSimulation()
        sim.reset(sp, grip)
        if trace:
            sim.trace = []
        sims.append(sim)
    n = int((go_at + max_sec) / dc.FIXED_DT)
    for i in range(n):
        clock = (i + 1) * dc.FIXED_DT
        if clock >= go_at - 1e-9:
            for sim in sims:
                sim.signal_go()
        done = True
        for sim, (spec, drv) in zip(sims, entries):
            if sim.phase == dc.FINISHED:
                continue
            done = False
            thr, lp, held, sp = drv.step(sim)
            sim.step(thr, lp, held, sp)
        if done:
            break
    return sims


def result_time(sim, distance):
    """RaceController.BuildResult L428-L439."""
    if sim.false_start:
        return 999.0
    if sim.phase == dc.FINISHED:
        return sim.finish_time
    remain = distance + sim.s.StageGapM - sim.dist
    return sim.time + remain / max(5.0, sim.v)
