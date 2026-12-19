# QS_CHECK Ausrüstungsprobe Windows (Spiel-Thread, 18.12.)
- Befund PC: Test „Ausrüstung: Verdrahtung im echten Spiel“ rot, „fehlt“ = genau die Pflichtzeilen mit Umlaut/Gedankenstrich (Öffnen, Schnellzugriff 6–0, Schließen, ungebundene … öffnet). Ursache: stdout des Kindprozesses ist unter Windows nicht UTF-8, Sonderzeichen gehen verloren; Cloud/Linux ist UTF-8 = grün.
- Fix: Probe gibt nur ASCII aus (AusruestungTest.Ascii: ä→ae, ö→oe, ü→ue, ß→ss, – → -), Test vergleicht gegen die ASCII-Fassung der Pflichtzeilen. Keine Spielfunktion berührt (nur Test/Probe).
- Cloud: Probe Exit 0, 13 Zeilen, Test grün. Windows-Bestätigung: BB1 am PC (Suite-Zeile „Verdrahtung im echten Spiel (Taste P …)“).
- Spielnachweis (Liste W): Test fährt weiter das echte Spiel (Taste P) als Kindprozess.
