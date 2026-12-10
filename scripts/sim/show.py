# Sonuc dosyasini kisa tablolar halinde yazdirir: python3 show.py before|after [bolumler]
import json, sys
R = json.load(open("results_%s.json" % sys.argv[1]))
parts = sys.argv[2].split(",") if len(sys.argv) > 2 else ["cars", "windows", "launch", "reward", "cont", "win", "career"]
if "cars" in parts and "cars" in R:
    print("car          st     PR   t400  t800  trap  z100 vmax   TS    mu   perf  good  avg   bad")
    for r in R['cars']:
        print("%-12s %-5s %4d %5.2f %5.2f %5.0f %4.2f %4.0f %5.2f %4.2f %5.2f %5.2f %5.2f %5.2f" % (r['car'], r['stage'], r['pr'], r['t400'], r['t800'], r['trap'], r['z100'], r['vmax'], r['ts'], r['mu'], r['t_perfect'], r['t_good'], r['t_average'], r['t_bad']))
if "windows" in parts and "windows" in R:
    for w in R['windows']:
        print(w['car'], w['stage'], "min", w['min_perfect'], [x[2] for x in w['gears']])
if "launch" in parts and "launch" in R:
    for k, v in R['launch'].items():
        print(k, {a: round(b, 2) for a, b in v.items()})
if "reward" in parts and "reward" in R:
    for r in R['reward']:
        p = r['perfect']
        print("%-12s perf %.2f | goodL %+.2f bog %+.2f spin %+.2f | goodSh %+.2f earlySh %+.2f | noN %+.2f bogN %+.2f allgood %+.2f | ant %s | react %s" % (
            r['car'], p, r['good_launch'] - p, r['bog_launch'] - p, r['spin_launch'] - p, r['good_shifts'] - p, r['early_shifts'] - p, r['no_nitro'] - p, r['bog_with_nitro'] - p, r['all_good'] - p,
            {k: (round(v[0] - p, 2) if not v[1] else "DQ") for k, v in r['anticipate'].items()}, {k: round(v - p, 2) for k, v in r['react'].items()}))
if "cont" in parts and "continuity" in R:
    for r in R['continuity']:
        print(r)
if "win" in parts and "win" in R:
    for k, v in R['win'].items():
        print("%-18s %.2f" % (k, v))
    print({k: round(v, 2) for k, v in sorted(R['win_breakdown'].items())})
    print({k: round(v, 2) for k, v in sorted(R['win_percar_avg'].items())})
if "career" in parts and "career_matrix" in R:
    for r in R['career_matrix']:
        good = sorted([x for x in r['res']['average'] if x[2] >= 0.5], key=lambda x: x[0])
        print(r['idx'], r['name'], r['car'], r['prog'], r['skill'], r['pr'], r['dist'], "%.2f" % r['rival_perfect'], "avg>=50%:", [(a, b, round(c, 2)) for a, b, c in good][:12])
