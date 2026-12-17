# Praxistest Bauer-Prompt v2: Ueberarbeitung des Musterhauses (Bestandsbau, ls-poi v1).
# Aufruf: python bauer_v2_musterhaus.py <musterhaus_vorher.lspoi.json> <ausgabe.lspoi.json>
import json, sys

d = json.load(open(sys.argv[1], encoding="utf-8-sig"))
deko = d["deko"]

def add(s, x, y, z, nx=0, nz=1):
    deko.append({"x": x, "y": y, "z": z, "nx": nx, "nz": nz, "set": s})

# Q7: Kinderzimmer mit Stockbett (eigener Block statt m:kinderbett)
deko[:] = [e for e in deko if e["set"] != "m:kinderbett"]
add("dm:ls_block_etagenbett_1x1", 9.40, 4, 11.0, 1, 0)

# S17/Q7: Lampe am zweiten Nachttisch
add("m:tischlampe_buero", 8.15, 4.6, 13.5, -1, 0)

# Q15: eigene Bloecke am Eingang und an der Strasse (Haustuer Zelle x=10, Suedwand z=19)
add("dm:ls_block_wandleuchte_aussen_1x1", 9.55, 1.55, 19.70, 0, 1)
add("dm:ls_block_wandleuchte_aussen_1x1", 11.45, 1.55, 19.70, 0, 1)
add("dm:ls_block_briefkasten_anlage_1x1", 13.0, -0.3, 25.5, 0, 1)

# Q6: Nutzzone und Fahrzeugrest
add("wrack_pkw", 2.0, -0.3, 16.0, 0, 1)
add("dm:brennholzstapel_2m", 4.12, -0.3, 13.5, -1, 0)
add("dm:muelltonne_rost", 13.2, -0.3, 17.5, 1, 0)
add("dm:hackklotz", 3.4, -0.3, 10.2, -1, 0)

# Q4: Alterung mit vorhandenen Mitteln (keine farbe:-Kaesten, Kern 0.8 Nr. 2)
add("efeu_wand:2", 7.0, -0.3, 9.34, 0, -1)
add("efeu_wand:2", 4.34, -0.3, 17.5, -1, 0)
add("dm:bretter_vernagelt_06", 5.5, 1.0, 9.34, 0, -1)

# Q14: Mikro-Teile auf Auflageflaechen
for s, x, y, z in [
    ("tasse", 5.05, 0.94, 13.3), ("zeitung_offen", 5.15, 0.94, 12.95),
    ("topfpflanze_kaktus", 4.52, 1.02, 11.5), ("einmachglas", 4.52, 1.02, 16.5),
    ("buecherstapel_v01", 5.5, 1.02, 9.52), ("flasche_gruen", 6.5, 1.02, 18.48),
    ("tasse", 5.35, 4.86, 16.85), ("buch_liegend_v03", 4.52, 5.02, 11.5),
    ("einmachglas", 11.48, 5.02, 11.5), ("dose_heil_v03", 11.48, 5.02, 16.5),
]:
    add("dm:" + s, x, y, z)

# Q7: Beute je Raum
for x, y, z, t in [(5.1, 0, 10.0, "haus"), (5.3, 0, 14.3, "kueche"),
                   (5.1, 4, 13.7, "schlafzimmer"), (11.2, 4, 14.2, "schlafzimmer")]:
    d["kisten"].append({"x": x, "y": y, "z": z, "tabelle": t})

# Zustaende: ohne eigener_zustand=False erzeugt das Spiel Zerstoert/Ruine nicht (Falle, fehlt in v2)
d["flags"]["eigener_zustand"] = False
d["name"] = "Musterhaus v2-Test"
d["tags"] = sorted(set(d.get("tags", []) + ["generisch", "prompt_v2_test"]))
json.dump(d, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
print("deko", len(deko), "kisten", len(d["kisten"]))
