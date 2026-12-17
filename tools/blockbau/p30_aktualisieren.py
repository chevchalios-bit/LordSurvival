"""Neu gerechnete BB3-GLBs in den Repo-Stand uebernehmen (nur IDs, die schon in zugaenge_bb3.json stehen):
kopieren an den Pfad aus der Liste -> p30_verkleinern (unter 1 m Blockgroesse 1024 px) -> p30_extern (bb3/tex per uri)
-> masse_m und animiert nachziehen -> verwaiste Texturen in bb3/tex loeschen.
Aufruf: python p30_aktualisieren.py <repo> <ergebnis.json> ...   Block-Bauer 3, 16.12."""
import glob, json, os, shutil, struct, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import p30_anmelden as A
import p30_extern as X
import p30_verkleinern as V
import p45_pbr_ergaenzen as PBR
import p46_strom_knoten as P46
import p47_an_aus as P47


def main(repo, dateien):
    nb = os.path.join(repo, "game/assets/neue_bloecke"); zp = os.path.join(nb, "zugaenge_bb3.json")
    z = json.load(open(zp, encoding="utf-8")); tex = os.path.join(nb, "bb3/tex")
    erg = {}
    for d in dateien: erg.update(json.load(open(d)))
    n = 0
    for bid, e in erg.items():
        t = z["teile"].get(bid)
        if t is None: continue
        ziel = os.path.join(repo, "game", t["pfad"][len("res://"):])
        shutil.copy(e["pfad"], ziel)
        V.verkleinern(ziel, 1024 if max(e["masse_m"]) <= 1.0 else 2048)   # Lord 16.12. 18:29 kein Limit: ab 1 m wieder 2K
        X.auslagern(ziel, tex)
        PBR.kacheln_bauen(tex); PBR.ergaenzen(ziel, os.path.relpath(tex, os.path.dirname(ziel)).replace(os.sep, "/"))   # Normal + ORM je Slot (Lord 15.12. 22:10)
        t["masse_m"] = e["masse_m"]
        k, an = A.glb_knoten(ziel)
        if "open" in an: t["animiert"] = {"clips": ["open", "close"], "knoten": sorted(x for x in k if x.startswith(("tuer_", "schublade_", "hub_")))}
        else: t.pop("animiert", None)
        n += 1
    json.dump(z, open(zp, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    P46.main(repo); A.alle_nachziehen(repo); P47.main(repo)   # strom_in + Station/Strom-Felder (Lord 16.12. 18:47)
    ref = set()
    for p in glob.glob(os.path.join(nb, "bb3/**/*.glb"), recursive=True) + glob.glob(os.path.join(nb, "*.glb")):
        js, _ = V.lesen(p)
        for im in js.get("images", []):
            if "uri" in im: ref.add(os.path.normpath(os.path.join(os.path.dirname(p), im["uri"])))
    weg = [f for f in glob.glob(os.path.join(tex, "*")) if os.path.normpath(f) not in ref]
    for f in weg: os.remove(f)
    import subprocess; subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "p30_metadaten_weg.py"), os.path.dirname(tex)])   # BB1 17.12.: keine Bild-Metadaten
    print(f"aktualisiert {n}, verwaiste Texturen entfernt {len(weg)}, Texturordner {len(os.listdir(tex))}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
