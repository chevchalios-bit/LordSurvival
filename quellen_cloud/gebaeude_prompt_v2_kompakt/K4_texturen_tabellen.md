# Nachschlage-Kapitel `K4_texturen_tabellen.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 1020-1084 -->
### 5.1 📸 Baustoffe `BMat` (13.12.2026: 11) – Feld `stoff` · live: `poi_katalog.json → baustoffe`, Optik `Art.BlockDefs`
| `stoff` | Optik im Spiel (Megascans-PBR) | Spannweite | Rolle (§5.7) |
|---|---|---:|---|
| `Holz` | Naturholz, senkrechte Bretterschalung verwittert | 3 | rustikal/ländlich, Dielen, Holzdach, Stufen |
| `Blech` | Blech/Metall mit Rostflecken | 5 | industriell/leicht, Halle, Vordach |
| `Beton` | neutrales Betongrau, Schalung/Poren/Estrich | 4 | robust/Fundament/Estrich |
| `Ziegel` | Ziegel NF, 12 Reihen/m | 2 | schwer/wetterfest: Sockel, Klinker, Schornstein |
| `Putz` | Außenputz | 2 | regionale Fassade, Innenwand neutral |
| `Stahl` | Stahlplatten | 6 | tragend/Panzerung |
| `Stahlbeton` | Beton mit Tafeln und Bewehrung | 5 | Großbau/Bunker/große Spannweite |
| `Tapete` | Tapete auf Putz, **Muster im Shader je Raum gewählt**, verblasst, abgelöst | 2 | wohnlich/warm |
| `Vertaefelung` | schmale senkrechte Bretter, dunkel lasiert | 3 | repräsentativ/warm (Flur, Amt, Gasthof) |
| `HolzGestrichen` | Stülpschalung gestrichen, Lack mit Fehlstellen | 3 | Holzhaus-Fassade |
| `Schindel` | Bitumenschindeln (nur geneigte Flächen) | 3 | Dachhaut Wohnhaus |
- 📸 Nur im Tankstellen-Worktree (Branch `claude/tankstelle-lord`, uncommittet): `BMat.FlieseWand` (cremeweiße Wandfliesen bis 2 m) und `BMat.FlieseBoden` (dunkle Sechseck-Bodenfliesen). **Erst verwenden, wenn sie im Live-Katalog stehen.** **[AUS poi_katalog.json ERGÄNZEN SOBALD PC ONLINE]**

### 5.2 📸 Teile `Part` (13) – Feld `teil`
`Fundament` · `Wand` · `Ecke` · `Fensterbank` · `Innenwand` · `Decke` · `Dach` · `Giebel` · `Vordach` · `Stuetze` · `Insel` · `Fenster` · `Gelaender`. Teile steuern Zustände und Prüfungen – **immer korrekt setzen** (Wände `Wand`, Eckstücke `Ecke`, Pfosten `Stuetze`, Zapfinsel/Theke-Sockel `Insel`).

### 5.3 📸 Prop-Stoffe `Mat` (9) – nur `props`/`kleinkram`
`Plaster` · `Brick` · `Wood` · `Roof` · `Concrete` · `Facade` · `Steel` · `Carpet` · `Glass` (zerbrechlich).

### 5.4 📸 Ziel-PBR-Texturen (13.12.2026: 24 Sets, 2K, nahtlos – auf der Box, noch NICHT als `BMat` im Spiel)
Im Prefab nächstliegenden BMat wählen und die **Ziel-Textur** im Bau-Bericht vermerken. Sobald ein Set als Baustoff/Oberfläche angemeldet ist: **direkt verwenden**. **[OFFEN: Anmeldung / Oberflächen je Seite – laut BLOCKFORMEN.md „Später“]**
| Set | Familie | Verwendung | Kachel | Rolle (§5.7) | nächster BMat heute |
|---|---|---|---|---|---|
| `kirche_sandstein_quader` | Kirche/Friedhof | Außenwand, Sockel, Mauer | 1,2 m | repräsentativ-historisch / schwer | Ziegel/Putz |
| `kirche_innenputz_kalk` | Kirche | Innenwand | 3,2 m | neutral hell | Putz |
| `kirche_schieferdach` | Kirche/Amt | Dach | 3,0 m | Dachhaut edel | Schindel |
| `amt_fassadenputz_hellgrau` | Amt | Außen-, Innenwand oben | 1,5 m | öffentlich/sachlich | Putz |
| `amt_holzvertaefelung_dunkel` | Amt | Innenwand unten | 1,0 m | repräsentativ warm | Vertaefelung |
| `amt_terrazzo_boden` | Amt, Kino-Foyer, Klinik, Laden | Boden | 2,0 m | öffentlich/abwaschbar | Beton |
| `kino_artdeco_fassade` | Kino/Stadthalle | Außenwand | 2,0 m | Wahrzeichen | Putz |
| `kino_wand_bordeaux_samt` | Kino | Innenwand | 2,0 m | festlich/warm | Tapete |
| `kino_holz_messing_sockel` | Kino | Sockel innen | 1,0 m | repräsentativ | Vertaefelung |
| `jva_sichtbeton_schalung` | JVA/Kontrollpunkt/Industrie | Außenwand, Mauer, Sockel | 2,0 m | robust/abweisend | Beton |
| `jva_zellenwand_putz_grau` | JVA | Innenwand/Zellen | 1,0 m | kalt/institutionell | Putz |
| `bunker_stahlbeton_schwer` | Bunker/Militär | Wand, Decke, Flachdach | 2,0 m | schwer/schützend | Stahlbeton |
| `bunker_panzerstahl_grau` | Bunker | Panzerwand, Laibung | 2,0 m | Panzerung | Stahl |
| `industrie_klinker_rotbraun` | Industrie/Werkstatt/Brauerei | Außenwand | 3,0 m | gewerblich robust | Ziegel |
| `industrie_wellblech_verzinkt` | Industrie | Außenwand, Dach | 2,0 m | industriell leicht | Blech |
| `werkstatt_betonboden_oelfleck` | Werkstatt/Keller/Bunker | Boden | 2,0 m | robust | Beton |
| `klinik_wandfliesen_weiss_alt` | Klinik/Sanitär | Innenwand | 0,6 m | abwaschbar | Putz (bzw. FlieseWand) |
| `schule_putz_beige_abgenutzt` | Schule/Klinik | Außen-/Innenwand | 1,0 m | institutionell freundlich | Putz |
| `altbau_fassade_putz_ocker` | Altbau/Wohnhaus | Außenwand | 2,0 m | regional/wohnlich | Putz |
| `altbau_fassade_putz_grau_laden` | Ladenzeile | Außenwand | 2,0 m | gewerblich-städtisch | Putz |
| `altbau_sockel_bruchstein` | Altbau/Kirche/Amt | Sockel | 2,0 m | schwer/wetterfest | Ziegel |
| `dachziegel_ton_verwittert` | Altbau/Wohnhaus/Schule | Dach | 2,5 m | Dachhaut regional | Schindel/Holz |
| `asphalt_rabenmark_rissig` | Straßen/Plätze | Straße, Platz | 2,0 m | Verkehrsfläche | (Gelände/Decal) |
| `gehweg_betonplatten` | Straßen/Bahn | Gehweg, Bahnsteig, Hof | 1,8 m | Verkehrsfläche | Beton |

**📸 Gebäudegruppen (Texturpakete, 13.12.2026):**
| Gruppe | Außenwand | Innenwand | Sockel | Boden | Dach |
|---|---|---|---|---|---|
| `kirche_st_jakobus_friedhof` | kirche_sandstein_quader | kirche_innenputz_kalk | kirche_sandstein_quader / altbau_sockel_bruchstein | amt_terrazzo_boden, gehweg_betonplatten | kirche_schieferdach |
| `amtsgericht_kreishaus` | amt_fassadenputz_hellgrau | amt_holzvertaefelung_dunkel (unten) + amt_fassadenputz_hellgrau (oben) | altbau_sockel_bruchstein | amt_terrazzo_boden | kirche_schieferdach |
| `raben_lichtspiele_stadthalle` | kino_artdeco_fassade | kino_wand_bordeaux_samt | kino_holz_messing_sockel | amt_terrazzo_boden | bunker_stahlbeton_schwer (flach) / dachziegel_ton_verwittert |
| `tageblatt_druckhaus` | industrie_klinker_rotbraun | amt_fassadenputz_hellgrau, jva_sichtbeton_schalung | jva_sichtbeton_schalung | werkstatt_betonboden_oelfleck | industrie_wellblech_verzinkt |
| `jva_kontrollpunkt` | jva_sichtbeton_schalung | jva_zellenwand_putz_grau | jva_sichtbeton_schalung | werkstatt_betonboden_oelfleck, gehweg_betonplatten | bunker_stahlbeton_schwer |
| `bunker_militaer_verteidigung` | bunker_stahlbeton_schwer | jva_sichtbeton_schalung, bunker_panzerstahl_grau | bunker_stahlbeton_schwer | werkstatt_betonboden_oelfleck | bunker_stahlbeton_schwer |
| `industrie_werkstatt_kfz_flugplatz` | industrie_klinker_rotbraun, industrie_wellblech_verzinkt | jva_sichtbeton_schalung, klinik_wandfliesen_weiss_alt (Sanitär) | jva_sichtbeton_schalung | werkstatt_betonboden_oelfleck | industrie_wellblech_verzinkt |
| `schule_klinik` | schule_putz_beige_abgenutzt | klinik_wandfliesen_weiss_alt / schule_putz_beige_abgenutzt | altbau_sockel_bruchstein, jva_sichtbeton_schalung | amt_terrazzo_boden | dachziegel_ton_verwittert |
| `altbau_laden_wohnhaus_gasthof` | altbau_fassade_putz_ocker, altbau_fassade_putz_grau_laden, industrie_klinker_rotbraun (Brauerei) | kirche_innenputz_kalk, schule_putz_beige_abgenutzt | altbau_sockel_bruchstein | amt_terrazzo_boden (Laden), werkstatt_betonboden_oelfleck (Keller) | dachziegel_ton_verwittert |
| `strassen_plaetze_bahn` | – | – | gehweg_betonplatten | asphalt_rabenmark_rissig, gehweg_betonplatten | – |
