# Port dogrulamasi:
#  1) NetRandom bilinen .NET degerleri
#  2) Elle hesaplanan ilk iki yaris adimi (kivilcim_88 stok, kusursuz kalkis) - formul formul
#  3) SelfTests.cs L22-L30: tum araclar stok/maks kusursuz surede katalog hedefine < 0.08 sn
#  4) SelfTests.cs L35-L76: hatali kalkis / fren / zorunlu kalkis / nitro kurallari
#  5) UpgradeMath: B Lv2 maliyeti 16600, stok/maks PR
import math
import sys
import drag_core as dc
import isr_game as g
from netrandom import NetRandom

variant = sys.argv[1] if len(sys.argv) > 1 else "before"
if variant == "after":
    import tuning_after  # noqa: F401  (after varyantini kaydeder)
g.set_variant(variant)
ok = fail = 0


def check(cond, msg):
    global ok, fail
    if cond:
        ok += 1
    else:
        fail += 1
        print("FAIL:", msg)


check(NetRandom(0).next() == 1559595546, "NetRandom(0)")
check(NetRandom(42).next() == 1434747710, "NetRandom(42)")

# ---- 2) elle adim hesabi
spec = g.build_for_progress(g.car("kivilcim_88"), 0.0).clone()
s = spec
sim = dc.DragSimulation()
sim.reset(s, 1.0)
# staging: stage_rpm'i 0.73*redline'a getirmek icin dogrudan ata (StepStaging davranisi ayrica test edilir)
sim.stage_rpm = 0.73 * s.RedlineRpm
sim.signal_go()
sim.step(False, True)            # kalkis adimi (go_clock=dc.FIXED_DT, BeginLaunch)
check(sim.launch_result == dc.LQ_PERFECT, "kalkis kusursuz olmali")
check(abs(sim.nitro_charge - 0.75) < 1e-9, "nitro 0.5+0.25")
# Ilk yaris adimi, elle:
slip = 0.73 * s.RedlineRpm - s.StageRpmFallPerSec * dc.FIXED_DT   # kalkis adiminda gaz yok: StepStaging devri 30 rpm dusurur (L250)
rpm0 = max(slip * (1 - dc.FIXED_DT / 1.2), s.IdleRpm)     # tekerlek devri 0, debriyaj tutar (L295)
ratio = s.GearRatios[0] * s.FinalDrive
tq = None
p, t = s.RpmPoints, s.TorqueNm
for i in range(1, 7):
    if rpm0 <= p[i]:
        tq = t[i - 1] + (t[i] - t[i - 1]) * (rpm0 - p[i - 1]) / (p[i] - p[i - 1])
        break
# turbo: staging'de throttle yoktu -> boost 0; bu adimda hedef BoostTarget(rpm0), dolum hizi max/spool
bt = s.TurboBoostMax * min(1, max(0, (rpm0 - s.TurboOnsetRpm) / 2200.0))
boost = min(bt, s.TurboBoostMax / 0.55 * dc.FIXED_DT)
drive = tq * s.TorqueScale * (1 + boost) * ratio * 0.90 / 0.355
launch_f = 1 + (s.LaunchPerfectMult - 1) * 1.0
drive *= launch_f
m = s.MassKg
load = m * 9.81 * s.RearWeightShare + 0 + 0            # RWD, prev_accel 0, v 0
traction = s.TireFriction * 1.0 * load * launch_f
spin = 0.0
kinetic = traction * (s.TireKineticRatio + (1 - s.TireKineticRatio) * (1 - spin))
if drive > traction:
    spin = min(1.0, dc.FIXED_DT * 3.5 * (drive / traction - 1 + 0.2))
    drive = kinetic
resist = s.RollingResistance * m * 9.81
a1 = (drive - resist) / m
v1 = a1 * dc.FIXED_DT
sim.step(True)
print("adim1 elle: rpm=%.2f tq=%.2f drive=%.1f trac=%.1f a=%.4f v=%.5f | sim: a=%.4f v=%.5f spin=%.4f" % (rpm0, tq, drive, traction, a1, v1, sim.accel, sim.v, sim.spin))
check(abs(sim.accel - a1) < 1e-9 and abs(sim.v - v1) < 1e-12, "adim1 ivme/hiz")
check(abs(sim.spin - spin) < 1e-12, "adim1 patinaj")
# Adim 2: yuk transferi prev_accel ile
v = v1
rpm_w = v / 0.355 * 60 / 6.2831855 * ratio
rpm2 = max(rpm_w, slip * (1 - 2 * dc.FIXED_DT / 1.2), s.IdleRpm)
for i in range(1, 7):
    if rpm2 <= p[i]:
        tq2 = t[i - 1] + (t[i] - t[i - 1]) * (rpm2 - p[i - 1]) / (p[i] - p[i - 1])
        break
bt2 = s.TurboBoostMax * min(1, max(0, (rpm2 - s.TurboOnsetRpm) / 2200.0))
boost2 = min(bt2, boost + s.TurboBoostMax / 0.55 * dc.FIXED_DT)
lt = s.LaunchBonusSec - dc.FIXED_DT
launch_f2 = 1 + (s.LaunchPerfectMult - 1) * min(1, lt / s.LaunchBonusSec)
drive2 = tq2 * s.TorqueScale * (1 + boost2) * ratio * 0.90 / 0.355 * launch_f2
down = 0.5 * 1.2 * s.ClA * v * v
load2 = m * 9.81 * s.RearWeightShare + m * max(a1, 0) * s.CgHeightM / s.WheelbaseM + down * 0.55
trac2 = s.TireFriction * load2 * launch_f2
kin2 = trac2 * (s.TireKineticRatio + (1 - s.TireKineticRatio) * (1 - spin))
if drive2 > trac2:
    spin = min(1.0, spin + dc.FIXED_DT * 3.5 * (drive2 / trac2 - 1 + 0.2))
    drive2 = kin2
else:
    spin = max(0.0, spin - dc.FIXED_DT * 2.2)
    if drive2 > kin2 and spin > 0:
        drive2 = kin2
a2 = (drive2 - (0.5 * 1.2 * s.CdA * v * v + s.RollingResistance * m * 9.81)) / m
sim.step(True)
print("adim2 elle: a=%.5f | sim a=%.5f" % (a2, sim.accel))
check(abs(sim.accel - a2) < 1e-9, "adim2 ivme")

# ---- 3) kalibrasyon (SelfTests L22-L30)
print("\n%-12s %7s %7s %7s %7s" % ("arac", "stokH", "stok", "maksH", "maks"))
for c in g.catalog():
    t0 = dc.perfect_run_time(g.build_for_progress(c, 0.0), 1.0)
    t1 = dc.perfect_run_time(g.build_for_progress(c, 1.0), 1.0)
    print("%-12s %7.2f %7.3f %7.2f %7.3f" % (c.Id, c.StockSec, t0, c.MaxSec, t1))
    check(abs(t0 - c.StockSec) < 0.08, c.Id + " stok")
    check(abs(t1 - c.MaxSec) < 0.08, c.Id + " maks")

# ---- 4) kurallar (SelfTests L35-L76)
spec = g.build_for_progress(g.car("kivilcim_88"), 0.0)
sim = dc.DragSimulation(); sim.reset(spec, 1.0); launched = False
for i in range(400):
    if sim.phase == dc.FINISHED:
        break
    tt = i * dc.FIXED_DT
    lp = False
    if not launched and tt >= 2.0:
        lp = True; launched = True
    if tt >= 3.0 and not sim.go:
        sim.signal_go()
    sim.step(True, lp)
check(sim.false_start, "erken kalkis hatali")
sim = dc.DragSimulation(); sim.reset(spec, 1.0); launched = False
for i in range(400):
    if sim.phase == dc.FINISHED:
        break
    tt = i * dc.FIXED_DT
    lp = held = False
    if not launched and tt >= 2.6:
        lp = True; launched = True
    if launched and not sim.go and (sim.dist > 1.6 or variant == "after"):
        held = True   # after: CIK'tan once yuvarlanma hatali kalkis; frene hemen basilir
    if tt >= 3.0 and not sim.go:
        sim.signal_go()
    sim.step(True, lp, held)
check(not sim.false_start, "frenle bekleyen")
sim = dc.DragSimulation(); sim.reset(spec, 1.0); sim.signal_go()
for i in range(100):
    sim.step()
check(sim.phase == dc.RACING and sim.launch_result == dc.LQ_BOG, "zorunlu kalkis")
sim = dc.DragSimulation(); sim.reset(spec, 1.0)
for i in range(11):
    sim.step(False, True)
check(not sim.nitro_active, "nitro once yok")

# ---- 5) UpgradeMath
if variant == "before":
    check(g.level_cost(g.B, 2) == 16600, "B Lv2 16600")
for c in g.catalog():
    check(g.pr_of(c, [1] * 8, [0] * 8) == c.StockPR, c.Id + " stokPR")
    check(g.pr_of(c, [10] * 8, [3] * 8) == c.MaxPR, c.Id + " maksPR")
g.save_disk()
print("\nDOGRULAMA (%s): %d gecti, %d kaldi" % (variant, ok, fail))
