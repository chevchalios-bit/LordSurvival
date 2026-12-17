# QS_CHECK Zombie-Arten als Daten (Roadmap R28 vorgezogen, Lord 17.12.)

Master v19 Kap. 10, 10a, 10g; Vergleichsliste V5/V6 (`spielgefuehl/VERGLEICHSLISTE_7DTD_UL.md`).

- **Was:** `game/data/zombie_arten.json` (Schlurfer, Läufer, Dicker, Wütender) als Faktoren auf den Grundzombie: Leben, Tempo, Größe, Schaden, Angriffspause, Wahrnehmung, wild_bonus, Blockschaden, Gewicht Ort/Horde. Neue Art = neuer Eintrag, kein Code. Eigene Werte, nichts 1:1 aus Mods.
- **Lord-Vorgaben:** kein Spinnenzombie; Rancher/Schneezombie ohne Wurf-/Spuckattacke (Feld `fernangriff` bei allen false, Test prüft).
- **Verdrahtet:** `ZombieSim.Spawn(..., species)` (Species/HpMax), Wahrnehmung (`SenseMul`), Schaden, Angriffspause, Blockschaden; Population und HordeDirector wählen gewichtet über Ortshash (verbraucht keinen Rng, alte Rng-Folgen bleiben). Spielstand: `ZombieRec.Sa` (alt = 0).
- **Schalter:** (`zombie_dichte` auf Lords Wunsch 17.12. ganz entfernt, auch Dichte-Auswahl im Neue-Welt-Menü, Vorlage „Entspannt“, WorldConfig.ZombieDensity), `zombie_wahrnehmung` (aus/nur Tag/nur Nacht/immer; Standard jetzt "aus"), `wanderhorden` (HordeDirector.Update; Blutmond unberührt). Alle drei auf eingebaut.
- **A (Abnahme):** Standardwerte gleich wie vorher außer der Artenmischung. **G:** Test `ZombieArten Daten/Auswahl/Schalter`. **M:** Maßstab Größe 0,97–1,12 um Grundzombie. **P Leistung:** keine neue Belegung im Takt (nur Arrayzugriffe, `ZombieSpecies.Of` ohne Allokation); Messung am PC offen (nur Cloud-Tests, Lord 17.12.). **V:** Optik/Modelle unverändert, Größe nur Skala; eigene Modelle je Art folgen mit R28-Rest.
- **Offen:** Spawn-Zuordnung je POI-Art (Polizist, Arzt …) und eigene Modelle (R28 Rest); Verstohlenheit (V6-Zeile); Spiel-/PC-Nachweis.
