---
name: projektablage-pc
description: Wo ausgelagerte Asset-Pakete liegen (Lords PC) und wie man große Dateien hinkopiert
---
- 7.12. (Lord ok): 10 Ordner aus lordsurvival/assets auf Lords PC verschoben nach I:\LordSurvival\_projektablage\assets\<ordner>\ (zombies_aab, zombies, texturen, fab_stationen_kueche, animation_quellen, metahuman_haendler, fab_moebel, zombies_tf, fab_kisten, waffen ohne vorschau/). Liste: lordsurvival/assets/AUSGELAGERT.md. Projekt danach ca. 4,9 GB für lordsurvival.
- waffen/*/vorschau/ (~1,4 GB) blieb im Projekt, weil Waffen-Threads dort laufend neu rendern. Verifizierte Kopie liegt auch auf dem PC: nächster Kandidat, falls Platz nötig.
- Technik: device_commit_files liest aus /mnt/project-files höchstens 25 MB je Datei und 50 Dateien je Aufruf. Bewährt: tar + split in 24-MB-Teile, rundenweise (ca. 430 MB) über einen Zwischenordner, auf dem PC per Remote Control mit PowerShell zusammensetzen, prüfen (SHA256) und mit tar.exe auspacken. Remote Control verweigert Löschbefehle ohne Lords eigenes Wort.
- Teilpakete _projektablage\_teile auf Lords Wort (7.12. 06:02) gelöscht (8 GB). Beim nächsten Mal das Skript die zusammengesetzten .tar sofort löschen lassen.
