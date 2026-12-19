#!/usr/bin/env python3
"""Stichwortregister für Agenten: erzeugt docs/REGISTER.md.

Deterministisch, ohne KI, ohne Netz, ohne Hooks. Es liest nur und verlinkt
Fundstellen (Datei:Zeile), es formuliert keine Regel um.

Aufruf (im Repo-Wurzelordner):
    python tools/register.py            # docs/REGISTER.md neu schreiben
    python tools/register.py --check    # Exit 1, wenn REGISTER.md veraltet ist
"""
import argparse
import re
import sys
from collections import defaultdict
from pathlib import Path

AUSGABE = "docs/REGISTER.md"
DOKU_ENDUNGEN = {".md", ".txt"}
CODE_ENDUNG = ".cs"
SKIP_TEILE = {"archiv", "results", ".godot", ".mono", "bin", "obj"}
SKIP_DATEIEN = {"LordSurvival_Master_v18.txt", "REGISTER.md"}
MAX_FUNDSTELLEN = 6
MIN_LAENGE = 4

STOPP = set("""
und oder der die das den dem des ein eine einer eines mit von für fuer auf aus bei nach
vor ueber über unter nicht noch auch wie was wer wenn dann nur alle alles jede jeder jedes
neu neue neuer alt alte stand regel regeln lord thread threads abgabe v18 v19 teil
the and for with from this that into test tests
""".split())

UMLAUT = str.maketrans({"ä": "ae", "ö": "oe", "ü": "ue", "Ä": "Ae", "Ö": "Oe", "Ü": "Ue", "ß": "ss"})
WORT = re.compile(r"[A-Za-zÄÖÜäöüß][A-Za-zÄÖÜäöüß0-9_\-]*")
FETT = re.compile(r"\*\*([^*\n]{3,60})\*\*")
GROSS = re.compile(r"\b[A-ZÄÖÜ][A-ZÄÖÜß\-]{3,}(?:/[A-ZÄÖÜ][A-ZÄÖÜß\-]{3,})*\b")
LISTEN_KOPF = re.compile(r"^\s*(?:\d+\.|[-*])\s+([^:\n]{3,70}):")
FM_BESCHR = re.compile(r"^description:\s*(.+)$")
MD_KOPF = re.compile(r"^(#{1,6})\s+(.*\S)\s*$")
MASTER_KAPITEL = re.compile(r"^(\d{2}[a-z]?)\s+([A-ZÄÖÜ][^:]{2,80})$")
CS_TYP = re.compile(r"^\s*(?:public|internal|private|protected)?\s*(?:static\s+|sealed\s+|abstract\s+|partial\s+)*"
                    r"(?:class|struct|enum|interface|record)\s+([A-Za-z_][A-Za-z0-9_]*)")


def ueberspringen(pfad: Path, wurzel: Path) -> bool:
    teile = pfad.relative_to(wurzel).parts
    return any(t in SKIP_TEILE for t in teile) or pfad.name in SKIP_DATEIEN


def lesen(pfad: Path):
    try:
        return pfad.read_text(encoding="utf-8").splitlines()
    except (UnicodeDecodeError, OSError):
        return None


def kopf_eintraege(pfad: Path, zeilen):
    """Liefert [(zeile, ebene, titel)] für eine Doku-Datei."""
    ergebnis = []
    ist_master = pfad.name.startswith("LordSurvival_Master")
    im_codeblock = False
    for nr, z in enumerate(zeilen, 1):
        if z.lstrip().startswith("```"):
            im_codeblock = not im_codeblock
            continue
        if im_codeblock:
            continue
        m = MD_KOPF.match(z)
        if m:
            ergebnis.append((nr, len(m.group(1)), m.group(2)))
            continue
        if ist_master and nr > 80:
            k = MASTER_KAPITEL.match(z.strip())
            if k:
                ergebnis.append((nr, 1, f"{k.group(1)} {k.group(2)}"))
    return ergebnis


def woerter(text: str):
    for w in WORT.findall(text):
        w = w.strip("-_")
        if len(w) >= MIN_LAENGE and w.lower() not in STOPP:
            yield w


def bauen(wurzel: Path) -> str:
    wurzel = wurzel.resolve()
    doku = sorted(
        p for r in ("docs", "poi", "qs")
        if (wurzel / r).is_dir()
        for p in (wurzel / r).rglob("*")
        if p.is_file() and p.suffix in DOKU_ENDUNGEN and not ueberspringen(p, wurzel)
    )
    code = sorted(
        p for p in (wurzel / "game" / "src").rglob("*" + CODE_ENDUNG)
        if (wurzel / "game" / "src").is_dir() and not ueberspringen(p, wurzel)
    )

    dateien = []      # (rel, zeilenzahl, titel)
    koepfe = {}       # rel -> eintraege
    stich = defaultdict(list)   # stichwort(lower) -> [(rel, zeile)]
    anzeige = {}      # lower -> Schreibweise

    def merke(wort, rel, nr):
        # Mit und ohne Umlaute ablegen (Wandstärke = Wandstaerke), damit grep beides findet.
        for v in {wort, wort.translate(UMLAUT)}:
            k = v.lower()
            anzeige.setdefault(k, v)
            if (rel, nr) not in stich[k]:
                stich[k].append((rel, nr))

    for p in doku:
        zeilen = lesen(p)
        if zeilen is None:
            continue
        rel = p.relative_to(wurzel).as_posix()
        eintraege = kopf_eintraege(p, zeilen)
        for w in woerter(p.stem.replace("_", " ").replace("-", " ")):
            merke(w, rel, 1)
        koepfe[rel] = eintraege
        titel = eintraege[0][2] if eintraege else ""
        if not titel:
            for z in zeilen[:8]:
                m = FM_BESCHR.match(z)
                if m:
                    titel = m.group(1).strip()
                    break
        if not titel:
            titel = next((z.strip() for z in zeilen if z.strip() and z.strip() != "---"), "")
        dateien.append((rel, len(zeilen), titel[:90]))
        for nr, _, t in eintraege:
            for w in woerter(t):
                merke(w, rel, nr)
        # Fett gesetzte Begriffe und GROSSBUCHSTABEN-Schlagwörter (Regelnamen in den Wissensdateien)
        im_codeblock = False
        for nr, z in enumerate(zeilen, 1):
            if z.lstrip().startswith("```"):
                im_codeblock = not im_codeblock
            if im_codeblock:
                continue
            lk = LISTEN_KOPF.match(z)
            if lk:
                for w in woerter(lk.group(1)):
                    merke(w, rel, nr)
            for f in FETT.findall(z):
                for w in woerter(f):
                    merke(w, rel, nr)
            for g in GROSS.findall(z):
                for teil in g.split("/"):
                    if len(teil) >= MIN_LAENGE and teil.lower() not in STOPP and not teil.isdigit():
                        merke(teil, rel, nr)

    for p in code:
        zeilen = lesen(p)
        if zeilen is None:
            continue
        rel = p.relative_to(wurzel).as_posix()
        for nr, z in enumerate(zeilen, 1):
            m = CS_TYP.match(z)
            if m:
                merke(m.group(1), rel, nr)

    aus = []
    aus.append("# REGISTER – Stichwortregister für Agenten\n")
    aus.append("Erzeugt von `tools/register.py` (deterministisch, ohne KI). **Nicht von Hand ändern.** "
               "Neu erzeugen: `python tools/register.py`. Prüfen: `python tools/register.py --check`.\n")
    aus.append("**Benutzung:** erst `grep -i <stichwort> docs/REGISTER.md`, dann nur die gefundene Stelle "
               "(`Datei:Zeile`) lesen, nicht die ganze Datei. Das Register nennt Fundstellen, es ersetzt keine Regel. "
               "Es zählen weiter Lords Aussage, `docs/wissen/MEMORY.md` und Master v19.\n")

    aus.append("## 1. Dateien\n")
    aus.append("| Datei | Zeilen | Erste Überschrift |\n|---|---:|---|")
    for rel, n, t in dateien:
        aus.append(f"| `{rel}` | {n} | {t.replace('|', '/')} |")
    aus.append("")

    aus.append("## 2. Stichwörter (aus Überschriften und C#-Typnamen)\n")
    aus.append("Format: `stichwort` → `Datei:Zeile`, höchstens "
               f"{MAX_FUNDSTELLEN} Fundstellen, danach „+N weitere“.\n")
    for k in sorted(stich):
        orte = stich[k]
        zeige = ", ".join(f"`{r}:{n}`" for r, n in orte[:MAX_FUNDSTELLEN])
        if len(orte) > MAX_FUNDSTELLEN:
            zeige += f" +{len(orte) - MAX_FUNDSTELLEN} weitere"
        aus.append(f"- **{anzeige[k]}** → {zeige}")
    aus.append("")

    aus.append("## 3. Überschriften je Datei\n")
    for rel in sorted(koepfe):
        if not koepfe[rel]:
            continue
        aus.append(f"### `{rel}`")
        for nr, ebene, t in koepfe[rel]:
            if ebene <= 3:
                aus.append(f"- {nr}: {'  ' * (ebene - 1)}{t}")
        aus.append("")
    return "\n".join(aus).rstrip() + "\n"


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--check", action="store_true", help="Exit 1, wenn REGISTER.md veraltet ist")
    ap.add_argument("--wurzel", default=None, help="Repo-Wurzel (Standard: Ordner über tools/)")
    a = ap.parse_args(argv)
    wurzel = Path(a.wurzel) if a.wurzel else Path(__file__).resolve().parent.parent
    neu = bauen(wurzel)
    ziel = wurzel / AUSGABE
    if a.check:
        alt = ziel.read_text(encoding="utf-8") if ziel.exists() else ""
        if alt != neu:
            print("REGISTER.md ist veraltet: python tools/register.py ausführen.", file=sys.stderr)
            return 1
        print("REGISTER.md aktuell.")
        return 0
    ziel.write_text(neu, encoding="utf-8", newline="\n")
    print(f"{AUSGABE} geschrieben ({len(neu.encode('utf-8')) // 1024} KB).")
    return 0


if __name__ == "__main__":
    sys.exit(main())
