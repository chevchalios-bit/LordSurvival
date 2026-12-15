import os
#!/usr/bin/env python3
"""Pflegt GLB-Bloecke, die auf dem PC liegen, aber noch nicht im Masterkatalog stehen, in LORDSURVIVAL_BLOCK_MASTERKATALOG.json nach
(Welle 14 Vordaecher/Markisen/Schaufenster, Dachrinnen/Fallrohre K1, Attika K1, spaeter neue Pakete des Block-Bauers).
Aufruf: python tools/katalog_nachpflegen.py [--pc-root I:/LordSurvival] [--trocken]
Bei mehreren Kopien gleichen Namens gewinnt die neueste Datei (Remaster). Vorher wird der Katalog nach _neue_bloecke/_backup_katalog_vor_nachpflege_<datum>/ gesichert.
Masse kommen aus der Bounding-Box der GLB (POSITION-Accessor), Animationen aus dem GLB-JSON. Nur Standardbibliothek."""
import argparse, glob, json, os, shutil, struct, datetime

SKIP = ("_backup", "pruefung", "preview", "szenen", "werk/", "_arbeit", "vorschau")

def glb_json(p):
    with open(p, "rb") as f:
        h = f.read(12)
        if h[:4] != b"glTF": return None
        n, t = struct.unpack("<II", f.read(8))
        return json.loads(f.read(n).decode("utf-8"))

def _versatz(g):
    """Summe der Knoten-Translationen je Mesh (nur Translation, Ruhepose)."""
    v = {}
    def walk(i, t):
        n = g["nodes"][i]; t = [t[k] + n.get("translation", [0, 0, 0])[k] for k in range(3)]
        if "mesh" in n: v.setdefault(n["mesh"], t)
        for c in n.get("children", []): walk(c, t)
    for r in g["scenes"][g.get("scene", 0)]["nodes"]: walk(r, [0, 0, 0])
    return v

def bbox(g):
    mn = [1e9] * 3; mx = [-1e9] * 3; vs = _versatz(g)
    colm = {n.get("mesh") for n in g.get("nodes", []) if "mesh" in n and "col" in n.get("name", "").lower().split("_mesh")[-1]}
    for mi, m in enumerate(g.get("meshes", [])):
        if mi in colm: continue
        for pr in m.get("primitives", []):
            a = g["accessors"][pr["attributes"]["POSITION"]]
            o = vs.get(mi, [0, 0, 0])
            for i in range(3):
                mn[i] = min(mn[i], a["min"][i] + o[i]); mx[i] = max(mx[i], a["max"][i] + o[i])
    if mn[0] > 1e8: return [0, 0, 0], [0, 0, 0]
    return mn, mx

import glob as _g
VEREDELT = {os.path.basename(f)[:-4] for w in ('welle20_veredelung', 'welle21_props2', 'welle23_fab2', 'welle24_fab3', 'welle26_fab4', 'welle27_fab5', 'welle29_leuchten2', 'welle30_friedhof', 'welle31_kurbel') for f in _g.glob('I:/LordSurvival/_neue_bloecke/' + w + '/glb/*.glb')}

def klassifiere(i):
    if i in VEREDELT or i.startswith(("ls_block_kompressor_alt", "ls_block_werkzeugwagen_gruen", "ls_block_werkbank_rostig", "ls_block_fass_", "ls_block_kanister_gruen", "ls_block_reifen_alt", "ls_block_reifen_haufen")): return ("Veredelt Fab/PH", ["Werkstatt", "Tankstelle", "Industrie/Fabrik", "Bauernhof", "Laden/Supermarkt"], "AAA-Prop (Poly Haven CC0 / Fab)")
    if "zapfsaeule" in i or "zapfinsel" in i or "waschanlage" in i or "domschacht" in i or "luftdruck" in i or "entlueftungsrohr" in i or "propan_tank" in i or "gasflaschen_rack" in i: return ("Tankstellen-Technik", ["Tankstelle"], "Zapfanlage/Tank")
    if "automat" in i or "eistruhe" in i or "tiefkuehl" in i or "kuehltheke" in i or "zeitungsstaender" in i: return ("Möbel/Gerät", ["Tankstelle", "Laden/Supermarkt"], "Automat/Kühlgerät")
    if i.startswith("ls_block_wc_"): return ("Ausstattung innen", ["Tankstelle", "Gastronomie", "Büro"], "WC")
    if "notaus" in i or "feuerloescher" in i or "flutlicht" in i or "laterne_vordach" in i or "muelleimer" in i or "scheibenwaescher" in i or "sandbox" in i: return ("Ausstattung außen", ["Tankstelle", "Werkstatt"], "Zubehör")
    if "kiosk_schiebefenster" in i or "stahltuer_lager" in i: return ("Fenster/Tür", ["Tankstelle", "Laden/Supermarkt"], "Kiosk/Lagertür")
    if "schild_hinweis" in i: return ("Schild/Werbung", ["Tankstelle", "Werkstatt"], "Hinweisschild")
    if "regal_laden" in i: return ("Möbel/Regal", ["Laden/Supermarkt", "Tankstelle"], "Ladenregal")
    if "werkbank" in i or "werkzeugwagen" in i or "kompressor" in i: return ("Ausstattung innen", ["Werkstatt", "Industrie/Fabrik", "Bauernhof"], "Werkstattgerät")
    if "fass_" in i or "kanister" in i or "reifen" in i: return ("Streugut", ["Werkstatt", "Tankstelle", "Industrie/Fabrik", "Bauernhof"], "Fass/Kanister/Reifen")
    if "hausnummer" in i or "wandleuchte_haus" in i: return ("Fassade Zubehör", ["Wohnhaus", "Bauernhof", "Büro", "Laden/Supermarkt"], "Hausnummer/Wandleuchte")
    if "vordach" in i and "blende" not in i or "markise" in i: return ("Dach/Aufbau", ["Tankstelle", "Werkstatt", "Laden/Supermarkt", "Gastronomie"], "Vordach/Markise")
    if "schaufenster" in i: return ("Fenster", ["Laden/Supermarkt", "Gastronomie", "Büro"], "Schaufenster")
    if "dachrinne" in i or "fallrohr" in i: return ("Dach/Aufbau", ["Wohnhaus", "Bauernhof", "Laden/Supermarkt", "Industrie/Fabrik"], "Entwässerung")
    if "attika" in i: return ("Dach/Aufbau", ["Laden/Supermarkt", "Industrie/Fabrik", "Büro", "Wohnhaus"], "Dachabschluss")
    if "stuetze" in i: return ("Stütze/Träger", ["Tankstelle", "Werkstatt", "Industrie/Fabrik", "Laden/Supermarkt"], "Stahlstütze")
    if "blende" in i: return ("Dach/Aufbau", ["Tankstelle", "Werkstatt", "Industrie/Fabrik"], "Vordach-Blende")
    if "eckpfeiler" in i or "abschlussprofil" in i or "fassade" in i: return ("Fassade", ["Wohnhaus", "Laden/Supermarkt", "Büro", "Werkstatt"], "Fassade")
    if "rolltor" in i: return ("Tor/Tür", ["Werkstatt", "Industrie/Fabrik", "Feuerwehr", "Laden/Supermarkt"], "Rolltor/Kasten")
    if "leuchte" in i: return ("Licht", ["Tankstelle", "Werkstatt", "Industrie/Fabrik", "Laden/Supermarkt"], "Leuchte")
    if "preismast" in i or "preisstele" in i: return ("Schild/Werbung", ["Tankstelle"], "Preisanzeige")
    if "gasflasche" in i: return ("Ausstattung außen", ["Tankstelle", "Laden/Supermarkt"], "Gasflaschenkäfig")
    if "poller" in i or "radstopper" in i or "rammschutz" in i or "prellbock" in i: return ("Ausstattung außen", ["Tankstelle", "Werkstatt", "Laden/Supermarkt", "Industrie/Fabrik"], "Poller/Anfahrschutz")
    if "zaun" in i: return ("Zaun", ["Werkstatt", "Industrie/Fabrik", "Tankstelle", "Bauernhof"], "Zaun")
    if "regal" in i or "werkzeugwand" in i or "schweisstisch" in i or "lichtband" in i: return ("Ausstattung innen", ["Werkstatt", "Industrie/Fabrik"], "Werkstattausstattung")
    if "schild" in i: return ("Schild/Werbung", ["Tankstelle", "Werkstatt", "Laden/Supermarkt"], "Schild")
    if "theke" in i: return ("Möbel/Theke", ["Laden/Supermarkt", "Gastronomie", "Büro", "Werkstatt", "Tankstelle"], "Theken-Modul")
    if "diner" in i or "hocker" in i or "sitznische" in i: return ("Möbel/Sitz", ["Gastronomie"], "Diner")
    if "aufsteller" in i or "wegweiser" in i: return ("Schild/Werbung", ["Gastronomie", "Laden/Supermarkt", "Tankstelle"], "Aufsteller/Wegweiser")
    if "kuehlraum" in i: return ("Wand/Tür", ["Laden/Supermarkt", "Gastronomie", "Industrie/Fabrik"], "Kühlraum")
    if "vollblock" in i: return ("Wand/Boden Vollblock", ["Laden/Supermarkt", "Büro", "Wohnhaus", "Industrie/Fabrik", "Gastronomie"], "Vollblock-Set")
    if "erker" in i or "gaube" in i or "dachfenster" in i: return ("Dach/Aufbau", ["Wohnhaus", "Laden/Supermarkt", "Büro"], "Erker/Gaube")
    if "fachwerk" in i: return ("Fassade", ["Wohnhaus", "Laden/Supermarkt", "Gastronomie"], "Fachwerk")
    if "duschkabine" in i or "spind" in i: return ("Ausstattung innen", ["Werkstatt", "Industrie/Fabrik", "Feuerwehr", "Gastronomie"], "Dusche/Spind")
    if "lichterkette" in i or "laterne" in i: return ("Licht", ["Gastronomie", "Laden/Supermarkt", "Wohnhaus"], "Lichterkette/Laterne")
    return ("Allgemein", ["unzugeordnet"], "Sonstiges")

def paket_von(pfad):
    top = pfad.replace("\\", "/").split("/")[0]
    return top

def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--pc-root", default="I:/LordSurvival"); ap.add_argument("--trocken", action="store_true"); ap.add_argument("--aktualisiere", default="", help="Paket-Vorsilbe (z. B. welle15): Maße/Bounding-Box bereits eingetragener Blöcke neu aus der GLB lesen")
    a = ap.parse_args()
    nb = os.path.join(a.pc_root, "_neue_bloecke"); kat = os.path.join(nb, "LORDSURVIVAL_BLOCK_MASTERKATALOG.json")
    j = json.load(open(kat, encoding="utf-8"))
    if a.aktualisiere:
        n = 0
        for e in j["eintraege"]:
            if not e["paket"].startswith(a.aktualisiere): continue
            pth = e["zielpfad_pc"].replace("I:\\LordSurvival", a.pc_root).replace("\\", "/")
            g = glb_json(pth)
            if not g: continue
            mn, mx = bbox(g); sz = [round(mx[i] - mn[i], 3) for i in range(3)]
            e.update(masse_m=f"{sz[0]} x {sz[1]} x {sz[2]} m (B x H x T)", groesse_m={"breite": sz[0], "hoehe": sz[1], "tiefe": sz[2]}, bbox_min=[round(v, 4) for v in mn], bbox_max=[round(v, 4) for v in mx]); n += 1
        json.dump(j, open(kat, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1); print(n, "Einträge aktualisiert"); return
    have = {e["datei"] for e in j["eintraege"]}
    best = {}
    for p in glob.glob(os.path.join(nb, "**", "*.glb"), recursive=True):
        rel = os.path.relpath(p, nb).replace("\\", "/")
        if any(s in rel.lower() for s in SKIP) or "/glb/" not in "/" + rel and "/" in rel and False: continue
        b = os.path.basename(p)
        if b in have or not b.startswith(("ls_block_", "bb_block_")): continue
        if b not in best or os.path.getmtime(p) > os.path.getmtime(best[b]): best[b] = p
    neu = []
    for b, p in sorted(best.items()):
        g = glb_json(p)
        if not g: continue
        mn, mx = bbox(g); sz = [round(mx[i] - mn[i], 3) for i in range(3)]
        id_ = b[:-4]; rel = os.path.relpath(p, nb).replace("\\", "/"); art, gt, rolle = klassifiere(id_)
        clips = [x.get("name") for x in g.get("animations", [])]
        neu.append({"id": id_, "datei": b, "paket": paket_von(rel), "zielpfad_pc": "I:\\LordSurvival\\_neue_bloecke\\" + rel.replace("/", "\\"), "typ": "baublock",
                    "name": id_.replace("ls_block_", "").replace("_", " ").title(), "masse_m": f"{sz[0]} x {sz[1]} x {sz[2]} m (B x H x T)", "raster": None,
                    "groesse_m": {"breite": sz[0], "hoehe": sz[1], "tiefe": sz[2]}, "bbox_min": [round(v, 4) for v in mn], "bbox_max": [round(v, 4) for v in mx],
                    "animiert": bool(clips), "clips": clips, "interaktion": "Taste E" if clips else "statisch", "collider": "ConcavePolygonShape3D (-col)",
                    "gebaeude_bauer": {"gebaeude_typen": gt, "lore_pois": [], "einbau_rolle": art, "anschluss_hinweis": rolle + " (nachgepflegt 15.12.2026)"},
                    "remaster": "remaster" in rel.lower() or None})
    print(f"{len(neu)} Blöcke nachzupflegen")
    for e in neu: print("  ", e["id"], e["masse_m"], e["paket"])
    if a.trocken or not neu: return
    bk = os.path.join(nb, "_backup_katalog_vor_nachpflege_" + datetime.date.today().strftime("%Y%m%d")); os.makedirs(bk, exist_ok=True)
    if not os.path.exists(os.path.join(bk, os.path.basename(kat))): shutil.copy2(kat, bk)
    j["eintraege"].extend(neu)
    j["statistik"]["eintraege_gesamt"] = len(j["eintraege"])
    json.dump(j, open(kat, "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    print("Katalog geschrieben, Sicherung:", bk)
if __name__ == "__main__": main()
