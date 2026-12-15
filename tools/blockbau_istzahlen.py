#!/usr/bin/env python3
"""Ist-Zaehlung der Bloecke je Familie, Zustand und Variante (Auftrag Koordinator 15.12.) aus dem Masterkatalog.
Ausgabe: docs/qs/BLOCKBAU_ISTZAHLEN.md + .json. Aufruf: python tools/blockbau_istzahlen.py"""
import json, re, collections, os, datetime
KAT = "I:/LordSurvival/_neue_bloecke/LORDSURVIVAL_BLOCK_MASTERKATALOG.json"
HIER = os.path.dirname(os.path.abspath(__file__))
FAM = [("Grabstein/Friedhof", r"grabstein|friedhof|urnenwand"), ("Kurbel/Tor-Technik", r"handkurbel"), ("Tore/Rolltore", r"rolltor|hallentor|schiebetor|garagentor|scheunentor|hoftor|zauntor|bunkertor|hangar|zugbruecke|friedhof_tor"),
       ("Tueren", r"tuer|tresor"), ("Fenster/Glas", r"fenster|glasfassade|schaufenster|scheibe|oberlicht|dachfenster|gaube|erker"), ("Leuchten/Lampen", r"leuchte|lampe|laterne|lichterkette|radleuchter|leuchtstoff"),
       ("Schilder/Embleme", r"schild|emblem|wegweiser|aufsteller|aushang|plakat|banner|pylon|preismast|preisstele"), ("Theken/Gastro", r"theke|diner|hocker|sitznische|backofen|kuehl|vitrine|kuehltheke"),
       ("Vordach/Stuetzen", r"vordach|stuetze|markise|kragarm"), ("Zaun/Mauer", r"zaun|mauer|gitter|schranke|poller|geländer|gelaender|sockel_gerade|stacheldraht"),
       ("Dach/Fassade/Wand", r"dach|fassade|wand|fachwerk|giebel|attika|schornstein|kamin|rinne|fallrohr|sims|vollblock|boden_"), ("Strasse/Stadt", r"bank_park|bus|ampel|hydrant|telefon|container|muell|strassen|bahnuebergang|schiene|signal|parkschein"),
       ("Tankstelle/Werkstatt", r"zapfsaeule|tank|werkbank|werkzeug|reifen|hebebuehne|kompressor|fass|gasflasche|ol_|oel|kfz|generator|aggregat|schaltschrank|schaltkasten"),
       ("Industrie/Bau", r"gruest|bau|beton|stahl|kran|foerder|palette|silo|rohr|schubkarre|mischer|bewehr|abbruch|truemmer|leiter"), ("Props/Haushalt", r"kiste|truhe|regal|schrank|spind|bett|tisch|stuhl|bank|herd|ofen|toilette|waschtisch|boiler|fernseher|monitor|matratze|pritsche|zelle|kanne|eimer|korb|tonne"),
       ("Natur/Garten", r"hecke|blumen|holzstapel|heuballen|trog|bildstock|wachturm"), ("Kirche", r"kirche|kirchen|altar|strebe")]
ZUST = ["zerbrochen", "zerstoert", "umgekippt", "verbrannt", "verwittert", "beschaedigt", "defekt", "abgehaengt", "offen", "halboffen", "aufgebrochen", "aufgeschlitzt", "schief", "umgeknickt", "verklemmt", "ausgerissen", "leer", "loch", "umgefallen", "moosig", "hell", "dunkel", "ueberwuchert", "rostig", "verbogen"]
def fam(i):
    for n, p in FAM:
        if re.search(p, i): return n
    return "Sonstiges"
def zerlege(i):
    b = re.sub(r"^(ls|bb)_block_", "", i); toks = b.split("_"); z = [t for t in toks if t in ZUST]
    ohne = [t for t in toks if t not in ZUST and not re.fullmatch(r"\d+x\d+(x\d+)?", t) and not re.fullmatch(r"[abc]|v\d", t)]
    return "_".join(ohne), (z[0] if z else "heil")
def main():
    kat = json.load(open(KAT, encoding="utf-8"))["eintraege"]
    akt = [e for e in kat if not str(e.get("status", "")).startswith("zurueckgezogen") and e.get("typ") in ("baublock", "zaun", "schiene", "bunker")]
    zur = [e for e in kat if str(e.get("status", "")).startswith("zurueckgezogen")]
    F = collections.defaultdict(lambda: dict(blocke=0, basen=collections.defaultdict(set), zustaende=collections.Counter(), kurz=[]))
    for e in akt:
        f = fam(e["id"]); basis, z = zerlege(e["id"]); F[f]["blocke"] += 1; F[f]["basen"][basis].add(z); F[f]["zustaende"][z] += 1
    out = dict(stand=datetime.datetime.now().strftime("%d.%m.%Y %H:%M"), aktiv=len(akt), zurueckgezogen=len(zur), nur_billboards_emblems=len(kat) - len(akt) - len(zur), familien={})
    L = ["# Block-Ist-Zahlen (Block-Bauer, Stand %s)" % out["stand"], "", "Quelle: `LORDSURVIVAL_BLOCK_MASTERKATALOG.json` (nur aktive Baublöcke/Zäune/Schienen/Bunker, Status nicht zurückgezogen). Erzeugt von `tools/blockbau_istzahlen.py`.",
         "Zählung: **Blöcke** = Katalogeinträge (jede ID). **Basen** = verschiedene Grundblöcke (ID ohne Zustandssuffix, Größe, Variantenbuchstabe). **Zustände je Basis** = Mittelwert. „Dünn“ = Basen mit nur 1 Zustand (Nachrüstziel: mind. 3 Zustände, mind. 3 Geometrievarianten je häufiger Familie).", "",
         "Gesamt: **%d aktive Blöcke**, %d zurückgezogen (nicht AAA, durch Eigenbau/Fab ersetzt)." % (len(akt), len(zur)), "",
         "| Familie | Blöcke | Basen | Ø Zustände/Basis | Basen nur 1 Zustand | häufigste Zustände |", "|---|---:|---:|---:|---:|---|"]
    for f, d in sorted(F.items(), key=lambda kv: -kv[1]["blocke"]):
        nb = len(d["basen"]); avg = sum(len(s) for s in d["basen"].values()) / nb; duenn = sum(1 for s in d["basen"].values() if len(s) == 1)
        out["familien"][f] = dict(bloecke=d["blocke"], basen=nb, zustaende_je_basis=round(avg, 2), basen_nur_ein_zustand=duenn, zustaende=dict(d["zustaende"].most_common()), duenne_basen=sorted(b for b, s in d["basen"].items() if len(s) == 1))
        L.append("| %s | %d | %d | %.1f | %d | %s |" % (f, d["blocke"], nb, avg, duenn, ", ".join("%s %d" % kv for kv in d["zustaende"].most_common(6))))
    L += ["", "## Zustände gesamt", "", "| Zustand | Blöcke |", "|---|---:|"]
    zs = collections.Counter(); [zs.update(d["zustaende"]) for d in F.values()]
    L += ["| %s | %d |" % kv for kv in zs.most_common()]
    L += ["", "## Dünne Familien (Nachrüstliste, je Basis nur 1 Zustand), Auszug", ""]
    for f, d in sorted(out["familien"].items(), key=lambda kv: -kv[1]["basen_nur_ein_zustand"])[:8]:
        L.append("- **%s**: %d von %d Basen einzeln, z. B. %s" % (f, d["basen_nur_ein_zustand"], d["basen"], ", ".join(d["duenne_basen"][:10])))
    # Marke (Lord 15.12.): je Blockstamm mind. 4 Geometrie-Varianten und mind. 3 Zustaende
    ST = collections.defaultdict(lambda: dict(fam="", basen=set(), z=set()))
    for f, d in F.items():
        for b, zz in d["basen"].items():
            stamm = b.split("_")[0]; ST[stamm]["fam"] = f; ST[stamm]["basen"].add(b); ST[stamm]["z"] |= zz
    unter = {k: v for k, v in ST.items() if len(v["basen"]) < 4 or len(v["z"]) < 3}
    out["marke_stamm"] = dict(stamm_gesamt=len(ST), unter_marke=len(unter))
    L += ["", "## Marke: je Blockstamm mind. 4 Geometrie-Varianten und 3 Zustände (Lord 15.12.)", "",
          "Blockstamm = erster Namensteil der Basis-ID (Varianten = verschiedene Basen mit diesem Stamm). Aktuell **%d von %d Stämmen unter der Marke**." % (len(unter), len(ST)), "",
          "| Familie | Stämme | davon unter Marke | Beispiele (Stamm: Varianten/Zustände) |", "|---|---:|---:|---|"]
    byf = collections.defaultdict(list)
    for k, v in ST.items(): byf[v["fam"]].append((k, v))
    for f, lst in sorted(byf.items(), key=lambda kv: -sum(1 for k, v in kv[1] if len(v["basen"]) < 4 or len(v["z"]) < 3)):
        u = [(k, v) for k, v in lst if len(v["basen"]) < 4 or len(v["z"]) < 3]
        L.append("| %s | %d | %d | %s |" % (f, len(lst), len(u), ", ".join("%s: %d/%d" % (k, len(v["basen"]), len(v["z"])) for k, v in sorted(u, key=lambda kv: (len(kv[1]["basen"]), len(kv[1]["z"])))[:5])))
    out["unter_marke_familien"] = {f: sum(1 for k, v in lst if len(v["basen"]) < 4 or len(v["z"]) < 3) for f, lst in byf.items()}
    out["zustaende_gesamt"] = dict(zs.most_common())
    open(os.path.join(HIER, "..", "docs", "qs", "BLOCKBAU_ISTZAHLEN.md"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
    json.dump(out, open(os.path.join(HIER, "..", "docs", "qs", "BLOCKBAU_ISTZAHLEN.json"), "w", encoding="utf-8", newline="\n"), ensure_ascii=False, indent=1)
    print("\n".join(L[:34]))
main()
