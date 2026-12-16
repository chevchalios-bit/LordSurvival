# Skill ls-block-remaster (Lord 16.12. 18:38 „Ja, Speicher die Skills und lass sie die Bauer direkt nutzen“)

Lord 16.12. 17:36: Alte Blöcke gefallen ihm. Look behalten, nur Qualität auf 10. Nicht durch neues Design ersetzen, keine alten IDs zurückziehen, bis Lord je Familie nach Vergleichstafel entscheidet.

1. Alte GLB und Maße aus dem Index (Audit: `/mnt/project-files/block_katalog/audit_alte_bloecke/NACHARBEIT_PRIORITAET.md`, Spalte „Look“). Falle: Welle 1–13 sichtbares Netz heißt `<id>-col`, ab Welle 15 ist `-col` die Kollisionshülle.
2. Referenzbild des alten Blocks mit Maßen (gleiche Kamera wie die Tafel).
2a. **Texturquelle zuerst** (Lord 16.12. 20:03: alte Texturen wirken stimmiger): Quelle der Original-Texturen bestimmen. CC0 → weiterverwenden. Fab/Megascans → nächstliegenden CC0-Scan wählen und per Histogramm an Farbton, Kontrast, Fugenbild und Alterung angleichen (Vergleich alt/neu nebeneinander). Erst danach Geometrie. Quelle als `textur_quelle` in extras/Index eintragen (`cc0:<scan>` | `fab-angeglichen:<cc0-scan>`).
3. Silhouette, Proportionen, Farbwirkung behalten. Verbessern: saubere Geometrie (Fasen, Profile, Details), UVs neu (Welle-14-Vordächer haben keine), CC0-PBR (Albedo + Normal + ORM) statt Fab, Zustände aus der gemeinsamen Verfallslogik, Container/Animation nach Lord-Regeln.
3a. **Charakter UND Realismus** (Lord 16.12. 20:08, gilt für neue Blöcke und Remaster): stimmige, charaktervolle Texturen und Farbwirkung mit Geschichte (Gebrauchsspuren, Marken-/Lore-Farben, eigene Handschrift wie die alten Blöcke), nicht nur fotorealistisch-neutral. Tafel: Charakter eigene Zeile in der Note; neutral-graues Ergebnis = keine 9.
4. Gleiche ID, gleiche `masse_m`, Raster einhalten. Funktion nachrüsten (Lord 18:47): was Station oder Behälter sein könnte, bekommt `station`/`container` mit Knoten `tuer_`/`klappe_`/`schublade_` + Clips open/close; Strom-Geräte `braucht_strom`, `verbrauch_w`, `strom_fallback`, an/aus-Zustand.
5. `vorab_pruefung.py`, dann Tafel: alter Block klein oben, neuer groß, Echtfoto daneben, einspaltig fürs Handy.
6. Ehrliche Note, erst ab 9 liefern; Lord entscheidet je Familie.

Tempo: Familien mit gleichem Fehlerbild (keine UVs, nur Fab-Textur) als Stapel per Unteragent (Sonnet) vorbereiten; Urteil beim Opus-Thread.
