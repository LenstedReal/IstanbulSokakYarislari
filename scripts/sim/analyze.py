# Denge analizleri. Kullanim: python3 analyze.py before|after [hizli]
# Ciktilar: results_<varyant>.json (rapor uretici bunu okur)
import json
import math
import random
import statistics as st
import sys
import collections
import drag_core as dc
import isr_game as g
import players as pl

VARIANT = sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] in ("before", "after") else "before"
QUICK = len(sys.argv) > 2 and sys.argv[2] == "hizli"
if VARIANT == "after":
    import tuning_after  # noqa: F401
g.set_variant(VARIANT)
STAGES = ["stock", "mid", "max"]
PROFS = ["perfect", "good", "average", "bad"]
R = {"variant": VARIANT}


def spec_for(cid, stage):
    lv, pro = g.levels_for_stage(stage)
    c = g.car(cid)
    return g.build(cid, lv, pro), g.pr_of(c, lv, pro)


def eval_basis(sim_trace_row, s):
    # vites degerlendirmesinde kullanilan devir: before = gercek devir, after = gosterge devri
    return sim_trace_row[5] / s.RedlineRpm


# ---------------------------------------------------------------- A) arac tablosu
def car_table():
    rows = []
    for c in g.catalog():
        for stg in STAGES:
            s, pr = spec_for(c.Id, stg)
            out = []
            t400 = dc.perfect_run_time(s, 1.0, sim_out=out)
            sim = out[0]
            s8 = s.clone(); s8.TrackLengthM = 800
            out8 = []
            t800 = dc.perfect_run_time(s8, 1.0, sim_out=out8)
            prof_t = {}
            rng = random.Random(7)
            for prof in PROFS:
                ts = []
                for i in range(12 if QUICK else 30):
                    sm = pl.run_race([(s, pl.HumanDriver(prof, rng))], 1.0, 400)[0]
                    ts.append(pl.result_time(sm, 400))
                prof_t[prof] = st.mean(ts)
            vmax = s.RedlineRpm * 6.2831855 / 60 * s.WheelRadiusM / (s.GearRatios[-1] * s.FinalDrive) * 3.6
            rows.append(dict(car=c.Id, name=c.Name, cls=g.CLS_NAME[c.Class], price=c.Price, cur=c.Currency, stage=stg, pr=pr,
                             t400=t400, t800=t800, trap=sim.trap_kmh, trap800=out8[0].trap_kmh, z100=sim.z100, vmax=vmax,
                             ts=s.TorqueScale, mu=s.TireFriction, react=sim.reaction, **{"t_" + k: v for k, v in prof_t.items()}))
    R["cars"] = rows


# ---------------------------------------------------------------- B) vites/kalkis pencereleri
class LateBot(pl.PerfectBot):
    def step(self, sim):
        thr, lp, h, sp = super().step(sim)
        if sim.phase == dc.RACING:
            sp = (not sim.shifting) and sim.rpm_n >= 0.995 and sim.gear < sim.gear_count
        return thr, lp, h, sp


def windows():
    rows = []
    for c in g.catalog():
        for stg in ["stock", "max"]:
            s, pr = spec_for(c.Id, stg)
            sim = pl.run_race([(s, LateBot())], 1.0, 800, trace=True)[0]
            per_gear = []
            for gear in range(1, len(s.GearRatios)):
                tr = [x for x in sim.trace if x[4] == gear and not x[8]]
                # gosterge (shown) devri: trace[5] gercek devir; shown = min(red, rpm*(1+0.22*spin))
                pw = gw = 0.0
                for x in tr:
                    true_n = x[5] / s.RedlineRpm
                    shown_n = min(1.0, true_n * (1 + 0.22 * x[6]))
                    n = shown_n if VARIANT == "after" else true_n
                    if s.ShiftPerfectMin <= n <= s.ShiftPerfectMax:
                        pw += dc.FIXED_DT
                    if s.ShiftGoodMin <= n <= s.ShiftGoodMax:
                        gw += dc.FIXED_DT
                grace = getattr(s, "ShiftGraceSec", 0.0)
                per_gear.append((round(pw * 1000), round(gw * 1000), round((pw + 2 * grace) * 1000) if pw > 0 or grace > 0 else 0))
            rows.append(dict(car=c.Id, stage=stg, gears=per_gear, min_perfect=min(x[2] for x in per_gear)))
    R["windows"] = rows
    # kalkis basarisi (profil bazinda)
    lrow = {}
    for prof in PROFS:
        cnt = collections.Counter()
        rng = random.Random(11)
        for c in g.catalog():
            s, _ = spec_for(c.Id, "mid")
            for i in range(10 if QUICK else 25):
                sim = pl.run_race([(s, pl.HumanDriver(prof, rng))], 1.0, 400)[0]
                cnt[sim.launch_result] += 1
                for x in sim.shift_log:
                    cnt["s%d" % x[2]] += 1
        tot = sum(v for k, v in cnt.items() if isinstance(k, int))
        stot = sum(v for k, v in cnt.items() if isinstance(k, str))
        lrow[prof] = dict(perfect=cnt[dc.LQ_PERFECT] / tot, good=cnt[dc.LQ_GOOD] / tot, bog=cnt[dc.LQ_BOG] / tot, spin=cnt[dc.LQ_SPIN] / tot,
                          sh_perfect=cnt["s3"] / stot, sh_good=cnt["s2"] / stot, sh_early=cnt["s1"] / stot, sh_late=cnt["s4"] / stot)
    R["launch"] = lrow


# ---------------------------------------------------------------- C) kusursuzluk odulu, nitro, erken kalkis istismari
class ScriptBot:
    """Kalkis devri ve vites devri sabit; nitro acik/kapali; CIK'a gore kalkis ani."""

    def __init__(self, launch_n, shift_n, nitro=True, launch_delay=0.0, anticipate=None):
        self.ln, self.sn, self.nitro, self.delay, self.ant = launch_n, shift_n, nitro, launch_delay, anticipate
        self.t = 0.0
        self.go_t = None
        self.launched = False

    def step(self, sim):
        self.t += dc.FIXED_DT
        if sim.go and self.go_t is None:
            self.go_t = self.t
        if sim.phase == dc.STAGING:
            lp = False
            if not self.launched:
                if self.ant is not None and self.t >= pl.GO_AT - self.ant:
                    lp = True; self.launched = True
                elif self.ant is None and self.go_t is not None and self.t - self.go_t >= self.delay - 1e-9:
                    lp = True; self.launched = True
            return sim.rpm_n < self.ln, lp, False, False
        held = self.ant is not None and not sim.go and sim.dist > sim.s.StageGapM - 0.5
        sp = (not sim.shifting) and sim.rpm_n >= self.sn and sim.gear < sim.gear_count
        lp = self.nitro and sim.nitro_charge >= 1.0 and not sim.nitro_active and sim.go
        return True, lp, held, sp


def reward_tests():
    rows = []
    for cid in ["kivilcim_88", "bozkurt_x", "tufan_k8", "ruzgar_s", "kuzgun_s9"]:
        s, _ = spec_for(cid, "mid")
        lm = (s.LaunchPerfectMin + s.LaunchPerfectMax) / 2
        smid = (s.ShiftPerfectMin + s.ShiftPerfectMax) / 2
        def t(bot):
            return pl.result_time(pl.run_race([(s, bot)], 1.0, 400)[0], 400)
        base = t(ScriptBot(lm, smid))
        good_launch = t(ScriptBot((s.LaunchGoodMin + s.LaunchPerfectMin) / 2, smid))
        bog = t(ScriptBot(0.40, smid))
        spin = t(ScriptBot(0.95, smid))
        good_shift = t(ScriptBot(lm, (s.ShiftPerfectMax + s.ShiftGoodMax) / 2))
        early_shift = t(ScriptBot(lm, s.ShiftGoodMin - 0.04))
        no_nitro = t(ScriptBot(lm, smid, nitro=False))
        bog_nitro = t(ScriptBot(0.40, smid, nitro=True))
        good_all = t(ScriptBot((s.LaunchGoodMin + s.LaunchPerfectMin) / 2, (s.ShiftPerfectMax + s.ShiftGoodMax) / 2))
        ant = {}
        for a in (0.2, 0.4, 0.6, 0.8, 1.0):
            sim = pl.run_race([(s, ScriptBot(lm, smid, anticipate=a))], 1.0, 400)[0]
            ant[str(a)] = (pl.result_time(sim, 400), sim.false_start)
        react = {}
        for d in (0.15, 0.25, 0.35):
            react[str(d)] = t(ScriptBot(lm, smid, launch_delay=d))
        rows.append(dict(car=cid, perfect=base, good_launch=good_launch, bog_launch=bog, spin_launch=spin, good_shifts=good_shift,
                         early_shifts=early_shift, no_nitro=no_nitro, bog_with_nitro=bog_nitro, all_good=good_all, anticipate=ant, react=react))
    R["reward"] = rows


# ---------------------------------------------------------------- D) ivme surekliligi
def continuity():
    rows = []
    for cid in ["kivilcim_88", "tufan_k8", "kuzgun_s9", "bozkurt_x"]:
        s, _ = spec_for(cid, "max")
        sim = pl.run_race([(s, pl.PerfectBot())], 1.0, 400, trace=True)[0]
        tr = sim.trace
        ev = collections.defaultdict(list)
        for i in range(1, len(tr)):
            da = tr[i][3] - tr[i - 1][3]
            dv = tr[i][2] - tr[i - 1][2]
            kind = None
            if tr[i][8] and not tr[i - 1][8]:
                kind = "vites_kesme"
            elif tr[i - 1][8] and not tr[i][8]:
                kind = "vites_donus"
            elif tr[i][7] and not tr[i - 1][7]:
                kind = "nitro_ac"
            elif tr[i - 1][7] and not tr[i][7]:
                kind = "nitro_kapa"
            elif tr[i - 1][9] > 0 and tr[i][9] <= 0:
                kind = "kalkis_bonus_bitti"
            elif abs(da) > 1.5:
                kind = "diger"
            if kind:
                ev[kind].append(round(da, 2))
        maxdv = max(abs(tr[i][2] - tr[i - 1][2]) for i in range(1, len(tr)))
        rows.append(dict(car=cid, events={k: (len(v), min(v), max(v)) for k, v in ev.items()}, max_dv_step=maxdv,
                         max_dx_step=max(tr[i][1] - tr[i - 1][1] for i in range(1, len(tr)))))
    R["continuity"] = rows


# ---------------------------------------------------------------- E) kazanma oranlari
def win_rates():
    modes = {m: g.mode_skill(m) for m in ("quick", "daily", "pink")}
    N = 6 if QUICK else 16
    out = {}
    detail = []
    for mode, skill in modes.items():
        for prof in PROFS:
            wins = tot = 0
            for c in g.catalog():
                for stg in STAGES:
                    ps, ppr = spec_for(c.Id, stg)
                    for i in range(N):
                        seed = 1000 + i * 7919 + hash((c.Id, stg, mode)) % 10007
                        m = g.match_rival(ppr, c.Class, seed, skill)
                        ai_s = g.ai_spec(m["car"], m["progress"])
                        rng = random.Random(seed * 3 + PROFS.index(prof))
                        grip = g.TRACK_GRIPS[i % 4]
                        dist = 800 if i % 3 == 2 else 400
                        sims = pl.run_race([(ps, pl.HumanDriver(prof, rng)), (ai_s, g.AIDriver(m["skill"], seed))], grip, dist)
                        tp, ta = pl.result_time(sims[0], dist), pl.result_time(sims[1], dist)
                        w = tp < ta and not sims[0].false_start
                        wins += w
                        tot += 1
                        if mode == "quick":
                            detail.append((prof, c.Id, stg, int(w), tp - ta))
            out["%s/%s" % (mode, prof)] = wins / tot
    R["win"] = out
    # sinif/asama kirilimi (quick)
    br = collections.defaultdict(lambda: [0, 0])
    for prof, cid, stg, w, d in detail:
        k = "%s/%s/%s" % (prof, g.CLS_NAME[g.car(cid).Class], stg)
        br[k][0] += w
        br[k][1] += 1
    R["win_breakdown"] = {k: v[0] / v[1] for k, v in br.items()}
    percar = collections.defaultdict(lambda: [0, 0])
    for prof, cid, stg, w, d in detail:
        if prof == "average":
            percar[cid][0] += w
            percar[cid][1] += 1
    R["win_percar_avg"] = {k: v[0] / v[1] for k, v in percar.items()}


# ---------------------------------------------------------------- F) kariyer rakipleri: hangi arac/asama ile yenilir
def career_matrix():
    rows = []
    rivals = g.career()
    cands = [(c.Id, stg) for c in g.catalog() for stg in ["stock", "mid", "max"]]
    for idx, r in enumerate(rivals):
        rc = g.car(r.CarId)
        rs = g.ai_spec(rc, r.Progress)
        grip = g.TRACK_GRIPS[idx % 4]
        dist = 800 if idx >= 10 else 400
        res = {}
        for prof in ["good", "average"]:
            best = []
            for cid, stg in cands:
                ps, ppr = spec_for(cid, stg)
                w = 0
                n = 8 if QUICK else 20
                for i in range(n):
                    rng = random.Random(i * 31 + idx)
                    sims = pl.run_race([(ps, pl.HumanDriver(prof, rng)), (rs, g.AIDriver(r.Skill, 500 + i))], grip, dist)
                    if pl.result_time(sims[0], dist) < pl.result_time(sims[1], dist) and not sims[0].false_start:
                        w += 1
                best.append((cid, stg, w / n))
            res[prof] = best
        rows.append(dict(idx=idx + 1, name=r.Name, car=r.CarId, prog=r.Progress, skill=r.Skill, pr=g.rival_pr(r), grip=grip, dist=dist,
                         rival_perfect=dc.perfect_run_time(rs, 1.0), res=res))
    R["career_matrix"] = rows


if __name__ == "__main__":
    which = sys.argv[3].split(",") if len(sys.argv) > 3 else ["cars", "windows", "reward", "cont", "win", "career"]
    if "cars" in which: car_table(); print("cars ok")
    if "windows" in which: windows(); print("windows ok")
    if "reward" in which: reward_tests(); print("reward ok")
    if "cont" in which: continuity(); print("cont ok")
    if "win" in which: win_rates(); print("win ok")
    if "career" in which: career_matrix(); print("career ok")
    g.save_disk()
    fn = "results_%s.json" % VARIANT
    try:
        old = json.load(open(fn))
    except Exception:
        old = {}
    old.update(R)
    json.dump(old, open(fn, "w"), indent=1, default=str)
    print("yazildi", fn)
