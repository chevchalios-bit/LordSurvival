"""Baut game/data/griffe.json aus den ausgelesenen Quellposen (griffe.py) und leitet Nahkampfgriffe ab.
stiel: Kraftgriff der rechten Hand am Gewehr-Pistolengriff (xidepunk AS_Rifle_Idle_Pose), Zeigefinger wie der
Mittelfinger um den Stiel gelegt statt am Abzug. Linke Hand am Stiel = gespiegelter rechter Griff
(Spiegeln im Handrahmen = Normale negieren). Aufruf: python griffe_bauen.py <roh.json> <ziel.json>"""
import sys, json, copy
roh = json.load(open(sys.argv[1]))
P = roh["posen"]
def spiegel(f): return {k: [[a, b, -c] for a, b, c in v] for k, v in f.items()}
r = copy.deepcopy(P["gewehr"]["r"]["finger"])
stiel = copy.deepcopy(r)
stiel["index"] = [[x[0] + 0.0, x[1], x[2]] for x in r["middle"]]
import math
def nachbeugen(f, grad):
    """Fingerglieder in der Beugeebene (Fingerrichtung -> Handfläche = -Normale) weiter einrollen."""
    o = {}
    for k, v in f.items():
        if k == "thumb": o[k] = v; continue
        o[k] = []
        for g, (a, b, c) in zip(grad, v):
            d = math.radians(g); o[k].append([a, round(b * math.cos(d) + c * math.sin(d), 5), round(c * math.cos(d) - b * math.sin(d), 5)])
    return o
faust = nachbeugen(stiel, (12, 30, 35))
quelle = f'{P["gewehr"]["r"]["quelle"]} Bild {P["gewehr"]["r"]["bild"]}'
out = {"_info": roh["_info"] + " Nahkampfgriffe abgeleitet mit tools/waffen/griffe_bauen.py.",
       "posen": {
           "gewehr": {s: {"quelle": P["gewehr"][s]["quelle"], "finger": P["gewehr"][s]["finger"]} for s in ("r", "l")},
           "stiel": {"r": {"quelle": quelle + ", Zeigefinger um den Stiel", "finger": stiel},
                     "l": {"quelle": "stiel r gespiegelt", "finger": spiegel(stiel)}},
           "faust": {"r": {"quelle": "stiel r, Finger weiter eingerollt", "finger": faust},
                     "l": {"quelle": "faust r gespiegelt", "finger": spiegel(faust)}},
       }}
json.dump(out, open(sys.argv[2], "w"), indent=1, ensure_ascii=False)
print("ok", list(out["posen"]))
