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
    ("spind", "container", 12, "spind"),                    # P53 Spinde (Tuer = tuer_n)
    ("karton_stapel", "container", 10, "lager_karton"),     # P57 Kartons (Klappen = tuer_1..4)
    ("karton", "container", 6, "lager_karton"),
    ("leitkegel", "statisch", 0, None), ("leitbake", "statisch", 0, None),
    ("werkstattschrank", "container", 24, "werkstatt_lager"),
    ("blechschrank", "container", 10, "werkstatt_lager"),
    ("stahlkiste", "container", 16, "werkstatt_lager"),
    ("transportkiste_militaer", "container", 12, "militaer"),
    ("transportkiste", "container", 12, "einsatz"),
    ("aktenschrank", "container", 16, "buero"),
    ("schubladenschrank", "container", 20, "werkstatt_kleinteile"),
    ("oelfass_rack", "container", 8, "werkstatt_oel"),  # liegende Faesser im Regal (Lord 18:47: alles, was Container sein kann)
    ("kassentheke_klappe", "statisch", 0, None),      # Durchgang (Klappe + Pendeltuer), kein Stauraum
    ("kassentheke", "container", 16, "laden_kasse"),
    ("kuehlschrank_glastuer_3tuer", "container", 42, "laden_kuehlung"),
    ("kuehlschrank_glastuer_2tuer", "container", 30, "laden_kuehlung"),
    ("kuehlschrank", "container", 18, "laden_kuehlung"),
    ("eistruhe", "container", 20, "laden_tiefkuehl"),
    ("ladenregal", "container", 24, "laden_regal"),
    ("werkbank_rostig", "station", 0, None),
    ("reifenmontiermaschine", "station", 0, None), ("wuchtmaschine", "station", 0, None),          # Original: offener Tisch ohne Schublade (Lord 18:44), Station ohne Stauraum
    ("werkbank", "station", 24, "werkstatt_werkzeug"),
    ("lagerwagen", "container", 30, "werkstatt_lager"),
    ("werkzeugwagen", "container", 20, "werkstatt_werkzeug"),
    ("werkzeugkasten", "container", 12, "werkstatt_werkzeug"),
    ("werkzeugkiste", "container", 8, "werkstatt_werkzeug"),
    ("schweisswagen", "container", 9, "werkstatt_schweissen"),
    ("zapfsaeule", "container", 2, "treibstoff"),           # Lord 18:47: Behaelter-Moeglichkeit vorbereiten (Kraftstoff im Geraet)
    ("generator_tragbar", "container", 1, "treibstoff"),
    ("kompressor", "container", 2, "werkstatt_druckluft"),
    ("reifenregal", "container", 10, "werkstatt_reifen"),   # offenes Lagerregal (Reifen/Raeder)
    ("regal", "container", 24, "werkstatt_lager"),
    ("elektroherd", "container", 8, "kueche"),   # Backofen (Tuer klappt nach unten) + Schublade, Audit C6
    ("kanister", "container", 4, "treibstoff"),
    ("fass_", "container", 6, "fass"),
    ("hebebuehne", "station", 0, None),   # Fahrzeug-Wartung (Master v19 Kap. Fahrzeuge), animiert hub_n
    ("saeulenbohrmaschine", "station", 0, None), ("tischbohrmaschine", "station", 0, None), ("schraubstock", "station", 0, None),
]
ZERSTOERT_SLOTS = 0.5   # zerstoerte Behaelter: halbe Slotzahl (Fach/Tuer weg), umgekippt bleibt voll

ERSETZEN = {"ls_block_kaefigleuchte_industrie_1x1", "ls_block_kaefigleuchte_industrie_1x1_zerbrochen", "ls_block_werkzeugwagen_gruen_1x1", "ls_block_hallenleuchte_haengend_1x1", "ls_block_hallenleuchte_haengend_1x1_abgehaengt", "ls_block_hallenleuchte_haengend_1x1_zerbrochen", "ls_block_elektroherd_1x1", "ls_block_kfz_werkbank_rollschrank_2x2", "ls_block_kfz_reifenregal_2x2", "ls_block_werkbank_rostig_1x1", "ls_block_hallenleuchte_emaille_1x1"}   # Bestand war ganzer Baukasten (BB1 16.12.: gleiche ID ersetzen)
EIGENBAU = ("werkbank", "kassentheke", "kuehlschrank", "eistruhe", "ladenregal", "hebebuehne_2saeulen", "preismast", "preisstele", "schild_")


# Lord 16.12. 18:47: alles, was Container oder Crafting-Station sein koennte, vorbereiten (Spiellogik macht der Spiel-Thread).
# Schema (BB1/vorab_pruefung): "station": {"art", "stufe"}, "braucht_strom", "strom_fallback": keiner|handkurbel|gas|feuer,
# "verbrauch_w" (realistisch), Kuehlgeraete "kuehlt_inhalt": true. (Schluessel, Station-Art oder None, Strom-Watt oder 0, Fallback, Zusatz)
GERAETE = [
    ("elektroherd", "kochen", 2000, "keiner", {"station_auch": ["backen"]}),
    ("kuehlschrank", "kuehlen", 350, "keiner", {"kuehlt_inhalt": True}),
    ("eistruhe", "kuehlen", 300, "keiner", {"kuehlt_inhalt": True, "tiefkuehl": True}),
    ("reifenmontiermaschine", "werkbank", 1100, "keiner", {"spezial": "reifen", "braucht_druckluft": True}),
    ("wuchtmaschine", "werkbank", 400, "keiner", {"spezial": "auswuchten"}),
    ("kfz_werkbank", "werkbank", 0, None, {}),
    ("werkbank", "werkbank", 0, None, {}),
    ("saeulenbohrmaschine", "werkbank", 750, "keiner", {"spezial": "bohren"}), ("tischbohrmaschine", "werkbank", 350, "keiner", {"spezial": "bohren"}),
    ("schraubstock", "werkbank", 0, None, {}),
    ("hebebuehne", "werkbank", 3000, "keiner", {"spezial": "fahrzeug"}),
    ("schweisswagen", "schmiede", 0, "gas", {"spezial": "schweissen"}),
    ("kompressor", None, 2200, "keiner", {"spezial": "druckluft"}),
    ("generator_tragbar", None, 0, None, {"erzeugt_strom_w": 2000, "treibstoff": "benzin"}),
    ("zapfsaeule", None, 750, "keiner", {"spezial": "tanken"}),
    ("kassentheke_gerade", None, 60, "keiner", {"spezial": "kasse"}),
    ("hallenleuchte", None, 72, "keiner", {}), ("kaefigleuchte", None, 60, "keiner", {}), ("sicherheitsleuchte", None, 50, "keiner", {}),
    ("wandleuchte", None, 40, "keiner", {}), ("rohrleuchte", None, 40, "keiner", {}), ("tankdach_feld_leuchte", None, 150, "keiner", {}),
    ("schild_tankstelle_dach", None, 200, "keiner", {}), ("preismast", None, 300, "keiner", {}), ("preisstele", None, 150, "keiner", {}),
]


def geraet_felder(bid, t):
    """Station-/Strom-Felder nach Schema setzen (rueckwirkend auf alle Zugaenge anwendbar)."""
    for k, art, watt, fb, extra in GERAETE:
        if k not in bid: continue
        tot = t.get("zustand") == "zerstoert"
        if art:
            t["station"] = {"art": art, "stufe": 1}
            if extra.get("station_auch"): t["station"]["auch"] = extra["station_auch"]
            if t.get("funktion") in (None, "statisch"): t["funktion"] = "station"
        if watt:
            t["braucht_strom"] = True; t["verbrauch_w"] = watt; t["strom_fallback"] = fb
        elif fb == "gas":
            t["braucht_strom"] = False; t["strom_fallback"] = "gas"
        if extra.get("spezial"): t["spezial"] = extra["spezial"]   # Funktion ausserhalb StationKind (Spiel-Thread: tanken, kasse, druckluft ...)
        if not art:
            t.pop("station", None)
            if t.get("funktion") == "station": t["funktion"] = "container" if t.get("container") else "statisch"
        for x in ("kuehlt_inhalt", "tiefkuehl", "erzeugt_strom_w", "treibstoff", "braucht_druckluft"):
            if x in extra: t[x] = extra[x]
        if watt and "licht_zustand" not in t:   # an/aus vorbereitet: Standard aus, zerstoert dauerhaft aus (Emissionsmaterial "_an" folgt je Geraet)
            t["an_aus"] = {"standard": "aus", "defekt": tot}
        if tot: t["station_defekt"] = True   # zerstoert: Station/Geraet ohne Funktion, Container bleibt (halbe Slots)
        return t
    return t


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
            teile[bid] = geraet_felder(bid, t); neu += 1
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"neu/ersetzt {neu}, vorhanden belassen {alt}, Zugaenge {len(teile)}")


OFFEN = ("oelfass_rack", "werkzeugwagen", "ladenregal", "regal_", "lagerwagen", "kassentheke_ecke", "kassentheke_ende", "kassentheke_gerade")   # offene Faecher ohne Tuer
DECKEL = ("fass_", "kanister", "werkzeugkasten", "werkzeugkiste", "schweisswagen", "zapfsaeule", "generator", "kompressor")   # Zugang per Deckel/Klappe im UI


# Remaster (Lord 16.12. 20:03): Texturquelle des Originals, Praefix der ID -> cc0:<scan> | fab-angeglichen:<cc0-scan>
TEXTUR_QUELLE = {
    "ls_block_werkzeugwagen_gruen": "cc0:polyhaven/tool_cart (Original-Textur)",
    "ls_block_elektroherd": "cc0:polyhaven/electric_stove (Original-Textur)",
    "ls_block_kaefigleuchte_industrie": "cc0:polyhaven/industrial_caged_sconce (Original-Textur)",
    "ls_block_hallenleuchte_haengend": "cc0:eigene Lackkacheln aus polyhaven-Scans (Original-Texturen beim PC angefragt)",
    "ls_block_kfz_werkbank_rollschrank": "cc0:polyhaven/plywood, bench_vice_01, metal_toolbox + eigene Lackkacheln (Original-Texturen beim PC angefragt)",
    "ls_block_kfz_reifenregal": "cc0:polyhaven/old_tyre + eigene Lackkacheln (Original-Texturen beim PC angefragt)",
    "ls_block_werkbank_rostig": "fab-angeglichen:polyhaven/rusty_metal_02 (p49_texturen.py: Platte rot abgeplatzt, Beine grau; Messwerte HERKUNFT.md BB1)",
}


def alle_nachziehen(repo):
    """Rueckwirkend: Station-/Strom-/Container-Felder fuer alle Zugaenge neu setzen (Lord 16.12. 18:47)."""
    ip = os.path.join(repo, "game/assets/neue_bloecke/zugaenge_bb3.json"); idx = json.load(open(ip, encoding="utf-8"))
    for bid, t in idx["teile"].items():
        f, slots, beute = funktion(bid)
        if not slots and f != "container" and t.pop("container", None) is not None:   # Regel ohne Stauraum (z. B. Werkbank rostig) -> altes Feld weg
            pass
        if slots and "container" not in t:
            t["container"] = {"slots": max(1, int(slots * (ZERSTOERT_SLOTS if t.get("zustand") == "zerstoert" else 1))), "beute": beute}
            if t.get("funktion") in (None, "statisch"): t["funktion"] = "container"
        geraet_felder(bid, t)
        for k, v in TEXTUR_QUELLE.items():
            if bid.startswith(k): t["textur_quelle"] = v
        c = t.get("container")
        if c and "animiert" not in t:
            if any(k in bid for k in OFFEN): c["offen"] = True
            elif any(k in bid for k in DECKEL): c["zugang"] = "deckel"
    json.dump(idx, open(ip, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("Felder nachgezogen", len(idx["teile"]))


if __name__ == "__main__":
    if "--nachziehen" in sys.argv:
        alle_nachziehen([x for x in sys.argv[1:] if not x.startswith("--")][0]); sys.exit(0)
    a = [x for x in sys.argv[1:] if not x.startswith("--")]
    main(a[0], a[1:], "--ersetzen" in sys.argv)
