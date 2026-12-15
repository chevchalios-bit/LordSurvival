---
name: Waffen-Umwandlung Stand ab 7.12.
description: Neuere Regeln/Fallen der Waffen-Umwandlung (Visier, Skala, Speicher); Fortsetzung
---
- Fortsetzung von waffen-umwandlung.md.
- Konfig marker_unity (Kimme/Korn) gilt VOR "skala": GLB-y = Konfig-y × skala (Revolver-Fehler 7.12.). Visier korrigieren aus kimme_korn_nah: FOV 10°, Auge 0,1 m hinter Kimme (Pistole FOV 7°, 0,3 m), Pixelversatz → Markerkorrektur.
- Bild-QS P2: kimme_korn_nah echte Nahaufnahme vom Auge (godot_vorschau --nur visier); Pistolen zusätzlich gegenlicht_seite (Seiten-Gegenlicht). Konfig gegenlicht_faktor (MP5A5 0,9), vorschau_zusatz_eltern (Teile, die im Anbaubild mit eingeblendet werden, z. B. SVD Visiere + Seitenmontage).
- tools/waffen/kornstift.py <obj> <y0> <y1> <zmitte> [breite tiefe]: Kornstift ergänzen (AR181 hatte leeres Korn); nach jedem bundle_zu_kit neu anwenden; in LIZENZEN.md als eigenes Werk.
- Projektdateien-Speicher 10 GB voll (7.12. ~00:15): Schreiben scheitert still. Paket 1+2-Quellkopien gelöscht (~950 MB); quellen/LIESMICH.md.
- 7.12. ~01:25 auch Paket-3-Quellen gelöscht (~770 MB, Kopie /home/user/quellen_p3 im Container). Koordinator 01:24: NICHTS mehr im Projektspeicher löschen, bis Lord (5-Uhr-Update) entscheidet.
- Gegenlicht (Ober-QS 7.12.): Waffe quer, ≥0,6 Bildbreite; SpielVorschau --gegenlicht-quer (FOV 35, Abstand auto, Konfig gegenlicht_abstand), alte Ansicht = gegenlicht_hinten.
- Freigaben 7.12.: Glock 21, M1911, Revolver (Bild+Maß), MP9/MP9N Maß; PR #6 Code-QS frei bei c084bc5 (83/83 Tests).
- Paket 3 Maßstab (Helfer): AA-12/S686/MP7/SMG II frei; Remington 870(+Magpul)/M1897 ×1,10 zu groß (M-28), UMP45 −7 % (M-29), PPSh/Winchester Belegmaße offen (M-30).
- Helfer 7.12. 04:30 (cc57375, Branch claude/project-thread-9bleiu): Paket 3 fertig, 8 von Ober-QS endfreigegeben (870, M1897, AA-12, S686, MP7, UMP45, SMG II, UMP378). Offen: ppsh41 (Trommel-Quelle Maßstab), 870 Magpul (M-28). Neu: Konfig auge_abstand, anschlag_drehen (WaffenVorschau.cs --knoten-drehen); Visiermarker immer aus Querprofil + kimme_korn_nah messen (geschätzte lagen 1,4 cm falsch), Marker dürfen x≠0 haben (PPSh-Visier 4,8 mm seitlich). Diopter: Lochmitte=Kimme, Ring/Pfosten=Korn; Kerbe: Kimme=Kerbenoberkante (gestrichen Korn). M1897-Nickel ≈124 bleibt (Ober-QS, „vernickelt“). Lord 7.12. 04:35: M1897 nur normale Munition (Fantasieladungen raus, Konfig werte_weglassen, 162ed1b). 870 Magpul skala 0,892 (M-28), Bild-QS frei. Lord 04:41: Waffen niedrige Priorität, keine neuen Pakete.
- 7.12. ~05:30: Branch yrgltu = 162ed1b mit allen 43 Waffen (Paket 3 eingemergt); 17 eigene Waffen mit Gegenlicht quer (0,63–0,71), M4 Modular/MP5A5/FAL/P90/SVD/Mossberg Maßstab frei, an Bild-QS + Ober-QS gemeldet. Nur noch QS-Befunde abarbeiten. Offen: Makarov/Malorian/Rainier Neu-Render (Stahlregel).
