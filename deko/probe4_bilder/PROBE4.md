# Deko Probe 4 – Lieferung 4: Varianten

Stand 09.12.2026. Ziel (Lord 9.12.): nicht in jedem Haus dieselben Bilder, Bücher, Pflanzen, Teppiche. Varianten über Material/Textur derselben Geometrie, je Variante eigene glb-id `<teil>_vNN`. Bau: `_quellen/deko/_werkzeug/eigenbau4.py` (setzt auf eigenbau3 auf), Texturen `eigen_texturen4.py` + Etiketten. Kein Godot-Render, nur Blender-Kontrollbild `kontrolle_4.jpg`. Zeitlimit 07:45 – was fehlt, steht unten.

## Varianten

- **Bilderrahmen:** 11 Varianten (klein 3, mittel 3, groß 3, gefallen 2). 8 neue eigene Motive `bild_4..11` (Landschaften Herbst/Winter/Ufer/Abend, 2 Stillleben), verblichen, vergilbt, Stockflecken, bei der Hälfte Glas gesprungen. Rahmen dunkel (Nussbaum) / schwarz / hell getönt (als „gold“ angelegt, wirkt im Bild nur wie helles Holz – Gold-Abblätterung fehlt noch).
- **Bücher:** 10 Varianten (liegend 4, offen 3, Stapel 3), Einbandfarben von 5 auf 11 erweitert, je Variante andere Mischung.
- **Teppiche:** 7 Varianten mit 3 neuen eigenen Mustern (geometrisch 70er, Flickenteppich, Orient blau): groß 2, klein 2, **Läufer 0,7 × 2,5 m neu** 3.
- **Topfpflanzen:** vertrocknete Geranie, Kaktus (neue Geometrie, Tontopf), aufhebbar raycastonly.
- **Etiketten:** Bierflasche 3, Wodkaflasche 3 (eigene Etiketten ohne Marken/Text), Dose 6 Farben.

Kollision, Dreieckslimits und Lizenzfelder wie Lieferung 3 (Varianten erben die Einstellungen ihres Grundteils).

## Messtabelle

Ergebnis: 11 bestanden, 0 nicht bestanden, 24 nur Raycast, 7 ohne Kollision.

| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Lizenz | Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|---|
| bilderrahmen_gefallen_v01 | mittel | 0.44×0.06×0.53 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gefallen_v02 | mittel | 0.41×0.05×0.51 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v01 | mittel | 0.72×0.88×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v02 | mittel | 0.71×0.88×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_gross_v03 | mittel | 0.67×0.85×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v01 | klein | 0.24×0.28×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v02 | klein | 0.23×0.28×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_klein_v03 | klein | 0.23×0.27×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v01 | mittel | 0.47×0.56×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v02 | mittel | 0.44×0.53×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| bilderrahmen_mittel_v03 | mittel | 0.48×0.56×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv eigene prozedurale Textur (eigen_texturen4.py), kein Fremdbild |
| buch_liegend_v01 | klein | 0.26×0.03×0.22 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v02 | klein | 0.18×0.03×0.24 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v03 | klein | 0.20×0.03×0.25 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_liegend_v04 | klein | 0.27×0.03×0.25 | 336 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buch_offen_v01 | mittel | 0.34×0.02×0.37 | 470 | 304 | 1 | 0.4 | 0.9 | – | bestanden | CC0 | – |
| buch_offen_v02 | mittel | 0.25×0.02×0.32 | 470 | 304 | 1 | 0.4 | 1.0 | – | bestanden | CC0 | – |
| buch_offen_v03 | mittel | 0.29×0.02×0.35 | 470 | 304 | 1 | 0.4 | 1.0 | – | bestanden | CC0 | – |
| buecherstapel_v01 | klein | 0.20×0.14×0.25 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buecherstapel_v02 | klein | 0.21×0.12×0.27 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| buecherstapel_v03 | klein | 0.20×0.12×0.26 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| teppich_gross_v01 | gross | 2.00×0.06×3.00 | 5820 | 2328 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_gross_v02 | gross | 2.00×0.06×3.00 | 5820 | 2328 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_klein_v01 | gross | 1.00×0.05×1.50 | 2512 | 1004 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_klein_v02 | gross | 1.00×0.05×1.50 | 2512 | 1004 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v01 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v02 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| teppich_laeufer_v03 | gross | 0.70×0.06×2.50 | 2306 | 922 | 0 | – | – | – | keine Kollision | CC0 | flach (1 cm): keine Kollision (Auftrag) |
| topfpflanze_geranie | mittel | 0.35×0.42×0.29 | 1940 | 775 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| topfpflanze_kaktus | mittel | 0.24×0.50×0.24 | 872 | 348 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | aufhebbar: nur raycastonly-Form (Auftrag) |
| bierflasche_stehend_v01 | klein | 0.07×0.26×0.07 | 485 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_stehend_v02 | klein | 0.07×0.26×0.07 | 485 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| bierflasche_stehend_v03 | klein | 0.07×0.26×0.07 | 485 | 194 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#3d2814, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v01 | klein | 0.07×0.27×0.07 | 484 | 193 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v02 | klein | 0.07×0.27×0.07 | 485 | 194 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| wodkaflasche_stehend_v03 | klein | 0.07×0.27×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | Fab Standard | Glasfläche eigenes Material 'glas' (#8f9893, roughness 0.08, opak) für Fake-Glas-Shader |
| dose_heil_v01 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v02 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v03 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v04 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v05 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |
| dose_heil_v06 | klein | 0.07×0.12×0.07 | 484 | 192 | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | – |

## Nicht gemacht / Abweichungen

- Bucheinbände: einfarbig gealtert, noch ohne Prägezeilen/Titel und ohne eigene Einbandtextur (24 Einbände nicht erreicht: 11 Farben).
- Teppich-Muster: 4 statt 12 (1 alt + 3 neu).
- Töpfe Emaille/Plastik und weitere Pflanzenarten: entfallen (Auftrag geändert: Pflanzen kommen vom Asset-Thread); Geranie/Kaktus nur im Tontopf.
- Geschirr-Dekore: Auftrag zurückgezogen; Blender-Dateien `teller_v01..03`, `tasse_v01..03` liegen gebaut, aber nicht gebacken.

## Gemälde (Lieferung 4b, 09.12.2026)

Auf Lords Ja (08:44) 16 gemeinfreie Gemälde von Wikimedia Commons geladen (Maler vor 1900 gestorben, auf Commons „Public domain“): `_quellen/deko/gemaelde/` (je ~1280 px) mit `info.json` (Titel, Maler, Todesjahr, Commons-URL, Lizenz). Aufbereitung `gemaelde_altern.py`: auf das Rahmenformat zugeschnitten (Querformat-Bilder in Querrahmen), verblichen, vergilbt, Stockflecken, jedes dritte Glas gesprungen. Rahmentöne neu: Nussbaum, schwarz, **weiß gestrichen** und **Blattgold mit Abplatzern** (Lack/Gold über Holz, an Flecken abgeplatzt, Gold metallisch). Kontrollbild `kontrolle_4b.jpg`.

| id | Gemälde | Maler | Rahmen | Quelle |
|---|---|---|---|---|
| bilderrahmen_gross_v12 | Ivan Ivanovich Shishkin - Rye field, 1878.jpg | Iwan Schischkin († 1898) | nuss | [Commons](https://commons.wikimedia.org/wiki/File:Ivan_Ivanovich_Shishkin_-_Rye_field,_1878.jpg) |
| bilderrahmen_mittel_v13 | Shishkin, Ivan - Morning in a Pine Forest.jpg | Iwan Schischkin († 1898) | gold | [Commons](https://commons.wikimedia.org/wiki/File:Shishkin,_Ivan_-_Morning_in_a_Pine_Forest.jpg) |
| bilderrahmen_klein_v14 | At the Edge of a Birch Grove (Shishkin).jpg | Iwan Schischkin († 1898) | schwarz | [Commons](https://commons.wikimedia.org/wiki/File:At_the_Edge_of_a_Birch_Grove_(Shishkin).jpg) |
| bilderrahmen_mittel_v15 | Ivan Shishkin - Winter.JPG | Iwan Schischkin († 1898) | weiss | [Commons](https://commons.wikimedia.org/wiki/File:Ivan_Shishkin_-_Winter.JPG) |
| bilderrahmen_gross_v16 | RooksBackOfSavrasov.jpg | Alexei Sawrassow († 1897) | nuss | [Commons](https://commons.wikimedia.org/wiki/File:RooksBackOfSavrasov.jpg) |
| bilderrahmen_klein_v17 | Алексей К. Саврасов - Проселок (1873).jpg | Alexei Sawrassow († 1897) | gold | [Commons](https://commons.wikimedia.org/wiki/File:%D0%90%D0%BB%D0%B5%D0%BA%D1%81%D0%B5%D0%B9_%D0%9A._%D0%A1%D0%B0%D0%B2%D1%80%D0%B0%D1%81%D0%BE%D0%B2_-_%D0%9F%D1%80%D0%BE%D1%81%D0%B5%D0%BB%D0%BE%D0%BA_(1873).jpg) |
| bilderrahmen_gefallen_v18 | Fyodor Vasilyev - Thaw - Google Art Project.jpg | Fjodor Wassiljew († 1873) | schwarz | [Commons](https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_-_Thaw_-_Google_Art_Project.jpg) |
| bilderrahmen_mittel_v19 | Fyodor Vasilyev Wet meadow Study 11011.jpg | Fjodor Wassiljew († 1873) | weiss | [Commons](https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_Wet_meadow_Study_11011.jpg) |
| bilderrahmen_gross_v20 | John Constable - The Hay Wain (1821).jpg | John Constable († 1837) | nuss | [Commons](https://commons.wikimedia.org/wiki/File:John_Constable_-_The_Hay_Wain_(1821).jpg) |
| bilderrahmen_klein_v21 | Souvenir de Mortefontaine - Jean-Baptiste Camille Corot - Musée du Louvre Peintures MI 692 bis - photo 2.jpg | Camille Corot († 1875) | gold | [Commons](https://commons.wikimedia.org/wiki/File:Souvenir_de_Mortefontaine_-_Jean-Baptiste_Camille_Corot_-_Mus%C3%A9e_du_Louvre_Peintures_MI_692_bis_-_photo_2.jpg) |
| bilderrahmen_mittel_v22 | De molen bij Wijk bij Duurstede Rijksmuseum SK-C-211.jpeg | Jacob van Ruisdael († 1682) | schwarz | [Commons](https://commons.wikimedia.org/wiki/File:De_molen_bij_Wijk_bij_Duurstede_Rijksmuseum_SK-C-211.jpeg) |
| bilderrahmen_gross_v23 | Meindert Hobbema 001.jpg | Meindert Hobbema († 1709) | weiss | [Commons](https://commons.wikimedia.org/wiki/File:Meindert_Hobbema_001.jpg) |
| bilderrahmen_gefallen_v24 | Sortie de forêt à Fontainebleau, soleil couchant par Théodore Rousseau.jpg | Théodore Rousseau († 1867) | nuss | [Commons](https://commons.wikimedia.org/wiki/File:Sortie_de_for%C3%AAt_%C3%A0_Fontainebleau,_soleil_couchant_par_Th%C3%A9odore_Rousseau.jpg) |
| bilderrahmen_klein_v25 | Still Life Pewter and Silver Vessels and a Crab.jpg | Willem Claesz. Heda († 1680) | gold | [Commons](https://commons.wikimedia.org/wiki/File:Still_Life_Pewter_and_Silver_Vessels_and_a_Crab.jpg) |
| bilderrahmen_mittel_v26 | Jean Siméon Chardin - Still-Life with Cat and Rayfish - WGA04740.jpg | Jean Siméon Chardin († 1779) | schwarz | [Commons](https://commons.wikimedia.org/wiki/File:Jean_Sim%C3%A9on_Chardin_-_Still-Life_with_Cat_and_Rayfish_-_WGA04740.jpg) |
| bilderrahmen_gefallen_v27 | Pieter Claesz - still life famsf.jpg | Pieter Claesz († 1660) | weiss | [Commons](https://commons.wikimedia.org/wiki/File:Pieter_Claesz_-_still_life_famsf.jpg) |

Messwerte:

| Teil | Klasse | B×H×T m | LOD0 Δ | LOD1 Δ | Hüllen | p95 cm | max cm | Abstellfl. cm | Ergebnis | Lizenz | Hinweis |
|---|---|---|---|---|---|---|---|---|---|---|---|
| bilderrahmen_gross_v12 | mittel | 0.88×0.70×0.03 | 446 | 288 | 1 | 1.2 | 1.2 | – | bestanden | CC0 | Motiv: Ivan Ivanovich Shishkin - Rye field, 1878.jpg – Iwan Schischkin († 1898), Public Domain, https://commons.wikimedia.org/wiki/File:Ivan_Ivanovich_Shishkin_-_Rye_field,_1878.jpg; Rahmen nuss |
| bilderrahmen_mittel_v13 | mittel | 0.54×0.45×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Shishkin, Ivan - Morning in a Pine Forest.jpg – Iwan Schischkin († 1898), Public Domain, https://commons.wikimedia.org/wiki/File:Shishkin,_Ivan_-_Morning_in_a_Pine_Forest.jpg; Rahmen gold |
| bilderrahmen_klein_v14 | klein | 0.23×0.27×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv: At the Edge of a Birch Grove (Shishkin).jpg – Iwan Schischkin († 1898), Public Domain, https://commons.wikimedia.org/wiki/File:At_the_Edge_of_a_Birch_Grove_(Shishkin).jpg; Rahmen schwarz |
| bilderrahmen_mittel_v15 | mittel | 0.55×0.47×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Ivan Shishkin - Winter.JPG – Iwan Schischkin († 1898), Public Domain, https://commons.wikimedia.org/wiki/File:Ivan_Shishkin_-_Winter.JPG; Rahmen weiss |
| bilderrahmen_gross_v16 | mittel | 0.68×0.86×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: RooksBackOfSavrasov.jpg – Alexei Sawrassow († 1897), Public Domain, https://commons.wikimedia.org/wiki/File:RooksBackOfSavrasov.jpg; Rahmen nuss |
| bilderrahmen_klein_v17 | klein | 0.23×0.28×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv: Алексей К. Саврасов - Проселок (1873).jpg – Alexei Sawrassow († 1897), Public Domain, https://commons.wikimedia.org/wiki/File:%D0%90%D0%BB%D0%B5%D0%BA%D1%81%D0%B5%D0%B9_%D0%9A._%D0%A1%D0%B0%D0%B2%D1%80%D0%B0%D1%81%D0%BE%D0%B2_-_%D0%9F%D1%80%D0%BE%D1%81%D0%B5%D0%BB%D0%BE%D0%BA_(1873).jpg; Rahmen gold |
| bilderrahmen_gefallen_v18 | mittel | 0.59×0.06×0.52 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Fyodor Vasilyev - Thaw - Google Art Project.jpg – Fjodor Wassiljew († 1873), Public Domain, https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_-_Thaw_-_Google_Art_Project.jpg; Rahmen schwarz |
| bilderrahmen_mittel_v19 | mittel | 0.54×0.46×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Fyodor Vasilyev Wet meadow Study 11011.jpg – Fjodor Wassiljew († 1873), Public Domain, https://commons.wikimedia.org/wiki/File:Fyodor_Vasilyev_Wet_meadow_Study_11011.jpg; Rahmen weiss |
| bilderrahmen_gross_v20 | mittel | 0.88×0.71×0.03 | 446 | 288 | 1 | 1.2 | 1.2 | – | bestanden | CC0 | Motiv: John Constable - The Hay Wain (1821).jpg – John Constable († 1837), Public Domain, https://commons.wikimedia.org/wiki/File:John_Constable_-_The_Hay_Wain_(1821).jpg; Rahmen nuss |
| bilderrahmen_klein_v21 | klein | 0.27×0.23×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv: Souvenir de Mortefontaine - Jean-Baptiste Camille Corot - Musée du Louvre Peintures MI 692 bis - photo 2.jpg – Camille Corot († 1875), Public Domain, https://commons.wikimedia.org/wiki/File:Souvenir_de_Mortefontaine_-_Jean-Baptiste_Camille_Corot_-_Mus%C3%A9e_du_Louvre_Peintures_MI_692_bis_-_photo_2.jpg; Rahmen gold |
| bilderrahmen_mittel_v22 | mittel | 0.54×0.46×0.03 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: De molen bij Wijk bij Duurstede Rijksmuseum SK-C-211.jpeg – Jacob van Ruisdael († 1682), Public Domain, https://commons.wikimedia.org/wiki/File:De_molen_bij_Wijk_bij_Duurstede_Rijksmuseum_SK-C-211.jpeg; Rahmen schwarz |
| bilderrahmen_gross_v23 | mittel | 0.88×0.71×0.03 | 446 | 288 | 1 | 1.2 | 1.2 | – | bestanden | CC0 | Motiv: Meindert Hobbema 001.jpg – Meindert Hobbema († 1709), Public Domain, https://commons.wikimedia.org/wiki/File:Meindert_Hobbema_001.jpg; Rahmen weiss |
| bilderrahmen_gefallen_v24 | mittel | 0.56×0.05×0.48 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Sortie de forêt à Fontainebleau, soleil couchant par Théodore Rousseau.jpg – Théodore Rousseau († 1867), Public Domain, https://commons.wikimedia.org/wiki/File:Sortie_de_for%C3%AAt_%C3%A0_Fontainebleau,_soleil_couchant_par_Th%C3%A9odore_Rousseau.jpg; Rahmen nuss |
| bilderrahmen_klein_v25 | klein | 0.27×0.23×0.02 | 446 | – | 1 | – | – | – | nur raycastonly (aufhebbar) | CC0 | Motiv: Still Life Pewter and Silver Vessels and a Crab.jpg – Willem Claesz. Heda († 1680), Public Domain, https://commons.wikimedia.org/wiki/File:Still_Life_Pewter_and_Silver_Vessels_and_a_Crab.jpg; Rahmen gold |
| bilderrahmen_mittel_v26 | mittel | 0.46×0.55×0.03 | 446 | 288 | 1 | 1.0 | 1.0 | – | bestanden | CC0 | Motiv: Jean Siméon Chardin - Still-Life with Cat and Rayfish - WGA04740.jpg – Jean Siméon Chardin († 1779), Public Domain, https://commons.wikimedia.org/wiki/File:Jean_Sim%C3%A9on_Chardin_-_Still-Life_with_Cat_and_Rayfish_-_WGA04740.jpg; Rahmen schwarz |
| bilderrahmen_gefallen_v27 | mittel | 0.54×0.05×0.60 | 446 | 288 | 1 | 1.1 | 1.1 | – | bestanden | CC0 | Motiv: Pieter Claesz - still life famsf.jpg – Pieter Claesz († 1660), Public Domain, https://commons.wikimedia.org/wiki/File:Pieter_Claesz_-_still_life_famsf.jpg; Rahmen weiss |

Lizenz: Motiv Public Domain; das Rahmenholz nutzt eine Megascans-Textur → Teil gesamt „Fab Standard“ (nicht rot).

## Rahmenmaterialien (4c, 09.12.2026)

Alle Bilderrahmen v01–v27 neu gebaut und gebacken (gleiche ids), Werkzeug `rahmen4c.py`:
- **Geometrie:** vier Profilleisten mit **Gehrung** (45°-Fugen an den Ecken, 0,4 mm Fuge), Kanten leicht abgestoßen (Fase 1,5 mm). Keine Plankentextur mehr.
- **Holz (Nussbaum/schwarz):** eigene prozedurale Maserung **längs jeder Leiste** (eigene UV je Leiste), **Kehle** als Profil im Normal; schwarz = Lack über Nussbaum, an Kanten/Ecken abgestoßen.
- **Blattgold:** gedeckter Goldton #9c7a3c–#7a5f2e, metallic 1, Rauheit 0,4 (Patina 0,6), dunkle Patina in der Kehle; kleine Abplatzer (1–5 mm) nur an Kanten und Ecken, darunter rotbrauner Bolus bzw. Kreidegrund. Kein Fleckmuster mehr.
- **Weiß gestrichen:** vergilbtes Weiß, feines Craquelé, Abplatzer an Kanten/Ecken mit grauem Holz darunter.
- Kontrollbild `kontrolle_4c.jpg`: je Rahmen 1,5 m und 0,5 m (bei großen Rahmen zeigt 0,5 m nur einen Ausschnitt). Kollision: alle bestanden bzw. raycastonly wie vorher. Lizenz unverändert (jetzt ohne Megascans-Textur im Rahmen: CC0/eigen bzw. Motiv Public Domain).
