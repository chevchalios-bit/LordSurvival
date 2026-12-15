
# Bau-Blatt 66 – Schachtanlage „Glückauf Aschendorf“ (Bergbaugesellschaft Rabenmark)

Plan: `docs/poi_plaene/66_schachtanlage_glueckauf_aschendorf.md` · `Warehouse`+`Shed` [Offen: Kind Bergwerk] · einmalig · Untertage nur Master 01c [Offen] · Regeln: Vollblock (Lord 15.12.), Lampe je Raum, Schild nach Lore, eigene Blöcke vor Fab (Möbel: Fab, lokal), Zustände/Varianten nach FEHLLISTE_MASTER §7, nichts erfinden.

## 1. Lore
**[Lore bb_67]** Aschendorf, 05341/1924, Erz · Kohle · Stollenbau seit 1924, Besucherbergwerk & Werkverkauf, Führungen Sa & So, Emblem Förderturm über Schlägel und Eisen.

## 2. Aufbau
Förderturm (Stahlgerüst hoch, Planer-Vorschlag 22 m), Fördermaschinenhaus 14×10, Kaue/Waschkaue 12×8, Verwaltung, Werkverkauf 8×6, Lohnhalle, Halde, Stollenmundloch mit Schienen. Variationen: Turm mittig im U / Hang mit Stollen seitlich / lange Halde. Lampen: Kaue, Verwaltung, Grubenlampen am Stollen.

## 3. Schilder
Emblem Förderturm/Schlägel/Eisen GL-01, Wegweiser „Führungen Sa & So“ GL-02, „Glückauf“-Schild, Zechenschild.

## 4. Eigene Blöcke
Förderturm-Set (Seilscheibe, Gerüst, Schachtdeckel), Grubenwagen, Schienen-Set, Grubenholz-Ausbau, Halde, Kaue-Garderobe (Körbe an Decke), Maschinenhaus-Deko (Winde).

## 5. Fehlliste
| Nr | Block | Prio |
|---|---|---|
| GL-01 | `ls_block_emblem_schlaegel_eisen_2x2`, `_schild_gluckauf_*`, `_wegweiser_fuehrungen_*` | **A** |
| GL-02 | `ls_block_foerderturm_*` (Gerüst, Seilscheibe, Kopf; 3 Zustände), `_schachtdeckel_*`, `_foerderseil_*`, `_winde_*` | **A** |
| GL-03 | `ls_block_grubenwagen_*` (Kipp-/Hunt; auch entgleist), `_grubenschiene_*`, `_stollen_ausbau_holz_*` (3 Zustände), `_stollen_mundloch_*`, `_grubenlampe_*` | A |
| GL-04 | `ls_block_kaue_korb_decke_*`, `_waschkaue_*`, `_halde_haufen_*` | B |
| GL-05 | Ruinen | A |

## 6. Maßprüfung Ausstattung
Ausstattung und Stellflächen nach `MASSPRUEFUNG.md` geprüft (Lord 15.12. 12:03). Pro Raum Maßmarker (Fahrzeug, Hebebühne, Regal, Bett, Bänke …) und Rangierfläche einplanen; Räume < 2,5 m Kantenlänge zusammenlegen. Offene Punkte hier als [Offen] eintragen.

## 7. Varianten und Verfall
Mind. 3 Layout-Varianten nach den Achsen in `VERFALLSSTUFEN.md` (hier konkrete Varianten eintragen, [Offen] solange nicht geplant). Je Layout Verfallsstufen **V0 intakt, V1 leicht, V2 mittel, V3 stark verfallen, V4 halb eingestürzt in Stufen 25/50/75 %** (+ zerstört/völlig zerstört nach Master) mit den Bruch-, Dach-, Decken-, Schutt- und Überwuchsblöcken aus `VERFALLSSTUFEN.md`; Besonderheiten dieses Gebäudes (z. B. Kran, Silo, Becken, Turm, Glasfront) in Abschnitt 5 als Block-Zeilen ergänzen. Fenster/Türen sind eigene Blöcke.
