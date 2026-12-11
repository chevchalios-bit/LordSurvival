---
name: Kamin Feuer 1x1 (M2-29b)
description: Kamin-Umbau auf 1-m-Feuerzelle, PR #68 (enthält #12) auf main, offene Punkte
---
- Lord 9.12. „Feuer 1x1 Block, wie in der Vorlage“; Ober-QS-Regel 1–5 freigegeben. PR #68 (Branch claude/kamin-1x1-1796793099), seit 9.12. 06:40 Basis main, enthält #12 und main 9c8a4a70. 9.12. 07:49 ENDFREIGABE Ober-QS auf 9028f904; 9.12. ~09:01 Berlin #68 und #12 auf main gemergt. Offen danach (eigene Folge-PRs): Fab-Sitzmöbel einbauen (HouseFurniture an, konvexe Kollision), kamin_1 erst nach AS-Feuerraum-Umbau. Texturen als fertige .res in game/assets/textures/kamin/ (kein Backen im Spiel, LS_KAMIN_BACKEN=1 zum Neubacken).
- Technik: Feuerplatz = freie Rasterzelle unter rauchfang (#69, Blocks.Find) oder Schornstein mit genau einer offenen Seite. Feuer ×1,95 (FireScale). Fertiger Kamin 2,0×2,0×1,3 m + Herd 0,5, Öffnung 1,1×1,1. BShape 12 nur Zierkamin. FireHook Standard = VfxFire.Attach. BlockPlan mit Herdstein + Abdeckplatte (Platte zieht, Block verschließt).
- Helligkeit: Restlicht 0,02 je Umgebung, Scheite ×0,4; Rückwand Median 26–29 bei Tag (Bild-QS-Ziel 18–30). Im Brennraum ist fast alles Emission (ohne Restlicht Median 0).
- Fallen: nach main-Merge nie `git add -A game/src` (zieht fremde .uid mit, Ober-QS P1). main stellt Sofas frei in Räume → Seating.SeatOn Rücken zur näheren Wand/Blick zum Tisch.
- QS_CHECK docs/nachtraege/M2-29b_QS_CHECK.md, Bilder Projektdateien lordsurvival/bilder/M2-29b_kamin_1x1/<fall>/. Vorschau lokal /tmp/vs2 (+#69 eingemischt, geht verloren); Render /tmp/r2.sh.
- kamin_1 (Fab) erst nach AS-Feuerraum-Umbau.
