"""Meldet P30/P31-Ergebnisse im zweiten Blockindex an (game/assets/neue_bloecke/neue_bloecke.json).
- kopiert GLB nach game/assets/neue_bloecke/
- vorhandene IDs (heil) bleiben unangetastet (Lord 15.12.: gleiche ID, Gebaeude bleiben stabil), ausser --ersetzen
- Felder: pfad, masse_m, zustand, funktion, quelle; Leuchten zusaetzlich braucht_strom, licht, licht_zustand
Aufruf: python p30_anmelden.py <repo> <ergebnis.json> [...] [--ersetzen]"""
import json, os, shutil, sys

FUNKTION = {  # Lord 16.12. 11:44: Funktionsbloecke (statisch|animiert|container|station|anzeige)
    "werkzeugkasten": "container", "werkzeugwagen": "container", "werkzeugkiste": "container", "schweisswagen": "container",
    "lagerwagen": "container", "regal": "container", "kanister": "container", "fass_": "container",
    "saeulenbohrmaschine": "station", "tischbohrmaschine": "station", "schraubstock": "station", "kompressor": "statisch",
}


def funktion(bid):
    for k, v in FUNKTION.items():
        if k in bid: return v
    return "statisch"


def main(repo, dateien, ersetzen):
    ip = os.path.join(repo, "game/assets/neue_bloecke/neue_bloecke.json")
    idx = json.load(open(ip, encoding="utf-8")); teile = idx["teile"]
    neu = alt = 0
    for d in dateien:
        for bid, e in json.load(open(d)).items():
            ziel = os.path.join(repo, "game/assets/neue_bloecke", bid + ".glb")
            if bid in teile and not ersetzen:
                alt += 1; continue
            shutil.copy(e["pfad"], ziel)
            t = {"pfad": f"res://assets/neue_bloecke/{bid}.glb", "masse_m": e["masse_m"], "zustand": e["zustand"],
                 "funktion": funktion(bid), "quelle": "Poly Haven CC0, Zustaende Block-Bauer 3 (p30/p31)"}
            for k in ("braucht_strom", "licht", "licht_zustand"):
                if k in e: t[k] = e[k]
            teile[bid] = t; neu += 1
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"neu/ersetzt {neu}, vorhanden belassen {alt}, Index {len(teile)}")


if __name__ == "__main__":
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(a[0], a[1:], "--ersetzen" in sys.argv)
