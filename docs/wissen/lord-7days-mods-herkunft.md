---
name: Lords 7-Days-Mods: Herkunft und Übernahme
description: Was aus I:\7 Days Mods in LordSurvival darf (Ampel), Doc-Link, offene Fragen
---
- 6.12.: Prüfung nur lesend. Doc: https://claude.ai/artifact/VEor65TTZwUVpkpNDSUtUe (Abnahme durch Lord offen).
- Lord 6.12.: LordSurvival ist reines Privatprojekt (kein Verkauf, keine Veröffentlichung). Ampel trotzdem privat vs. Veröffentlichung getrennt.
- Ergebnis: keine selbst gebauten Modelle gefunden. Grün: Sketchfab-Downloads in MODS\, Rüstungen\, gegenstände\, I:\ANIMATION (meist CC-BY, bumstrum/ccransh/txyrm70/yronthal) mit FBX/GLB. Gelb/Rot: Fallout-4-, Cyberpunk-(„CYPER“), Ready-or-Not-Mods von Nexus, Izayo-Arme/Animationen (aus 7D1.0_Izayo_* ausgelesen), Vanilla-7DTD (TFP), Forza-Rips. Halo/Helldivers/Metro-Fanmodelle: privat ok, Veröffentlichung nein.
- Lord 6.12. 13:19 fragte, warum Rot nicht geht (privat). Antwort: privat praktisch nutzbar; rote Teile im Spiel kennzeichnen, damit sie vor Weitergabe (auch an den Coop-Partner) ersetzt werden können. Doc entsprechend angepasst.
- Plan (Lord 6.12. 13:26 „speichern wir für später“, nicht begonnen): Basis = Lords fertige 7DtD-Waffen-Bundles (zz_UL_LordWaffen\Resources\<Kategorie>, Unity 2022.3.62f2) per UnityPy/AssetRipper → GLB. Übernehmen: Waffenmodell + Anbauteile getrennt, Lage/Griffpunkte, Bewegungsabläufe als Vorlage (Retargeting + IK auf neue Spielfigur), XML-Werte/Rezepte. Arme NICHT übernehmen (Lord: kommen von neuer Spielfigur). Voraussetzung: Spielfigur Ich-Perspektive mit Körper. C#-Logik (Inspizieren, Einzelladen usw.) neu schreiben. Schätzung: erste Waffe 1–2 Tage, danach ~1 h je Waffe; nur 10–15 Favoriten, Probewaffe Izayo-Waffe (FAL/AR 181/MG42).
- 6.12. 15:47 I:\ANIMATION lesend freigegeben und geprüft: nur Ego-Waffen-Arme, nichts für Körper/Zombies. 22 bumstrum-FBX (Cinema 4D, eigenes Arm-Skelett, eine Zeitleiste → schneiden, CC-BY), 3 ccransh-FBX (Blender-Rig mit IK, benannte Clips, CC-BY = bester Teil), P90 NC, dazu Fremd-Mods (iiMothMan, Pants = 7DtD; Misriah hkx, Revolvers = FO4). Im Doc ergänzt.
- Lord 10.12. 16:12: „hol dir das alles“ – alle 7DtD-Waffen/Werkzeuge/Bögen/Schusswaffen-Bundles + Ego-Clips + Griff-Offsets + eigene Mods kopieren (nur intern, _projektablage). Handhaltung künftig 7DtD 1:1 (Clip+Finger+Waffe am Handknochen), Arme passen sich an.
- Immer nutzbar: Lords XML-Werte, Rezepte, Forschungsbaum, Code-Ideen (Einzelladen Revolver, Inspektion, Feuermodus, Gasmaske/Filter).
- Sketchfab-Lizenzen per Claude-Browser: fetch api.sketchfab.com/v3/search (Cloud-curl blockiert).
- Offen: mehrdeutige Sketchfab-Namen (Colt1911, Desert Eagle, Kimber, Makarov, M16A4, PBR Helmet, Sci-fi Revolver), Herkunft Narwal Mk2, I:\ANIMATION nicht freigegeben.
