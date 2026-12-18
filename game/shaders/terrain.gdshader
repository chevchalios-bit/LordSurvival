// LordSurvival Gelände (Kapitel 04a/04b): Gras, Erde, Asphalt, Fels und Schnee nach Neigung, Höhe und Masken.
// Nässe senkt Rauheit und dunkelt offenen Boden ab; Asphalt spiegelt nass stärker.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D detail : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D detail_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform int weg_test = 0;   // nur Vorschau/QS: 1 Kies, 2 Laub, 3 einspurig, 4 zweispurig (erzwingt die Wegvariante)
uniform float snow_line = 150.0;
uniform float schnee_versatz_m = 0.0;   // > 0: Alpha der Biomkarte b = Versatz der Schneegrenze (0,5 = 0, 0/1 = −/+ diesen Wert), Welt-Designer
// Biomkarten des Weltgenerators (WorldGen.BiomeMaps, Art.SetBiomes): a = Buchenwald, Aue/Moor, Bergwald, Brand;
// b = Tagebau/Dünen, Hochgebirge, Ödland, frei. Rest (1 − Summe) = offene Wiese.
uniform bool biome_aktiv = false;
uniform sampler2D biome_a : filter_linear, repeat_disable;
uniform sampler2D biome_b : filter_linear, repeat_disable;
// Felskarte (Welt-Designer R7, WorldGen.RockMap): R8 im 2-m-Raster, 0 = kein Fels, 255 = Wand. Für Felsnadeln
// und Felswände, deren Form in der Geometrie liegt; der Shader färbt sie nur. Ohne Versatz abgetastet, damit
// die Farbe genau auf der Form sitzt (die Biome tasten verzahnt ab, der Fels nicht).
uniform bool fels_aktiv = false;
uniform sampler2D fels_karte : filter_linear, repeat_disable;
uniform vec2 fels_ursprung = vec2(0.0);   // eigenes 2-m-Raster, nicht das der Biomkarten
uniform float fels_groesse = 1.0;
uniform vec2 biome_ursprung = vec2(-1536.0);
uniform float biome_groesse = 3072.0;
// Optik T3: Bodenscans (Poly Haven CC0) als Texturstapel, je Lage 1024² für 2 × 2 m. boden_lagen.json nennt die Lagen:
// 0 Wiese, 1 Buchenlaub, 2 Waldboden, 3 Schlamm mit Laub, 4 Graspfad, 5 Kies, 6 Erde, 7 Erde mit Steinen.
// boden_alb: RGB Grundfarbe, A Rauheit · boden_nrm: RG Normal (OpenGL), B Höhe, A AO
uniform bool scans_aktiv = false;
uniform sampler2DArray boden_alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray boden_nrm : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float scan_meter = 2.4;            // Kachelgröße in m (Scan 2 m, etwas gestreckt)
uniform vec3 lage_ton[11];                  // Farbabgleich je Lage (linear, mal Scanfarbe)
uniform float scan_nah = 70.0;             // bis hier volle Scanschärfe, danach Übergang in die Fernfarbe
uniform float scan_fern = 160.0;

uniform float baum_weite = 0.0;            // Walddach (Bau/Welt P1 8.12.): Bäume enden hier (TerrainManager.TreeDistance), 0 = aus
uniform vec2 baum_mitte = vec2(0.0);       // Mittelpunkt der Baumabschnitte (Spielerposition beim Abtasten)
uniform float krone_hoehe = 14.0;          // Höhe des Walddachs über dem Boden in m

varying vec3 wpos;
varying vec3 wnrm;
varying float krone;
varying float wald;

// Waldstreu (Lord 18.12. „wie aus einem Guss“, Referenzen referenz_intern/waldboden_lord_18-12/): Megascans-Decals (Fab, nur privat)
// als Teppich über dem Bodenscan, nur wo Wald steht (UV.x = WorldGen.Forest je Ecke, TerrainManager). Zwei Abtastungen:
// A Nadelteppich bzw. Laub (Fleckwahl), B Zweige/Zapfen (Regionswahl, gedreht). Lagen: tools/baeume/waldstreu_atlas.py.
uniform bool streu_aktiv = false;
uniform sampler2DArray streu_alb : source_color, filter_linear_mipmap, repeat_enable;   // Liste P: ohne Anisotropie (flach weit weg trägt die Makrofarbe)
uniform float streu_meter = 2.0;
uniform vec3 streu_ton = vec3(0.66, 0.70, 0.66);   // Scans sind orange fotografiert (Fichtenstreu im Wald grau-braun, Referenz 01)
uniform float streu_saett = 0.55;
uniform float streu_deck = 2.6;                   // Deckung des Teppichs (Alpha × Faktor): durchgehend statt Flecken
uniform float streu_fern = 45.0;   // Liste P 18.12.: 60 → 45 m
uniform float streu_relief = 0.035;   // Relief aus der Streu-Helligkeit (Bildschirmableitungen, keine Abtastung): Zweige/Zapfen werfen Licht
uniform vec3 moos_ton = vec3(1.05, 1.2, 0.85);   // Moos (Lagen 8/9) sattgrün wie Referenz 02

float flecken_oed(float n) { return smoothstep(0.45, 0.7, n); }

// Wertrauschen mit Gitter-Hash, bitgleich zu GrassField.WertRauschen (C#), damit Gras und Boden dieselbe Biomgrenze sehen
float wr_hash(vec2 g) {
	uint h = uint(int(g.x)) * 0x8DA6B343u ^ uint(int(g.y)) * 0xD8163841u;
	h ^= h >> 13u; h *= 0x5BD1E995u; h ^= h >> 15u;
	return float(h & 0xFFFFFFu) / 16777215.0;
}
float wr(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float v0 = mix(wr_hash(i), wr_hash(i + vec2(1.0, 0.0)), f.x);
	float v1 = mix(wr_hash(i + vec2(0.0, 1.0)), wr_hash(i + vec2(1.0, 1.0)), f.x);
	return mix(v0, v1, f.y);
}
// Biomgrenzen-Verzahnung in m, gleiche Formel wie GrassField.BiomVersatz
vec2 biom_versatz(vec2 p) {
	return vec2(wr(p * 0.035 + vec2(3.1, 0.0)) - 0.5, wr(p * 0.035 + vec2(40.3, 17.0)) - 0.5) * 30.0
	     + vec2(wr(p * 0.11 + vec2(0.0, 7.7)) - 0.5, wr(p * 0.11 + vec2(23.0, 51.0)) - 0.5) * 9.0;
}

// Eine Lage mit Kachelbruch: zweite Abtastung gedreht und versetzt, Überblendung per Rauschen mit Kontrasterhalt.
// Ergebnis: Farbe (rgb) + Rauheit (a), Normal xy + Höhe + AO.
void lage(int i, vec2 p, float t, float fern, out vec4 alb, out vec4 nrm) {
	float L = float(i);
	vec2 u1 = p / scan_meter;
	const mat2 R = mat2(vec2(0.7374, 0.6755), vec2(-0.6755, 0.7374));   // 42,5°
	vec2 u2 = R * (p / (scan_meter * 1.17)) + vec2(0.37, 0.71);
	vec4 a1 = texture(boden_alb, vec3(u1, L)), a2 = texture(boden_alb, vec3(u2, L));
	vec4 n1 = texture(boden_nrm, vec3(u1, L)), n2 = texture(boden_nrm, vec3(u2, L));
	// Höhe entscheidet mit, welche Abtastung oben liegt (kein weiches Verschwimmen)
	float h = clamp((n2.b - n1.b) * 1.0 + (t - 0.5) * 3.0 + 0.5, 0.0, 1.0);   // Höhe schwächer: hohe Kiesel einer Kachel gewannen immer → Raster je 2,4 m
	h = smoothstep(0.3, 0.7, h);
	vec4 mean = textureLod(boden_alb, vec3(u1, L), 12.0);
	float k = inversesqrt(h * h + (1.0 - h) * (1.0 - h));
	alb = mean + (mix(a1, a2, h) - mean) * k;
	// Ferne (Bau/Welt-QS: Kachelraster im Laub von oben sichtbar): dritte, große und anders gedrehte Abtastung einmischen
	// und den Kachelkontrast zum Mittelwert hin abbauen; großräumige Struktur kommt dann aus Biom- und Helligkeitswolken
	if (fern > 0.01) {
		const mat2 R3 = mat2(vec2(0.2588, -0.9659), vec2(0.9659, 0.2588));   // −75°
		vec4 a3 = texture(boden_alb, vec3(R3 * (p / (scan_meter * 3.7)) + vec2(0.13, 0.52), L));
		alb = mix(alb, mix(a3, mean, 0.35), fern * 0.55);
		alb = mean + (alb - mean) * (1.0 - 0.6 * fern);
	}
	// Einzelne helle Steine eines Scans (Kiesel, graue Steinchen im Laub) liegen in jeder Kachel an derselben Stelle und
	// lesen sich von oben als Raster (Bild-QS R2/R3). Helle Ausreißer auf das 1,5-fache des Kachelmittels begrenzen.
	alb.rgb = min(alb.rgb, mean.rgb * ((i == 5 || i == 7) ? 1.15 : 1.5));   // Kies/Steine: enger (Hochgebirge-Raster)
	alb.rgb = max(alb.rgb, vec3(0.0)) * lage_ton[i];
	// Normal der gedrehten Abtastung zurückdrehen
	vec2 d1 = n1.rg * 2.0 - 1.0, d2 = transpose(R) * (n2.rg * 2.0 - 1.0);
	nrm = vec4(mix(d1, d2, h), mix(n1.b, n2.b, h), mix(n1.a, n2.a, h));
}

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	// Walddach jenseits der Baumweite: Wald endete sonst als Kreis um den Spieler (sichtbar von Kuppen, Türmen, Dächern).
	// Kronendichte kommt als 1 − COLOR.a (Standard 1 = kein Wald). Angehoben erst hinter dem letzten Baumabschnitt
	// (halbe Abschnittsdiagonale 46 m), eingefärbt schon davor, dort liegt es als dunkler Waldboden unter echten Bäumen.
	krone = 0.0;
	wald = UV.x;
	if (baum_weite > 0.0) {
		float kr = 1.0 - COLOR.a;
		float d = distance(wpos.xz, baum_mitte);
		float hoch = kr * krone_hoehe * smoothstep(baum_weite + 46.0, baum_weite + 110.0, d);
		VERTEX.y += hoch;
		wpos.y += hoch;
		krone = kr * smoothstep(baum_weite - 60.0, baum_weite + 46.0, d);
	}
}

void fragment() {
	float n_lo = texture(detail, wpos.xz * 0.013).r;
	float n_mid = texture(detail, wpos.xz * 0.09 + vec2(0.31, 0.77)).r;
	float n_hi = texture(detail, wpos.xz * 0.55).r;
	float slope = 1.0 - clamp(wnrm.y, 0.0, 1.0);

	// Die Rauschtextur liegt bei 0,55–1,08 (nicht 0–1): erst auf 0–1 bringen. Vorher stand überall das trockene Gras_b,
	// der Boden wirkte sandgelb (QS W5, Lords Regel Vorschau = Spiel).
	float g_lo = clamp((n_lo - 0.55) / 0.53, 0.0, 1.0), g_mid = clamp((n_mid - 0.55) / 0.53, 0.0, 1.0), g_hi = clamp((wr(vec2(0.8 * wpos.x - 0.6 * wpos.z, 0.6 * wpos.x + 0.8 * wpos.z) * 0.55 + vec2(3.0, 8.0)) * 0.65 + wr(wpos.xz * 1.7 + vec2(41.0, 5.0)) * 0.35 - 0.5) * 2.2 + 0.5, 0.0, 1.0);   // vorher Rauschtextur ×0,55: Periode 1,8 m = Punktraster von oben
	vec3 grass_a = vec3(0.038, 0.068, 0.020);   // sattes Wiesengrün (Boden zwischen den Büscheln ist dichte Grasnarbe)
	vec3 grass_b = vec3(0.075, 0.095, 0.035);   // trockener, gelblicher
	vec3 grass = mix(grass_a, grass_b, smoothstep(0.45, 0.85, g_lo) * 0.7) * (0.8 + 0.4 * g_hi);
	// Fleckenmaske ohne Periode (R40: Leopardenmuster/Streuraster von oben, das Rauschbild wiederholt sich bei 0,09 alle 11 m):
	// zwei gedrehte Abtastungen mit unverwandten Maßstäben gemittelt, dazu großräumige Bündelung
	vec2 pr = mat2(vec2(0.825, 0.565), vec2(-0.565, 0.825)) * wpos.xz;
	float fl = wr(pr * 0.17 + vec2(5.0, 9.0)) * 0.6 + wr(wpos.xz * 0.61 + vec2(9.0, 2.0)) * 0.28 + wr(pr * 2.3) * 0.12;   // Flecken 2–6 m, organisch
	float g_fl = clamp((fl - 0.5) * 2.4 + 0.5, 0.0, 1.0);
	float buendel = smoothstep(0.38, 0.62, wr(wpos.xz * 0.022 + vec2(71.0, 3.0)) * 0.7 + wr(pr * 0.07 + vec2(1.0, 33.0)) * 0.3);
	vec4 ba = vec4(0.0), bb = vec4(0.0);
	float wiese = 1.0;
	if (biome_aktiv) {
		// Biomgrenzen natürlich verzahnt (Bau/Welt-QS Runde 27: Übergänge): Abtastort großräumig (±8 m) und mittel (±2,5 m)
		// verschoben, so folgt die Grenze keinem 8-m-Zellraster und keiner Geraden, sondern greift in Zungen ineinander.
		// Bild-QS/Bau-Welt R40: ±2 m Saum sah aus wie ein Lineal → zusätzlich sehr großräumige Zungen (Periode ~250 m, ±13 m)
		vec2 verz = biom_versatz(wpos.xz) + (vec2(g_mid, g_hi) - 0.5) * 4.0;   // ±19 m Zungen, feiner Saum
		vec2 bu = (wpos.xz + verz - biome_ursprung) / biome_groesse;
		ba = texture(biome_a, bu); bb = texture(biome_b, bu);
		wiese = clamp(1.0 - dot(ba, vec4(1.0)) - dot(bb.rgb, vec3(1.0)), 0.0, 1.0);
		// Laubboden (Buchenwald): braunes Altlaub, dazwischen Moos; Aue: sattes dunkles Grün; Bergwald: Nadelstreu;
		// Brand: Asche/Kohle; Tagebau: Sand; Hochgebirge: karges Gras und Geröll; Ödland: trockenes Gras/Erde
		vec3 laub = mix(vec3(0.062, 0.040, 0.022), vec3(0.095, 0.060, 0.030), g_hi) * mix(1.0, 0.7, smoothstep(0.6, 0.9, g_fl));
		laub = mix(laub, vec3(0.055, 0.075, 0.028), smoothstep(0.7, 0.95, g_lo) * 0.6);
		vec3 aue = vec3(0.045, 0.085, 0.028) * (0.85 + 0.3 * g_hi);
		vec3 nadel = mix(vec3(0.080, 0.060, 0.035), vec3(0.060, 0.070, 0.035), g_fl) * (0.85 + 0.3 * g_hi);
		vec3 brand = vec3(0.035, 0.032, 0.030) * (0.8 + 0.5 * g_hi);
		vec3 sand = vec3(0.34, 0.28, 0.19) * (0.85 + 0.25 * g_fl);
		vec3 alpin = vec3(0.105, 0.110, 0.115) * (0.85 + 0.3 * g_fl);   // Ferne = Scan-Grau (Bild v10: jenseits der Scans grün-gelb)
		vec3 oed = mix(vec3(0.150, 0.135, 0.075), vec3(0.150, 0.115, 0.075), g_fl);
		grass = grass * wiese + laub * ba.r + aue * ba.g + nadel * ba.b + brand * ba.a + sand * bb.r + alpin * bb.g + oed * bb.b;
	}
	vec3 dirt = vec3(0.150, 0.115, 0.075) * (0.75 + 0.5 * g_fl);
	vec3 asphalt = vec3(0.045, 0.045, 0.047) * (0.8 + 0.4 * n_hi);
	vec3 rock = vec3(0.17, 0.16, 0.15) * (0.65 + 0.6 * n_mid);
	vec3 snow = vec3(0.78, 0.80, 0.84);

	// Straßenzustand (M2-25) in COLOR.b: 0 intakt .. 1 zerfallen
	float wear = COLOR.b;
	// Feldwege: mit der Zeit wächst Gras in der Mitte und von den Rändern herein
	float dirt_road = COLOR.r * (1.0 - COLOR.g);
	// Erdflecken je Biom unterschiedlich (QS P2: überall dieselben schwarzen Klumpen): Wald/Aue vom Laub bedeckt, Hochgebirge ohne
	float erd_anteil = 0.35 * (1.0 - 0.6 * ba.r - 0.5 * ba.b - 0.7 * ba.g - bb.g);
	float dirt_m = clamp(COLOR.r + smoothstep(0.62, 0.8, g_fl) * buendel * max(erd_anteil, 0.0) * (1.0 - COLOR.g), 0.0, 1.0);   // vorher roher Rauschwert: überall 35 % Erde
	// Feld-/Waldwege (Ober-QS 9.12.): lesbar über ausgefransten Rand und zwei Fahrspuren, nicht über einen Farbbalken.
	// COLOR.r fällt im 2-m-Raster von der Wegmitte zum Rand linear ab → dirt_road dient als Abstand zur Mitte.
	// Verschleiß (COLOR.b) lässt Gras auf dem Mittelstreifen, in den Spuren fleckig und von den Rändern hereinwachsen.
	// Variation je Wegabschnitt (Lord 9.12.: „mehr Variation“): langsames Rauschen (~35–60 m) wählt Breite, Zuwachs,
	// ein-/zweispurig und Belag; Biom und Hang verschieben die Wahl
	float wv1 = wr(wpos.xz * 0.021 + vec2(31.0, 7.0)), wv2 = wr(wpos.xz * 0.017 + vec2(3.0, 59.0)), wv3 = wr(wpos.xz * 0.028 + vec2(77.0, 21.0));
	float weg_wear = clamp(wear + (wv2 - 0.5) * 0.7, 0.0, 1.0);                               // mal frisch befahren, mal stark zugewachsen
	// Breite nur nach innen variieren: die Wegmaske endet nach einem Rasterfeld (2 m), breiter → gerade Kante am Rasterrand (Bild-QS #73)
	float weg_breit = -wv1 * 0.16;                                                              // volle Zufahrt bis schmaler Pfad
	float weg_e = dirt_road + weg_breit + (n_mid - 0.8) * 0.45 + (g_hi - 0.5) * 0.22;         // ausgefranster Rand (n_mid liegt bei 0,55–1,08: um 0,8 zentriert, sonst drückt es den Rand bis an die Maskengrenze)
	// Übergangszone ~30 cm (Bild-QS R2): Erdflecken im Gras statt messerscharfer Kante, feines Rauschen (~12 cm) zersetzt den Rand
	float weg_fein = wr(wpos.xz * 8.0 + vec2(7.0, 13.0)) * 0.6 + wr(wpos.xz * 3.1 + vec2(2.0, 5.0)) * 0.4;
	float weg_rand = smoothstep(0.10, 0.45, weg_e + (weg_fein - 0.5) * 0.32);
	// Mittelstreifen aus der unverrauschten Maske: Spuren laufen parallel, Abstand ~1,5–1,6 m (Ober-QS R2); nur der Außenrand franst.
	// Einspurige Abschnitte (Fußpfad, Viehtrieb) ohne Mittelstreifen
	float weg_zwei = weg_test == 3 ? 0.0 : (weg_test == 4 ? 1.0 : smoothstep(0.35, 0.5, wv3));
	float weg_mitte = smoothstep(0.66, 0.74, dirt_road + (weg_fein - 0.5) * 0.06) * smoothstep(0.15, 0.55, weg_wear) * weg_zwei;
	float weg_wuchs = smoothstep(0.35, 1.0, weg_wear + (n_mid - 0.5) * 0.5) * smoothstep(0.45, 0.75, g_hi) * 0.8;   // Grasflecken in den Spuren
	float weg = weg_rand * (1.0 - weg_mitte * 0.85) * (1.0 - weg_wuchs);
	// Belag: Kies/Schotter (aufgeschüttete Zufahrten, am Hang ausgewaschen) und Laub im Wald, sonst Erde
	float weg_kies = 0.6 * smoothstep(0.62, 0.75, wv1 + 0.25 * bb.g + 0.6 * smoothstep(0.12, 0.3, slope));   // Kies mit Erde gemischt
	float weg_laub = (ba.r + ba.b) * smoothstep(0.4, 0.6, wv2) * 0.3;   // nur Laubflecken: Waldwege müssen lesbar bleiben
	if (weg_test == 1) { weg_kies = 0.6; weg_laub = 0.0; } else if (weg_test == 2) { weg_kies = 0.0; weg_laub = 0.3; } else if (weg_test >= 3) { weg_kies = 0.0; }
	float weg_maske = smoothstep(0.02, 0.14, dirt_road);   // Maske weit außen: ihre unverrauschte Grenze war die gerade Linie (Bild-QS #73 R2)
	dirt_m = mix(dirt_m, max(weg, dirt_m * (1.0 - weg_maske)), weg_maske);
	vec3 c = mix(grass, dirt, dirt_m);
	float s_rough = 0.93;
	vec3 s_n = vec3(0.0, 0.0, 1.0);
	float s_ao = 1.0;
	float dist = length(wpos - CAMERA_POSITION_WORLD);
	float fern_k = smoothstep(12.0, 45.0, dist);
	// Mischwert der beiden Scan-Abtastungen wechselt schneller als eine Kachel (2,4 m): jede Wiederholung sieht anders aus
	// (Bild-QS R2: graue Tupfen im Laub / helle Kiesel im Hochgebirge in festen Abständen)
	float t_mix = wr(pr * 0.75 + vec2(17.0, 4.0)) * 0.75 + g_fl * 0.25;
	float scan_m = scans_aktiv ? 1.0 - smoothstep(scan_nah, scan_fern, dist) : 0.0;
	// Waldzonen (Lord 18.12. 11:04 „zu gleichmäßig“): zone 15 m, feucht = Mulden dunkel/Moos, trocken = graue Nadelinseln.
	// Werden vom Waldgrund (Lagen 8–10) und von der Streu benutzt. wf = Walddichte ohne Wege/Hochgebirge (LS_AUS=waldstreu = aus).
	float wf = streu_aktiv ? smoothstep(0.15, 0.55, wald) * (1.0 - bb.g) : 0.0;
	float nadel_k = clamp(0.45 + 0.4 * smoothstep(85.0, 105.0, wpos.y) + ba.b - ba.r, 0.0, 1.0);   // wie BaumOrte: über 95 m 85 % Nadelbäume
	float zone = wr(pr * 0.065 + vec2(13.0, 27.0));
	float feucht = smoothstep(0.42, 0.6, zone * 0.7 + fl * 0.3);   // Rand mit 2–6-m-Flecken ausgefranst (keine Höhenlinien)   // Wertrauschen liegt meist bei 0,3–0,7 → schmale Schwelle
	float trocken_w = smoothstep(0.44, 0.56, wr(pr * 0.11 + vec2(7.0, 51.0)) * 0.6 + fl * 0.25 + nadel_k * 0.15) * (1.0 - feucht);   // Nadelboden-Inseln, im Nadelwald häufiger
	if (scans_aktiv) {
		// Gewichte je Lage aus Biomen, Feldwegen und Rauschen
		float w[11];
		// Waldgrund (Lord 18.12. 11:19 „maximal 5, natürlicher, organischer“): vollflächige Megascans-Waldböden als eigene Lagen
		// 8 Nadelboden, 9 Waldmoos, 10 Moosboden; Zonen wie die Streu (feuchte Mulden Moos, trockene Inseln Nadeln), Höhenblende im Lagenpaar
		// Liste P (LP 2335f6f +0,43 ms): je Ort meist EINE Waldlage (schmale Zonenränder) → zweite lage()-Abtastung nur in den Übergängen
		w[9] = wf * feucht;
		w[8] = wf * (1.0 - feucht) * trocken_w;
		w[10] = wf * (1.0 - feucht) * (1.0 - trocken_w);
		float trocken = smoothstep(0.55, 0.9, g_lo) * 0.5;
		w[0] = wiese * (1.0 - trocken) + ba.g * 0.8;   // Aue: feuchte Wiese als Grund (Bau/Welt R40: war nackter schwarzer Schlamm)
		w[4] = wiese * trocken + bb.g * 0.35 + bb.b * 0.45 * (1.0 - flecken_oed(g_fl) * buendel);
		float flecken = smoothstep(0.55, 0.8, g_fl);
		w[1] = ba.r * (1.0 - 0.45 * flecken);
		w[2] = ba.r * 0.45 * flecken + ba.b;
		// Aue (QS Runde 27: war ziegelrot): Auelehm grau- bis dunkelbraun und feucht, Laub nur in Flecken
		w[3] = ba.g * 0.3 * flecken;
		w[6] = ba.g * 0.9 * flecken_oed(g_fl) * buendel;   // Schlamm nur in Senken/Flecken
		// Hochgebirge (QS Runde 27: wie heller Strandsand): grober, kantiger Schotter mit Steinen, wenig Feinkies
		w[5] = bb.r + bb.g * 0.3;                       // Hochgebirge: Schotter und Kies statt Wiese (QS: sah aus wie Ödland)
		w[6] += bb.b * (0.1 + 0.7 * flecken_oed(g_fl) * buendel);  // Ödland: offene, trockene Erde in Flecken
		w[7] = ba.a + bb.g * 0.6;
		// Feldwege und offene Erde: Erde
		for (int i = 0; i < 8; i++) w[i] *= 1.0 - wf;
		w[1] += ba.r * wf * (1.0 - nadel_k) * 0.9;   // Laubwald behält sein Buchenlaub (Lage 1)
		for (int i = 0; i < 11; i++) w[i] *= 1.0 - dirt_m;
		// Wegbelag: Erde (halb trockene Lage, heller), Kies/Schotter oder Laub je Abschnitt
		float wb = dirt_m * weg_maske;
		w[6] += dirt_m * (1.0 - weg_maske) + wb * 0.5 * (1.0 - weg_kies) * (1.0 - weg_laub);
		w[4] += wb * 0.5 * (1.0 - weg_kies) * (1.0 - weg_laub);
		w[5] += wb * weg_kies * 0.8;
		w[0] += wb * weg_kies * 0.2;   // Kieswege bewachsen: Grasreste zwischen den Steinen
		w[1] += wb * weg_laub * (1.0 - weg_kies);
		// zwei stärkste Lagen
		int i1 = 0, i2 = 1;
		if (w[1] > w[0]) { i1 = 1; i2 = 0; }
		for (int i = 2; i < 11; i++) {
			if (w[i] > w[i1]) { i2 = i1; i1 = i; } else if (w[i] > w[i2]) { i2 = i; }
		}
		vec4 a1, n1, a2, n2;
		lage(i1, wpos.xz, t_mix, fern_k, a1, n1);
		float f = w[i2] / max(w[i1] + w[i2], 1e-4);
		vec4 a = a1, n = n1;
		if (f > 0.04) {
			lage(i2, wpos.xz + vec2(13.7, 5.3), t_mix, fern_k, a2, n2);
			// Höhenblende: Laub liegt über Erde, Erde füllt die Senken
			float hb = smoothstep(-0.12, 0.12, 0.4 * (n2.b - n1.b) + 2.0 * f - 1.0);   // Höhe nur noch schwach (Bild-QS: graue Steine der Waldbodenlage je Kachel als Tupfen)
			// Hochgebirge: Kieslage (hell) stach mit ihren Steinspitzen durch die Steinlage, je Kachel an derselben Stelle
			// (Punktraster von oben, Bild-QS R3). Dort weich nach Anteil mischen statt nach Höhe.
			hb = mix(hb, f, bb.g * 0.85);
			// Wegsaum (Bild-/Ober-QS R2): weich nach Anteil mit Höhenrauschen, Erde füllt die Lücken zwischen den Grasbüscheln
			hb = mix(hb, smoothstep(0.05, 0.95, f + 0.35 * (n2.b - n1.b)), weg_maske * (1.0 - bb.g));
			a = mix(a1, a2, hb); n = mix(n1, n2, hb);
		}
		// Kies auf Wegen grau-braun und dunkler als die Wiese (Bild-QS #73 R2: Median 171/151/101 = Sandweg)
		float kies_k = weg_kies / 0.6 * weg_maske * dirt_m * (1.0 - bb.g);
		a.rgb = mix(a.rgb, vec3(dot(a.rgb, vec3(0.3, 0.5, 0.2))) * vec3(1.06, 1.0, 0.90), 0.75 * kies_k) * (1.0 - 0.6 * kies_k);
		// Waldweg festgetreten: dunkler als das Laub daneben, damit er lesbar bleibt (Bild-QS #73 R2 P2)
		a.rgb *= 1.0 - 0.3 * weg_maske * dirt_m * (ba.r + ba.b) * (1.0 - weg_kies);
		// großflächige Helligkeitswolken gegen Gleichförmigkeit
		a.rgb *= 0.82 + 0.36 * g_lo;
		// Ödland trocken und ausgeblichen, Hochgebirge grau-kühl (Biome unterscheidbar, QS Bau/Welt)
		a.rgb *= mix(vec3(1.0), vec3(1.10, 0.98, 0.76), bb.b);
		float lum = dot(a.rgb, vec3(0.3, 0.59, 0.11));
		// Helligkeit verdichtet (Wurzel): heller Kies und dunkle Steine liegen sonst 1:4 auseinander (Bild: Schwarz-Weiß-Flecken)
		a.rgb = mix(a.rgb, vec3(0.36 * sqrt(min(lum, 0.075))) * vec3(0.95, 1.0, 1.06) * (0.85 + 0.3 * g_hi), bb.g);
		// Bergwald: Nadelstreu fehlt noch (Asset-Thread), bis dahin Waldboden dunkler und kühler statt khaki
		a.rgb *= mix(vec3(1.0), vec3(0.72, 0.70, 0.66), ba.b);   // Schotter grau (Gneis/Granit), nicht weiß
		// Auelehm: entsättigt grau-dunkelbraun, feucht dunkler und glatter
		a.rgb = mix(a.rgb, vec3(lum) * vec3(1.06, 0.98, 0.86) * 0.72, ba.g * 0.65 * w[6] / max(w[6] + w[0], 1e-3));
		a.a = mix(a.a, a.a * 0.62, ba.g);
		// Steinscan (Lage 7) ist nass fotografiert (Rauheit bis 0,29): im Hochgebirge trocken und matt, sonst weiße Glanzflecken
		a.a = mix(a.a, max(a.a, 0.85), bb.g);
		// Endgrafik R2 (Nachtrag S10, 11.12.): Scan als DETAIL auf der Makrofarbe statt als Ersatz. Vorher ersetzte der
		// Scan die Grundfarbe ganz → Erdflecken/Grasinseln der Grundfarbe weg, Boden gleichförmig, aus der Höhe waagerechte Bänder
		// (Kachelkontrast im Mip). Jetzt: Scan / eigenes Mittel × Grundfarbe, zur Ferne hin flacheres Detail; 40 % Scan-Eigenton bleibt.
		vec3 m1 = textureLod(boden_alb, vec3(0.5, 0.5, float(i1)), 12.0).rgb * lage_ton[i1];
		vec3 m2 = textureLod(boden_alb, vec3(0.5, 0.5, float(i2)), 12.0).rgb * lage_ton[i2];
		vec3 a_mittel = max(mix(m1, m2, f), vec3(0.01));
		float det_k = 1.0 - 0.75 * smoothstep(20.0, 90.0, dist);
		vec3 scan_det = mix(vec3(1.0), clamp(a.rgb / a_mittel, vec3(0.25), vec3(2.5)), det_k);
		vec3 a_makro = mix(c * scan_det, a.rgb, mix(0.4, 0.85, wf) * det_k);   // Waldgrund trägt seine eigene Farbe
		c = mix(c, a_makro, scan_m);
		s_rough = mix(s_rough, a.a, scan_m);
		// Ferne: Scan-Normale und -AO abschwächen; einzelne steile Kiesel im Normalbild glänzten von oben als Raster je Kachel
		s_n = vec3(n.rg * scan_m * (1.0 - 0.75 * fern_k), 1.0);
		s_ao = mix(1.0, n.a, scan_m * (1.0 - 0.6 * fern_k));
		// Waldstreu: Deckung steigt mit der Walddichte, Wege/Erde frei, zur Ferne weich aus (dort trägt die Makrofarbe)
		float st_m = streu_aktiv ? smoothstep(0.15, 0.55, wald) * (1.0 - dirt_m) * (1.0 - smoothstep(streu_fern * 0.6, streu_fern, dist)) * (1.0 - bb.g) : 0.0;
		// Grasinseln (GrassField.LichtInsel, bitgleich): dort Wiesenboden statt Streu
		float insel = 0.0;
		if (streu_aktiv && wald > 0.15) insel = smoothstep(0.55, 0.75, wr(wpos.xz * 0.12 + vec2(5.3, -8.1)) * 0.7 + wr(wpos.xz * 0.4 + vec2(1.7, 9.2)) * 0.3);   // Liste P: nur im Wald rechnen
		st_m *= 1.0 - 0.75 * insel;
		if (insel > 0.0) c = mix(c, c * 0.4 + grass * 0.9, 0.6 * insel * smoothstep(0.15, 0.55, wald) * (1.0 - dirt_m));   // grüne Grasnarbe unter den Halmen
		if (st_m > 0.01) {
			// Nadelteppich (früher Lage A) kommt jetzt vollflächig aus dem Waldgrund (Bodenscan-Lagen 8–10): eine Abtastung weniger
			vec2 warp = vec2(fl - 0.5, g_fl - 0.5) * 0.9;   // Fleckenrauschen verzerrt die Kachel
			float wb = wr(wpos.xz * 0.11 + vec2(11.0, 3.0));
			float lb = wb < 0.2 ? 3.0 : (wb < 0.38 ? 4.0 : (wb < 0.56 ? 1.0 : (wb < 0.72 ? 7.0 : (wb < 0.86 ? 2.0 : 6.0))));   // Zweige, Nadelhaufen, Stöcke, Zapfen
			vec2 q = mat2(vec2(0.6, 0.8), vec2(-0.8, 0.6)) * wpos.xz;
			vec4 sb = texture(streu_alb, vec3((q + warp * 0.8) / (streu_meter * 1.15) + vec2(0.37, 0.71), lb));
			float dB = sb.a * st_m * smoothstep(0.25, 0.6, wr(wpos.xz * 0.27 + vec2(5.0, 61.0))) * mix(1.25, 0.6, feucht);       // Zweige nicht überall gleich dicht
			const vec3 LW = vec3(0.2126, 0.7152, 0.0722);
			vec3 fb = mix(vec3(dot(sb.rgb, LW)), sb.rgb, streu_saett + 0.2) * streu_ton;
			vec3 zton = mix(vec3(1.0), vec3(0.52, 0.56, 0.6), feucht) * mix(vec3(1.0), vec3(1.2, 1.17, 1.12), trocken_w) * (0.78 + 0.44 * g_fl);   // trocken = graue tote Nadeln
			fb *= mix(vec3(1.0), zton, 0.6);
			// Moosflecken (Referenz 02/04): eigene Abtastung nur in Moosregionen (2–6 m Flecken), unter den Zweigen
			float mo = smoothstep(0.58, 0.78, wr(wpos.xz * 0.21 + vec2(43.0, 17.0)) * 0.7 + g_fl * 0.3 + feucht * 0.5 - trocken_w * 0.3) * st_m;
			if (mo > 0.01) {
				vec2 qm = mat2(vec2(0.8, -0.6), vec2(0.6, 0.8)) * wpos.xz;
				vec4 sm = texture(streu_alb, vec3(qm / (streu_meter * 1.3) + vec2(0.13, 0.52), wr(wpos.xz * 0.09 + vec2(2.0, 9.0)) > 0.5 ? 8.0 : 9.0));
				float dM = smoothstep(0.1, 0.85, sm.a) * mo * (0.55 + 0.45 * g_hi);   // weicher Rand, Nadeln liegen teils obenauf (Aufkleber-Kanten, Cloud R6)
				c = mix(c, sm.rgb * moos_ton, dM);
				s_n.xy *= 1.0 - 0.5 * dM;
			}
			c = mix(c, fb, dB);
			// Relief (Lord-Referenz 01/02: Zweige liegen erhaben): Höhe = Helligkeit der Streu, Oberflächengradient nach Mikkelsen
			if (fern_k < 0.999) {   // Liste P: Relief nur nah (ab 45 m ohnehin null)
			float hs = dot(fb, LW) * dB * 1.5 * (1.0 - fern_k);
			vec3 dpx = dFdx(wpos), dpy = dFdy(wpos);
			vec3 r1 = cross(dpy, wnrm), r2 = cross(wnrm, dpx);
			float det = dot(dpx, r1);
			vec3 sg = sign(det) * (dFdx(hs) * r1 + dFdy(hs) * r2) / max(abs(det), 1e-6);
			vec2 rel = -sg.xz * streu_relief;
			s_n.xy += rel / max(1.0, length(rel) / 0.6);
			}
			s_rough = mix(s_rough, mix(0.9, 0.72, feucht), dB);
			s_ao *= mix(1.0, 0.8, dB);            // unter Zweigen dunkler (Kontakt)
		}
	}
	// Leistung (Liste P): Der ganze Straßenteil samt drei Detail-Abtastungen (Risse, Schlaglöcher) läuft nur noch
	// dort, wo überhaupt Straße liegt. Außerhalb ist road_m null, das Ergebnis also bitgleich.
	float road_m = 0.0, pothole = 0.0;
	vec2 dwx = dFdx(wpos.xz), dwy = dFdy(wpos.xz);   // Ableitungen außerhalb des Zweigs: textureGrad statt texture
	if (COLOR.g > 0.001) {
		// Asphalt: ausbleichen, Risse (Netz aus zwei Rauschlagen), Schlaglöcher (Erde, sammeln Wasser), Bewuchs aus Rändern und Rissen
		float n_crk = textureGrad(detail, wpos.xz * 0.21 + vec2(0.57, 0.13), dwx * 0.21, dwy * 0.21).r;
		float n_pot = textureGrad(detail, wpos.xz * 0.17 + vec2(0.11, 0.62), dwx * 0.17, dwy * 0.17).r;
		float n_crk2 = textureGrad(detail, wpos.xz * 0.47 + vec2(0.29, 0.41), dwx * 0.47, dwy * 0.47).r;
		float cw = 0.012 + 0.035 * wear;
		float crack = max(1.0 - smoothstep(0.0, cw, abs(n_crk - 0.5)), (1.0 - smoothstep(0.0, cw * 0.8, abs(n_crk2 - 0.5))) * smoothstep(0.4, 0.7, wear));
		crack *= smoothstep(0.12, 0.45, wear);
		pothole = smoothstep(0.82 - 0.3 * wear, 0.85 - 0.3 * wear, n_pot) * smoothstep(0.3, 0.55, wear);
		float pot_rim = smoothstep(0.77 - 0.3 * wear, 0.82 - 0.3 * wear, n_pot) * smoothstep(0.3, 0.55, wear) * (1.0 - pothole);
		float edge_grass = smoothstep(1.0 - wear * 0.9, 1.05 - wear * 0.9, 1.0 - COLOR.g + (n_hi - 0.5) * 0.3) * smoothstep(0.3, 0.7, wear);
		vec3 worn = asphalt * mix(1.0, 2.1, smoothstep(0.1, 0.9, wear) * (0.6 + 0.4 * n_lo));   // ausgeblichen, grauer
		worn = mix(worn, vec3(0.012), crack);
		worn = mix(worn, grass * 0.8, crack * smoothstep(0.55, 0.9, wear) * smoothstep(0.4, 0.7, n_hi));   // Gras in den Rissen
		worn = mix(worn, vec3(0.02, 0.018, 0.016), pot_rim);
		worn = mix(worn, dirt * 0.65, pothole);
		road_m = COLOR.g * (1.0 - edge_grass);
		c = mix(c, worn, road_m);
	}
	// Hochgebirge: anstehender Fels auch in der Ebene, als Platten zwischen dem Schotter
	// Platten in großräumigen Feldern bündeln (Bild v5 Hochsicht: gleichmäßig gestreut wie Streusel);
	// in der Ferne verschwimmt das Feinmuster zu ruhigen Flächen
	float fels_feld = smoothstep(0.55, 0.85, wr(wpos.xz * 0.03 + vec2(13.0, 61.0)));   // Plattenfelder ~30 m, dazwischen nur Schotter (R40: Tarnmuster)
	float fels_fein = clamp((wr(pr * 0.17 + vec2(5.0, 9.0)) * 0.8 + wr(wpos.xz * 0.61 + vec2(9.0, 2.0)) * 0.2 - 0.5) * 2.4 + 0.5, 0.0, 1.0);   // nur grob: Feinanteil gab helle Splitter-Inseln (Punktraster Bild v11)
	float fels_hg = bb.g * fels_feld * smoothstep(0.62 - 0.1 * fels_feld, 0.72, fels_fein);
	float fels_karte_m = 0.0;
	if (fels_aktiv) {
		fels_karte_m = texture(fels_karte, (wpos.xz - fels_ursprung) / fels_groesse).r;
		// Nur an steilen Stellen voll: am Fuß einer Nadel läuft der Boden heran, oben steht blanker Fels
		fels_karte_m *= smoothstep(0.12, 0.45, slope + (wr(wpos.xz * 0.4 + vec2(5.0, 1.0)) - 0.5) * 0.2);
	}
	float rock_m = max(max(smoothstep(0.32, 0.5, slope + (n_mid - 0.5) * 0.15), fels_hg), fels_karte_m) * (1.0 - COLOR.g);
	// Hochgebirge: Felsplatten dunkler als der Fels der Hänge, sonst leuchten sie zwischen grauem Schotter wie Schnee/Sand (Bild v4)
	// Fels nach Welthöhe färben: unten feucht und dunkel, oben ausgebleicht; Gesimsbänder liegen in der Form
	vec3 rock_k = rock * mix(0.72, 1.25, clamp(wpos.y / 90.0, 0.0, 1.0)) * (0.9 + 0.2 * g_fl);
	c = mix(c, mix(mix(rock, rock_k, fels_karte_m), rock * 0.5 * (0.8 + 0.4 * g_hi), bb.g), rock_m);
	// Schneegrenze (Bild-QS W2h: wie mit dem Lineal): Versatz je Ort aus der Welt-Karte (Rinne tiefer, Grat höher)
	// plus mittleres Rauschen, damit sie auch im Kleinen ausfranst
	float snow_ort = snow_line + (biome_aktiv && schnee_versatz_m > 0.0 ? (bb.a - 0.5) * 2.0 * schnee_versatz_m : 0.0) - (g_fl - 0.5) * 12.0;
	float snow_m = smoothstep(snow_ort - 15.0, snow_ort + 10.0, wpos.y + n_lo * 20.0) * (1.0 - smoothstep(0.45, 0.65, slope));
	c = mix(c, snow, snow_m);

	// Nässe: offene, flache Flächen; in Senken stärker
	float wet = wetness * (1.0 - smoothstep(0.2, 0.5, slope)) * (1.0 - snow_m);
	// Rauschtextur liegt bei 0,55–1,08: Pfützen nur in den obersten Werten (Senken), nicht flächig
	float puddle = wet * max(smoothstep(1.0, 1.05, n_lo) * (COLOR.g * 0.6 + dirt_m * 0.5), pothole * COLOR.g);
	// Pfützen in den Fahrspuren von Erdwegen (Senken ~1–3 m), nicht auf Kies
	float pf_n = wr(wpos.xz * 0.38 + vec2(9.0, 4.0)) + (wr(wpos.xz * 2.9 + vec2(3.0, 7.0)) - 0.5) * 0.05;
	float pf_weg = wet * weg * weg_maske * (1.0 - weg_kies);
	puddle = max(puddle, pf_weg * smoothstep(0.69, 0.72, pf_n));
	float pf_rand = pf_weg * smoothstep(0.60, 0.70, pf_n);   // nasser, dunkler Rand um die Pfütze
	// Aue: stehende Pfützen in den Kernen der Schlammsenken, auch bei trockenem Wetter (Ober-QS R40: Aue nicht feucht)
	float aue_pf = ba.g * smoothstep(0.76, 0.82, g_fl) * buendel * (1.0 - smoothstep(0.08, 0.2, slope));
	puddle = max(puddle, aue_pf);
	c = mix(c, c * vec3(0.55, 0.52, 0.45) + vec3(0.004, 0.005, 0.005), aue_pf);   // Wasser über Schlamm: dunkel, leicht trüb
	wet = max(wet, ba.g * 0.35);                                                // feuchter Auenboden
	// Pfütze (Bild-/Ober-QS #73 R2: waren hellgraue matte Platten): Wasser über Schlamm fast schwarz, das Bild macht die Spiegelung
	ALBEDO = c * (1.0 - 0.38 * wet) * (1.0 - 0.35 * pf_rand) * mix(1.0, 0.18, puddle);
	// nasses Gras bleibt matt (Halme streuen), nasser Asphalt glänzt
	ROUGHNESS = mix(mix(s_rough, 0.82 + 0.08 * wear, road_m), mix(0.78, 0.42, road_m), wet);
	ROUGHNESS = mix(mix(ROUGHNESS, 0.3, pf_rand), 0.02, puddle);
	// Pflanzendecke glänzt kaum (sonst weißer Schleier im Streiflicht), Asphalt/Fels/Nässe wie bisher
	SPECULAR = mix(0.2, 0.35, max(road_m, max(rock_m, snow_m))) + 0.15 * wet * (0.3 + 0.7 * max(road_m, puddle));
	SPECULAR = mix(SPECULAR, 0.25, puddle);   // Wasser F0 = 0,02
	if (scans_aktiv) {
		// Gelände hat keine Tangenten: Scan-Normal in Weltkoordinaten aufsetzen (u = +x, v = +z)
		float nd = (1.0 - krone) * mix(1.0, 0.0, puddle) * (1.0 - snow_m * 0.8) * (1.0 - road_m) * (1.0 - rock_m * (1.0 - 0.7 * bb.g));
		vec3 wn = normalize(wnrm + vec3(s_n.x, 0.0, s_n.y) * nd);
		NORMAL = normalize((VIEW_MATRIX * vec4(wn, 0.0)).xyz);
		// Scan-AO steht für Hohlräume unter Blattgröße: dunkelt Sonne und Himmelslicht gleich ab. Mit 0,3 nur im Schatten
		// wirkte, fiel der Bodenschatten auf Laub auf 22 % (QS-Maß ≥ 35 %).
		AO = mix(1.0, s_ao, 0.8 * (1.0 - road_m) * (1.0 - snow_m));
		AO_LIGHT_AFFECT = 1.0;
	} else {
		NORMAL_MAP = texture(detail_normal, wpos.xz * 0.35).rgb;
		NORMAL_MAP_DEPTH = mix(0.9, 0.2, puddle) * (1.0 - snow_m * 0.6) * (1.0 - krone);
	}
	if (krone > 0.001) {
		// Kronen 4–9 m mit dunklen Lücken, Nadelwald oben dunkler und blauer, Laubwald heller
		vec2 kq = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * wpos.xz;
		float kn = wr(kq * 0.16 + vec2(13.0, 7.0)) * 0.6 + wr(wpos.xz * 0.43 + vec2(2.0, 31.0)) * 0.4;
		float nadel = smoothstep(100.0, 120.0, wpos.y);
		vec3 kc = mix(vec3(0.034, 0.052, 0.020), vec3(0.018, 0.030, 0.020), nadel) * (0.75 + 0.5 * wr(wpos.xz * 0.05 + vec2(5.0, 1.0)));
		kc = mix(kc * 0.35, kc, smoothstep(0.32, 0.6, kn));
		ALBEDO = mix(ALBEDO, kc, krone);
		ROUGHNESS = mix(ROUGHNESS, 0.85, krone);
		SPECULAR = mix(SPECULAR, 0.2, krone);
	}
}
