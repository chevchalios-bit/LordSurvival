# 7DtD-Ego-Clips → LS-Mensch v2.1 (Animations-Regie 9.12.)

**ROT:** Die Bewegungen stammen aus Vanilla 7 Days to Die (The Fun Pimps). Sie sind nur privat nutzbar und vor jeder Weitergabe zu ersetzen.
Die Rohdaten (Unity-YAML) liegen nur auf Lords PC unter `I:\LordSurvival\_quellen\7dtd_ego\`, mit eigener LIESMICH, und nie im Repo.

## Ablauf
1. Die Quelle in einen Ordner holen (`Q` in `wandeln.py`): `clips/*.anim`, `rig/baseRigFP.prefab`.
2. `FPS=60 python3 wandeln.py` liest Prefab und Clips (Hermite-Kurven) und schreibt `npz/` mit den lokalen und den Weltlagen.
3. `kamraum.json` erzeugen (Codeblock in der Commit-Beschreibung, oder `kam.kamraum` je Knochen und Bild). Es enthält die Lagen im Godot-Kameraraum. Der Kameraraum ist der CameraNode-Raum; Unity (x,y,z) wird zu (x,y,−z), Quaternion (x,y,z,w) zu (−x,−y,z,w).
4. `python3 faust7.py` schreibt `faust7.json` mit der Faustachse der 7DtD-Hand je Clip (Zylinderausgleich der Fingergelenke im Handrahmen).
5. `sh paket.sh` baut mit `sieben.py` (bpy) die Clips `ego_7d_<waffe>_<ruhe|schlag|schwer|ziehen|wegstecken>` und exportiert `ego_nahkampf_7d_{einhand,beid}.glb`. Danach schreibt `python3 paket_json.py` die zugehörige JSON (bahn wie in `ego_nahkampf_schwung.json`).

## sieben.py
- Die Hand wird im Godot-Kameraraum 1:1 aus 7DtD übernommen: Handgelenk und Handrahmen (Mittelfinger-Knöchel, Zeige- und Kleinfinger-Knöchel).
- Die Stielachse (griffe.json AX) wird um die Griffmitte MI auf die 7DtD-Faustachse gedreht.
- Die Arme laufen über IK. Den Ellbogen setzt Pol `POL=hand` auf die Handrichtung, damit das Handgelenk gerade bleibt.
- Die 7DtD-Kamera sitzt etwa 20 cm hinter den Schultern. Bei weiten Schlägen zieht deshalb das Schlüsselbein mit (`ZUGMAX`, Standard 45°, ab `REICH` 0,96 der Armlänge). Was dann noch fehlt, wird zur Schulter hin geklemmt (`klemm_mm`).
- Die Finger werden nicht übertragen (`FINGER=0`). Auf v2.1 halten die 7DtD-Fingerwinkel den Stiel nur mit den Fingerspitzen, und das Spiel nimmt ohnehin die griffe.json-Faust.
- Beidhänder (`BEID=-0.19`): Die linke Hand sitzt 0,19 m unter der rechten auf dem Stiel. Ihre Rolle um den Stiel wird so gewählt, dass der Ellbogen erreichbar ist.
- Ausgaben: `*_mess.json` (Handgelenk, Reichweite, Schulterzug, Klemmung je Bild) und `*_bahn.json`.

## Prüfen
- `ZIEL=<clip> sh lauf7.sh <name> <waffe> <phasen> <FP_Clip>` ersetzt im Test-Worktree einen Schwungclip und rendert die Waffenvorschau mit festgehaltenen Phasen.
- `nah.py` erzeugt Nahbilder der Hand mit Prüfstiel, `griff7.py` den Griffrahmen aus RightWeapon.

## R2 (9.12., Bild-QS-Befunde R1)
- `L_FEST=1`: Einhänder: linker Arm bleibt in der Ruhelage (außerhalb des Ich-Bilds), kein 7DtD-Linksarm mehr.
- `ROLL_MAP=Club=330,...`: rechte Hand um die Stielachse gedreht → Handrücken zur Kamera in Ruhe (Liste D < 0). Die Waffe dreht im Spiel per `clip_stiel_dreh` zurück: Einhänder +30 (Keule/Machete), Schläger +45, Axt/Hammer 150 (statt 90). Suche mit `scan.sh <Quelle7> <beid> <Rollen…>`.
- `WMAX=45`: Handgelenk (Spiel-Definition Unterarm→middle_01) höchstens 45°, Überschuss dreht die Hand samt Waffe zum Unterarm.
- `BEID_STARR=1`: Beidhänder-Linke starr zur Rechten wie in ego_schwung_beidhaendig Bild 40 (Bild-QS r5 frei), statt 7DtD-Rollensuche (Knitterhand).
- `treffer.py`: Trefferbild = erstes Bild ab der schnellsten Spitze mit Waffenkopf im Ich-Bild.
- 7DtD-PipeBaton hält den Stiel nach hinten (Waffenachse zeigt im Schlag zum Auge) → keine Rohr-Clips mehr, Rohr nimmt die Keulen-Clips.
- Spieltests: `r2_lauf.sh` (LS_STIEL_DREH als Ausgleich).

## R3 (9.12., Bild-QS/Ober-QS: Einhänder Handgelenk ≤30° ohne Ausnahme)
- Einhänder `WMAX=30`, Beidhänder 45. Schläger: `ROLL_MAP Bat=300` (Handfläche im Ausholen ≤ +0,17), `TW_MAP=Bat=1.0` (ganze Handdrehung in den Unterarm, kein Bonbon-Knick am Handgelenk), `SWIVEL_NUR=Bat` (Ellbogen um Schulter-Hand-Achse gegen Hautverdrehung). Axt `ROLL_MAP Axe=290` (Handfläche ≤ +0,23).
- clip_stiel_dreh: Keule/Rohr/Machete +30, Schläger +60, Axt 160, Hammer 150.
- `ROLL_FREI`/`RF_POL` (freie Handrolle je Bild) ausprobiert, verworfen (Handfläche zur Kamera).

- R3b: Schläger (Bat) aus dem Paket genommen (Bild-QS: Unterarm-Netzriss bei TW 0,8–1,0, Handgelenk-Knick bei 0,5; braucht Twist-Knochen). Messwert stiel_arm_mm (Stielende–Handgelenk, Achsabstand) in mess.json.

## R4 (9.12., Lord: „Griff/Handposition geht gar nicht“, Liste D-Zielbild)
- `HALTE="Waffe=ref_g;ref_a;ziel_g;ziel_a|..."` (Godot-Kameraraum): 7DtD-Halte-Griff starr auf Zielgriff/-achse verschoben. Gewicht je Clipart: ruhe 1, ziehen 0→1, wegstecken 1→0, schlag/schwer 1 in den ersten/letzten `HALTE_F`=10 Bildern, dazwischen 0 (smoothstep). `HALTE_UA` = Rolle um den Stiel, damit die Hand in Unterarmrichtung (von rechts unten) zeigt. `HALTE_ART` erzwingt die Clipart für Einzeltests (lauf7 heißt den Clip ego_7d_test).
- Ergebnis: alle Ruheclips Handgelenk 22°, Handfläche zur Kamera ≈ +0,6 (Liste D-Zielbild erlaubt bis +0,7 mit geschlossener Faust), Hand ganz im Bild. Trefferbilder unverändert. Werte in paket.sh.
