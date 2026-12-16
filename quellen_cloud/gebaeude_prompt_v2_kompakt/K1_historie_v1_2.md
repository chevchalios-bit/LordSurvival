# Nachschlage-Kapitel `K1_historie_v1_2.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 79-102 -->
### 0.5 Änderungen in v1.2 (Gegentest „Rudis Werkstatt“, 13.12.2026)
Quelle: `gegentest/GEGENTEST_BERICHT.md` (C#-Nachbau von Parser, Validator und `Settle` + 96-Punkte-Prüfung eines 1.200-Zellen-Test-POIs, Code-Stand Box-Kopie `lsbot/s3`). Umgesetzte Korrekturen:
| Nr | Thema | Wo |
|---|---|---|
| P1 | Licht-Mechanik am Code: nur Leuchten-Möbel, fest warmweiß, 4,5/2,5 m, **nur Intakt**, `dm:laterne` ohne Licht, „warm gegen kalt“ entfällt | §1.3, §10.1, §9 |
| P2 | Muster A/B: Doppel-Kisten entfernt, `technik` ≠ Tabelle, Laterne kein Licht; Regel „Kisten spawnen ihr Modell selbst“ | §2.6, §6.5, §10.9–§10.11 |
| P3 | Exit 0 ≠ lauffähig; Pflicht-Vorabprüfung `pruefe_prefab_vorab.py` | §2.7, §8.1–§8.3 |
| P4 | `boden` explizit, sobald die tiefste Ebene nicht die ganze Fläche deckt | §2.4 |
| P5 | Praxisregel Halt/Spannweite (Innenwand unter dem Dach trägt nicht) | §2.4 |
| P6 | Schnellausgang nur als **Einweg-Ausstieg**, von außen nicht kürzer als der Hinweg (Muster B: Absprung-Podest statt Außenleiter) | §10.4, §10.8, §10.11 |
| P7 | Plan 06 → **T2**; T3-Beispiele Pläne 10/13/02/44; Tier folgt der Plan-Grundfläche | §10.8 |
| P8 | Schläfer-Blickrichtung nicht abbildbar → Position als Ersatz | §2.6, §6.6, §10.8 |
| P9 | Kisten ohne Qualitätsstufe → hochwertigere **Tabelle** wählen | §6.5, §10.3 |
| P10 | Schutt nur im EG (`y = 0` über belegter Zelle `y = -1`) | §2.6, §10.2 |
| P11 | Kein Rolltor/Garagentor/Luke im Prefab → Ersatz-Bauweise + GLB-Wunsch | §2.6, §3.5 |
| P12 | Türnormalen-Konvention (Normale = Außenseite, Blatt schwenkt entgegen) | §2.6 |
| P15 | Kletterbarkeit `lt_k` **[OFFEN]** bis Spieltest | §10.2, §9 |
| P16 | Außen-Deko nur auf befestigter Zelle oder `y = -0,3` | §4.1, §7.2 |
| P17 | Zwei Validator-Stände (`dm:`-Warnung) benannt | §2.6 |
| P18 | Prüfer F4 „Lampe je Raum“ ↔ §10.1 aufgelöst („auf dem Pfad“) | Prüfer F4 |
| P19 | Empore/Lagerboden ≥ 2,0 m lichte Höhe als Ausnahme | §4.4 |
| P20 | Offline-Ersatz für A1 (Vorab-Skript, Ergebnis „vorläufig“) | §2.7, Prüfer A1/A16 |
| P13, P14, P21, P22 | Nur Code/Format: Werbetafel-Position, `LootState.Normal`, Möbelmaße, `flags`-Wirkung | §2.6, §6.7, §9 Nr. 16–21 |
