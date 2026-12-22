"""Compare Fluide, la vérité du faux jeu et PresentMon. Échoue si l'écart de FPS dépasse 3 %."""
import csv
import json
import statistics
import sys

fluide, verite, presentmon = sys.argv[1:4]


def stats(d):
    d = sorted(d)
    med = statistics.median(d)
    p = .99 * (len(d) - 1)
    c = d[int(p)] + (d[min(int(p) + 1, len(d) - 1)] - d[int(p)]) * (p - int(p))
    return 1000 * len(d) / sum(d), 1000 / c, 60000 * sum(x > 25 and x > 2.5 * med for x in d) / sum(d)


f = json.load(open(fluide, encoding="utf-8-sig"))
print(json.dumps(f, indent=1, ensure_ascii=False))
if f["erreur"]:
    sys.exit("Fluide : " + f["erreur"])
s = f["test"]["stats"]
lignes = {"Fluide": (s["FpsMoyen"], s["UnPourcentBas"], s["SaccadesParMinute"])}
t = [float(x) for x in open(verite)]
lignes["Verite"] = stats([b - a for a, b in zip(t, t[1:])])
try:
    r = list(csv.DictReader(open(presentmon, encoding="utf-8-sig")))
    col = next(c for c in ("MsBetweenPresents", "msBetweenPresents", "FrameTime") if c in r[0])
    lignes["PresentMon"] = stats([float(x[col]) for x in r if x[col] != "NA" and float(x[col]) > 0])
except (OSError, IndexError, StopIteration) as e:
    print("PresentMon indisponible :", repr(e), r[0].keys() if "r" in globals() and r else "")
ok = True
print(f"{'':12}{'FPS':>8}{'1% bas':>8}{'saccades/min':>14}")
for n, (a, b, c) in lignes.items():
    ecart = abs(lignes["Fluide"][0] - a) / a
    ok &= ecart < .03
    print(f"{n:12}{a:8.2f}{b:8.2f}{c:14.1f}   ecart FPS {ecart:.2%}")
print(f"Cout de Fluide : {f['fluideProcesseur']:.2f} % du processeur, {f['fluideRamMo']:.0f} Mo")
sys.exit(0 if ok else "Ecart trop grand")
