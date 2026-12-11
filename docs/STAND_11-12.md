# Stand 11.12.2026, 07:10 Berlin (Nachtrag zu STAND_10-12.md)

Dieses Blatt ergänzt `docs/STAND_10-12.md` (Orte, Befehle, Branch-Regeln, QS-Anspruch, Lord-Regeln gelten weiter). Hier steht nur, was seit 10.12. dazugekommen ist.

## 1. main = c527eb6a (259/259 Tests grün, Lord-Regel: nur Ober-QS-endfreigegebene Stände)
- **LP-20** (8223a969): Möbeltexturen liegen als eigene jpg/png mit VRAM-Kompression neben der glb. Stadt-VRAM im Release trotzdem 2.028 MB (Ziel ≤ 1.700). Der Nachladen-Patch liegt zurückgestellt in den Projektdateien (`lordsurvival/lp20/moebel_nachladen_hausnaehe.patch`). Erst nach Tageslauf-Messung entscheiden.
- **#91** (5b4bed20): Fremd-Metadaten (C2PA, ICC) aus Bildern entfernt. Bilder, die über die Projektablage kommen, tragen C2PA: vor dem Einchecken mit `tools/lp20/c2pa_weg.py` säubern.
- **Handhaltung, #92 + #93** (28afac29, c527eb6a): Nahkampf nach 7 Days 1:1, Griffe für Axt, Hammer, Machete, Vorladen der Nicht-Ego7-Waffen. **Offene Restpunkte:** Nachzug d0f5014d (Waffen-Thread, eigener PR, nicht freigegeben); Rohr-Hand und Makarov im Release noch einmal prüfen (offene Hand, blasse Haut im letzten Messlauf); Einhand-Pose der Regie.
- **.gitignore** (da0c52ba): `*.uid`, ui/formen- und ui/studio-`.import`, `tests/results/`, `_projektablage/` u. a. werden ignoriert. Nichts wurde gelöscht.
- Zurückgestellt: Musterhaus-Kaminsockel 2a66f7f4 (Lord: Sockel zweistufig, Tür und Fenster am Sockel, Freigabe zurückgenommen). Wand-PR c5cf448f (Innenwand) liegt in `docs/patches/`.

## 2. Neue Werkzeuge auf Lords PC
- **ComfyUI** unter `E:\ComfyUI`. Konzeptbilder liegen in `referenz/konzept_comfy`. Das sind Zielbilder, keine Spielbilder.
- **Strata** ist eingerichtet (Verwendung und Lizenz bei Lord erfragen, bevor Assets daraus ins Repo gehen).

## 3. Befund Nachtlauf 11.12.
- Die **135 „Festgesteckt“-Meldungen kommen vom Bot**, nicht von Spielern. An **8 Platzhaltertüren** fehlt die Stufe, sie werden nicht nachgerüstet (Platzhalter). **Offen:** die Tür am **Blockhaus bei (−166, 417)**, prüfen, ob Stufe/Schwelle fehlt.
- Der Nachtlauf baut die Testwelt LORD-16 noch mit `ls-gen-3.0`. Darum kommen dort nur Platzhaltergebäude aus der BuildingFactory vor, nicht Musterhaus, Bauernhaus, Scheune.

## 4. Nächste Schritte (oberster zuerst)
1. **Nachtlauf auf aktuellen Weltstand:** Branch `claude/nachtlauf-weltstand` (f0efcdce) liegt fertig. Nachtlauf nutzt `ls-gen-3.2`, Spielerwelten bleiben `ls-gen-3.0`, `LS_NACHT_GEN=ls-gen-3.0` stellt zurück, neuer Test `NachtlaufWeltStand` grün (einzeln). Fehlt: volle Suite nach frischem Import (`git clean -fdX game/assets`, `.godot/imported/kiste_holz_*` löschen), Ober-QS-Endfreigabe, Merge. Danach den Nachtlauf-Bericht mit den neuen POIs lesen und neue Befunde melden.
2. Tür am Blockhaus (−166, 417) ansehen (Abschnitt 3).
3. Handhaltung fertig prüfen (Abschnitt 1, offene Restpunkte), Release-Bild von Rohr-Hand und Makarov.
4. LP-20 VRAM-Ziel ≤ 1.700 MB: Tageslauf messen, sonst Nachladen-Patch (nur auf Lords Wort).
5. Danach die Prioritäten aus `STAND_10-12.md` Abschnitt 6 (Grundgerüst-Abnahme, Wand-PR, Gras-Mindestbreite, Asphalt #77).

## 5. Fallen
- Nach `git clean -X` auch `.godot/imported/kiste_holz_*` und alte entpackte `moebel_muster`-Texturen (`*_basecolor.jpg` ohne Git-Eintrag) entfernen, sonst sind Kisten- und JpegMetaTest rot.
- Vor jedem main-Merge die **volle Suite** nach frischem `--import` (zuletzt 259/259, ca. 17 min, im Hintergrund starten und in 30-s-Schleifen warten).
- Lord hat wenig Token: kurz melden, nur nachfragen, wenn eine Entscheidung sein Ziel ändert.
