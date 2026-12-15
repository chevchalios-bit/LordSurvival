# Varianten und Verfallsstufen je Gebäude (Planer, Lord 15.12. 20:09)

Lord: Von jedem Gebäude braucht es später **mehrere Varianten**, jeweils **leicht, mittel, stark verfallen**. Das gilt zusätzlich zu den Master-Zuständen heil / zerstört / völlig zerstört (S15/S23). Jedes Bau-Blatt hat dafür Abschnitt 7.

## Variantenachsen (Layout, mind. 3 je Gebäudeart, nach Mega-Prompt Q11)
Grundriss/Anbauten (L/T/U, Anbau links/rechts), Dachform, Fassadenmaterial, Geschosszahl/Höhe, Eingangslage, Schild/Firmenfarbe, Grundstücksform/Bodenbelag. Einmalige Wahrzeichen: 1 Layout, 3 Ausprägungen aus Seed (nur Verfall/Dekor).

## Verfallsstufen (je Layout)
| Stufe | Bild | Gebäudehülle | Innen | Außen |
|---|---|---|---|---|
| **V0 intakt** | gepflegt/leicht gealtert | alles dicht | Möbel an Wand, Lampen leuchten | Beläge heil |
| **V1 leicht verfallen** | verwittert | Putz-/Farbschäden, Moos, einzelne Scheiben zerbrochen, Türen/Läden schief oder offen, Dachziegel fehlen vereinzelt, Rinne lose | Staub, Laub, umgekippte Stühle, Müll | Risse, Unkraut in Fugen, Graffiti, Zaun lückig |
| **V2 mittel verfallen** | ungepflegt, beschädigt | Wandlöcher, Dachloch(er), viele Scheiben weg, Türen ausgehängt, Ziegel-/Putzabplatzungen bis Mauerwerk, Balken sichtbar | Möbel verrutscht/zerbrochen, Wasserflecken, Schutt in Ecken, Pfützen | Schlaglöcher, Büsche an der Wand, Autowrack, Zaun umgekippt |
| **V3 stark verfallen** | Ruine | Teileinsturz (Dach teils/überwiegend weg, Giebel/Wandstümpfe, Decke durchgebrochen, Treppe abgerissen), Wandkronen zahnig | Schutthaufen, Balken/Sparren, Bäume und Sträucher im Raum | Bäume im Dach, Asphalt aufgebrochen, Überwuchs |
(Darüber: zerstört / völlig zerstört nach Master.)

## Blockbedarf für Verfall (an Block-Bauer)
- **Bruchformen je Wand-/Dach-/Deckenfamilie:** Halb-, Viertel-, Dreiviertelblock (Ecken diagonal gebrochen), Wandstumpf 1/2/3 m, Zahnkante (3 Varianten), Giebelrest, Fensterbogen-Rest, Schornsteinrest.
- **Dach-Verfall:** Dach mit Loch (klein/mittel/groß), Sparren sichtbar, Dach eingestürzt (Rampe, Bruchkante), Ziegelschutt, Moos-/Bewuchs-Zustand.
- **Decken/Treppen:** Deckendurchbruch, Deckenrest mit Balken, Treppe abgebrochen (Stufen fehlen, Wange schief).
- **Schutt/Streugut:** Schutthaufen 1×1, 2×2, 3×3 (Ziegel, Putz, Holz, Beton, Dach), Glassplitter, umgestürzte Regale/Möbel, Dachrinnen- und Fallrohrreste.
- **Überwuchs:** Efeu/Wildwuchs an Wand (Decal+Block), Gras/Strauch im Innenraum, Baum durch Dach (2 Größen), Moos auf Dach und Boden.
- **Zustände je Block:** heil, leicht (verwittert), mittel (beschädigt), stark (zerstört), plus Sonderzustände je Art. Gleiche ID/Maße, siehe FEHLLISTE_MASTER §7.
- Fenster/Türen bleiben eigene Blöcke, ihre Zustände (zerbrochen, ausgehängt, verzogen, fehlt) gehören zur Verfallsstufe.

## Prüfregeln Planer
1. Jede Stufe muss logisch aus der vorherigen folgen (V2 hat die Schäden von V1 plus mehr). 2. Nichts schwebt (Statik, Stützen/Reste stehen), Schuttmengen plausibel zur Gebäudemasse. 3. Lampen/Strom: ab V2 Lampen defekt/teils aus.
