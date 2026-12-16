# Nachschlage-Kapitel `K7_muster_a_b.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 1653-1949 -->
### 10.10 Muster A – 7DTD-Wohnküche (5 × 5 × 3, Flucht-/Einbruchsszene)
**Szene:** Die Familie wollte fliehen: Der Tisch ist für drei gedeckt, der Stuhl liegt um, die Haustür ist von innen **verbarrikadiert**, die Fluchttür zum Flur steht offen, Kartons stehen halb gepackt. Plünderer sind durch das **Einbruchsfenster** (Süd, leere Fensterzelle) gekommen. Ein Schläfer döst im Sessel der dunklen Sitzecke, ein Notgroschen steckt unter Brettern in der Haustür-Ecke. Zustand der Vorlage: **Intakt**; ausnahmsweise **eine** offene Fensterzelle (Einbruchsstelle) – das ist die Narrativ-Ausnahme zu §1.3 (max. 1 je Raum, nur mit Lore).
- **Plan-Bezug:** Wohnhaus-Archetyp (`planDatei` `49_generische_gebaeude_wohnen_land.md`), Tier **T1**.
- **Maße:** Bauzellen `x 0–6, z 0–6` (Umfangsring = Wände), Innenfläche 5,75 × 5,75 m = **5 × 5 Möbelmodule + 0,75 m Gang**, lichte Höhe **3** (`y 0–2`), Decke `y = 3` (1 Block), Fundament `y = -1`.
- **Öffnungen:** Fluchttür Nord `(2,0..1,0)` (1×2, offen) · Haustür Süd `(4,0..1,6)` (1×2, geschlossen, barrikadiert) · **Einbruchsfenster Süd `(2,1,6)`** (leere Zelle, Brüstung 1,0 m, Sturz volle Zelle) · Fenster West `(0,1,3)` über der Spüle (`sf_k_m`, innen vernagelt).
- **Materialien (Rollen §5.7):** Wand West/Süd `Putz` (Küche, abwaschbar-Ersatz), Wand Nord (Flurseite ab Zarge) und Ost `Tapete` (Wohn-/Essbereich, Teil `Innenwand`), Wechsel an der **Türzarge** (Sturz `Putz`); Boden `Holz`-Dielen (Wohn-/Essbereich, Teppich nur hier), Küchenstreifen `x = 1` + Umfangsring `Beton` (abwaschbar); Decke `Holz` (Grenzfall Spannweite: Mittelzelle 3 = Span `Holz` 3 → bei Prüferfehler „Statik“ auf `Beton` wechseln). Ziel-Texturen (📸, noch nicht als `BMat`): `klinik_wandfliesen_weiss_alt` für den Küchenstreifen, sobald angemeldet. = **3 Hauptmaterialien** (Putz, Tapete, Holz) + Akzent Beton.
- **Fokus-Möbel & Funktionsgruppen:** Fokus = **gedeckter Esstisch** `m:esstisch` mit Hängeleuchte (Gruppe Essen: Tisch + 3 Stühle + Teppich + Leuchte); Küchenzeile West (`m:kuehlschrank_alt` – `m:k_schubladen` – `m:k_spuele` unter dem Fenster – `m:ofen_alt_1` – `m:k_schubladen`, Oberschrank ≥ 1 Block neben Fenstern); Sitzecke NE (`m:sessel_alt` + `m:beistelltisch`).
```json
{"palette":[
  {"z":"E","form":"block","stoff":"Beton","rot":0,"teil":"Fundament"},
  {"z":"F","form":"block","stoff":"Holz","rot":0,"teil":"Fundament"},
  {"z":"a","form":"q_r8_r8_m2","stoff":"Putz","rot":0,"teil":"Wand"},
  {"z":"b","form":"q_r8_r8_m2","stoff":"Putz","rot":1,"teil":"Wand"},
  {"z":"c","form":"q_r8_r8_m2","stoff":"Tapete","rot":0,"teil":"Innenwand"},
  {"z":"d","form":"q_r8_r8_m2","stoff":"Tapete","rot":1,"teil":"Innenwand"},
  {"z":"e","form":"wv_em_4","stoff":"Putz","rot":0,"teil":"Ecke"},
  {"z":"f","form":"wv_em_4","stoff":"Putz","rot":1,"teil":"Ecke"},
  {"z":"g","form":"wv_em_4","stoff":"Putz","rot":2,"teil":"Ecke"},
  {"z":"h","form":"wv_em_4","stoff":"Putz","rot":3,"teil":"Ecke"},
  {"z":"w","form":"sf_k_m","stoff":"Holz","rot":1,"teil":"Fenster"},
  {"z":"D","form":"block","stoff":"Holz","rot":0,"teil":"Decke"}
]}
```
**Raster (Ausschnitt, `ebenen`):**
```
y = -1   (Zeile = z, Zeichen = x)
  z0  EEEEEEE
  z1  EEFFFFE
  z2  EEFFFFE
  z3  EEFFFFE
  z4  EEFFFFE
  z5  EEFFFFE
  z6  EEEEEEE

y = 0   (Zeile = z, Zeichen = x)
  z0  ea.cccf
  z1  b.....d
  z2  b.....d
  z3  b.....d
  z4  b.....d
  z5  b.....d
  z6  haaa.ag

y = 1   (Zeile = z, Zeichen = x)
  z0  ea.cccf
  z1  b.....d
  z2  b.....d
  z3  w.....d
  z4  b.....d
  z5  b.....d
  z6  ha.a.ag

y = 2   (Zeile = z, Zeichen = x)
  z0  eaacccf
  z1  b.....d
  z2  b.....d
  z3  b.....d
  z4  b.....d
  z5  b.....d
  z6  haaaaag

y = 3   (Zeile = z, Zeichen = x)
  z0  DDDDDDD
  z1  DDDDDDD
  z2  DDDDDDD
  z3  DDDDDDD
  z4  DDDDDDD
  z5  DDDDDDD
  z6  DDDDDDD
```
```json
{"ebenen":[{"y":-1,"zeilen":["EEEEEEE","EEFFFFE","EEFFFFE","EEFFFFE","EEFFFFE","EEFFFFE","EEEEEEE"]},{"y":0,"zeilen":["ea.cccf","b.....d","b.....d","b.....d","b.....d","b.....d","haaa.ag"]},{"y":1,"zeilen":["ea.cccf","b.....d","b.....d","w.....d","b.....d","b.....d","ha.a.ag"]},{"y":2,"zeilen":["eaacccf","b.....d","b.....d","b.....d","b.....d","b.....d","haaaaag"]},{"y":3,"zeilen":["DDDDDDD","DDDDDDD","DDDDDDD","DDDDDDD","DDDDDDD","DDDDDDD","DDDDDDD"]}]}
```
- **Breadcrumb-Licht (Lichtplan):**
| Nr | Ort | Rolle | Quelle (echte Leuchte / Tageslicht) | Reichweite · Zustand | Begründung |
|---|---|---|---|---|---|
| 1 | Einbruchsfenster `(2,1,6)` | Einstieg | Tageslichtkegel durch die leere Fensterzelle | Tag (auch Zerstoert/Ruine) | zeigt den Weg Fenster → Flurtür |
| 2 | `(4,3,3.5)` (Lichtpunkt 2,62 m) | Fokus | `m:haengeleuchte` über dem gedeckten Tisch | 4,5 m · nur Intakt | Blickfang ab Einstieg, Wohn-/Fluchtszene |
| 3 | Flurtür Nord `(2,0,0)` | Weg weiter/Rückweg | offener Türspalt, Tageslicht/Flurlicht aus dem Gesamtprefab (hier keine Lampe) | Tag | Pfad führt zur offenen Tür |
| – | Sitzecke NE, Haustür-Ecke SE, Küchenzeile | **dunkel gelassen** | keine Lampe (`m:stehlampe_holz` bewusst weggelassen) | – | Schläfer- und Versteck-Zone bleibt im Halbdunkel |
- **Kausale Mikro-Deko-Cluster (`dm:`):** (1) *Abgebrochene Mahlzeit:* `dm:teller` ×3, `dm:tasse`, `dm:wodkaflasche_stehend_v02`, gekippter Stuhl `m:stuhl_holz_weiss:0:90`, `dm:teller_zerbrochen` · (2) *Einbruchsfenster:* `dm:teller_zerbrochen` ×2 (Scherben-Ersatz), `dm:flasche_gruen`, `dm:dose_eingedrueckt`, zweiter Kippstuhl · (3) *Haustür-Barrikade:* `m:kommode_1` (mit Beute), `dm:bretter_vernagelt_09` auf der Türinnenseite, `dm:bretter_angelehnt` · (4) *Fluchttür:* `dm:karton`, `dm:karton_platt`, `dm:zeitung_offen`, `dm:buch_liegend_v04`, `dm:bilderrahmen_gefallen_v27` · (5) *Küchenzeile:* `dm:topf_emailliert` auf dem Herd, `dm:einmachglas`, `dm:dose_heil_v02`, `dm:flasche_gruen` auf der Zeile, Brett am Fenster `dm:bretter_vernagelt_06` · Wandbilder `dm:bilderrahmen_gross_v12`, `dm:bilderrahmen_klein_v14`, `dm:bilderrahmen_mittel_v13`.
- **Hidden Stash (1):** Kiste (`kisten[]`, **ohne** `m:kiste_*`-Möbel – die Kiste spawnt ihr Modell selbst, §6.5) in der SE-Ecke `(6.018, 0, 5.5)` **hinter `dm:bretter_angelehnt` + `dm:zeitungsstapel`**, Tabelle `schlafzimmer` (Wertsachen/Notgroschen; würfelt selten die Kistenart `kleiner_tresor`). Spur: die Bretter lehnen **zu ordentlich** an der Wand; Zugang über Zelle `(5,5)` frei.
- **Schläfer (1, T1):** `(5.9, 0, 1.5)` im `m:sessel_alt` (Sitzecke NE). **Sichtlinie:** ab Einstieg `(2.5, 5.5)` **5,25 m** entfernt, im Halbdunkel (keine Lampe in der Sitzecke). **Hinterhalt-Begründung:** er schläft im Sessel (Möbel als Anker; **Blickrichtung ist im Format nicht abbildbar**, §2.6); wer den Tisch plündert oder zur Fluchttür geht, kommt ihm auf ≥ 3 m nah – fair, kein Instant-Hit am Einstieg/Türrahmen. `art` leer (Gebäude-Standard).
- **Beute (`kisten`, Tabellen ∈ `beute.json`):** `kueche` ×2 (Kühlschrank → Kistenart `kuehlschrank`/`kuechenschrank`; Schubladen), `haus` (Kommode in der Barrikade), `schlafzimmer` (Stash; kann `kleiner_tresor` würfeln). Wenig Beute am Einstieg, Wert am Rand (Stash) → Pacing §6.7.
- **Begehbarkeit (geprüft per Zellraster):** Einbruchsfenster `(2,5)` → Gang zwischen Küchenzeile und Tisch (1,9 m breit) → Fluchttür `(2,1)` frei; Haustür-Zelle `(4,6)` gesperrt (gewollt). Stühle am Tisch ≥ 1,8 m von der Küchenzeile.
- **Deko-Dichte:** 46 Deko-Teile in 5 Clustern (Wohnraum-Richtwert 15+ ✔), Lampe ✔, Fokus ✔, Mikro auf Auflageflächen (0,75 / 0,85 / 0,755 m) ✔.
```json
{"deko":[
  {"x":0.985,"y":0,"z":1.5,"nx":1,"nz":0,"set":"m:kuehlschrank_alt"},
  {"x":0.943,"y":0,"z":2.5,"nx":1,"nz":0,"set":"m:k_schubladen"},
  {"x":0.943,"y":0,"z":3.5,"nx":1,"nz":0,"set":"m:k_spuele"},
  {"x":0.879,"y":0,"z":4.5,"nx":1,"nz":0,"set":"m:ofen_alt_1"},
  {"x":0.943,"y":0,"z":5.5,"nx":1,"nz":0,"set":"m:k_schubladen"},
  {"x":0.835,"y":1.45,"z":5.5,"nx":1,"nz":0,"set":"m:k_oberschrank"},
  {"x":0.86,"y":0.826,"z":4.5,"nx":1,"nz":0,"set":"dm:topf_emailliert"},
  {"x":0.85,"y":0.85,"z":2.2,"nx":1,"nz":0,"set":"dm:einmachglas"},
  {"x":0.88,"y":0.85,"z":2.65,"nx":1,"nz":0,"set":"dm:dose_heil_v02"},
  {"x":0.8,"y":0.85,"z":2.92,"nx":1,"nz":0,"set":"dm:flasche_gruen"},
  {"x":0.64,"y":1.0,"z":3.5,"nx":1,"nz":0,"set":"dm:bretter_vernagelt_06"},
  {"x":4.0,"y":0,"z":3.5,"nx":0,"nz":1,"set":"m:esstisch"},
  {"x":3.5,"y":0,"z":2.5,"nx":0,"nz":1,"set":"m:stuhl_holz_alt"},
  {"x":4.5,"y":0,"z":2.5,"nx":0,"nz":1,"set":"m:stuhl_holz_weiss"},
  {"x":3.5,"y":0,"z":4.5,"nx":0,"nz":-1,"set":"m:stuhl_holz_weiss"},
  {"x":5.35,"y":0.2215,"z":4.65,"nx":-1,"nz":0,"set":"m:stuhl_holz_weiss:0:90"},
  {"x":4.0,"y":3.0,"z":3.5,"nx":0,"nz":1,"set":"m:haengeleuchte"},
  {"x":4.0,"y":0,"z":3.6,"nx":1,"nz":0,"set":"dm:teppich_klein_v01"},
  {"x":3.5,"y":0.75,"z":3.25,"nx":0,"nz":1,"set":"dm:teller"},
  {"x":4.5,"y":0.75,"z":3.25,"nx":0,"nz":1,"set":"dm:teller"},
  {"x":3.5,"y":0.75,"z":3.75,"nx":0,"nz":-1,"set":"dm:teller"},
  {"x":4.0,"y":0.75,"z":3.5,"nx":0.96,"nz":0.29,"set":"dm:tasse"},
  {"x":4.35,"y":0.75,"z":3.7,"nx":0,"nz":1,"set":"dm:wodkaflasche_stehend_v02"},
  {"x":4.9,"y":0,"z":4.2,"nx":0.57,"nz":0.82,"set":"dm:teller_zerbrochen"},
  {"x":2.3,"y":0,"z":5.45,"nx":0.57,"nz":0.82,"set":"dm:teller_zerbrochen"},
  {"x":2.75,"y":0,"z":5.75,"nx":-0.45,"nz":0.89,"set":"dm:teller_zerbrochen"},
  {"x":1.85,"y":0,"z":5.2,"nx":1,"nz":0,"set":"dm:flasche_gruen"},
  {"x":2.6,"y":0,"z":5.05,"nx":1,"nz":0,"set":"dm:dose_eingedrueckt"},
  {"x":1.55,"y":0.2215,"z":5.15,"nx":-1,"nz":0,"set":"m:stuhl_holz_weiss:0:90"},
  {"x":4.5,"y":0,"z":6.129,"nx":0,"nz":-1,"set":"m:kommode_1"},
  {"x":4.5,"y":0.4,"z":6.36,"nx":0,"nz":-1,"set":"dm:bretter_vernagelt_09"},
  {"x":5.45,"y":0,"z":6.16,"nx":0,"nz":-1,"set":"dm:bretter_angelehnt"},
  {"x":6.017,"y":0,"z":1.5,"nx":-1,"nz":0,"set":"m:sessel_alt"},
  {"x":6.128,"y":0,"z":2.5,"nx":-1,"nz":0,"set":"m:beistelltisch"},
  {"x":6.12,"y":0.755,"z":2.45,"nx":-0.96,"nz":0.29,"set":"dm:buecherstapel_v03"},
  {"x":6.2,"y":0.755,"z":2.65,"nx":-0.37,"nz":0.93,"set":"dm:tasse"},
  {"x":5.7,"y":0,"z":5.55,"nx":-1,"nz":0,"set":"dm:bretter_angelehnt"},
  {"x":5.35,"y":0,"z":5.1,"nx":0.98,"nz":0.2,"set":"dm:zeitungsstapel"},
  {"x":3.4,"y":0,"z":1.15,"nx":0.97,"nz":0.24,"set":"dm:karton"},
  {"x":3.45,"y":0,"z":1.7,"nx":0.86,"nz":0.51,"set":"dm:karton_platt"},
  {"x":2.5,"y":0,"z":1.9,"nx":0.45,"nz":0.89,"set":"dm:zeitung_offen"},
  {"x":1.95,"y":0,"z":2.3,"nx":-0.98,"nz":-0.2,"set":"dm:buch_liegend_v04"},
  {"x":2.9,"y":0,"z":2.35,"nx":-0.37,"nz":0.93,"set":"dm:bilderrahmen_gefallen_v27"},
  {"x":6.36,"y":1.298,"z":3.7,"nx":-1,"nz":0,"set":"dm:bilderrahmen_gross_v12"},
  {"x":6.36,"y":1.315,"z":2.5,"nx":-1,"nz":0,"set":"dm:bilderrahmen_klein_v14"},
  {"x":4.5,"y":1.523,"z":0.64,"nx":0,"nz":1,"set":"dm:bilderrahmen_mittel_v13"}
]}
```
```json
{"tueren":[{"x":2.5,"z":0.5,"nx":0,"nz":-1,"y":0,"offen":true},{"x":4.5,"z":6.5,"nx":0,"nz":1,"y":0,"offen":false}]}
{"kisten":[{"x":0.985,"y":0,"z":1.5,"tabelle":"kueche"},{"x":0.943,"y":0,"z":2.5,"tabelle":"kueche"},{"x":4.5,"y":0,"z":6.129,"tabelle":"haus"},{"x":6.018,"y":0,"z":5.5,"tabelle":"schlafzimmer"}]}
{"schlaefer":[{"x":5.9,"y":0,"z":1.5,"art":""}]}
```

### 10.11 Muster B – 7DTD-Werkstatt-/Garagen-Ecke (6 × 6 × 4, Einstieg über Nebentür, Zwischen-Loot & Rückweg-Leiter)
**Szene:** *Rudis Werkstatt*-Archetyp: Das Rolltor ist **verklemmt/geschlossen**, der Einstieg erfolgt über die **Nebentür** (Süd, Laterne davor). In der Halle steht die Hebebühne (Reifen/Öl/Werkzeug-Cluster an ihrer Nordkante), an der Nordwand die Werkbank mit Feierabendbier und einem schlafenden Mechaniker (Zwischen-Loot). Eine **Empore** (Meisterbüro, `y = 2`) hält den Haupt-Loot der Ecke samt Wächter; der **Rückweg** ist ein **Einweg-Absprung**: Luke Ost → Podest → 2 m Sprung auf einen Schutthaufen (kein Aufstieg von außen, §10.4). Ein **Dachloch** wirft Tageslicht auf den Boden vor der Hebebühne (Schutt + Eimer). Ein Notvorrat steckt im SW-Eck hinter Fässern und Palette.
- **Plan-Bezug:** `planDatei` `06_rudis_werkstatt.md` (Werbetafel `bb_45_rudis_werkstatt` außen laut Plan), Tier **T2** (Plan 06 = 12 × 12 m, §10.8; der Ausschnitt ist die Halle samt Empore).
- **Maße:** Bauzellen `x 0–7, z 0–7` (+ Absprung-Podest `x = 8`, Landung `x = 9`), Innenfläche 6,75 × 6,75 m = **6 × 6 Module + 0,75 m Gang**, lichte Höhe **4** (`y 0–3`, Halle §4.4), Decke `y = 4`, Fundament `y = -1`, Empore Oberkante `y = 2,0` (Kopfhöhe darüber 2,0 m = **Empore-Ausnahme** §4.4, P19; Raum darunter 1,0 m = gesperrt).
- **Materialien:** Wand `Ziegel` (robust, Rolle „Robust/industriell“), Rolltor-Ersatz `Blech`, Boden `Beton` (📸 Ziel-Textur `werkstatt_betonboden_oelfleck`), Decke `Stahlbeton` (halbe Spannweite 3,5 ≤ Span 5), Empore + Stützen `Stahl`, Geländer `gl_5_8_m`, Leitern `lt_k` = **3 Hauptmaterialien** (Ziegel, Beton, Stahl) + Akzent Blech.
- **Öffnungen:** Nebentür `(6,0..1,7)` (1×2, geschlossen) · Rolltor-Zone `(2..4,0..2,7)` (Blech-Ersatz, GLB-Wunsch ↓) · hohe Hallenfenster West `(0,2,2)`, `(0,2,5)` (eins innen vernagelt) · **Luke Ost `(7,2..3,2)`** (1×2, offen, zum **Absprung-Podest** `(8,1,2)`, Oberkante `y = 2,0`, Landung auf `schutt` `(9,0,2)`) · Dachloch `(3,4,5)`.
- **Fokus & Funktionsgruppen:** Fokus = **Hebebühnen-Zone** (GLB, freie Fläche 3 × 2 in der Mitte); Gruppe Werkbank (`m:schreibtisch_2` + `m:stuhl_holz_alt` + `m:tischlampe_buero` + Kleinteile); Gruppe Meisterbüro auf der Empore (`m:tisch_2` + Stuhl + Lampe + Kisten).
```json
{"palette":[
  {"z":"E","form":"block","stoff":"Beton","rot":0,"teil":"Fundament"},
  {"z":"a","form":"q_r8_r8_m2","stoff":"Ziegel","rot":0,"teil":"Wand"},
  {"z":"b","form":"q_r8_r8_m2","stoff":"Ziegel","rot":1,"teil":"Wand"},
  {"z":"k","form":"q_r8_r8_m2","stoff":"Blech","rot":0,"teil":"Wand"},
  {"z":"e","form":"wv_em_4","stoff":"Ziegel","rot":0,"teil":"Ecke"},
  {"z":"f","form":"wv_em_4","stoff":"Ziegel","rot":1,"teil":"Ecke"},
  {"z":"g","form":"wv_em_4","stoff":"Ziegel","rot":2,"teil":"Ecke"},
  {"z":"h","form":"wv_em_4","stoff":"Ziegel","rot":3,"teil":"Ecke"},
  {"z":"w","form":"sf_k_m","stoff":"Holz","rot":1,"teil":"Fenster"},
  {"z":"D","form":"block","stoff":"Stahlbeton","rot":0,"teil":"Decke"},
  {"z":"S","form":"block","stoff":"Stahl","rot":0,"teil":"Decke"},
  {"z":"T","form":"block","stoff":"Stahl","rot":0,"teil":"Stuetze"},
  {"z":"R","form":"gl_5_8_m","stoff":"Stahl","rot":1,"teil":"Gelaender"},
  {"z":"r","form":"gl_5_8_m","stoff":"Stahl","rot":0,"teil":"Gelaender"},
  {"z":"l","form":"lt_k","stoff":"Stahl","rot":0,"teil":"Wand"}
]}
```
**Raster (Ausschnitt, `ebenen`):**
```
y = -1   (Zeile = z, Zeichen = x)
  z0  EEEEEEEE..
  z1  EEEEEEEE..
  z2  EEEEEEEEEE
  z3  EEEEEEEE..
  z4  EEEEEEEE..
  z5  EEEEEEEE..
  z6  EEEEEEEE..
  z7  EEEEEEEE..

y = 0   (Zeile = z, Zeichen = x)
  z0  eaaaaaaf..
  z1  b......b..
  z2  b......b..
  z3  b...T.Tb..
  z4  b.....lb..
  z5  b......b..
  z6  b......b..
  z7  hakkka.g..

y = 1   (Zeile = z, Zeichen = x)
  z0  eaaaaaaf..
  z1  b...SSSb..
  z2  b...SSSbS.
  z3  b...SSSb..
  z4  b.....lb..
  z5  b......b..
  z6  b......b..
  z7  hakkka.g..

y = 2   (Zeile = z, Zeichen = x)
  z0  eaaaaaaf..
  z1  b...R..b..
  z2  w...R.....
  z3  b...Rr.b..
  z4  b.....lb..
  z5  w......b..
  z6  b......b..
  z7  hakkkaag..

y = 3   (Zeile = z, Zeichen = x)
  z0  eaaaaaaf..
  z1  b......b..
  z2  b.........
  z3  b......b..
  z4  b......b..
  z5  b......b..
  z6  b......b..
  z7  haaaaaag..

y = 4   (Zeile = z, Zeichen = x)
  z0  DDDDDDDD..
  z1  DDDDDDDD..
  z2  DDDDDDDD..
  z3  DDDDDDDD..
  z4  DDDDDDDD..
  z5  DDD.DDDD..
  z6  DDDDDDDD..
  z7  DDDDDDDD..
```
```json
{"ebenen":[{"y":-1,"zeilen":["EEEEEEEE..","EEEEEEEE..","EEEEEEEEEE","EEEEEEEE..","EEEEEEEE..","EEEEEEEE..","EEEEEEEE..","EEEEEEEE.."]},{"y":0,"zeilen":["eaaaaaaf..","b......b..","b......b..","b...T.Tb..","b.....lb..","b......b..","b......b..","hakkka.g.."]},{"y":1,"zeilen":["eaaaaaaf..","b...SSSb..","b...SSSbS.","b...SSSb..","b.....lb..","b......b..","b......b..","hakkka.g.."]},{"y":2,"zeilen":["eaaaaaaf..","b...R..b..","w...R.....","b...Rr.b..","b.....lb..","w......b..","b......b..","hakkkaag.."]},{"y":3,"zeilen":["eaaaaaaf..","b......b..","b.........","b......b..","b......b..","b......b..","b......b..","haaaaaag.."]},{"y":4,"zeilen":["DDDDDDDD..","DDDDDDDD..","DDDDDDDD..","DDDDDDDD..","DDDDDDDD..","DDD.DDDD..","DDDDDDDD..","DDDDDDDD.."]}]}
```
- **GLB-Einbauliste (📸 nicht angemeldet, §3.4.1):**
```json
{"glb":[{"id":"ls_block_rolltor_3x3","zellen":"x2-4,y0-2,z7","front":"+Z","zweck":"Rolltor (verklemmt/geschlossen) statt Blech-Ersatz"},{"id":"ls_block_werkstatt_hebebuehne_3x2","zellen":"x1-3,y0,z3-4","front":"+Z","zweck":"Hebebuehne, Cluster 'Reifen/Oel/Werkzeug' liegt an der Nordkante"}]}
```
- **Breadcrumb-Licht (Lichtplan):**
| Nr | Ort | Rolle | Quelle (echte Leuchte / Tageslicht) | Reichweite · Zustand | Begründung |
|---|---|---|---|---|---|
| 1 | `(5.5, 4.0, 5.5)` (Lichtpunkt 3,62 m) | Einstieg/Leiterfuß | `m:haengeleuchte` | 4,5 m · nur Intakt | **einziger** Lampenpunkt am Eingang: beleuchtet die Nebentür-Innenseite (≈ 1,6 m) und den Leiterfuß `(6,0..2,4)`; die `dm:laterne` vor der Tür ist **Deko ohne Licht** (nur Blickfang), das Rolltor bleibt dunkel |
| 2 | Dachloch `(3,4,5)` | Fokus/Orientierung | Tageslichtkegel auf Schutt-Haufen | Tag (auch Zerstoert/Ruine) | beleuchtet das Hebebühnen-Vorfeld, ohne Lampe |
| 3 | `(1.4, 0.807, 0.95)` (Lichtpunkt 1,26 m) | Zwischen-Loot | `m:tischlampe_buero` auf der Werkbank | 2,5 m · nur Intakt | Lichtinsel zeigt Beute und Schläfer-Zone (Kontrast zur dunklen Halle) |
| 4 | `(5.5, 2.73, 0.85)` (Lichtpunkt y = 3,18 = 1,18 m über der Empore) | Finale | `m:tischlampe_buero` auf dem Meistertisch | 2,5 m · nur Intakt | Haupt-Loot-Fokus auf der Empore (Lichtinsel) |
| 5 | Luke Ost `(7,2..3,2)` | Rückweg | Tageslicht durch die offene Luke | Tag (auch Zerstoert/Ruine) | **Schnellausgang** ist vom Finale aus sichtbar |
| – | SW-Eck (Stash), Rolltor-Seite | **dunkel gelassen** | keine Lampe | – | Versteck und verschlossener Weg bleiben im Halbdunkel |
- **Echte Lichtquellen im Ausschnitt: 3** (`m:haengeleuchte`, 2 × `m:tischlampe_buero`), alle nur im Zustand Intakt; Tageslicht über Dachloch und Luke (T2-Gesamtbudget 4–8, §10.8).
- **Kausale Mikro-Deko-Cluster:** (1) *Hebebühne:* `dm:reifenstapel_3`, `dm:reifen_liegend`, `dm:reifen_angelehnt`, `dm:eimer_holz` (Öl-/Werkzeugcluster, Nordkante) · (2) *Werkbank:* `dm:einmachglas` ×2 (Schrauben), `dm:dose_heil_v03`, `dm:bierflasche_liegend` · (3) *Dachloch:* `schutt` `ru_s_3` + `dm:eimer_holz` als Tropfeimer · (4) *Meisterbüro:* `dm:zeitung_offen`, `dm:tasse`, `dm:bierflasche_stehend_v01`, `dm:karton`, `dm:bilderrahmen_gefallen_v24` · (5) *Stash-Sichtschutz:* `dm:fass_stahl_alt`, `dm:fass_rotweiss`, `dm:europalette` · außen/Eingang `dm:muelltonne_rost`, `dm:bretter_vernagelt_06` am Westfenster.
- **Hidden Stash (1):** Kiste (`kisten[]`, **ohne** `m:kiste_*`-Möbel, §6.5) im SW-Eck `(0.982, 0, 6.4)` hinter `dm:fass_stahl_alt` / `dm:fass_rotweiss` / `dm:europalette`, Tabelle `keller` (Notvorrat des Meisters; Wert durch das Versteck, nicht durch eine höhere Stufe, P9). Spur: Fässer **abgerückt**, Schleifspur zur Palette; Greifen aus Zelle `(1,6)`.
- **Zwischen-Loot (Halle):** Kiste an der Nordwand neben der Werkbank `(3.4, 0, 0.99)` `werkstatt`, Westwand-Kiste `(0.982, 0, 2.5)` `werkstatt` (Kisten spawnen ihr Modell selbst, **kein** `m:kiste_holz_intakt` darauf); **Haupt-Loot der Ecke (Empore):** `autowerkstatt` ×2 (würfelt u. a. die Kistenart `technik`); Stash `keller`.
- **Schläfer (2, T2-Ausschnitt):** **S1** `(2.0, 0, 1.9)` am Werkbank-Stuhl: ≥ 6 m vom Einstieg, durch Hebebühne/Reifen-Cluster abgeschirmt, Hinterhalt beim Plündern der Bank (≥ 3 m zum Weg). **S2** `(5.5, 2.0, 1.7)` als **Wächter** am Meistertisch der Empore, **Rücken zur Leiter** (Blickrichtung selbst ist im Format nicht abbildbar, §2.6), **2,06 m** vom Leiterkopf `(6.5, 3.5)` → fair (≥ 2 m), Gruppe ≤ 3 nicht überschritten.
- **Route & Rückweg:** Nebentür `(6,7)` → Leiterfuß `(6,5)` → `lt_k` `(6,0..2,4)` **[OFFEN: Kletterbarkeit, Spieltest]** → Empore (Landung `(6,3)`) → Luke `(7,2,2)` → **Absprung-Podest** `(8,1,2)` (Oberkante 2,0 m) → 2-m-Sprung auf `schutt` `(9,0,2)` ins Freie (Hinweg Nebentür → Empore ≈ 3 m + Leiter, Rückweg Empore → Podest ≈ 3 m: kein Rücklauf durch die Halle ✔ §10.4). **Einweg:** von außen ist die Podest-Oberkante 2,0 m über dem Gelände ohne Leiter/Stufe **nicht ersteigbar** [OFFEN: Sprunghöhe] – der kürzeste Weg von außen zum Haupt-Loot führt nur durch die Nebentür ✔ (E17). Begehbarkeit per Zellraster verifiziert (Nebentür → Leiterfuß ✔, Leiterkopf → Luke → Podest ✔).
- **Deko-Dichte:** 27 Deko-Teile in 5 Clustern (Werkstatt-Richtwert 12+ ✔), **3 echte Lichtquellen** im Ausschnitt (sparsam, §10.1), Fokus ✔.
```json
{"deko":[
  {"x":2.0,"y":0,"z":0.994,"nx":0,"nz":1,"set":"m:schreibtisch_2"},
  {"x":1.4,"y":0.807,"z":0.95,"nx":0,"nz":1,"set":"m:tischlampe_buero"},
  {"x":2.3,"y":0.807,"z":1.0,"nx":0,"nz":1,"set":"dm:einmachglas"},
  {"x":2.45,"y":0.807,"z":1.1,"nx":0,"nz":1,"set":"dm:einmachglas"},
  {"x":1.8,"y":0.807,"z":0.9,"nx":0,"nz":1,"set":"dm:dose_heil_v03"},
  {"x":2.7,"y":0.807,"z":1.0,"nx":0.86,"nz":0.51,"set":"dm:bierflasche_liegend"},
  {"x":2.0,"y":0,"z":1.8,"nx":0,"nz":-1,"set":"m:stuhl_holz_alt"},
  {"x":2.4,"y":0,"z":2.65,"nx":0,"nz":1,"set":"dm:reifenstapel_3"},
  {"x":3.1,"y":0,"z":2.7,"nx":0,"nz":1,"set":"dm:reifen_liegend"},
  {"x":1.6,"y":0,"z":2.75,"nx":1,"nz":0,"set":"dm:reifen_angelehnt"},
  {"x":3.55,"y":0,"z":2.45,"nx":0,"nz":1,"set":"dm:eimer_holz"},
  {"x":1.45,"y":0,"z":6.0,"nx":0,"nz":1,"set":"dm:fass_stahl_alt"},
  {"x":1.9,"y":0,"z":6.55,"nx":0,"nz":1,"set":"dm:fass_rotweiss"},
  {"x":1.5,"y":0,"z":5.45,"nx":1,"nz":0,"set":"dm:europalette"},
  {"x":3.7,"y":0,"z":5.4,"nx":0,"nz":1,"set":"dm:eimer_holz"},
  {"x":7.0,"y":0,"z":5.6,"nx":-1,"nz":0,"set":"dm:muelltonne_rost"},
  {"x":6.5,"y":2.3,"z":7.72,"nx":0,"nz":1,"set":"dm:laterne"},
  {"x":5.5,"y":4.0,"z":5.5,"nx":0,"nz":1,"set":"m:haengeleuchte"},
  {"x":5.5,"y":2.0,"z":0.852,"nx":0,"nz":1,"set":"m:tisch_2"},
  {"x":5.5,"y":2.0,"z":1.65,"nx":0,"nz":-1,"set":"m:stuhl_holz_alt"},
  {"x":5.5,"y":2.73,"z":0.85,"nx":0,"nz":1,"set":"m:tischlampe_buero"},
  {"x":5.2,"y":2.73,"z":0.9,"nx":0,"nz":1,"set":"dm:zeitung_offen"},
  {"x":5.9,"y":2.73,"z":1.0,"nx":-0.37,"nz":0.93,"set":"dm:tasse"},
  {"x":5.75,"y":2.73,"z":0.85,"nx":0,"nz":1,"set":"dm:bierflasche_stehend_v01"},
  {"x":4.7,"y":2.0,"z":3.3,"nx":0.93,"nz":0.37,"set":"dm:karton"},
  {"x":5.9,"y":2.0,"z":2.2,"nx":0.45,"nz":0.89,"set":"dm:bilderrahmen_gefallen_v24"},
  {"x":0.64,"y":2.0,"z":2.5,"nx":1,"nz":0,"set":"dm:bretter_vernagelt_06"}
]}
```
```json
{"tueren":[{"x":6.5,"z":7.5,"nx":0,"nz":1,"y":0,"offen":false}]}
{"kisten":[{"x":3.4,"y":0,"z":0.99,"tabelle":"werkstatt"},{"x":0.982,"y":0,"z":2.5,"tabelle":"werkstatt"},{"x":0.982,"y":0,"z":6.4,"tabelle":"keller"},{"x":6.5,"y":2.0,"z":1.5,"tabelle":"autowerkstatt"},{"x":5.5,"y":2.0,"z":2.5,"tabelle":"autowerkstatt"}]}
{"schlaefer":[{"x":2.0,"y":0,"z":1.9,"art":""},{"x":5.5,"y":2.0,"z":1.7,"art":""}]}
{"schutt":[{"x":3,"z":5,"form":"ru_s_3","stoff":"Beton","rot":0},{"x":9,"z":2,"form":"ru_s_3","stoff":"Beton","rot":0}]}
```

### 10.12 Verifikation der Muster-Schlüssel (Pflicht bei jeder Änderung der Muster)
- Skript `pruefe_muster_schluessel.py` (liegt neben diesem Prompt): liest die JSON-Blöcke von §10.10/§10.11 **und** alle `…`-Schlüssel der Prosa und gleicht sie ab gegen `katalog.json` (Formen, Baustoffe, Teile, Zustände, `deko.moebel`, `deko.teile`, `setArten`), `beute.json` (Tabellen) und den Master-Katalog (GLB-IDs).
- **Zusatzprüfungen (v1.2):** Das Skript meldet **Fehler (Exit 1)** bei (a) `m:kiste_*` innerhalb 0,6 m eines `kisten[]`-Eintrags im selben Muster (Doppel-Kisten), (b) einer Kistenart (`technik`, `werkzeugkiste` …) als `kisten[].tabelle` **und** als Tabelle im Prosa-Text (Kistenarten nur in Zeilen, die das Wort „Kistenart“ enthalten), (c) einem `dm:`-Teil oder unbekannten Möbel in einer **Lichtplan-Zeile** (Quellen nur `m:haengeleuchte`, `m:stehlampe_holz`, `m:tischlampe_buero` oder Tageslicht), (d) einer Hängeleuchte, deren Lichtpunkt (y − 0,38 m) über 3,7 m liegt, (e) unbekannten `m:`-/`dm:`-/Form-/Tabellen-/GLB-Schlüsseln. `--selftest` führt dazu fünf **Negativtests** aus (erfundener Schlüssel, Doppel-Kiste, Kistenart als Tabelle, `dm:laterne` als Lichtquelle, zu hohe Hängeleuchte) – jeder muss anschlagen.
- **Letzter Lauf (13.12.2026, v1.2):** 92 eindeutige Schlüssel geprüft (7 Formen, 8 Baustoffe, 8 Teile, 17 Möbel, 36 Deko-Teile, 11 Beutetabellen/Kistenarten, 3 GLB-IDs, 2 Ziel-Texturen) plus 73 Deko-Einträge, 9 Kisten, 2 Schutt-Einträge, Paletten, Raster-Zeichen und 2 Lichtpläne → **100 % gefunden, 0 unbekannt, 0 Doppel-Kisten, 0 Kistenart-als-Tabelle, 0 falsche Lichtquellen**. Gegenprobe: derselbe Lauf gegen den **alten v1.1-Stand** schlägt mit 7 Fehlern an (5 Doppel-Kisten, `dm:laterne` als Lichtquelle, Kistenart `technik` als Tabelle); `--selftest`: **5 von 5 Negativtests schlagen an**.
- Nach jeder Katalogänderung (§8.5): Skript erneut laufen lassen; entfallene Schlüssel in den Mustern ersetzen und §10.12 aktualisieren.
- **Offene Annahmen der Muster [OFFEN]:** Rotationen (Ecken, Leitern, Geländer, Türnormalen) per Schnittvorschau bestätigen; Halbtiefen nicht verifizierter Möbel (`m:tischlampe_buero`, `m:stuhl_holz_alt`) aus Modell prüfen (P21); **Kletterbarkeit `lt_k`** und **Sprunghöhe** (2,0 m Podest) im Spieltest; Schwenkseite der Innentüren; Möbel-/Kistenmodell-Überlappung bei Behälter-Möbeln mit `kisten[]` (Kühlschrank, Schubladen, Kommode). Lichtwirkung und Tür-Entriegelung sind **geklärt bzw. als Format-Lücke dokumentiert** (§10.1, §10.4).