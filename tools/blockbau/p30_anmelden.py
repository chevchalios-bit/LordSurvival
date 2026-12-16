"""Schreibt P30-P35-Ergebnisse als Zugangsliste game/assets/neue_bloecke/zugaenge_bb3.json (Absprache BB1 16.12.:
neue_bloecke.json wird auf dem PC aus dem Masterkatalog erzeugt, BB1 mischt die Liste mit --nur-zugaenge ein).
- kopiert GLB nach game/assets/neue_bloecke/
- vorhandene IDs (heil) bleiben unangetastet (Lord 15.12.: gleiche ID, Gebaeude bleiben stabil), ausser --ersetzen
- Felder: pfad, masse_m, zustand, funktion, quelle; Leuchten zusaetzlich braucht_strom, licht, licht_zustand
Aufruf: python p30_anmelden.py <repo> <ergebnis.json> [...] [--ersetzen]"""
import json, os, shutil, sys

import struct

# Lord 16.12. 11:44 Funktionsbloecke; 11:36: alles, was ein Behaelter ist (Schraenke, Kisten, Kommoden, Theken, Regale ...),
# ist ein Container zum Lagern und fuer Beute -> "container": {slots, beute}. Werkbank = Station UND Container (Schubladen).
# (Schluessel, Funktion, Slots, Beutegruppe) - erster Treffer gilt, Reihenfolge spezifisch -> allgemein.
REGELN = [
    ("kassentheke_klappe", "statisch", 0, None),      # Durchgang (Klappe + Pendeltuer), kein Stauraum
    ("kassentheke", "container", 16, "laden_kasse"),
    ("kuehlschrank_glastuer_3tuer", "container", 42, "laden_kuehlung"),
    ("kuehlschrank_glastuer_2tuer", "container", 30, "laden_kuehlung"),
    ("kuehlschrank", "container", 18, "laden_kuehlung"),
    ("eistruhe", "container", 20, "laden_tiefkuehl"),
    ("ladenregal", "container", 24, "laden_regal"),
    ("werkbank", "station", 24, "werkstatt_werkzeug"),
    ("lagerwagen", "container", 30, "werkstatt_lager"),
    ("werkzeugwagen", "container", 20, "werkstatt_werkzeug"),
    ("werkzeugkasten", "container", 12, "werkstatt_werkzeug"),
    ("werkzeugkiste", "container", 8, "werkstatt_werkzeug"),
    ("schweisswagen", "container", 9, "werkstatt_schweissen"),
    ("regal", "container", 24, "werkstatt_lager"),
    ("elektroherd", "container", 8, "kueche"),   # Backofen (Tuer klappt nach unten) + Schublade, Audit C6
    ("kanister", "container", 4, "treibstoff"),
    ("fass_", "container", 6, "fass"),
    ("hebebuehne", "station", 0, None),   # Fahrzeug-Wartung (Master v19 Kap. Fahrzeuge), animiert hub_n
    ("saeulenbohrmaschine", "station", 0, None), ("tischbohrmaschine", "station", 0, None), ("schraubstock", "station", 0, None),
]
ZERSTOERT_SLOTS = 0.5   # zerstoerte Behaelter: halbe Slotzahl (Fach/Tuer weg), umgekippt bleibt voll

ERSETZEN = {"ls_block_kaefigleuchte_industrie_1x1", "ls_block_kaefigleuchte_industrie_1x1_zerbrochen", "ls_block_werkzeugwagen_gruen_1x1", "ls_block_hallenleuchte_haengend_1x1", "ls_block_hallenleuchte_haengend_1x1_abgehaengt", "ls_block_hallenleuchte_haengend_1x1_zerbrochen", "ls_block_elektroherd_1x1", "ls_block_kfz_werkbank_rollschrank_2x2"}   # Bestand war ganzer Baukasten (BB1 16.12.: gleiche ID ersetzen)
EIGENBAU = ("werkbank", "kassentheke", "kuehlschrank", "eistruhe", "ladenregal", "hebebuehne_2saeulen", "preismast", "preisstele", "schild_")


def funktion(bid):
    for k, f, slots, beute in REGELN:
        if k in bid: return f, slots, beute
    return "statisch", 0, None


def glb_knoten(pfad):
    """Knotennamen und Animationsnamen aus dem GLB-JSON (ohne Godot/Blender)."""
    d = open(pfad, "rb").read(); n = struct.unpack("<I", d[12:16])[0]; j = json.loads(d[20:20 + n])
    return [x.get("name", "") for x in j.get("nodes", [])], [a.get("name", "") for a in j.get("animations", [])]


def main(repo, dateien, ersetzen):
    bestand = json.load(open(os.path.join(repo, "game/assets/neue_bloecke/neue_bloecke.json"), encoding="utf-8"))["teile"]
    ip = os.path.join(repo, "game/assets/neue_bloecke/zugaenge_bb3.json")
    idx = json.load(open(ip, encoding="utf-8")) if os.path.exists(ip) else {"teile": {}}
    teile = idx["teile"]
    neu = alt = 0
    for d in dateien:
        for bid, e in json.load(open(d)).items():
            ziel = os.path.join(repo, "game/assets/neue_bloecke", bid + ".glb")
            if bid in bestand and not (ersetzen or bid in ERSETZEN):
                alt += 1; continue
            shutil.copy(e["pfad"], ziel)
            f, slots, beute = funktion(bid)
            eigen = any(k in bid for k in EIGENBAU)
            t = {"pfad": f"res://assets/neue_bloecke/{bid}.glb", "masse_m": e["masse_m"], "zustand": e["zustand"], "funktion": f,
                 "quelle": "Eigenbau Block-Bauer 3 (p32-p39), Texturen Poly Haven CC0 / eigene Schildgrafik" if eigen else "Poly Haven CC0, Zustaende Block-Bauer 3 (p30/p31)"}
            if slots:
                t["container"] = {"slots": max(1, int(slots * (ZERSTOERT_SLOTS if e["zustand"] == "zerstoert" else 1))), "beute": beute}
            knoten, anims = glb_knoten(ziel)
            if "open" in anims:   # Knotenregel wie Tueren: Clips open/close, Ruhelage zu
                t["animiert"] = {"clips": ["open", "close"], "knoten": sorted(k for k in knoten if k.startswith(("tuer_", "schublade_", "hub_")))}
            for k in ("braucht_strom", "licht", "licht_zustand", "tausch", "einbaulage"):
                if k in e: t[k] = e[k]
            if bid in bestand: t["ersetzt_bestand"] = True
            teile[bid] = t; neu += 1
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"neu/ersetzt {neu}, vorhanden belassen {alt}, Zugaenge {len(teile)}")


if __name__ == "__main__":
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(a[0], a[1:], "--ersetzen" in sys.argv)
