# "after" varyanti: bu calismada C# tarafina uygulanan tum denge degisiklikleri (tek kaynak).
# Import edildiginde isr_game / drag_core tablolarini doldurur.
import hashlib
import json
import isr_game as g
import drag_core as dc

# --- 1) Katalog sureleri: tek PR->sure egrisi (stok noktalarina dogrusal uyum, artiklar <= 0.11 sn)
#     t(PR) = 17.106 - 0.0080525 * PR  ->  ayni PR = ayni kusursuz sure (eslestirme adil, sinif ici sirali)
def t_of_pr(pr):
    return round(17.106 - 0.0080525 * pr, 2)


CAT = []
for (cid, name, cls, spr, mpr, ss, ms, cur, price) in g.CATALOG_BEFORE:
    CAT.append((cid, name, cls, spr, mpr, t_of_pr(spr), t_of_pr(mpr), cur, price))
g.CATALOG["after"] = CAT

# --- 2) DragCarSpec varsayilanlari
g.SPEC_OVERRIDES["after"] = dict(
    SpinRpmFlare=0.06,          # gosterge patinajda %22 yerine %6 sicrar (yanlis "erken vites" engellenir)
    ShiftGraceSec=0.06,         # yesil bolgeye 60 ms erken/gec basis da kusursuz sayilir
    FalseStartRollM=0.15,       # CIK'tan once 15 cm'den fazla yuvarlanma = hatali kalkis
    NitroRampSec=0.15,          # nitro itkisi 0.15 sn'de devreye girer/cikar
    StageRpmRisePerSec=3600.0,  # 5000 -> 3600: kalkis devrini tutmak telefonda kolaylasir
    StageRpmFallPerSec=2600.0,  # 3000 -> 2600
    LaunchPerfectMin=0.66, LaunchPerfectMax=0.80,   # 0.68-0.78 -> 0.66-0.80
    LaunchGoodMin=0.56, LaunchGoodMax=0.88,         # 0.58-0.86 -> 0.56-0.88
    LaunchPerfectMult=1.15, LaunchBogMult=0.86, LaunchWheelSpinMult=0.80, LaunchBonusSec=1.2,   # kalkis odulu belirgin
)
NITRO_ACC = 2.6   # NitroForceN = kutle * 2.6 (3.4'ten): nitro kalkisi/vitesi gereksiz kilmasin


def spec_hook(s, cid):
    n = len(s.GearRatios)
    s.NitroChargePerPerfect = 1.25 / n        # vites sayisindan bagimsiz nitro dolumu
    s.NitroForceN = s.MassKg * NITRO_ACC
    if s.Drive == dc.FWD:
        s.RearWeightShare = 0.38              # onden cekisli: on aks yuku %62 (cekis siniri)


g.AFTER_HOOK["fn"] = spec_hook
# lastik siniri yukseltme ilerlemesiyle artar (Lastik/Suspansiyon): 1.45 -> 1.75
g.MU_CAP["after"] = lambda prog: 1.45 + 0.30 * prog

# --- 3) Yapay zeka
# kilitli kalkista oyuncunun tepkisi 0: rakip de buna yakin kalkar (yoksa her beceride %92-99 oyuncu kazaniyordu)
g.AI_PARAMS["after"] = dict(g.AI_PARAMS["before"], react_lo=0.12, react_hi=0.0, react_rand_lo=0.08, react_rand_hi=0.01)

# GameFlow: mod bazinda rakip becerisi (skillBase + U[0,0.2])
g.MODE_SKILL["after"] = {"quick": 0.55, "bet": 0.55, "daily": 0.62, "pink": 0.55, "fourp": (0.48, 0.08)}

# --- 4) Ekonomi
g.ECON["after"] = dict(g.ECON["before"])
# Yukseltme: 1.38^(Lv-1) ustel artis bir B aracini tam yukseltmeyi 4.3 M (aracin 50 kati) yapiyordu.
# Yeni: taban B 5000 / A 16000 / S 40000, artis 1.20 -> tam yukseltme B ~0.83 M, A ~2.7 M, S ~6.7 M
g.ECON["after"]["base_part_cost"] = {g.S: 40000, g.A: 16000, g.B: 5000}
g.ECON["after"]["cost_growth"] = 1.20

# --- 5) Kariyer
# rakip PR'i duzgun artar (460 -> 960), beceri 0.25 -> 0.70; son rakip maks kuzgun_s9 ile ortalama oyuncuya yenilir
_CAR = [
    ("kivilcim_88", 0.00, 0.25), ("yildirim_hb", 0.05, 0.30), ("doruk_20t", 0.10, 0.35), ("zumrut_r", 0.20, 0.40),
    ("yanki_q", 0.35, 0.45), ("bozkurt_x", 0.45, 0.50), ("koray_v8", 0.20, 0.52), ("tufan_k8", 0.35, 0.55),
    ("ayaz_gt", 0.40, 0.58), ("pars_400", 0.60, 0.60), ("ruzgar_s", 0.60, 0.62), ("safak_v10", 0.75, 0.64),
    ("kuzgun_s9", 0.30, 0.66), ("kuzgun_s9", 0.55, 0.68), ("poyraz_zr", 0.40, 0.70)]
g.CAREER["after"] = [(b[0], c[0], c[1], c[2], b[4], b[5], b[6]) for b, c in zip(g.CAREER_BEFORE, _CAR)]

_cfg = json.dumps([g.SPEC_OVERRIDES["after"], [g.MU_CAP["after"](x / 4) for x in range(5)], "fwd.38", "nitro1.25/n", NITRO_ACC, "clutchblock"], sort_keys=True)
g.CALIB_TAG["after"] = hashlib.md5(_cfg.encode()).hexdigest()[:8]
