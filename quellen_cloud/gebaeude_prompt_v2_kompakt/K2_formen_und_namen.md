# Nachschlage-Kapitel `K2_formen_und_namen.md` (unverändert aus v1.5; Original-Zeilennummern in Klammern)


<!-- v1.5 Zeilen 348-584 -->
### 3.1 Überblick (📸 13.12.2026)
| Ebene | Anzahl | Live-Quelle | Im `ls-poi` nutzbar? |
|---|---:|---|---|
| Parametrische Katalogformen (12 Kategorien) | **2.357** (14 legacy) | `poi_katalog.json → formen` (📸 Anhang A) | **Ja** (`palette[].form`) |
| Baubare Öffnungen (`BuildDoors`) | 11 | `BuildDoors.cs` | über Türblätter/Öffnungsformen |
| Custom-GLB-Baublöcke (Wellen 1–13, Lückenfüller, Zäune, Schienen, Bunker, Billboard-Gestellblöcke) | **256** (93 animiert) | Block-Master-Katalog (📸 §3.4 / Anhang B) | **Noch nein** – nicht im Spielkatalog angemeldet |
| Werbetafeln / Gerüste / Embleme | 85 / 6 / 30 | Block-Master-Katalog | über `werbetafeln`-Verknüpfung |

### 3.2 Kategorien der Katalogformen (📸 Zählung 13.12.2026)
| # | Kategorie | Formen | Inhalt |
|---|---|---:|---|
| 0 | Würfel | 384 | Block, Halbblock, Teilblöcke/Klötze im Achtelraster (`q_*`), Fasen (`fa_*`), Stufenblöcke (`o_*`) |
| 1 | Platten und Wände | 93 | Boden/Decke, Wandverbindungen (`wv_*`: Ecke, T, Kreuz, Ende, mit Boden/Decke, halbhoch), Diagonalwände (`dw`, `dwe`), Teilplatten (`tp`) |
| 2 | Rampen und Keile | 399 | Rampen (`r_*`), Steil-/Absatzrampen (`rs`, `ra`), Grat-/Kehlecken (`rg`, `rk`, `rgs`, `rks`, `rga`, `rka`), Spitzen (`sp2–4`), Keile (`k`, `ka`, `k60`, `k60b`) |
| 3 | Rund | 222 | Rundsäulen (`zy`), Halb-/Viertelrund, Bögen (`bg` Rund-, `sb` Segment-, `spb` Spitzbogen), Kehlen, Kuppeln, Rohre (`rohr`), Tonnendach |
| 4 | Säulen und Träger | 122 | `saeule`, `ng` Vieleck, `sfk` mit Fuß/Kopf, `pil` Pilaster, Stahlprofile (`ip`, `tp`, `up`, `lp`, `vk`), Knoten (`kn`), Streben (`st`, `stk`, `stx`), Balken |
| 5 | Treppen und Stege | 97 | `tr`, `trf` flach, `trh` hohl, `trw` Wange, `tre` Ecke, `tww`/`twg` Wendel, `tgl` mit Geländer, Leitern (`lt`), Laufstege (`ls`), Podeste (`pod`, `podh`) |
| 6 | Dach | 334 | Dachplatten (`dp`), Giebelwände (`gw`), Giebelspitzen (`gwf`), Firste (`fi`, `fib`, `first`), Traufen (`tf`, `tfr`), Ortgang (`og`), Dachüberstand (`dpu`, `dpur`, `dpure`, `dpura`), Zwickel (`dpz`), Rinnen/Fallrohre (`rinne`, `fallrohr`, `fr`, `wfr`), Gauben (`gb`, `gbf`), Dachfenster (`dfe`) |
| 7 | Zierleisten | 178 | Wände mit Sockel-/Stuhl-/Deckenleiste/Vertäfelung (`zl_*`), freie Leisten (`zf1–4`, `zf2g`), Gesimse (`ge`), Fensterbänke (`fb_i`, `fb_a`), Lisene, Kantenschutz, Außensockel (`sockel_a`, `sockel_e`) |
| 8 | Fenster und Türen | 154 | Fensteröffnungen (`fo`, `fs`), Türöffnungen (`to`, `ts`, `tol`), Brüstung/Sturz (`bst`, `bstl`), Sprossenfenster (`sf`), Rund-/Rundbogenfenster (`rf`, `rbf`), Schaufenster (`sch`), Rahmenteile (`rt`), Luken (`lk`), `fenster`, `tuer` |
| 9 | Zäune und Gitter | 83 | Lattenzaun (`lz`, `lze`, `lzp`), Koppel (`kop`), Geländer (`gl`, `glg`, `gle`, `gelaender`), Gitter (`gi`, `gio`, `gk`, `gsp`), Maschendraht (`md`), Bauzaun (`bz`), `btz`, `jgz`, `pal`, Mauer mit Gitter/Stacheldraht (`mgz`, `std`), Torpfosten (`tor`) |
| 10 | Bau | 208 | Dachstuhl (`sp`, `spp`, `pfette`, `kehlbalken`), Balkenlagen (`bl`, `blb`), Ständerwände (`sw`), Fundamente (`fu_*`), Gerüst (`gr`), Schrift (`zei_*`), Straße (`bs`, `gw_p`, `ri_s`, `lpl`, `pf`), Schutz (`sk`, `ps_h`, `st_w`, `zinne`, `schiess`), Lager/Ausstattung (`rb`, `sr_s`, `pal`, `fass`, `kiste_*`, `tank`, `tisch_b`, `tresen`, `bank`, `arbeitsfl`, `hochbeet`, `pflanzk`, `brunnen`), Kamine (`kaminoeffnung`, `schornstein`, `kamin_k`, `rauchfang`), `lueftung`, `klima`, Leitungen (`ka_w`, `ka_b`, `lt_w`, `lt_d`), `bw_m` |
| 11 | Ruinen | 83 | Mauerreste (`ru_w_*`), abgebrochene Platten (`ru_p_*`), abgeschlagene Blöcke (`ru_b_*`), eingebrochene Dächer (`ru_d_*`), Säulenreste, Schutthaufen (`ru_s_*`), zerbrochene Treppen |

### 3.3 Namenskonvention der Formschlüssel (zeitlos)
- **Aufbau:** `<präfix>_<parameter…>`. Brüche in Achteln: Ziffer n = n/8 m (`4` = ½, `2` = ¼, `8` = 1). Bei `q_*` bedeuten die drei Teile Breite × Höhe × Tiefe; `r` = ab Rand, `m` = mittig, `q` = ab 1/8 versetzt (`q_r8_r8_m2` = volle Breite/Höhe, ¼ tief, mittig = **Außenwand ¼ m auf Zellmitte**).
- **Suffixe:** `_m` mittig · `_r` am Rand · `_d` dicke Wand · `_h` halbe Breite/halbhoch · `_hm` halbe Breite mittig · `_v`/`_vm` Viertelbreite · `_e` Ende/Ecke · `_a` außen · `_i` innen · `_w` Wandstärke/Wand.
- **Rampen/Dach:** `r_<fuß>_<kopf>`, `dp_<fuß>_<kopf>_<dicke>` in Achteln (`dp_0_8_2` = Dachplatte 45°, ¼ dick).
- Schlüssel werden **nie umbenannt**; neue Familien werden hinten angehängt – **neue Präfixe im Live-Katalog sind daher normal**: Name (`name`-Feld) und Kategorie lesen, Rolle bestimmen, nutzen. Dubletten (📸 `gw_0_8_m`, `q_r8_r2_r4`, `ls_g`, `r30`, `r60`) gibt es nicht.

**📸 Präfix-Legende (13.12.2026: 202 Präfixe, automatisch aus dem Katalog erzeugt – neu erzeugen mit `aktualisiere_anhaenge.py`):**

| Kategorie | Präfix | Anzahl | Beispiel (Schlüssel = Name) |
|---|---|---:|---|
| Würfel | `block` | 1 | `block` = Block |
| Würfel | `halb` | 1 | `halb` = Halbblock |
| Würfel | `q` | 337 | `q_r8_r6_r6` = Teilblock ¾ × ¾ |
| Würfel | `o` | 9 | `o_7` = Stufenblock 3/8 |
| Würfel | `fa` | 36 | `fa_v1_8` = Fase ⅛ an einer Kante |
| Platten und Wände | `boden` | 1 | `boden` = Boden/Decke |
| Platten und Wände | `wand` | 1 | `wand` = Wand |
| Platten und Wände | `q` | 10 | `q_r8_r8_r6` = Teilblock ¾ |
| Platten und Wände | `dw` | 6 | `dw_1_4` = Diagonalwand ⅛, Höhe ½ |
| Platten und Wände | `dwe` | 6 | `dwe_1_4` = Diagonalwand an der Ecke ⅛, Höhe ½ |
| Platten und Wände | `wv` | 63 | `wv_er_8` = Wandecke ⅛ am Rand |
| Platten und Wände | `tp` | 6 | `tp_l_8` = Winkelplatte ⅛ |
| Rampen und Keile | `schraege` | 1 | `schraege` = Schräge |
| Rampen und Keile | `r` | 179 | `r_0_1` = Rampe 7°, Kopf ⅛ |
| Rampen und Keile | `rs` | 30 | `rs_2_2` = Steilrampe 18°, Kopf ¼, Anlauf ¼ |
| Rampen und Keile | `ra` | 30 | `ra_2_2` = Rampe mit Absatz 72°, Fuß ¼, eben ab ¼ |
| Rampen und Keile | `rg` | 36 | `rg_0_1` = Gratecke 7°, Kopf ⅛ |
| Rampen und Keile | `rk` | 36 | `rk_0_1` = Kehlecke 7°, Kopf ⅛ |
| Rampen und Keile | `rgs` | 12 | `rgs_2_2` = Steile Gratecke 18°, Kopf ¼ |
| Rampen und Keile | `rks` | 12 | `rks_2_2` = Steile Kehlecke 18°, Kopf ¼ |
| Rampen und Keile | `rga` | 12 | `rga_0_2` = Gratecke mit Absatz 76°, eben ab ¼ |
| Rampen und Keile | `rka` | 12 | `rka_0_2` = Kehlecke mit Absatz 76°, eben ab ¼ |
| Rampen und Keile | `sp4` | 4 | `sp4_2` = Zeltspitze, Höhe ¼ |
| Rampen und Keile | `sp3` | 4 | `sp3_2` = Walmende, Höhe ¼ |
| Rampen und Keile | `sp2` | 2 | `sp2_2` = Eckspitze, Höhe ¼ |
| Rampen und Keile | `rdg` | 1 | `rdg_4` = Diagonalrampe, Höhe ½ |
| Rampen und Keile | `rdg2` | 2 | `rdg2_4` = Steile Diagonalrampe, Höhe ½ |
| Rampen und Keile | `ek` | 2 | `ek_8` = Eckkeil 1 |
| Rampen und Keile | `k` | 10 | `k_2_2_6` = Keil ¼ × ¼, Höhe ¾ |
| Rampen und Keile | `ka` | 6 | `ka_2_2_6` = Abgeschrägte Ecke ¼ × ¼, Höhe ¾ |
| Rampen und Keile | `k60` | 4 | `k60_2` = Keil 60°, Höhe ¼ |
| Rampen und Keile | `k60b` | 4 | `k60b_2` = Keil 60° breit, Höhe ¼ |
| Rund | `zy` | 40 | `zy_m_1_8` = Rundsäule Ø ¼ |
| Rund | `hz` | 4 | `hz_8` = Halbrund |
| Rund | `hzr` | 4 | `hzr_8` = Halbrund am Rand |
| Rund | `vz1` | 4 | `vz1_8` = Viertelrund groß |
| Rund | `vz2` | 4 | `vz2_8` = Viertelrund klein |
| Rund | `vz3` | 4 | `vz3_8` = Viertelrund mittel |
| Rund | `gr1` | 12 | `gr1_2_8` = Block, eine Kante gerundet ¼ |
| Rund | `gr2` | 8 | `gr2_2_8` = Block, zwei Kanten gerundet ¼ |
| Rund | `gr4` | 12 | `gr4_2_8` = Block, alle Kanten gerundet ¼ |
| Rund | `kz` | 12 | `kz_4_8` = Hohlkehle ½ |
| Rund | `wl` | 5 | `wl_` = Viertelrund liegend |
| Rund | `wlk` | 5 | `wlk_` = Viertelrund liegend klein |
| Rund | `rkopf` | 5 | `rkopf_` = Rundkopf |
| Rund | `tonne` | 5 | `tonne_` = Tonnendach |
| Rund | `bg` | 32 | `bg_1_0_0` = Rundbogen 1 m, Teil 1/1 |
| Rund | `sb` | 15 | `sb_2_0` = Segmentbogen 2 m, Teil 1 |
| Rund | `spb` | 27 | `spb_3_0_0` = Spitzbogen 3 m, Teil 1/1 |
| Rund | `kugel` | 3 | `kugel` = Kugel |
| Rund | `kuppel` | 3 | `kuppel` = Halbkuppel |
| Rund | `kegel` | 2 | `kegel_4` = Kegel, Höhe ½ |
| Rund | `rohr` | 8 | `rohr_4_1_8` = Rohr Ø 1, Wand dünn |
| Rund | `rp` | 3 | `rp_k_1` = Runde Platte ⅛ |
| Rund | `rin` | 2 | `rin_g` = Halbrundrinne groß |
| Rund | `kac` | 1 | `kac_4` = Kugelachtel ½ |
| Rund | `kec` | 2 | `kec_2` = Block, Ecke rund ¼ |
| Säulen und Träger | `balken` | 1 | `balken` = Balken |
| Säulen und Träger | `saeule` | 1 | `saeule` = Säule |
| Säulen und Träger | `q` | 14 | `q_r8_r2_r2` = Leiste ¼ × ¼ |
| Säulen und Träger | `ip` | 3 | `ip_g` = Doppel-T-Träger 1 |
| Säulen und Träger | `tp` | 3 | `tp_g` = T-Träger 1 |
| Säulen und Träger | `up` | 3 | `up_g` = U-Profil 1 |
| Säulen und Träger | `lp` | 3 | `lp_g` = Winkelprofil 1 |
| Säulen und Träger | `vk` | 3 | `vk_g` = Vierkantrohr 1 |
| Säulen und Träger | `ipk` | 3 | `ipk_g` = Doppel-T-Kreuzung 1 |
| Säulen und Träger | `ipe` | 3 | `ipe_g` = Doppel-T-Ecke 1 |
| Säulen und Träger | `kn` | 18 | `kn_l_4` = Pfosten mit Eckanschluss ¼ |
| Säulen und Träger | `st` | 4 | `st_8_m` = Strebe 45° ⅛, mittig |
| Säulen und Träger | `stk` | 4 | `stk_8_m` = Kopfband ⅛, mittig |
| Säulen und Träger | `stx` | 4 | `stx_8_m` = Andreaskreuz ⅛, mittig |
| Säulen und Träger | `sfk` | 15 | `sfk_f_2` = Pfeiler ¼ mit Fuß |
| Säulen und Träger | `ng` | 32 | `ng_6_1_8` = Sechsecksäule Ø ¼ |
| Säulen und Träger | `ngp` | 2 | `ngp_6_1` = Sechseckplatte ⅛ |
| Säulen und Träger | `pil` | 6 | `pil_ek_2` = Pilaster ¼ mit Fuß und Kopf |
| Treppen und Stege | `treppe` | 1 | `treppe` = Treppe |
| Treppen und Stege | `tr` | 21 | `tr_2_hm` = Treppe 2 Stufen, halbe Breite mittig |
| Treppen und Stege | `trf` | 16 | `trf_2_0` = Flache Treppe 2 Stufen, unterer Teil |
| Treppen und Stege | `trh` | 16 | `trh_3_2` = Hohle Treppe 3 Stufen, Lauf dick |
| Treppen und Stege | `trw` | 2 | `trw_3` = Wangentreppe 3 Stufen |
| Treppen und Stege | `trw1` | 2 | `trw1_3` = Wangentreppe 3 Stufen, eine Wange |
| Treppen und Stege | `tro` | 2 | `tro_3` = Offene Treppe 3 Stufen |
| Treppen und Stege | `tre` | 4 | `tre_a_3` = Treppe Außenecke 3 Stufen |
| Treppen und Stege | `tww` | 4 | `tww_4_1` = Wendeltreppe 4 Stufen, mit Spindel |
| Treppen und Stege | `twg` | 2 | `twg_3` = Große Wendeltreppe, Viertel 3 Stufen |
| Treppen und Stege | `lt` | 4 | `lt_h` = Holzleiter |
| Treppen und Stege | `ls` | 10 | `ls_0` = Laufsteg ohne Geländer |
| Treppen und Stege | `lsr` | 2 | `lsr_0` = Laufstegrampe |
| Treppen und Stege | `tgl` | 6 | `tgl_3_1` = Treppe 3 Stufen mit Geländer einseitig |
| Treppen und Stege | `pod` | 2 | `pod_2` = Podest ¼ mit Geländer |
| Treppen und Stege | `podh` | 3 | `podh_2` = Podest ¼ hohl |
| Dach | `first` | 1 | `first` = Dachfirst |
| Dach | `fi` | 11 | `fi_2` = First 27°, Höhe ¼ |
| Dach | `fib` | 5 | `fib_2_2` = First 27° auf Sockel ¼ |
| Dach | `dp` | 183 | `dp_0_2_1` = Dachplatte 14° ⅛, Kopf ¼ |
| Dach | `gw` | 72 | `gw_0_1_d` = Giebelwand 7°, Kopf ⅛, dünn |
| Dach | `gwf` | 6 | `gwf_4_r` = Giebelspitze 45°, am Rand |
| Dach | `tf` | 3 | `tf_1` = Traufe ⅛ |
| Dach | `tfr` | 2 | `tfr_1` = Traufe mit Rinne ⅛ |
| Dach | `og` | 2 | `og_1` = Ortgangbrett ⅛ |
| Dach | `dpz` | 6 | `dpz_1` = Dachplatten-Zwickel 45° ⅛ |
| Dach | `dpu` | 6 | `dpu_1` = Dachüberstand 45° ⅛, halbe Tiefe, mit Stirnbrett |
| Dach | `rinne` | 3 | `rinne` = Dachrinne |
| Dach | `fallrohr` | 1 | `fallrohr` = Fallrohr |
| Dach | `gb` | 2 | `gb_4` = Gaubendach 45° |
| Dach | `gbf` | 2 | `gbf_4` = Gaubenfront 45° mit Fenster |
| Dach | `dfe` | 10 | `dfe_0_2` = Dachplatte mit Dachfenster 14°, Kopf ¼ |
| Dach | `dpur` | 6 | `dpur_1` = Dachüberstand 45° ⅛ mit Dachrinne |
| Dach | `dpure` | 4 | `dpure_1` = Dachüberstand 45° ⅛ mit Rinnenende |
| Dach | `dpura` | 2 | `dpura_1` = Dachüberstand 45° ⅛ mit Rinnenablauf |
| Dach | `fr` | 4 | `fr_s` = Fallrohr-Knie vom Rinnenablauf an die Wand |
| Dach | `wfr` | 3 | `wfr_s` = Wand dünn mit Fallrohr-Knie (Teil in der Wandzelle) |
| Zierleisten | `zl` | 118 | `zl_wr_8_s` = Wand ⅛ mit Sockelleiste |
| Zierleisten | `zf1` | 10 | `zf1_s` = Sockelleiste, eine Seite |
| Zierleisten | `zf2` | 10 | `zf2_s` = Sockelleiste, Innenecke |
| Zierleisten | `zf2g` | 10 | `zf2g_s` = Sockelleiste, zwei gegenüberliegende Seiten |
| Zierleisten | `zf3` | 10 | `zf3_s` = Sockelleiste, drei Seiten |
| Zierleisten | `zf4` | 10 | `zf4_s` = Sockelleiste, rundum |
| Zierleisten | `ge` | 4 | `ge_1` = Gesims einfach |
| Zierleisten | `fb` | 2 | `fb_i` = Fensterbank innen |
| Zierleisten | `ks` | 1 | `ks_1` = Kantenschutz |
| Zierleisten | `lisene` | 1 | `lisene` = Lisene |
| Zierleisten | `sockel` | 2 | `sockel_a` = Außensockel |
| Fenster und Türen | `fenster` | 1 | `fenster` = Fensterrahmen |
| Fenster und Türen | `tuer` | 2 | `tuer` = Türrahmen (unten, ohne Sturz) |
| Fenster und Türen | `fo` | 39 | `fo_4_2_6_m` = Fensteröffnung ½ breit, Brüstung ¼, Sturz ab ¾, mittig |
| Fenster und Türen | `to` | 18 | `to_4_7_m` = Türöffnung ½ breit, Sturz ab ⅞ (Oberteil), Durchreiche, nicht begehbar, mittig |
| Fenster und Türen | `rt` | 5 | `rt_5_1_m` = Rahmenteil ⅛ (links, oben), mittig |
| Fenster und Türen | `bst` | 15 | `bst_2_7_m` = Brüstung ¼ und Sturz ab ⅞, mittig |
| Fenster und Türen | `bstl` | 15 | `bstl_2_7_m` = Brüstung ¼ und Sturz ab ⅞ mit Laibung, mittig |
| Fenster und Türen | `tol` | 9 | `tol_4_m` = Türöffnung ½ mit Oberlicht, mittig |
| Fenster und Türen | `sf` | 8 | `sf_k_m` = Sprossenfenster Kreuz, mittig |
| Fenster und Türen | `rf` | 4 | `rf_2_m` = Rundfenster Ø ½, mittig |
| Fenster und Türen | `rbf` | 2 | `rbf_m` = Rundbogenfenster, mittig |
| Fenster und Türen | `lk` | 2 | `lk_1_4` = Bodenluke ½, Platte ⅛ |
| Fenster und Türen | `sch` | 6 | `sch_u_m` = Schaufenster unten, mittig |
| Fenster und Türen | `fs` | 22 | `fs_4_2_7_m` = Fensteröffnung ½ seitlich, Brüstung ¼, Sturz ab ⅞, mittig |
| Fenster und Türen | `ts` | 6 | `ts_4_7_m` = Türöffnung ½ seitlich, Sturz ab ⅞, mittig |
| Zäune und Gitter | `gelaender` | 1 | `gelaender` = Geländer |
| Zäune und Gitter | `lz` | 16 | `lz_4_4_0_m` = Lattenzaun 4 Latten, halbhoch, mittig |
| Zäune und Gitter | `kop` | 4 | `kop_2_0` = Koppelzaun 2 Riegel |
| Zäune und Gitter | `gl` | 12 | `gl_0_8_m` = Geländer mit Knieleiste, mittig |
| Zäune und Gitter | `glg` | 2 | `glg_m` = Glasgeländer, mittig |
| Zäune und Gitter | `gle` | 2 | `gle_m` = Geländer Ecke, mittig |
| Zäune und Gitter | `gi` | 6 | `gi_4_m` = Gitter 4 Stäbe, mittig |
| Zäune und Gitter | `gio` | 6 | `gio_4_m` = Gitterstäbe 4, ohne Rahmen, mittig |
| Zäune und Gitter | `gk` | 2 | `gk_m` = Kreuzgitter, mittig |
| Zäune und Gitter | `md` | 2 | `md_m` = Maschendrahtzaun, mittig |
| Zäune und Gitter | `bz` | 2 | `bz_m` = Bauzaun, mittig |
| Zäune und Gitter | `lze` | 2 | `lze_4` = Lattenzaun Ecke, halbhoch |
| Zäune und Gitter | `lzp` | 2 | `lzp_4` = Zaunpfosten, halbhoch |
| Zäune und Gitter | `gsp` | 4 | `gsp_5_m` = Spitzgitter 5 Stäbe, mittig |
| Zäune und Gitter | `mgz` | 4 | `mgz_5_m` = Mauer mit Gitteraufsatz 5 Stäbe, mittig |
| Zäune und Gitter | `std` | 2 | `std_m` = Mauer mit Stacheldraht, mittig |
| Zäune und Gitter | `tor` | 2 | `tor_m` = Torpfosten mit Bogen, mittig |
| Zäune und Gitter | `btz` | 4 | `btz_4_m` = Bretterzaun, halbhoch, mittig |
| Zäune und Gitter | `jgz` | 4 | `jgz_4_m` = Jägerzaun, halbhoch, mittig |
| Zäune und Gitter | `pal` | 4 | `pal_4_m` = Palisade, halbhoch, mittig |
| Bau | `kaminoeffnung` | 2 | `kaminoeffnung` = Kaminöffnung |
| Bau | `schornstein` | 1 | `schornstein` = Schornstein |
| Bau | `rauchfang` | 1 | `rauchfang` = Rauchfang über Feuerstelle |
| Bau | `gr` | 5 | `gr_0` = Gerüstfeld |
| Bau | `bl` | 6 | `bl_2_4` = Balkenlage 2 Balken ¼ |
| Bau | `blb` | 6 | `blb_2_4` = Balkenlage 2 Balken ¼ mit Dielen |
| Bau | `sw` | 7 | `sw_2_0` = Ständerwand 2 Ständer |
| Bau | `sp` | 38 | `sp_0_1` = Sparren 7°, Kopf ⅛ |
| Bau | `spp` | 36 | `spp_0_1` = Sparrenpaar 7°, Kopf ⅛ |
| Bau | `pfette` | 1 | `pfette` = Pfette |
| Bau | `kehlbalken` | 1 | `kehlbalken` = Kehlbalken |
| Bau | `bw` | 1 | `bw_m` = Bewehrungsmatte |
| Bau | `fu` | 4 | `fu_s` = Streifenfundament |
| Bau | `ka` | 2 | `ka_w` = Kabelkanal an der Wand |
| Bau | `lt` | 2 | `lt_w` = Leitungen an der Wand |
| Bau | `zei` | 51 | `zei_a` = Schriftzeichen A |
| Bau | `bs` | 7 | `bs_g` = Bordstein |
| Bau | `gw` | 1 | `gw_p` = Gehwegplatte erhöht |
| Bau | `ri` | 1 | `ri_s` = Straßenrinne |
| Bau | `lpl` | 2 | `lpl_g` = Leitplanke |
| Bau | `pf` | 3 | `pf_r` = Poller rund |
| Bau | `sk` | 2 | `sk_r` = Sandsackreihe |
| Bau | `ps` | 1 | `ps_h` = Panzersperre |
| Bau | `st` | 1 | `st_w` = Stahlplattenwand |
| Bau | `zinne` | 1 | `zinne` = Zinnenkranz |
| Bau | `schiess` | 1 | `schiess` = Wand mit Schießscharte |
| Bau | `rb` | 2 | `rb_1` = Regalboden |
| Bau | `sr` | 1 | `sr_s` = Schwerlastregal |
| Bau | `pal` | 2 | `pal` = Palette |
| Bau | `fass` | 2 | `fass` = Fass |
| Bau | `kiste` | 3 | `kiste_g` = Holzkiste groß |
| Bau | `tank` | 1 | `tank` = Tank stehend |
| Bau | `rohrb` | 1 | `rohrb` = Rohrbündel |
| Bau | `tisch` | 1 | `tisch_b` = Tischplatte auf Böcken |
| Bau | `tresen` | 2 | `tresen` = Tresen |
| Bau | `bank` | 1 | `bank` = Sitzbank gemauert |
| Bau | `arbeitsfl` | 1 | `arbeitsfl` = Arbeitsfläche |
| Bau | `hochbeet` | 1 | `hochbeet` = Hochbeet |
| Bau | `pflanzk` | 1 | `pflanzk` = Pflanzkübel |
| Bau | `brunnen` | 1 | `brunnen` = Brunnenring |
| Bau | `kamin` | 1 | `kamin_k` = Kaminkopf |
| Bau | `lueftung` | 2 | `lueftung` = Lüftungsschacht |
| Bau | `klima` | 1 | `klima` = Klimagerät auf dem Dach |
| Ruinen | `ru` | 83 | `ru_w_m_1` = Mauerrest 1, mittig |
