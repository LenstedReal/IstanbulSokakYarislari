# Tam kariyer oynanisi simulasyonu (ekonomi dahil).
# Kurallar: RaceController.Apply (L459-L583), Prog.AddXp/Achievements/Pass (Prog.cs), Ledger (PlayerProfile.cs),
# ScreenBet.RivalThinks (kacma/artirma, ScreenBet.cs L284-L315), GameFlow.Launch (rakip kurulumu).
# Kullanim: python3 career_sim.py before|after [profil] [strateji] [tohum sayisi]
import json
import math
import random
import statistics as st
import sys
import drag_core as dc
import isr_game as g
import players as pl

ACH = [  # Prog.cs L176-L192 (id, fn, hedef, nakit)
    ("first_win", lambda p: p.wins, 1, 10000), ("wins10", lambda p: p.wins, 10, 30000), ("wins50", lambda p: p.wins, 50, 120000),
    ("wins150", lambda p: p.wins, 150, 400000), ("races100", lambda p: p.races, 100, 80000), ("launch25", lambda p: p.pl, 25, 40000),
    ("shift100", lambda p: p.ps, 100, 60000), ("cars5", lambda p: len(p.cars), 5, 100000), ("career", lambda p: p.career, 15, 500000),
    ("bet10", lambda p: p.betwins, 10, 60000), ("level20", lambda p: p.level, 20, 150000),
]


def pass_reward(tier):  # Prog.cs L276
    if tier % 10 == 0:
        return dict(crate=2)
    if tier % 5 == 0:
        return dict(crate=1)
    if tier % 3 == 0:
        return dict(pro=tier % 8)
    if tier % 2 == 0:
        return dict()
    return dict(cash=10000 * (1 + tier // 3))


class Player:
    def __init__(self, rng):
        self.rng = rng
        self.cash = g.econ()["start_cash"]
        self.gold = 50
        self.level = 1
        self.xp = 0
        self.total_xp = 0
        self.cars = {"kivilcim_88": ([1] * 8, [0] * 8)}
        self.sel = "kivilcim_88"
        self.procards = [0] * 8
        self.career = 0
        self.races = self.wins = self.pl = self.ps = self.betwins = 0
        self.ach = set()
        self.pass_claimed = 0
        self.log = []
        self.income = {"kariyer": 0, "hizli": 0, "bahis": 0, "kacti": 0, "seviye": 0, "basari": 0, "kutu": 0, "sezon": 0, "bonus": 0}
        self.spent = {"yukseltme": 0, "arac": 0, "pro": 0}

    # ---- ilerleme
    def add_xp(self, xp):  # Prog.AddXp
        self.xp += xp
        self.total_xp += xp
        while self.level < 60 and self.xp >= g.xp_for_level(self.level):
            self.xp -= g.xp_for_level(self.level)
            self.level += 1
            c = g.level_up_cash(self.level)
            self.cash += c
            self.income["seviye"] += c
            self.gold += 10

    def claim_all(self):
        for (aid, fn, tgt, cash) in ACH:
            if aid not in self.ach and fn(self) >= tgt:
                self.ach.add(aid)
                self.cash += cash
                self.income["basari"] += cash
        reached = min(30, self.total_xp // 1800)
        while self.pass_claimed < reached:
            self.pass_claimed += 1
            r = pass_reward(self.pass_claimed)
            if "cash" in r:
                self.cash += r["cash"]
                self.income["sezon"] += r["cash"]
            if "pro" in r:
                self.procards[r["pro"]] += 1
            if "crate" in r:
                self.open_crate(r["crate"])

    def open_crate(self, typ):  # Prog.OpenCrate L228
        if typ == 1:
            c = 60000 + self.rng.randrange(6) * 10000
            self.procards[self.rng.randrange(8)] += 1
        elif typ == 2:
            c = 150000 + self.rng.randrange(6) * 25000
            self.procards[self.rng.randrange(8)] += 1
        else:
            c = 15000 + self.rng.randrange(4) * 5000
        self.cash += c
        self.income["kutu"] += c

    def pr(self, cid=None):
        cid = cid or self.sel
        lv, pro = self.cars[cid]
        return g.pr_of(g.car(cid), lv, pro)

    def spec(self, cid=None):
        cid = cid or self.sel
        lv, pro = self.cars[cid]
        return g.build(cid, lv, pro)


def race(player_spec, ai_spec, ai_skill, prof, rng, grip, dist, seed):
    sims = pl.run_race([(player_spec, pl.HumanDriver(prof, rng)), (ai_spec, g.AIDriver(ai_skill, seed))], grip, dist)
    tp, ta = pl.result_time(sims[0], dist), pl.result_time(sims[1], dist)
    s = sims[0]
    return (tp < ta and not s.false_start), s


def estimate(p, rival_idx, prof, n=10):
    r = g.career()[rival_idx]
    rs = g.ai_spec(g.car(r.CarId), r.Progress)
    grip = g.TRACK_GRIPS[rival_idx % 4]
    dist = 800 if rival_idx >= 10 else 400
    ps = p.spec()
    rng = random.Random(rival_idx * 1000 + p.pr())
    w = 0
    for i in range(n):
        ok, _ = race(ps, rs, r.Skill, prof, rng, grip, dist, 9000 + i)
        w += ok
    return w / n


def best_upgrade(p, cid):
    """En yuksek ilerleme/maliyet orani olan sonraki seviye (veya pro)."""
    c = g.car(cid)
    lv, pro = p.cars[cid]
    best = None
    for part in range(8):
        w = g.part_weight(part)
        if lv[part] < 10:
            cost = g.level_cost(c.Class, lv[part])
            gain = w * (1 - g.PRO_SHARE) / 9
            cand = (gain / cost, cost, part, "lv")
        elif pro[part] < 3 and p.procards[part] > 0:
            cost = int(g.level_cost(c.Class, 9) * 1.5)
            gain = w * g.PRO_SHARE / 3
            cand = (gain / cost, cost, part, "pro")
        else:
            continue
        if best is None or cand[0] > best[0]:
            best = cand
    return best


def next_car(p, need_pr):
    """Nakitle alinabilen, sahip olunmayan; maks (pro'suz) PR'i ihtiyaci karsilayan en ucuz arac."""
    best = None
    for c in g.catalog():
        if c.Currency != g.CASH or c.Id in p.cars:
            continue
        mx = g.pr_of(c, [10] * 8, [0] * 8)
        if mx < need_pr:
            continue
        if best is None or c.Price < best.Price:
            best = c
    return best


def playthrough(prof="average", strategy="quick", seed=1, max_races=1500, verbose=False):
    rng = random.Random(seed)
    p = Player(rng)
    rivals = g.career()
    beaten_at = []
    attempts = [0] * len(rivals)
    target_car = None
    grind_since = 0
    while p.career < len(rivals) and p.races < max_races:
        r = rivals[p.career]
        rpr = g.rival_pr(r)
        # ---- alisveris
        cur_max = g.pr_of(g.car(p.sel), [10] * 8, [0] * 8)
        need = rpr + 25 + 15 * (attempts[p.career] // 4)   # tekrar tekrar kaybeden oyuncu daha iyi araca yonelir
        if cur_max < need and target_car is None:
            # akilli oyuncu: sonraki 3 rakibi de kapsayan araci hedefler
            need = max(g.rival_pr(x) for x in rivals[p.career:p.career + 3]) + 25
        if cur_max < need and target_car is None:
            target_car = next_car(p, need)
        if target_car is not None and p.cash >= target_car.Price:
            p.cash -= target_car.Price
            p.spent["arac"] += target_car.Price
            p.cars[target_car.Id] = ([1] * 8, [0] * 8)
            p.sel = target_car.Id
            target_car = None
        if target_car is None:
            while True:
                u = best_upgrade(p, p.sel)
                if u is None or p.cash < u[1]:
                    break
                p.cash -= u[1]
                lv, pro = p.cars[p.sel]
                if u[3] == "lv":
                    lv[u[2]] += 1
                    p.spent["yukseltme"] += u[1]
                else:
                    pro[u[2]] += 1
                    p.procards[u[2]] -= 1
                    p.spent["pro"] += u[1]
        # ---- rakibe meydan oku?
        est = estimate(p, p.career, prof) if (p.pr() >= rpr - 40 or grind_since >= 6) else 0.0
        if est >= 0.45 or grind_since >= 25:
            grind_since = 0
            idx = p.career
            rs = g.ai_spec(g.car(r.CarId), r.Progress)
            grip = g.TRACK_GRIPS[idx % 4]
            dist = 800 if idx >= 10 else 400
            won, sim = race(p.spec(), rs, r.Skill, prof, rng, grip, dist, rng.randrange(1 << 30))
            attempts[idx] += 1
            br = g.base_reward(g.car(p.sel).Class, p.pr(), rpr)
            settle(p, won, sim, br)
            if won:
                p.cash += r.Cash
                p.income["kariyer"] += r.Cash
                p.gold += r.Gold
                if r.ProCard >= 0:
                    p.procards[r.ProCard] += 1
                p.career += 1
                beaten_at.append(p.races)
                if verbose:
                    print("rakip %2d yenildi: yaris %4d  arac %s PR %d  nakit %d" % (idx + 1, p.races, p.sel, p.pr(), p.cash))
        else:
            grind_since += 1
            grind(p, prof, strategy, rng)
        p.claim_all()
    return dict(beaten_at=beaten_at, attempts=attempts, races=p.races, cash=p.cash, cars=list(p.cars), sel=p.sel, pr=p.pr(), level=p.level,
                income=p.income, spent=p.spent, done=p.career >= len(rivals))


def settle(p, won, sim, base_reward, bonuses=True):
    """RaceController.Apply ortak kisim: istatistik, perfect bonuslari, XP, gumus kutu."""
    p.races += 1
    if sim.launch_result == dc.LQ_PERFECT:
        p.pl += 1
    p.ps += sim.perfect_shifts
    if won:
        p.wins += 1
        if bonuses:
            b = 0
            if sim.launch_result == dc.LQ_PERFECT:
                b += g.perfect_launch_bonus(base_reward)
            if sim.perfect_shifts > 0:
                b += g.perfect_shift_bonus(base_reward, sim.perfect_shifts)
            p.cash += b
            p.income["bonus"] += b
    xp = (450 if won else 150) + sim.perfect_shifts * 20 + (50 if sim.launch_result == dc.LQ_PERFECT else 0)
    p.add_xp(xp)
    if won and p.races % 5 == 0:
        p.open_crate(1)


def grind(p, prof, strategy, rng):
    c = g.car(p.sel)
    seed = rng.randrange(1 << 30)
    mode = strategy
    skill = g.mode_skill("bet" if mode == "bet" else "quick")
    m = g.match_rival(p.pr(), c.Class, seed, skill)
    ai = g.ai_spec(m["car"], m["progress"])
    grip = g.TRACK_GRIPS[rng.randrange(4)]
    dist = 800 if rng.random() < 0.3 else 400
    br = g.base_reward(c.Class, p.pr(), m["pr"])
    if mode == "bet" and p.cash >= g.MIN_BET:
        limit = g.bet_limit(c.Class)
        want = min(limit, p.cash * BET_FRACTION[0])
        steps = [s for s in g.BET_STEPS if s <= limit and s <= p.cash]
        stake = max([s for s in steps if s <= want] or [steps[0]])
        # ScreenBet.RivalThinks: kacma olasiligi ve artirma
        adv = m["pr"] - p.pr() + m["skill"] * 20 - 10
        flee_p = g.flee_chance(stake, limit, adv)
        if rng.random() < flee_p:
            p.cash += stake
            p.income["kacti"] += stake
            p.claim_all()
            return
        idx = steps.index(stake)
        if adv > 8 and idx + 1 < len(steps) and rng.random() < 0.5:
            stake = steps[idx + 1]
        p.cash -= stake
        won, sim = race(p.spec(), ai, m["skill"], prof, rng, grip, dist, seed)
        if won:
            p.cash += 2 * stake
            p.income["bahis"] += stake
            p.betwins += 1
        else:
            p.income["bahis"] -= stake
        settle(p, won, sim, br)
        return
    won, sim = race(p.spec(), ai, m["skill"], prof, rng, grip, dist, seed)
    pay = br if won else br // 5
    p.cash += pay
    p.income["hizli"] += pay
    settle(p, won, sim, br)


BET_FRACTION = [0.25]

if __name__ == "__main__":
    variant = sys.argv[1] if len(sys.argv) > 1 else "before"
    if variant == "after":
        import tuning_after  # noqa: F401
    g.set_variant(variant)
    prof = sys.argv[2] if len(sys.argv) > 2 else "average"
    strat = sys.argv[3] if len(sys.argv) > 3 else "quick"
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 3
    res = []
    for sd in range(n):
        r = playthrough(prof, strat, seed=sd + 1, verbose=(sd == 0))
        res.append(r)
        print("tohum %d: bitti=%s yaris=%d nakit=%d arac=%s PR=%d seviye=%d" % (sd + 1, r["done"], r["races"], r["cash"], r["sel"], r["pr"], r["level"]))
        print("   gelir", r["income"], "gider", r["spent"])
        print("   rakip yenilme yaris no:", r["beaten_at"], "deneme:", r["attempts"])
    out = "career_%s_%s_%s.json" % (variant, prof, strat)
    json.dump(res, open(out, "w"), indent=1)
    g.save_disk()
