# Istanbul Sokak Yarislari - ekonomi/katalog/ayar/yapay zeka portu.
# Kaynaklar:
#   Economy/VehicleCatalog.cs, Economy/CarTuning.cs, Economy/UpgradeMath.cs, Economy/Rewards.cs,
#   Economy/Career.cs, Economy/PlayerProfile.cs (Ledger), Game/Race/RaceTypes.cs (AIDriver),
#   Game/Race/RaceController.cs (MatchRival/AiEntry/Apply), Game/Core/GameFlow.cs, Game/Core/Prog.cs
import json
import math
import os
import drag_core as dc
from netrandom import NetRandom

HERE = os.path.dirname(os.path.abspath(__file__))
B, A, S = 0, 1, 2
CLS_NAME = {B: "B", A: "A", S: "S"}
CASH, GOLD, EVENT = 0, 1, 2

# ---------------------------------------------------------------- varyant tablolari
# VehicleCatalog.cs L30-L44 (degisiklik oncesi)
CATALOG_BEFORE = [
    # id, name, cls, stockPR, maxPR, stockSec, maxSec, currency, price
    ("alaz_x1", "ALAZ X1", S, 860, 995, 10.14, 8.87, EVENT, 2400000),
    ("kuzgun_s9", "KUZGUN S9", S, 875, 1015, 9.96, 8.78, CASH, 2850000),
    ("poyraz_zr", "POYRAZ ZR", S, 900, 1050, 9.78, 8.60, GOLD, 3200),
    ("safak_v10", "SAFAK V10", A, 785, 915, 10.86, 9.69, GOLD, 1400),
    ("tufan_k8", "TUFAN K8", A, 725, 860, 11.32, 10.23, CASH, 950000),
    ("pars_400", "KARAKURT 400", A, 745, 880, 11.14, 9.96, CASH, 1150000),
    ("ayaz_gt", "AYAZ GT", A, 760, 895, 11.05, 10.27, CASH, 1350000),
    ("kivilcim_88", "KIVILCIM 88", B, 460, 615, 13.40, 11.86, CASH, 85000),
    ("yildirim_hb", "YILDIRIM HB", B, 520, 675, 12.86, 12.17, CASH, 240000),
    ("doruk_20t", "SERAP T", B, 555, 710, 12.58, 12.25, CASH, 340000),
    ("zumrut_r", "ZUMRUT R", B, 585, 735, 12.40, 10.95, CASH, 450000),
    ("koray_v8", "KORAY V8", A, 710, 845, 11.50, 10.33, CASH, 820000),
    ("yanki_q", "KARAYEL Q", B, 605, 755, 12.22, 10.77, CASH, 540000),
    ("ruzgar_s", "LODOS R", A, 770, 905, 10.95, 10.23, CASH, 1480000),
    ("bozkurt_x", "BOZKURT X", B, 625, 775, 12.04, 10.59, CASH, 620000),
    ("ada_rs", "ADA RS", B, 545, 695, 12.72, 11.51, CASH, 305000),
    ("sarnic_16", "SARNIÇ 16", B, 490, 645, 13.16, 11.91, CASH, 154000),
    ("kordon_6", "KORDON 6", A, 725, 865, 11.27, 10.14, CASH, 955000),
    ("volkan_8", "VOLKAN 8", A, 798, 928, 10.68, 9.63, CASH, 1660000),
    ("simsek_r", "ŞİMŞEK R", S, 890, 1020, 9.94, 8.89, CASH, 3110000),
    ("yakamoz_gt", "YAKAMOZ GT", S, 845, 980, 10.3, 9.21, CASH, 2230000),
]

# Career.cs L22-L36
CAREER_BEFORE = [
    ("Cirak Emre", "kivilcim_88", 0.00, 0.35, 20000, 0, -1),
    ("Simitci Kaan", "yildirim_hb", 0.10, 0.45, 30000, 5, -1),
    ("Marco Rossi", "doruk_20t", 0.20, 0.50, 42000, 5, -1),
    ("Viktor Hayalet", "zumrut_r", 0.35, 0.55, 55000, 10, -1),
    ("Uskudar Golgesi", "yanki_q", 0.55, 0.60, 70000, 15, 4),
    ("Beykoz Kurdu", "bozkurt_x", 0.70, 0.62, 90000, 15, -1),
    ("Demir Murat", "koray_v8", 0.30, 0.65, 120000, 20, -1),
    ("Tufan Selim", "tufan_k8", 0.45, 0.68, 150000, 20, -1),
    ("Luca Moretti", "ayaz_gt", 0.55, 0.72, 180000, 25, -1),
    ("Julian Ashford", "pars_400", 0.70, 0.75, 220000, 30, 0),
    ("Carla Reyes", "ruzgar_s", 0.80, 0.78, 260000, 30, -1),
    ("Galata Efsanesi", "safak_v10", 0.90, 0.82, 320000, 40, -1),
    ("Konstantin Volkov", "kuzgun_s9", 0.40, 0.86, 400000, 50, 2),
    ("Kaptan Nikos", "kuzgun_s9", 0.80, 0.90, 500000, 60, -1),
    ("Bogaz Hukumdari", "poyraz_zr", 1.00, 0.95, 750000, 100, 1),
]

# CarTuning.cs L38-L52 (degismiyor)
PROFILES = {
    #             mass  tq   red   vmax drive gears cyl shape turbo mu    cda   cla   rear
    "ada_rs": (1180, 350, 7450, 252, dc.FWD, 6, 4, 1, 0.17, 1.71, 0.65, 0.16, 0.41),
    "sarnic_16": (1120, 295, 7600, 248, dc.RWD, 5, 4, 1, 0.19, 1.63, 0.69, 0.1, 0.49),
    "kordon_6": (1690, 670, 7280, 293, dc.AWD, 7, 6, 1, 0.23, 1.78, 0.71, 0.22, 0.53),
    "volkan_8": (1560, 785, 6950, 320, dc.RWD, 6, 8, 2, 0.0, 1.86, 0.65, 0.33, 0.55),
    "simsek_r": (1390, 782, 9100, 358, dc.AWD, 7, 10, 0, 0.0, 1.94, 0.6, 0.66, 0.59),
    "yakamoz_gt": (1520, 810, 8050, 340, dc.AWD, 8, 8, 1, 0.19, 1.89, 0.61, 0.42, 0.54),
    "alaz_x1":     (1520, 820, 8200, 345, dc.AWD, 6, 8, 2, 0.20, 1.95, 0.66, 0.55, 0.58),
    "kuzgun_s9":   (1480, 760, 8900, 350, dc.AWD, 7, 10, 0, 0.00, 1.90, 0.62, 0.45, 0.57),
    "poyraz_zr":   (1450, 800, 8500, 355, dc.AWD, 7, 8, 1, 0.25, 1.95, 0.58, 0.70, 0.58),
    "safak_v10":   (1500, 600, 8700, 325, dc.AWD, 7, 10, 0, 0.00, 1.85, 0.64, 0.50, 0.58),
    "tufan_k8":    (1680, 830, 6800, 310, dc.RWD, 6, 8, 2, 0.00, 1.75, 0.72, 0.20, 0.53),
    "pars_400":    (1850, 850, 6900, 305, dc.AWD, 8, 8, 1, 0.22, 1.80, 0.68, 0.15, 0.52),
    "ayaz_gt":     (1550, 620, 7200, 300, dc.RWD, 6, 6, 1, 0.25, 1.80, 0.64, 0.25, 0.54),
    "kivilcim_88": (1250, 380, 7200, 250, dc.RWD, 5, 4, 1, 0.30, 1.60, 0.66, 0.05, 0.52),
    "yildirim_hb": (1320, 420, 6800, 255, dc.FWD, 6, 4, 1, 0.30, 1.65, 0.68, 0.10, 0.40),
    "doruk_20t":   (1380, 440, 6800, 260, dc.FWD, 6, 4, 1, 0.28, 1.65, 0.64, 0.10, 0.41),
    "zumrut_r":    (1500, 480, 7000, 265, dc.AWD, 6, 5, 1, 0.28, 1.70, 0.66, 0.15, 0.48),
    "koray_v8":    (1720, 760, 7200, 300, dc.RWD, 6, 8, 2, 0.00, 1.75, 0.74, 0.15, 0.52),
    "yanki_q":     (1450, 470, 6900, 260, dc.AWD, 7, 4, 1, 0.28, 1.70, 0.64, 0.10, 0.47),
    "ruzgar_s":    (1350, 600, 7600, 305, dc.RWD, 6, 8, 0, 0.00, 1.80, 0.70, 0.20, 0.55),
    "bozkurt_x":   (2050, 780, 6600, 280, dc.AWD, 8, 6, 1, 0.25, 1.80, 0.85, 0.05, 0.50),
}

# Spec varsayilan alan farklari (DragPhysicsCore.cs L68-L98): "after" bu calismada degisenler
SPEC_OVERRIDES = {"before": {}, "after": {}}
# Diger ekonomi sabitleri
ECON = {
    "before": dict(base_part_cost={S: 110000, A: 45000, B: 12000}, cost_growth=1.38,
                   base_reward={S: (60000, 120000), A: (25000, 55000), B: (8000, 22000)},
                   match_lo=-28, match_hi=13, start_cash=150000),
    "after": None,
}
CATALOG = {"before": CATALOG_BEFORE, "after": None}
CAREER = {"before": CAREER_BEFORE, "after": None}

_V = {"name": "before"}


def set_variant(name):
    _V["name"] = name
    dc.set_variant(name)


def V():
    return _V["name"]


def econ():
    return ECON[V()]


class CarInfo:
    def __init__(self, t):
        (self.Id, self.Name, self.Class, self.StockPR, self.MaxPR, self.StockSec, self.MaxSec,
         self.Currency, self.Price) = t


def catalog():
    return [CarInfo(t) for t in CATALOG[V()]]


def car(cid):
    for t in CATALOG[V()]:
        if t[0] == cid:
            return CarInfo(t)
    return None


# ---------------------------------------------------------------- UpgradeMath.cs
PART_COUNT, MAX_LEVEL, PRO_TIERS, PRO_SHARE = 8, 10, 3, 0.15
CONTRIB = [  # L21-L31
    (0.55, 0.45, 0, 0), (0.30, 0.60, 0.10, 0), (0.45, 0.55, 0, 0), (0, 0, 0, 1),
    (0, 0.50, 0.50, 0), (0, 0.20, 0.80, 0), (0, 0, 1, 0), (0.60, 0, 0.40, 0)]
STAT_W = (0.32, 0.34, 0.18, 0.16)


def level_cost(cls, cur_level):  # L40
    e = econ()
    return int(round(e["base_part_cost"][cls] * e["cost_growth"] ** (cur_level - 1) / 100.0)) * 100


def part_weight(p):
    return sum(CONTRIB[p][k] * STAT_W[k] for k in range(4))


def progress(levels, pro):  # L54
    tot = got = 0.0
    for p in range(PART_COUNT):
        w = part_weight(p)
        tot += w
        lv = (min(max(levels[p], 1), MAX_LEVEL) - 1) / (MAX_LEVEL - 1)
        pr = min(max(pro[p], 0), PRO_TIERS) / PRO_TIERS
        got += w * (lv * (1 - PRO_SHARE) + pr * PRO_SHARE)
    return got / tot if tot > 0 else 0.0


def pr_of(c, levels, pro):  # L68 (C# Math.Round: banker's rounding)
    return int(round(c.StockPR + (c.MaxPR - c.StockPR) * progress(levels, pro)))


def physics_mult(levels, pro):  # L74
    s = [0.0] * 4
    w = [0.0] * 4
    for p in range(PART_COUNT):
        lv = (min(max(levels[p], 1), MAX_LEVEL) - 1) / (MAX_LEVEL - 1) * (1 - PRO_SHARE) + min(max(pro[p], 0), PRO_TIERS) / PRO_TIERS * PRO_SHARE
        for k in range(4):
            s[k] += CONTRIB[p][k] * lv
            w[k] += CONTRIB[p][k]
    speed, accel, ctrl, nit = s[0] / w[0], s[1] / w[1], s[2] / w[2], s[3] / w[3]
    return (1 + 0.22 * accel + 0.08 * speed, 1 + 0.18 * ctrl, 1 + 0.40 * nit, 1 - 0.10 * speed)


# ---------------------------------------------------------------- CarTuning.cs
SHAPE_NA = (0.55, 0.70, 0.82, 0.93, 1.00, 0.97, 0.82)
SHAPE_TURBO = (0.45, 0.80, 1.00, 1.00, 0.97, 0.88, 0.72)
SHAPE_MUSCLE = (0.70, 0.90, 1.00, 0.98, 0.92, 0.83, 0.70)


def base_spec(cid):  # L65
    (mass, tq, red, vmax, drive, gears, cyl, shape, turbo, mu, cda, cla, rear) = PROFILES[cid]
    s = dc.DragCarSpec()
    for k, v in SPEC_OVERRIDES[V()].items():
        setattr(s, k, v)
    s.MassKg = float(mass)
    s.RedlineRpm = float(red)
    s.Drive = drive
    s.RearWeightShare = rear
    s.CdA, s.ClA = cda, cla
    s.TireFriction = mu
    s.TurboBoostMax = turbo
    s.Cylinders = cyl
    s.IdleRpm = 950.0
    sh = SHAPE_NA if shape == 0 else (SHAPE_TURBO if shape == 1 else SHAPE_MUSCLE)
    s.RpmPoints = [1000.0 + (red - 1000.0) * i / 6.0 for i in range(7)]
    s.TorqueNm = [tq * sh[i] for i in range(7)]
    n = gears
    g1 = 4.70 if n >= 8 else (3.90 if n == 7 else (3.30 if n == 6 else 3.10))
    gn = 0.66 if n >= 7 else 0.82
    s.GearRatios = [g1 * math.pow(gn / g1, math.pow(0 if n == 1 else i / (n - 1), 0.88)) for i in range(n)]
    w = red * 6.2831855 / 60.0
    s.FinalDrive = w * s.WheelRadiusM / (vmax / 3.6 * s.GearRatios[n - 1])
    s.NitroForceN = mass * 3.4
    if V() == "after":
        _after_spec_hook(s, cid)
    return s


def _after_spec_hook(s, cid):
    """'after' varyantinda CarTuning.BaseSpec'e eklenen ayarlar (bkz. apply_after)."""
    hook = AFTER_HOOK.get("fn")
    if hook:
        hook(s, cid)


AFTER_HOOK = {}


def target_time(c, prog):  # L102
    prog = min(max(prog, 0.0), 1.0)
    return c.StockSec + (c.MaxSec - c.StockSec) * prog


CALIB_TAG = {}
MU_CAP = {"before": lambda prog: 1.45, "after": None}


def _apply(s, power, base_mu, cap=1.45):  # L153
    s.TorqueScale = power
    mu = base_mu * (0.82 + 0.12 * min(power, 1.5))
    s.TireFriction = cap if mu > cap else mu


_CACHE = {}
_DISK = {}
_DISK_LOADED = {}


def _disk_path():
    return os.path.join(HERE, "cache_calib_%s.json" % V())


def _load_disk():
    if _DISK_LOADED.get(V()):
        return
    _DISK_LOADED[V()] = True
    try:
        with open(_disk_path()) as f:
            _DISK[V()] = json.load(f)
    except Exception:
        _DISK[V()] = {}


def save_disk():
    for v, d in _DISK.items():
        with open(os.path.join(HERE, "cache_calib_%s.json" % v), "w") as f:
            json.dump(d, f)


def build_for_progress(c, prog, nitro_mult=1.0, drag_mult=1.0):  # L118
    bucket = int(round(prog * 200.0))
    key = "%s:%s:%d:%.2f:%.2f" % (V(), c.Id, bucket, nitro_mult, drag_mult)
    if key in _CACHE:
        return _CACHE[key]
    _load_disk()
    s = base_spec(c.Id)
    s.NitroForceN *= nitro_mult
    s.CdA *= drag_mult
    base_mu = s.TireFriction
    cap = MU_CAP[V()](bucket / 200.0)
    dk = key + ":" + str(c.StockSec) + ":" + str(c.MaxSec) + ":" + CALIB_TAG.get(V(), "")
    if dk in _DISK[V()]:
        best = _DISK[V()][dk]
    else:
        target = target_time(c, bucket / 200.0)
        lo, hi = 0.15, 2.4
        for _ in range(36):
            mid = (lo + hi) * 0.5
            _apply(s, mid, base_mu, cap)
            t = dc.perfect_run_time(s, 1.0)
            if t > target:
                lo = mid
            else:
                hi = mid
        best, best_err = hi, 1e30
        for k in range(41):
            x = hi * (0.85 + 0.30 * k / 40.0)
            _apply(s, x, base_mu, cap)
            err = abs(dc.perfect_run_time(s, 1.0) - target)
            if err < best_err:
                best_err, best = err, x
        _DISK[V()][dk] = best
    _apply(s, best, base_mu, cap)
    _CACHE[key] = s
    return s


def build(cid, levels, pro):  # L109
    c = car(cid)
    prog = progress(levels, pro)
    _tq, _grip, nitro, drag = physics_mult(levels, pro)
    return build_for_progress(c, prog, round(nitro, 2), round(drag, 2)).clone()


def levels_for_stage(stage):
    """Yukseltme asamasi: stock (tum Lv1), mid (Lv5-6), max (Lv10, pro yok), maxpro (Lv10 + Pro C)."""
    if stage == "stock":
        return [1] * 8, [0] * 8
    if stage == "mid":
        return [6, 6, 6, 5, 5, 5, 5, 5], [0] * 8
    if stage == "max":
        return [10] * 8, [0] * 8
    return [10] * 8, [3] * 8


# ---------------------------------------------------------------- Rewards.cs
MIN_BET, MAX_BET = 5000, 600000


def cs_round(x):
    """C# Math.Round (MidpointRounding.ToEven) == Python round."""
    return int(round(x))


def base_reward(cls, ppr, opr):  # L12
    lo, hi = econ()["base_reward"][cls]
    t = 0.5 + max(-0.5, min(0.5, (opr - ppr) / 80.0))
    return cs_round((lo + (hi - lo) * t) / 1000.0) * 1000


def perfect_launch_bonus(br):
    return cs_round(br * 0.10)


def perfect_shift_bonus(br, n):
    return cs_round(br * 0.05 * n)


def bet_limit(cls):  # GameFlow.cs L89
    return MAX_BET if cls == S else (350000 if cls == A else 150000)


BET_STEPS = [5000, 10000, 15000, 25000, 40000, 50000, 60000, 80000, 100000, 125000, 150000, 200000, 250000, 300000, 400000, 500000, 600000]


# ---------------------------------------------------------------- Career.cs
class Rival:
    def __init__(self, t):
        self.Name, self.CarId, self.Progress, self.Skill, self.Cash, self.Gold, self.ProCard = t


def career():
    return [Rival(t) for t in CAREER[V()]]


def rival_pr(r):
    c = car(r.CarId)
    return int(round(c.StockPR + (c.MaxPR - c.StockPR) * r.Progress))


# ---------------------------------------------------------------- Prog.cs (XP/seviye)
def xp_for_level(level):  # Prog.cs L46
    return 1000 + 350 * (level - 1)


def level_up_cash(level):  # Prog.cs L56
    return 15000 + 5000 * level


# ---------------------------------------------------------------- AIDriver (RaceTypes.cs L64-L113)
def lerp(a, b, t):
    t = min(max(t, 0.0), 1.0)
    return a + (b - a) * t


def clamp01(x):
    return min(max(x, 0.0), 1.0)


AI_PARAMS = {
    "before": dict(react_lo=0.42, react_hi=0.08, react_rand_lo=0.18, react_rand_hi=0.04,
                   shift_spread_lo=0.09, shift_spread_hi=0.015, launch_spread_lo=0.16, launch_spread_hi=0.03,
                   nitro_base=1.2, nitro_rand_lo=3.0, nitro_rand_hi=0.6),
    "after": None,
}


class AIDriver:
    def __init__(self, skill, seed):
        P = AI_PARAMS[V()]
        self.P = P
        self.skill = clamp01(skill)
        self.rng = NetRandom(seed)
        self.reaction = lerp(P["react_lo"], P["react_hi"], self.skill) + self.rng.next_double() * lerp(P["react_rand_lo"], P["react_rand_hi"], self.skill)  # L76
        self._new_shift_target()
        self.nitro_at = P["nitro_base"] + self.rng.next_double() * lerp(P["nitro_rand_lo"], P["nitro_rand_hi"], self.skill)  # L78
        self.launched = False
        self.go_time = -1.0
        self.t = 0.0
        self.launch_target = 0.0

    def _new_shift_target(self):  # L81
        P = self.P
        spread = lerp(P["shift_spread_lo"], P["shift_spread_hi"], self.skill)
        center = P.get("shift_center", 0.89)
        self.shift_target = center + (self.rng.next_double() * 2.0 - 1.0) * spread

    def step(self, sim):  # L88
        s = sim.s
        self.t += dc.FIXED_DT
        if sim.go and self.go_time < 0.0:
            self.go_time = self.t
        thr = lp = sp = False
        if sim.phase == dc.STAGING:
            if self.launch_target <= 0.0:
                mid = (s.LaunchPerfectMin + s.LaunchPerfectMax) * 0.5
                self.launch_target = mid + (self.rng.next_double() * 2.0 - 1.0) * lerp(self.P["launch_spread_lo"], self.P["launch_spread_hi"], self.skill)
            thr = sim.rpm_n < self.launch_target
            if self.go_time >= 0.0 and not self.launched and self.t - self.go_time >= self.reaction:
                lp = True
                self.launched = True
        else:
            thr = True
            if not sim.shifting and sim.gear < sim.gear_count and sim.rpm_n >= self.shift_target:
                sp = True
                self._new_shift_target()
            if sim.nitro_charge >= 1.0 and not sim.nitro_active and self.go_time >= 0.0 and self.t - self.go_time > self.nitro_at:
                lp = True
        return thr, lp, False, sp


# ---------------------------------------------------------------- RaceController.MatchRival (L83-L104)
AI_NAMES_N = 16
AI_PAINTS_N = 8


MATCH_AFTER = [False]


def match_rival_after(player_pr, cls, seed, skill_base):
    """after: once hedef PR secilir, sonra hedef PR'i kendi araligi icinde barindiran arac secilir
    (eski surumde stok PR'i hedefin ustunde kalan arac secilip ilerleme 0'a kirpiliyordu -> rakip guclu)."""
    rng = NetRandom(seed)
    pool = [c for c in catalog() if c.Class == cls and c.Currency != EVENT]
    if not pool:
        pool = [c for c in catalog() if c.Class == cls]
    e = econ()
    target = player_pr + rng.next(e["match_lo"], e["match_hi"])
    fit = [c for c in pool if c.StockPR <= target <= c.MaxPR]
    if fit:
        best = fit[rng.next(len(fit))]
    else:
        best = min(pool, key=lambda c: min(abs(target - c.StockPR), abs(target - c.MaxPR)))
    prog = clamp01((target - best.StockPR) / float(max(1, best.MaxPR - best.StockPR)))
    rng.next(AI_NAMES_N)
    skill = clamp01(skill_base + rng.next_double() * 0.2)
    rng.next(AI_PAINTS_N)
    pr = int(round(best.StockPR + (best.MaxPR - best.StockPR) * prog))
    return dict(car=best, progress=prog, skill=skill, pr=pr)


MODE_SKILL = {"before": {"quick": 0.45, "bet": 0.45, "daily": 0.60, "pink": 0.50, "fourp": (0.40, 0.08)}, "after": None}


def mode_skill(mode):
    return MODE_SKILL[V()][mode]


def match_rival(player_pr, cls, seed, skill_base=0.45):
    if V() == "after":
        return match_rival_after(player_pr, cls, seed, skill_base)
    rng = NetRandom(seed)
    pool = [c for c in catalog() if c.Class == cls and c.Currency != EVENT]
    if not pool:
        pool = [c for c in catalog() if c.Class == cls]
    best = pool[rng.next(len(pool))]
    for _ in range(12):
        c = pool[rng.next(len(pool))]
        if player_pr < c.StockPR - 30 or player_pr > c.MaxPR + 30:
            continue
        best = c
        break
    e = econ()
    target = player_pr + rng.next(e["match_lo"], e["match_hi"])
    prog = clamp01((target - best.StockPR) / float(max(1, best.MaxPR - best.StockPR)))
    rng.next(AI_NAMES_N)
    skill = clamp01(skill_base + rng.next_double() * 0.2)
    rng.next(AI_PAINTS_N)
    pr = int(round(best.StockPR + (best.MaxPR - best.StockPR) * prog))
    return dict(car=best, progress=prog, skill=skill, pr=pr)


def ai_spec(c, prog):  # AiEntry L69-L77
    return build_for_progress(c, clamp01(prog)).clone()


# Pist tutuslari (WorldManager.cs L30-L33): bogaz .84, taksim 1.0, beyoglu .72, kadikoy 1.0
TRACK_GRIPS = [0.84, 1.00, 0.72, 1.00]


def flee_chance(stake, limit, adv):
    """ScreenBet.RivalThinks L290-L291 (UI dosyasi; degistirilmedi)."""
    return min(max((stake / float(limit)) * 0.55 - adv / 60.0, 0.0), 0.45)
