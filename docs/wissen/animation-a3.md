---
name: Animation A3 Spielerkörper
description: A3 sichtbarer Spielerkörper: Tempo der Laufclips, Zuordnung, offene Clips
---
- Seit 7.12. ~07 Uhr Fokus (A1 geparkt). Plan + Tabelle in docs/ANIMATION.md Abschnitt A3 (Branch lb6ok1, 946de006).
- Messwerkzeug tools/animation/fusstempo.py (8 Unterbilder/Bild, Regression im Kontaktfenster). FALLE: Blender importiert glTF mit 24 fps → Szenen-fps nehmen, nie fest 30 (erste Tabelle war 25 % zu hoch, korrigiert).
- v2.1-Clips = Quaternius UAL: gehen=Walk_Loop 1,1 m/s, laufen=Jog_Fwd_Loop ≈6,0 (Kontaktmoment, kaum Bodenkontakt), sprinten=Sprint_Loop ≈8,5–9, ducken_gehen=Crouch_Fwd_Loop 0,7–0,9.
- UAL 1+2 Standard (CC0) liegt in animation_quellen/quaternius_ual/ (7.12.), bringt keine neuen Fortbewegungsclips; seitwärts/rückwärts nur in Pro (kein Kauf).
- Zuordnung: gehen 4,4 → laufen ×0,75–1,0 (per Tafel), Sprint 7,2 → sprinten ×0,8. Game Design R-S1: Ducken bleibt 1,3 m/s (Spielgefühl), Clip übergangsweise ×1,6 (keine Abnahme) → schnelleren Duckgang suchen/ableiten.
- Spieltempo als Konstanten in Player.cs: WalkSpeed 4,4, SprintSpeed 7,2, CrouchSpeed 1,3 (PR #30, 7.12.) → Clipfaktoren daraus rechnen.
- Offen: Seitwärts/Rückwärts ableiten (Mixamo nur mit Lords Okay, Adobe-Konto), Tafeln, Ich-Körper, Sitzen.
