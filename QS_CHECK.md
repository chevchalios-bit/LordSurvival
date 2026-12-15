# QS_CHECK – Musterhaus-Test Gebäude-Bauer-Prompt v1.3 (Master v19 Kap. 13d, Liste P)
Branch claude/musterhaus-v13, Basis claude/poi-schweben-fix.
- **A (Aufgabe):** Vorher/Nachher aus gleichen Kameras K1–K8, 3 Zustände. Nachher ist Bestandsbau + v1.3-Ergänzungen, keine Neukonstruktion (siehe qs/musterhaus_v13_vergleich/AUSWERTUNG.md, nicht eingecheckt).
- **G (Grenzen):** Neues CLI `--poi-export` (PoiCli.cs), Skript tools/poi/bauer_musterhaus_v13.py, Prefab docs/poi_plaene_test/musterhaus_v13.lspoi.json. Keine Änderung am Spielverhalten.
- **M (Master):** Kap. 13d Gebäude/POI; Prüfer `--poi-pruefen`: OK, 0 Fehler (611 Warnungen wie beim Export).
- **P (Leistung):** nicht berührt (nur CLI/Werkzeug).
- **V (Verifikation):** Build 0 Fehler; keine volle Suite gelaufen; kein Test für `--poi-export` (offen, Mangel).
- **Master-Abgleich:** Q15/Q16/Q17 im ls-poi nicht erfüllbar (keine GLB-Blöcke platzierbar), siehe Lückenliste.
