# Istanbul Sokak Yarislari - DragPhysicsCore.cs birebir Python portu.
# Kaynak: Assets/_Project/Scripts/SharedPhysics/DragPhysicsCore.cs (satir numaralari yorumlarda "L###").
# Not: C# float (32 bit) yerine Python double kullanilir; fark ~1e-6 duzeyindedir (kalibrasyon hedefleri
# 0.08 sn toleransla dogrulanir, bkz. validate_port.py).
import math
import copy

FIXED_DT = 0.02          # L115
AIR = 1.2                # L116
G = 9.81                 # L117
TWO_PI = 6.2831855       # L118

# Enum degerleri (L21-L25)
SQ_NONE, SQ_EARLY, SQ_GOOD, SQ_PERFECT, SQ_LATE = 0, 1, 2, 3, 4
LQ_NONE, LQ_BOG, LQ_GOOD, LQ_PERFECT, LQ_SPIN = 0, 1, 2, 3, 4
STAGING, RACING, FINISHED = 0, 1, 2
RWD, FWD, AWD = 0, 1, 2

# Cekirdek varyanti: "before" = mevcut C# (degisiklik oncesi), "after" = bu calismada uygulanan surum.
# Yalnizca degisen cekirdek davranislari burada anahtarlanir; spec alanlari DragCarSpec uzerinden gelir.
VARIANT = {"name": "before"}
AFTER = [False]


def set_variant(name):
    VARIANT["name"] = name
    AFTER[0] = (name == "after")


class DragCarSpec:
    """L36-L111 DragCarSpec varsayilanlari."""

    def __init__(self):
        self.MassKg = 1450.0
        self.WheelRadiusM = 0.355
        self.DrivetrainEfficiency = 0.90
        self.CdA = 0.62
        self.ClA = 0.25
        self.RollingResistance = 0.015
        self.TireFriction = 1.95
        self.TireKineticRatio = 0.86
        self.Drive = RWD
        self.RearWeightShare = 0.55
        self.CgHeightM = 0.48
        self.WheelbaseM = 2.70
        self.IdleRpm = 1000.0
        self.RedlineRpm = 8200.0
        self.RpmPoints = [1000.0, 2500.0, 4000.0, 5500.0, 6500.0, 7500.0, 8200.0]
        self.TorqueNm = [760.0, 1140.0, 1650.0, 1730.0, 1670.0, 1440.0, 760.0]
        self.GearRatios = [3.15, 2.20, 1.62, 1.25, 1.00, 0.82]
        self.FinalDrive = 3.55
        self.TorqueScale = 1.0
        self.TurboBoostMax = 0.0
        self.TurboSpoolSec = 0.55
        self.TurboOnsetRpm = 2600.0
        self.LimiterCutSec = 0.07
        self.Cylinders = 8
        # Vites penceresi (L68-L75)
        self.ShiftPerfectMin = 0.86
        self.ShiftPerfectMax = 0.92
        self.ShiftGoodMin = 0.78
        self.ShiftGoodMax = 0.97
        self.ShiftTimeSec = 0.12
        self.PerfectShiftMult = 1.10
        self.BadShiftMult = 0.80
        self.ShiftBonusSec = 1.0
        # Kalkis (L78-L92)
        self.StageMaxFraction = 0.95
        self.StageRpmRisePerSec = 5000.0
        self.StageRpmFallPerSec = 3000.0
        self.LaunchPerfectMin = 0.68
        self.LaunchPerfectMax = 0.78
        self.LaunchGoodMin = 0.58
        self.LaunchGoodMax = 0.86
        self.LaunchPerfectMult = 1.12
        self.LaunchWheelSpinMult = 0.85
        self.LaunchBogMult = 0.92
        self.LaunchBonusSec = 1.0
        self.ClutchSlipSpeedMs = 2.5
        self.StageGapM = 2.5
        self.AutoLaunchAfterGoSec = 0.5
        self.BrakeDecelMs2 = 7.5
        # Nitro (L95-L98)
        self.NitroForceN = 5200.0
        self.NitroDurationSec = 2.6
        self.NitroStartCharge = 0.5
        self.NitroChargePerPerfect = 0.25
        self.TrackLengthM = 400.0
        # --- "after" varyantinda eklenen alanlar (before'da kullanilmaz)
        self.SpinRpmFlare = 0.22        # before: sabit 0.22 (L299)
        self.ShiftGraceSec = 0.0        # vites penceresi zaman toleransi
        self.FalseStartRollM = 0.15     # CIK oncesi izin verilen yuvarlanma
        self.NitroRampSec = 0.0         # nitro giris/cikis yumusatma

    def clone(self):  # L103
        return copy.deepcopy(self)


def move_toward(cur, target, max_delta):  # L474
    if abs(target - cur) <= max_delta:
        return target
    return cur + math.copysign(1.0, target - cur) * max_delta


class DragSimulation:
    def __init__(self):
        self.s = None
        self.trace = None   # istenirse adim adim kayit

    # L209 Reset
    def reset(self, spec, grip):
        s = spec
        self.s = s
        # after: pist tutusunun etkisi yarilanir (islak pistte RWD/FWD ile AWD arasi fark 1.3 sn -> ~0.6 sn)
        self.grip = (1.0 - 0.5 * (1.0 - grip)) if AFTER[0] else grip
        self.phase = STAGING
        self.go = False
        self.go_clock = 0.0
        self.braking = False
        self.crossed = False
        self.cross_clock = 0.0
        self.stage_rpm = s.IdleRpm
        self.slip_rpm = 0.0
        self.shift_lock = 0.0
        self.shift_mult = 1.0
        self.shift_timer = 0.0
        self.launch_mult = 1.0
        self.launch_timer = 0.0
        self.nitro_charge = s.NitroStartCharge
        self.nitro_left = 0.0
        self.limiter_lock = 0.0
        self.prev_accel = 0.0
        self.spin = 0.0
        self.boost = 0.0
        self.since_launch = 0.0
        self.time = 0.0
        self.dist = 0.0
        self.v = 0.0
        self.accel = 0.0
        self.rpm = s.IdleRpm
        self.gear = 1
        self.slipping = False
        self.false_start = False
        self.reaction = 0.0
        self.launch_result = LQ_NONE
        self.last_shift = SQ_NONE
        self.shift_count = 0
        self.perfect_shifts = 0
        self.finish_time = 0.0
        self.trap_kmh = 0.0
        self.z100 = 0.0
        self.top_kmh = 0.0
        self.eval_rpm_n = 0.0   # (analiz) son vites aninda degerlendirilen devir
        self.shift_log = []     # (analiz) (zaman, vites, kalite, nrm)
        self._grace_gear = 0
        self._above_t = 0.0
        self._last_shown = 0.0
        self.launch_n = 0.0

    # Kisayol ozellikler (L141-L207)
    @property
    def rpm_n(self):
        return self.rpm / self.s.RedlineRpm

    @property
    def gear_count(self):
        return len(self.s.GearRatios)

    @property
    def shifting(self):
        return self.shift_lock > 0.0

    @property
    def nitro_active(self):
        return self.nitro_left > 0.0

    @property
    def on_limiter(self):
        return self.limiter_lock > 0.0

    # L230 SignalGo
    def signal_go(self):
        if self.go:
            return
        self.go = True
        self.go_clock = 0.0
        if self.crossed:
            self.reaction = -self.cross_clock
        if AFTER[0] and self.phase == RACING:
            # CIK'tan once kalkip frende bekleyen: kalkis bonusu ve debriyaj CIK'ta yeniden baslar
            self.reaction = -self.since_launch
            self.launch_timer = self.s.LaunchBonusSec
            self.since_launch = 0.0

    # L238 Step
    def step(self, throttle=False, left_pressed=False, left_held=False, shift_pressed=False):
        if self.s is None or self.phase == FINISHED:
            return
        if self.go:
            self.go_clock += FIXED_DT
        if self.phase == STAGING:
            self._staging(throttle, left_pressed)
        else:
            self._racing(left_pressed, left_held, shift_pressed)

    # L246 StepStaging
    def _staging(self, throttle, left_pressed):
        s = self.s
        if AFTER[0] and self.go:
            self.time += FIXED_DT   # after: sure CIK aninda baslar (tepki suresi sayilir)
        target = s.RedlineRpm * s.StageMaxFraction if throttle else s.IdleRpm
        rate = s.StageRpmRisePerSec if throttle else s.StageRpmFallPerSec
        self.stage_rpm = move_toward(self.stage_rpm, target, rate * FIXED_DT)
        self.rpm = self.stage_rpm
        bt = self._boost_target(self.stage_rpm) * 0.6 if throttle else 0.0
        self.boost = move_toward(self.boost, bt, (s.TurboBoostMax / max(0.05, s.TurboSpoolSec)) * FIXED_DT)
        if left_pressed:
            self._begin_launch(False)
            return
        if self.go and self.go_clock >= s.AutoLaunchAfterGoSec:
            self._begin_launch(True)

    # L260 BeginLaunch
    def _begin_launch(self, forced):
        s = self.s
        n = self.stage_rpm / s.RedlineRpm
        if forced:
            self.launch_result = LQ_BOG
            self.launch_mult = s.LaunchBogMult
        elif n > s.LaunchGoodMax:
            self.launch_result = LQ_SPIN
            self.launch_mult = s.LaunchWheelSpinMult
            self.spin = 1.0
        elif s.LaunchPerfectMin <= n <= s.LaunchPerfectMax:
            self.launch_result = LQ_PERFECT
            self.launch_mult = s.LaunchPerfectMult
            self._add_nitro(s.NitroChargePerPerfect)
        elif s.LaunchGoodMin <= n <= s.LaunchGoodMax:
            self.launch_result = LQ_GOOD
            self.launch_mult = 1.0
        else:
            self.launch_result = LQ_BOG
            self.launch_mult = s.LaunchBogMult
        self.launch_timer = s.LaunchBonusSec
        self.slip_rpm = self.stage_rpm
        if AFTER[0]:
            # after: asiri devirli kalkista debriyaj devri yesil bolge ustunde tutulmaz (vites seridi tetiklenmez)
            self.slip_rpm = min(self.stage_rpm, s.RedlineRpm * s.LaunchPerfectMax)
            self.reaction = self.go_clock if self.go else 0.0
        self.since_launch = 0.0
        self.launch_n = n
        self.phase = RACING

    # L279 BoostTarget
    def _boost_target(self, rpm):
        s = self.s
        if s.TurboBoostMax <= 0.0:
            return 0.0
        k = (rpm - s.TurboOnsetRpm) / 2200.0
        k = 0.0 if k < 0.0 else (1.0 if k > 1.0 else k)
        return s.TurboBoostMax * k

    # L287 StepRacing
    def _racing(self, left_pressed, left_held, shift_pressed):
        s = self.s
        dt = FIXED_DT
        ratio = s.GearRatios[self.gear - 1] * s.FinalDrive
        wheel_rpm = self.v / s.WheelRadiusM * 60.0 / TWO_PI
        rpm = wheel_rpm * ratio
        # L294-L298 kademeli debriyaj
        self.since_launch += dt
        hold = self.slip_rpm * max(0.0, 1.0 - self.since_launch / 1.2)
        if rpm < hold:
            rpm = hold
        if rpm < s.IdleRpm:
            rpm = s.IdleRpm
        if rpm > s.RedlineRpm:
            rpm = s.RedlineRpm
        flare = s.SpinRpmFlare if AFTER[0] else 0.22
        shown = rpm * (1.0 + flare * self.spin)   # L299
        self.rpm = s.RedlineRpm if shown > s.RedlineRpm else shown
        self.true_rpm = rpm

        # L303 vites yukseltme
        shown_n = self.rpm / s.RedlineRpm
        if AFTER[0]:
            if self.gear != self._grace_gear:
                self._grace_gear = self.gear
                self._above_t = 0.0
                self._last_shown = shown_n
        clutch_slip = AFTER[0] and wheel_rpm * ratio < hold   # after: debriyaj kayarken vites atilamaz
        if shift_pressed and self.gear < len(s.GearRatios) and self.shift_lock <= 0.0 and not clutch_slip:
            if AFTER[0]:
                nrm = shown_n
                q = self.evaluate_shift_graced(nrm, (shown_n - self._last_shown) / dt, self._above_t)
            else:
                nrm = rpm / s.RedlineRpm
                q = self.evaluate_shift(nrm)
            self.last_shift = q
            self.shift_count += 1
            self.gear += 1
            self.shift_lock = s.ShiftTimeSec
            self.shift_timer = s.ShiftBonusSec
            self.boost *= 0.80
            self.limiter_lock = 0.0
            if q == SQ_PERFECT:
                self.shift_mult = s.PerfectShiftMult
                self.perfect_shifts += 1
                self._add_nitro(s.NitroChargePerPerfect)
            elif q == SQ_GOOD:
                self.shift_mult = 1.0
            else:
                self.shift_mult = s.BadShiftMult
            ratio = s.GearRatios[self.gear - 1] * s.FinalDrive
            self.shift_log.append((self.time, self.gear - 1, q, nrm))
        if AFTER[0]:
            if shown_n > s.ShiftPerfectMax and self.shift_lock <= 0.0:
                self._above_t += dt
            elif shown_n <= s.ShiftPerfectMax:
                self._above_t = 0.0
            self._last_shown = shown_n

        # L329 nitro
        if self.go and left_pressed and self.nitro_charge >= 1.0 and self.nitro_left <= 0.0:
            self.nitro_left = s.NitroDurationSec
            self.nitro_charge = 0.0
            self.nitro_t = self.time

        # L336 turbo
        b_target = 0.0 if self.shift_lock > 0.0 else self._boost_target(rpm)
        spool = s.TurboBoostMax / max(0.05, s.TurboSpoolSec)
        self.boost = move_toward(self.boost, b_target, (spool if b_target > self.boost else spool * 2.5) * dt)

        # L341 devir kesici
        if self.limiter_lock <= 0.0 and rpm >= s.RedlineRpm - 1.0 and self.shift_lock <= 0.0 and self.gear < len(s.GearRatios) + 1:
            self.limiter_lock = s.LimiterCutSec

        drive = 0.0
        spinning = False
        if self.shift_lock > 0.0:                     # L350
            self.shift_lock -= dt
            self.spin = max(0.0, self.spin - dt * 2.2)
        elif self.limiter_lock > 0.0:                 # L355
            self.limiter_lock -= dt
            self.spin = max(0.0, self.spin - dt * 2.2)
        else:                                         # L360
            drive = self.torque(rpm) * s.TorqueScale * (1.0 + self.boost) * ratio * s.DrivetrainEfficiency / s.WheelRadiusM
            if self.shift_timer > 0.0:
                drive *= 1.0 + (self.shift_mult - 1.0) * min(1.0, self.shift_timer / s.ShiftBonusSec)
            launch_f = 1.0
            if self.launch_timer > 0.0:
                launch_f = 1.0 + (self.launch_mult - 1.0) * min(1.0, self.launch_timer / s.LaunchBonusSec)
            drive *= launch_f
            m = s.MassKg
            down = 0.5 * AIR * s.ClA * self.v * self.v
            transfer = m * self.prev_accel * s.CgHeightM / s.WheelbaseM
            if s.Drive == FWD:
                load = m * G * (1.0 - s.RearWeightShare) - transfer + down * 0.45
            elif s.Drive == AWD:
                load = m * G + down
            else:
                load = m * G * s.RearWeightShare + transfer + down * 0.55
            if load < m * G * 0.2:
                load = m * G * 0.2
            traction = s.TireFriction * self.grip * load * launch_f      # L380
            kinetic = traction * (s.TireKineticRatio + (1.0 - s.TireKineticRatio) * (1.0 - self.spin))
            if drive > traction:
                spinning = True
                self.spin = min(1.0, self.spin + dt * 3.5 * (drive / traction - 1.0 + 0.2))
                drive = kinetic
            else:
                self.spin = max(0.0, self.spin - dt * 2.2)
                if drive > kinetic and self.spin > 0.0:
                    drive = kinetic
        self.slipping = spinning or self.spin > 0.25
        if self.shift_timer > 0.0:
            self.shift_timer -= dt
        if self.launch_timer > 0.0:
            self.launch_timer -= dt
        if self.nitro_left > 0.0:                     # L397
            env = 1.0
            if AFTER[0] and s.NitroRampSec > 0.0:
                env = min(1.0, (s.NitroDurationSec - self.nitro_left + dt) / s.NitroRampSec, self.nitro_left / s.NitroRampSec)
            drive += s.NitroForceN * env
            self.nitro_left -= dt
            if self.nitro_left < 0.0:
                self.nitro_left = 0.0

        self.braking = (not self.go) and left_held    # L405
        if self.braking:
            drive = -s.BrakeDecelMs2 * s.MassKg

        resist = 0.5 * AIR * s.CdA * self.v * self.v + s.RollingResistance * s.MassKg * G   # L408
        if self.v <= 0.0 and drive < resist:
            resist = max(0.0, drive)
        accel = (drive - resist) / s.MassKg
        new_v = self.v + accel * dt
        if new_v < 0.0:
            new_v = 0.0
            accel = -self.v / dt
        self.accel = accel
        self.prev_accel = accel if accel > 0.0 else 0.0
        prev_kmh = self.v * 3.6
        self.v = new_v
        stp = self.v * dt
        self.dist += stp
        if self.v * 3.6 > self.top_kmh:
            self.top_kmh = self.v * 3.6

        if not self.crossed and self.dist >= s.StageGapM:   # L422
            self.crossed = True
            if self.go:
                self.reaction = self.go_clock
            else:
                self.false_start = True
        if AFTER[0] and not self.go and self.dist > s.FalseStartRollM:
            self.false_start = True   # after: CIK'tan once yuvarlanma = hatali kalkis
        if self.crossed and not self.go:
            self.cross_clock += dt
        if self.go or (self.crossed and not AFTER[0]):
            self.time += dt
        kmh = self.v * 3.6
        if self.z100 <= 0.0 and prev_kmh < 100.0 and kmh >= 100.0 and self.time > 0.0:
            f = (100.0 - prev_kmh) / max(1e-4, kmh - prev_kmh)
            self.z100 = self.time - dt + f * dt

        finish_at = s.StageGapM + s.TrackLengthM          # L437
        if self.dist >= finish_at:
            frac = (self.dist - finish_at) / stp if stp > 1e-6 else 0.0
            self.finish_time = self.time - frac * dt
            self.trap_kmh = self.v * 3.6
            self.phase = FINISHED
        if self.trace is not None:
            self.trace.append((self.time, self.dist, self.v, accel, self.gear, rpm, self.spin, self.nitro_left > 0, self.shift_lock > 0, self.launch_timer))

    def evaluate_shift_graced(self, n, rate, above_t):
        """after: gosterge devriyle degerlendirme + zaman toleransi (ShiftGraceSec)."""
        s = self.s
        g_ = s.ShiftGraceSec
        q = self.evaluate_shift(n)
        if q == SQ_PERFECT:
            return q
        if n < s.ShiftPerfectMin and rate > 0.0 and n + rate * g_ >= s.ShiftPerfectMin:
            return SQ_PERFECT
        if n > s.ShiftPerfectMax and above_t <= g_:
            return SQ_PERFECT
        if q == SQ_EARLY and rate > 0.0 and n + rate * g_ >= s.ShiftGoodMin:
            return SQ_GOOD
        return q

    # L447
    def evaluate_shift(self, n):
        s = self.s
        if s.ShiftPerfectMin <= n <= s.ShiftPerfectMax:
            return SQ_PERFECT
        if s.ShiftGoodMin <= n <= s.ShiftGoodMax:
            return SQ_GOOD
        return SQ_EARLY if n < s.ShiftGoodMin else SQ_LATE

    # L454
    def torque(self, rpm):
        p = self.s.RpmPoints
        t = self.s.TorqueNm
        n = len(p)
        if rpm <= p[0]:
            return t[0]
        if rpm >= p[n - 1]:
            return t[n - 1]
        for i in range(1, n):
            if rpm <= p[i]:
                k = (rpm - p[i - 1]) / (p[i] - p[i - 1])
                return t[i - 1] + (t[i] - t[i - 1]) * k
        return t[n - 1]

    def _add_nitro(self, a):  # L472
        self.nitro_charge = min(1.0, self.nitro_charge + a)


def perfect_run_time(spec, grip, max_sec=40.0, sim_out=None):
    """L485 ReferenceDriver.PerfectRunTime."""
    sim = DragSimulation()
    sim.reset(spec, grip)
    launch_n = (spec.LaunchPerfectMin + spec.LaunchPerfectMax) * 0.5
    shift_n = (spec.ShiftPerfectMin + spec.ShiftPerfectMax) * 0.5
    t = 0.0
    launched = False
    guard = int(max_sec / FIXED_DT) + 400
    for _ in range(guard):
        if sim.phase == FINISHED:
            break
        thr = lp = sp = False
        if sim.phase == STAGING:
            thr = sim.rpm_n < launch_n
            if t >= 3.0 and not sim.go:
                sim.signal_go()
            if sim.go and not launched and spec.LaunchPerfectMin <= sim.rpm_n <= spec.LaunchPerfectMax:
                lp = True
                launched = True
        else:
            thr = True
            if not sim.shifting and sim.rpm_n >= shift_n and sim.gear < sim.gear_count:
                sp = True
            if sim.nitro_charge >= 1.0 and not sim.nitro_active:
                lp = True
        sim.step(thr, lp, False, sp)
        t += FIXED_DT
    if sim_out is not None:
        sim_out.append(sim)
    return sim.finish_time if sim.phase == FINISHED else 999.0
