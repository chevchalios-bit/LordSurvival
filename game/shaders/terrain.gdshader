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
uniform vec3 lage_ton[8];                  // Farbabgleich je Lage (linear, mal Scanfarbe)
uniform float scan_nah = 70.0;             // bis hier volle Scanschärfe, danach Übergang in die Fernfarbe
uniform float scan_fern = 160.0;
// Asphalt (Leistungsprüfer #77): Risse, Flicken, Schlaglöcher und Korn gebacken (tools/asphalt_zellen.py), statt Voronoi je Pixel
uniform sampler2D asph_a : filter_linear_mipmap, repeat_enable;      // 64 m: R Rissabstand, G Flickkante (vorzeichenbehaftet), B Zellkante, A Punktabstand
uniform sampler2D asph_b : filter_linear_mipmap, repeat_enable;      // 64 m: R Rissgate je Kante, G Schlaglochzelle, BA Richtung
// Echte Asphaltscans (Poly Haven CC0, tools/asphalt_scans.py; Lord 9.12. 15:17 „mehr wie 7 Days“): 0 Fahrbahn mit Splitt,
// 1 alt/ausgeblichen, 2 Flick/Bitumen. alb RGB + A Rauheit, nrm RG Normal (GL) + B Höhe
uniform bool asph_scan_aktiv = false;
uniform sampler2DArray asph_scan_alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2DArray asph_scan_nrm : hint_default_black, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float asph_scan_m = 2.2;   // Kachel in m
uniform sampler2D asph_korn : filter_linear_mipmap_anisotropic, repeat_enable;   // 4 m: R/G Korn, B Splitt, A Ausfransung
// Leistungsprüfer #77 (Tageslauf 10.12.: +0,27 ms): Messschalter je Zweig (LS_AUS=asphaltkorn|asphaltrisse|asphaltloch) und
// Fernton = lineares Mittel der Scanlagen 0/1 (Code-QS R18: aus den BPTC-Lagen linear gemittelt, Konstanten), fern ohne Abfrage
uniform bool asph_korn_aktiv = true;
uniform bool asph_risse_aktiv = true;
uniform bool asph_loch_aktiv = true;
uniform vec3 asph_fern_0 = vec3(0.0499, 0.0460, 0.0409);
uniform float asph_fern_rau = 0.905;   // Mittel der Lagen-Alpha (Rauheit)
uniform vec3 asph_fern_1 = vec3(0.0799, 0.0750, 0.0679);

uniform float baum_weite = 0.0;            // Walddach (Bau/Welt P1 8.12.): Bäume enden hier (TerrainManager.TreeDistance), 0 = aus
uniform vec2 baum_mitte = vec2(0.0);       // Mittelpunkt der Baumabschnitte (Spielerposition beim Abtasten)
uniform float krone_hoehe = 14.0;          // Höhe des Walddachs über dem Boden in m

varying vec3 wpos;
varying vec3 wnrm;
varying float krone;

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
// Asphalt: Zellen (Voronoi) für gerade Riss-/Flickkanten. x = Abstand zur nächsten Zellkante, y = Zufallswert der Zelle (Zelleinheiten)
vec2 asph_h2(vec2 i) { return vec2(wr_hash(i), wr_hash(i + vec2(57.0, 113.0))); }
// Einpassig (Leistungsprüfer #77: +0,22 ms): nächster und zweitnächster Zellpunkt, Kantenabstand exakt zur Mittelsenkrechten
// der beiden. Ausgabe: kante = Abstand zur Zellkante, h = Zufallswert der Zelle, d1 = Abstand zum Zellpunkt, rich = Richtung Punkt→Pixel.
void asph_zellen(vec2 x, out float kante, out float h, out float d1, out vec2 rich) {
	vec2 n = floor(x), f = fract(x), r1 = vec2(1.0), r2 = vec2(2.0), g1 = vec2(0.0);
	float m1 = 8.0, m2 = 8.0;
	for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
		vec2 g = vec2(float(i), float(j)), r = g + asph_h2(n + g) - f;
		float d = dot(r, r);
		if (d < m1) { m2 = m1; r2 = r1; m1 = d; r1 = r; g1 = g; } else if (d < m2) { m2 = d; r2 = r; }
	}
	kante = (m2 - m1) / (2.0 * max(length(r2 - r1), 1e-4));
	h = wr_hash(n + g1 + vec2(3.0, 9.0));
	d1 = sqrt(m1);
	rich = -r1 / max(d1, 1e-5);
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
	if (baum_weite > 0.0) {
		float kr = 1.0 - COLOR.a;
		float d = distance(wpos.xz, baum_mitte);
		float hoch = kr * krone_hoehe * smoothstep(baum_weite + 46.0, baum_weite + 110.0, d);
		VERTEX.y += hoch;
		wpos.y += hoch;
		krone = kr * smoothstep(baum_weite - 60.0, baum_weite + 46.0, d);
	}
}

// Schlaglochgrund (R14): Zellrauschen, Ergebnis xy = Vektor Korn→Pixel, z = Abstand (Zelleinheiten), w = Hash
vec2 pot_h2(vec2 q) { q = vec2(dot(q, vec2(127.1, 311.7)), dot(q, vec2(269.5, 183.3))); return fract(sin(q) * 43758.5453); }
vec4 pot_steine(vec2 q) {
	vec2 g = floor(q), f = fract(q); vec4 b = vec4(0.0, 0.0, 9.0, 0.0);
	for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
		vec2 o = vec2(float(i), float(j)), h = pot_h2(g + o), r = f - o - (0.2 + 0.6 * h);
		float d = length(r); if (d < b.z) b = vec4(r, d, fract(h.x * 17.3 + h.y));
	}
	return b;
}
vec4 pot_zelle(vec2 q) {   // Voronoi: F1, F2−F1, Hash der nächsten Zelle, Richtung Zellpunkt→Pixel · Licht (xz 0,6/0,8)
	vec2 g = floor(q), f = fract(q); float m1 = 9.0, m2 = 9.0, hh = 0.0; vec2 r1 = vec2(0.0);
	for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
		vec2 o = vec2(float(i), float(j)), h = pot_h2(g + o + 0.5), r = f - o - (0.15 + 0.7 * h);
		float d = dot(r, r);
		if (d < m1) { m2 = m1; m1 = d; hh = fract(h.y * 13.1 + h.x); r1 = r; } else if (d < m2) { m2 = d; }
	}
	return vec4(sqrt(m1), sqrt(m2) - sqrt(m1), hh, dot(normalize(r1 + 1e-5), vec2(0.6, 0.8)));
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
	vec3 asphalt = vec3(0.036, 0.033, 0.030) * (0.85 + 0.3 * n_hi);   // warmes Anthrazit (Ober-QS #77 R4, vorher 0,045 mit Blaustich)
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
	if (scans_aktiv) {
		// Gewichte je Lage aus Biomen, Feldwegen und Rauschen
		float w[8];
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
		for (int i = 0; i < 8; i++) w[i] *= 1.0 - dirt_m;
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
		for (int i = 2; i < 8; i++) {
			if (w[i] > w[i1]) { i2 = i1; i1 = i; } else if (w[i] > w[i2]) { i2 = i; }
		}
		vec4 a1, n1, a2, n2;
		lage(i1, wpos.xz, t_mix, fern_k, a1, n1);
		float f = w[i2] / max(w[i1] + w[i2], 1e-4);
		vec4 a = a1, n = n1;
		if (f > 0.02) {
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
		c = mix(c, a.rgb, scan_m);
		s_rough = mix(s_rough, a.a, scan_m);
		// Ferne: Scan-Normale und -AO abschwächen; einzelne steile Kiesel im Normalbild glänzten von oben als Raster je Kachel
		s_n = vec3(n.rg * scan_m * (1.0 - 0.75 * fern_k), 1.0);
		s_ao = mix(1.0, n.a, scan_m * (1.0 - 0.6 * fern_k));
	}
	// Leistung (Liste P): Der ganze Straßenteil samt drei Detail-Abtastungen (Risse, Schlaglöcher) läuft nur noch
	// dort, wo überhaupt Straße liegt. Außerhalb ist road_m null, das Ergebnis also bitgleich.
	float road_m = 0.0, pothole = 0.0, road_rau = 0.0;
	vec3 road_bump = vec3(0.0);
	vec2 dwx = dFdx(wpos.xz), dwy = dFdy(wpos.xz);   // Ableitungen außerhalb des Zweigs: textureGrad statt texture
	float a_px = max(length(dwx), length(dwy));        // m je Pixel: feine Muster blenden aus, bevor sie flimmern
	float a_nah = 1.0 - smoothstep(0.006, 0.025, a_px);
	if (COLOR.g > 0.001) {
		// Asphalt (Bild-/Ober-QS #73 R3): wenige echte Risse statt Netz, Flickstellen als jüngerer Asphalt mit gerader Kante,
		// Schlaglöcher rund mit Tiefe, Rand und Wasser, feines Korn statt Schotter. Zellen (Voronoi) geben gerade Kanten,
		// Isolinien aus Rauschen hatten wie Höhenlinien gewirkt.
		vec2 p = wpos.xz;
		float alt = smoothstep(0.1, 0.9, wear);
		// Leistung (Leistungsprüfer #77): zwei einpassige Zellabfragen statt vier zweipassiger; Risse und Schlaglöcher nur bis 70 m
		// (dahinter unter einem Pixel), Flickstellen teilen sich die Zellen der Schlaglöcher.
		// 10.12. (Tageslauf +0,27 ms): Straßendetail nur nah. Risse/Flicken/Schlaglöcher bis 44 m (mittlere Risse bis ~40 m lesbar,
		// dahinter unter einem Pixel bei 1440p), Scan und Korn bis 40 m, dahinter fertig gemischter Fernton ohne Abfrage.
		float nah_d = 1.0 - smoothstep(50.0, 70.0, dist);   // Flicken/Schlaglöcher wie bisher (aus Höhe bei 50 m noch deutlich)
		float r_riss = 1.0 - smoothstep(34.0, 44.0, dist);  // Risse: mittlere bis ~40 m lesbar, dahinter unter einem Pixel
		float r_nah = 1.0 - smoothstep(30.0, 40.0, dist);
		float crack = 0.0, flick = 0.0, flick_fuge = 0.0, pot_rim = 0.0, pd = 9.0;
		pothole = 0.0;
		vec2 pot_rich = vec2(0.0);
		// Korn/Splitt/Ausfransung aus einer 4-m-Karte (vorher drei Wertrauschen je Pixel auf der ganzen Fläche)
		vec4 kt = vec4(0.5);
		if (asph_korn_aktiv && r_riss > 0.0) kt = mix(kt, textureGrad(asph_korn, p * 0.25, dwx * 0.25, dwy * 0.25), r_riss);
		// Scan früh abtasten: seine Höhe (Splitt/Poren) zackt Riss-, Flick- und Schlaglochkanten aus (Lord 15:42: alles in Scan-Qualität)
		vec2 su = p / asph_scan_m, gx = dwx / asph_scan_m, gy = dwy / asph_scan_m;
		mat2 R = mat2(vec2(0.7986, 0.6018), vec2(-0.6018, 0.7986));
		vec2 su2 = R * su + vec2(0.37, 0.71);
		vec4 s0 = vec4(asph_fern_0, asph_fern_rau), n0 = vec4(0.5, 0.5, 0.5, 1.0);
		if (asph_scan_aktiv && r_nah > 0.0) {
			// Anti-Kachel-Drehung nur in einem schmalen Band (~10 % der Pixel doppelt statt ~30 %); Normale nur bis 18 m
			float sh = smoothstep(0.45, 0.55, clamp((n_mid - 0.55) / 0.53, 0.0, 1.0));
			bool mit_n = dist < 18.0;
			vec4 sa = vec4(0.0), na = n0;
			// Code-QS #77 R7 P2: je Pixel nur die nötige Lage, beide nur im Übergangsband (sh zwischen 0 und 1)
			if (sh < 0.999) { sa = textureGrad(asph_scan_alb, vec3(su, 0.0), gx, gy); if (mit_n) na = textureGrad(asph_scan_nrm, vec3(su, 0.0), gx, gy); }
			if (sh > 0.001) {
				vec4 sb = textureGrad(asph_scan_alb, vec3(su2, 0.0), R * gx, R * gy), nb = na;
				if (mit_n) nb = textureGrad(asph_scan_nrm, vec3(su2, 0.0), R * gx, R * gy);
				sa = sh < 0.999 ? mix(sa, sb, sh) : sb; na = sh < 0.999 ? mix(na, nb, sh) : nb;
			}
			s0 = mix(s0, sa, r_nah);
			n0 = mix(n0, na, 1.0 - smoothstep(14.0, 18.0, dist));
		}
		float hs = n0.b - 0.5;   // Scanhöhe −0,5..0,5
		float seal = 0.0, k1m = 1.0, pot_wall = 0.0, crack_tief = 1.0;
		if (asph_risse_aktiv && nah_d > 0.0 && wear > 0.08) {
			vec4 ta = textureGrad(asph_a, p / 64.0, dwx / 64.0, dwy / 64.0);
			vec4 tb = textureGrad(asph_b, p / 64.0, dwx / 64.0, dwy / 64.0);
			// Längs-/Querrisse: Kanten großer Zellen (~7 m), je Zelle nur ein Teil gerissen, mit Alter mehr
			float r_gate = step(0.72 - 0.45 * alt, tb.r);
			// Bild-QS R5 P1: kein stumpfes Ende/kein gleichmäßiger Strang. Breite schwankt längs, ungegatete Kanten als Haarriss
			// weiter, damit ein Riss ausläuft statt abzubrechen
			float r_b = (0.012 + 0.02 * alt) * mix(0.25 + 0.3 * alt, 1.0, r_gate) * (0.5 + 0.9 * kt.a);
			float k_u = ta.b * 0.25 - (0.004 + 0.5 * max(0.031, a_px));   // R11 Code-QS P1: vorzeichenloser Abstand als Wächter gegen Phantomrisse (Vorzeichenwechsel abseits des Risses)
			k1m = max(max(abs(ta.r - 0.5) * 0.5, k_u) + hs * 0.022 + (kt.b - 0.5) * 0.008 + (kt.r - 0.5) * 0.006, 0.0);   // R9 P1: Splitt + zwei Kornlagen gegen den 3-cm-Rastertakt (Perlenkette)   // Rissflanke folgt dem Splitt (gezackt statt glatter Linie)
			// Bild-QS R8 P1: harte Rissflanke statt Verlauf über die ganze Breite (wirkte wie Airbrush). Halbbreite hw, Kantenglättung
			// nur über ein Pixel; unter Pixelgröße bleibt der Riss pixelbreit und wird über die Deckung schwächer.
			// Breite 1,4–3,2 cm (unter ~1,4 cm zerfällt der Riss am 3-cm-Abstandsraster in Punkte); schwankt längs (~2 m Wellen), damit ein gegateter Riss am Knoten meist schon dünn ausläuft
			float r_var = smoothstep(0.25, 0.7, clamp((n_hi - 0.55) / 0.53, 0.0, 1.0) + hs * 0.2);   // ~1,8-m-Wellen aus vorhandener Abfrage statt wr()
			float hw = (0.007 + (0.004 + 0.005 * alt) * r_var * r_gate) * (0.8 + 0.4 * kt.a), aa = max(0.0015, a_px * 0.75);
			float riss1 = (1.0 - smoothstep(max(hw, aa) - aa, max(hw, aa) + aa, k1m)) * clamp(hw / aa, 0.35, 1.0) * mix(0.45 * alt, 1.0, r_gate);   // Gate je Kante: Riss ganz statt halbseitig
			// Rissverguss wie im Vorbild: auf einem Teil der Kanten 4–7 cm breites Bitumenband, Riss darin nur noch schwach
			float s_w = 0.011 + 0.008 * kt.a;   // Bild-QS R7 P2: Verguss schmal und scharfkantig statt Pinselstrich
			seal = step(0.88, tb.r) * (1.0 - smoothstep(s_w, s_w + max(0.003, a_px), k1m)) * smoothstep(0.3, 0.6, wear) * nah_d;
			riss1 *= 1.0 - 0.75 * seal;
			// Netzrisse (Krokodilhaut) nur in seltenen 2–4-m-Flecken, verzerrte Zellen ~20–30 cm, Linien teils unterbrochen
			float netz_f = smoothstep(0.86 - 0.12 * alt, 0.9 - 0.12 * alt, clamp((n_mid - 0.55) / 0.53, 0.0, 1.0) * 0.55 + clamp((n_lo - 0.55) / 0.53, 0.0, 1.0) * 0.45 + (kt.a - 0.5) * 0.12) * smoothstep(0.5, 0.8, wear) * (1.0 - smoothstep(0.01, 0.03, a_px));   // Flecken aus vorhandenen Abfragen statt zwei wr()
			float riss2 = 0.0;
			if (netz_f > 0.001) {
				float k2, h2, d2x; vec2 r2x;
				asph_zellen(p * vec2(5.0, 3.2) + vec2(wr(p * 2.1), wr(p * 2.1 + vec2(4.0, 1.0))) * 1.3 + vec2(wr(p * 0.7 + vec2(9.0, 2.0)), wr(p * 0.7 + vec2(1.0, 6.0))) * 2.0, k2, h2, d2x, r2x);   // stärker verzerrt: kein Zellnetz
				riss2 = 0.6 * (1.0 - smoothstep(0.0, 0.025, k2 + hs * 0.04)) * netz_f * smoothstep(0.38, 0.5, wr(p * 1.1 + vec2(8.0, 8.0)) + hs * 0.35 + (kt.a - 0.5) * 0.3);   // Linien abschnittsweise (R7 P2: fern zu gleichmäßig)
			}
			crack = max(riss1, riss2 * 0.8) * smoothstep(0.08, 0.3, wear) * r_riss;
			crack_tief = riss1 >= riss2 * 0.8 ? 1.0 - clamp(k1m / max(hw, 0.002), 0.0, 1.0) : 0.8;
			// Zellen ~3 m: seltene Zellen = Flickstelle (gerade Kante, Bitumenfuge), Zellpunkt = Schlagloch (nur alte Straßen)
			float h4 = tb.g;
			pot_rich = tb.ba * 2.0 - 1.0;
			float f_sd = ta.g - 0.5 + (kt.b - 0.5) * 0.01 + hs * 0.008;   // gefräste Kante, nur Splitt-Ausbruch (Bild-QS R11 P1)   // m, > 0 in der Flickstelle (feste Zellen ≈ 9 %)
			float f_on = smoothstep(0.15, 0.4, wear);
			flick = smoothstep(-a_px * 0.5, a_px * 0.5, f_sd) * f_on;
			flick_fuge = (1.0 - smoothstep(0.0, max(0.012, a_px * 1.2), abs(f_sd))) * f_on * nah_d;
			float pr_r = (0.05 + 0.17 * fract(h4 * 7.3) * fract(h4 * 3.1 + 0.4)) * step(0.82 - 0.25 * alt, h4) * smoothstep(0.3, 0.6, wear) * (1.0 - flick);
			if (asph_loch_aktiv && pr_r > 0.0) {
				// ausgefranster Rand: Radius schwankt mit Rauschen in Weltkoordinaten (keine Teller-Ellipsen, Bild-QS #77)
				float pr_eff = pr_r * (0.6 + 0.8 * kt.a) * 3.05;   // Zelleinheiten → m (21 Zellen je 64 m)
				pd = ta.a / max(pr_eff, 1e-4) + hs * 0.16 + (kt.b - 0.5) * 0.11 + (kt.r - 0.5) * 0.05;   // Bruchkante in Brocken (Splitt 3 cm) statt Fransen-Zungen (Lord 9.12. 17:48)
				pot_wall = smoothstep(0.78, 0.9, pd) * (1.0 - smoothstep(0.985, 1.0, pd));   // Bruchfläche der Deckschicht (~4–6 cm)
				pothole = (1.0 - smoothstep(1.0 - max(0.04, a_px * 4.0), 1.0, pd)) * nah_d;   // harte Bruchkante (R7 P2: Hof weich)
				pot_rim = smoothstep(0.99, 1.0, pd) * (1.0 - smoothstep(1.02, 1.07, pd)) * nah_d;
			}
		}
		float edge_grass = smoothstep(1.0 - wear * 0.9, 1.05 - wear * 0.9, 1.0 - COLOR.g + (n_hi - 0.5) * 0.3) * smoothstep(0.3, 0.7, wear);
		// Grundton: ausgeblichen mit Alter, großflächig fleckig; Korn ~5–15 mm, nur nah, schwach (wirkte sonst wie Schotter)
		float fleck = clamp((n_mid * 0.6 + n_hi * 0.4 - 0.55) / 0.53, 0.0, 1.0);   // vorhandene Detailabfragen statt zwei Wertrauschen
		// Ober-QS #77 R4 P1-1/P1-2 (7-Days-Vergleich): dunkles, warmes Anthrazit; Ausbleichen nur in großen Verschleißwolken
		// (n_lo ~77 m, n_mid ~11 m) statt gleichmäßig, Korn fein und nur nah, Ölflecken (1–2 m, dunkel, glatter)
		float wolke = smoothstep(0.25, 0.85, clamp((n_lo * 0.55 + n_mid * 0.45 - 0.55) / 0.53, 0.0, 1.0));
		float bleich = alt * (0.15 + 0.85 * wolke) * (0.8 + 0.2 * fleck);
		float oel = smoothstep(0.8, 0.92, clamp((n_hi - 0.55) / 0.53, 0.0, 1.0)) * smoothstep(0.45, 0.7, clamp((n_mid - 0.55) / 0.53, 0.0, 1.0)) * (1.0 - flick);
		float korn = (kt.r - 0.5) * (1.0 - smoothstep(0.004, 0.012, a_px)) + (kt.g - 0.5) * 0.5 * (1.0 - smoothstep(0.01, 0.03, a_px));
		float splitt = smoothstep(0.88, 0.93, kt.b) * (1.0 - smoothstep(0.004, 0.012, a_px)) * (0.2 + 0.8 * alt);
		vec3 worn;
		vec3 a_n = vec3(0.0);   // Scan-Normal (x, z) + Höhe
		float a_rau = 0.0;
		if (asph_scan_aktiv) {
			// Scan statt Rauschkorn: Splitt, Poren und Bindemittel wie im Vorbild. Zwei Abtastungen derselben Lage, 37° gedreht und
			// versetzt, über die 11-m-Wolke gemischt: keine sichtbare 2,2-m-Kachel. Alt-Lage nur in Verschleißwolken (eigene Abfrage).
			worn = s0.rgb * (asphalt / vec3(0.050, 0.046, 0.041)) * 1.15;
			a_rau = s0.a; a_n = vec3(n0.rg * 2.0 - 1.0, n0.b);
			// Bleich-Lage ohne eigene Abfrage (10.12.): Korn der Grundlage, Ton der ausgeblichenen Lage
			vec3 s1 = s0.rgb * (asph_fern_1 / max(asph_fern_0, vec3(1e-3)));
			worn = mix(worn, s1 * 0.85, 0.6 * smoothstep(0.0, 0.9, bleich));
			if (flick > 0.001) {
				vec4 s2 = textureGrad(asph_scan_alb, vec3(su, 2.0), gx, gy);
				vec3 s2n = s2.rgb * (dot(worn, vec3(0.333)) / max(dot(s2.rgb, vec3(0.333)), 1e-3)) * 0.84;   // Flick nur etwas dunkler als die Umgebung (Ober-QS R11: große dunkle Flächen)
				worn = mix(worn, s2n * (0.92 + 0.16 * fleck), flick);
				a_rau = mix(a_rau, s2.a, flick);
			}
		} else {
			worn = asphalt * mix(1.0, 1.75, bleich);
			worn *= 1.0 + 0.22 * korn;
			worn = mix(worn, vec3(0.11, 0.105, 0.10), splitt * 0.2);
			worn = mix(worn, asphalt * (0.9 + 0.2 * fleck), flick);
		}
		worn = mix(worn, vec3(0.016, 0.015, 0.014), oel * 0.75);
		worn = mix(worn, worn * 0.55, flick_fuge * 0.8);   // Fuge schmal, Bitumen statt Schwarz
		if (asph_scan_aktiv) {
			worn = mix(worn, s0.rgb * 0.55 * (asphalt / vec3(0.050, 0.046, 0.041)), seal * (1.0 - flick));   // Verguss: dunkles Bitumen mit Scankorn
			worn *= 1.0 - 0.2 * (1.0 - smoothstep(0.004, 0.009 + 0.006 * kt.r, k1m - 0.008 * alt)) * smoothstep(0.08, 0.3, wear) * nah_d * (1.0 - seal);   // schmale ausgebrochene Schulter, bröselig
		}
		worn = mix(worn, mix(vec3(0.022, 0.02, 0.018) * (0.7 + 0.6 * kt.r), vec3(0.005), smoothstep(0.5, 0.85, crack_tief)), crack);   // R11 P2: äußere Hälfte graue Flanke, nur der Kern schwarz   // Tiefe: Flanke grau-bröselig, Mitte schwarz (R9 P2)
		worn = mix(worn, grass * 0.22, crack * smoothstep(0.6, 0.95, wear) * smoothstep(0.62, 0.8, kt.g) * smoothstep(0.4, 0.7, kt.r) * 0.6);   // Moos nur fleckig im Riss (R5: grüner Schlauch); Halme kommen aus GrassField
		worn = mix(worn, worn * 1.1, pot_rim * smoothstep(0.6, 0.85, kt.b));    // lose Brocken am Rand, heller statt dunkler Hof (Lord 17:48: Übergang)
		// Schlaglochgrund (Bild-QS R4 P1-4: nach dem Backen glatte braune Teller): Korn ungedämpft, grober Splitt, nasse Senke dunkler
		float pk = kt.r * 0.6 + kt.g * 0.4;
		if (pothole > 0.001) {   // Code-QS R13: nur Schlaglochpixel (~3 % der Fahrbahn) rechnen den Block
			float p_spl = smoothstep(0.66, 0.9, kt.b) * (0.6 + 0.4 * kt.r);
			vec3 p_grund = mix(dirt * 0.4, vec3(0.04, 0.037, 0.034), 0.65) * (0.8 + 0.4 * pk);   // Tragschicht grau-braun, wenig Wertrauschen (wirkte blockig)
			p_grund = mix(p_grund, vec3(0.075, 0.07, 0.065) * (0.7 + 0.6 * kt.g), p_spl * 0.45);   // Splitt gedeckt (R5: helle Flecken wirkten wie Tarnmuster)
			if (asph_scan_aktiv) p_grund = mix(s0.rgb * vec3(0.95, 0.92, 0.88) * 0.66, dirt * 0.35, 0.12) * (0.7 + 0.7 * n0.b);   // Grund = freigelegter Splitt des Scans (Korn statt Brei)   // Splitt des Scans im Grund
			p_grund *= mix(0.5, 0.72, smoothstep(0.2, 0.8, pd));                  // Grund deutlich dunkler als die Fahrbahn (Bild-QS R11: nur −24 %)
			// R13 (Bild-QS R12 P1: Ölfleck/Vignette): Rand nach Blickrichtung. Hinten (p_sicht 1) helle Bruchfläche mit Korn, vorn
			// Schlagschatten der Lippe auf dem Grund; Grund mit Scan-Splitt (Brocken aus Wertrauschen wirkten wie Tarnmuster).
			float p_sicht = smoothstep(-0.15, 0.45, dot(-pot_rich, normalize(CAMERA_POSITION_WORLD.xz - wpos.xz + vec2(1e-4))));   // 1 = Wand gegenüber der Kamera sichtbar
			if (asph_scan_aktiv) p_grund *= 0.55 + 0.9 * n0.b * n0.b * 1.6;   // Grund rau: Splitt des Scans mit Höhenkontrast (Bild-QS R12: glatt, Std 4,6)
			vec3 p_bruch = (asph_scan_aktiv ? s0.rgb * 1.6 : worn * 1.6) * (0.65 + 0.7 * kt.b) * mix(0.7, 1.05, smoothstep(0.8, 0.97, pd));   // Bruchfläche: Asphalt im Querschnitt, oben frisch
			// R15 (Bild-QS R14 P1): Splitt grau-braun wie der Zuschlag, zwei Größen, unregelmäßig, an Vorderwand und Rand gehäuft;
			// Brocken = unregelmäßige Voronoi-Polygone (keine Quadrate), dunkel wie die Deckschicht, Schatten statt heller Umrisse.
			// Lippen- und Kontaktschatten kommen NACH Splitt/Brocken (R14: Körner überdeckten den Schatten, Loch las sich als Fleck).
			float st_vis = 1.0 - smoothstep(0.004, 0.012, a_px);
			// Schatten zuerst als Faktoren (R15: Lochwirkung); Grund und Brocken voll, Splitt am Rand nur halb (Häufung bleibt lesbar)
			float sh_k = 1.0 - 0.45 * p_sicht * smoothstep(0.6, 0.74, pd) * (1.0 - smoothstep(0.74, 0.8, pd));   // Kontaktschatten Fuß hintere Wand
			float sh_l = 1.0 - 0.7 * (1.0 - p_sicht) * smoothstep(0.45, 0.7, pd + 0.12 * (kt.a - 0.5));         // Schlagschatten der vorderen Lippe
			p_grund *= sh_k * sh_l;
			if (st_vis > 0.0) {
				vec4 bz = pot_zelle(p * 8.0);   // x F1, y F2−F1 (Kante), z Hash, w Richtung Zellpunkt→Pixel · Licht
				float b_w = mix(0.08, 0.38, 1.0 - p_sicht) * smoothstep(0.4, 0.82, pd) * smoothstep(0.97, 0.88, pd);
				float b_on = step(1.0 - b_w, bz.z);
				float b_in = smoothstep(0.05, 0.09, bz.y) * b_on;
				p_grund *= 1.0 - 0.7 * b_on * (1.0 - smoothstep(0.0, 0.07, bz.y)) * step(bz.w, 0.2);   // Schlagschatten an der lichtabgewandten Fuge (Kantenhöhe)
				vec3 b_c = (asph_scan_aktiv ? s0.rgb : worn) * (0.55 + 0.2 * fract(bz.z * 7.7)) * sh_k * sh_l;
				float b_fl = 1.0 - smoothstep(0.09, 0.17, bz.y);                                  // Bruchflanke 1–2 cm
				b_c *= mix(1.0, mix(0.45, 1.5, smoothstep(-0.3, 0.5, bz.w)), b_fl);               // Flanke zum Licht hell, abgewandt dunkel (Dicke)
				p_grund = mix(p_grund, b_c, b_in);
				// R16 (Bild-QS R15 P1): Kornformen und Drehungen je Korn, Lichtseite nach der Kornnormalen, Häufung vorn/Rand heller als der Lippenschatten
				float haeuf = 0.08 + 0.75 * (1.0 - p_sicht) * smoothstep(0.5, 0.88, pd) + 0.45 * smoothstep(0.68, 0.9, pd);
				vec3 zuschlag = (asph_scan_aktiv ? s0.rgb * 1.25 : worn * 1.1) * vec3(1.04, 1.0, 0.93);
				for (int k = 0; k < 2; k++) {
					vec4 sk = pot_steine(p * (k == 0 ? 30.0 : 62.0) + float(k) * 17.3);
					float wk = fract(sk.w * 31.7) * 6.283, el = 0.55 + 0.45 * fract(sk.w * 19.1);
					vec2 rr = mat2(vec2(cos(wk), sin(wk)), vec2(-sin(wk), cos(wk))) * sk.xy; rr.x /= el;      // gedreht, gestreckt
					float ang = atan(rr.y, rr.x), dd = length(rr);
					float st_r = (0.14 + 0.2 * fract(sk.w * 7.1)) * (1.0 + 0.25 * sin(ang * 3.0 + sk.w * 40.0) + 0.12 * sin(ang * 5.0 + sk.w * 23.0));
					float da = step(1.0 - clamp(haeuf, 0.0, 0.95) * (k == 0 ? 0.8 : 1.0), fract(sk.w * 11.3)) * st_vis * smoothstep(0.95, 0.82, pd);
					float stein = (1.0 - smoothstep(st_r - 0.05, st_r, dd)) * da;
					vec2 l_k = normalize(vec2(0.6, 0.8) + (pot_h2(vec2(sk.w * 91.0, 3.0)) - 0.5) * 1.4);   // Kornnormale streut die Lichtseite
					float nl = clamp(dot(sk.xy, l_k) / max(st_r * el, 1e-3), -1.0, 1.0);
					p_grund *= 1.0 - 0.45 * (1.0 - smoothstep(st_r, st_r + 0.14, dd)) * smoothstep(-0.1, 0.3, -nl) * da;   // Schlagschatten lichtabgewandt
					vec3 st_c = zuschlag * (0.55 + 0.55 * fract(sk.w * 3.7)) * (0.85 + 0.4 * nl) * mix(sh_k * sh_l, 1.0, 0.55);
					p_grund = mix(p_grund, st_c, stein);
				}
			}
			p_grund = mix(p_grund, p_bruch, pot_wall * p_sicht);
			worn = mix(worn, p_grund, pothole);
		}
		road_rau = -0.08 * seal + 0.12 * crack + (asph_scan_aktiv ? (a_rau - 0.86) * 0.8 : korn * 0.06 - 0.06 * flick) - 0.25 * oel + pothole * (0.1 * pk);
		// Relief in Weltkoordinaten: Mulde neigt zum Zellpunkt hin, Rand als Kante; Korn als Mikrorelief
		road_bump = vec3(-pot_rich.x, 0.0, -pot_rich.y) * (0.35 * pothole * smoothstep(0.2, 0.75, pd) + 0.3 * pot_wall - 0.25 * pot_rim);   // Mulde neigt nach innen, Bruchkante nach außen
		road_bump += vec3(a_n.x, 0.0, a_n.y) * 0.8 * (1.0 - pothole) * (1.0 - smoothstep(0.02, 0.08, a_px));   // Splitt im Licht (Scan-Normal)
		// Fahrbahnrand (Bild-QS R7 P2: Weichzeichner-Saum an linealgerader Kante): Asphaltkante folgt Splitt und Rauschen und ist
		// fast hart, davor ein Bankett aus Sand/Schotter (~0,5 m), dann Gelände
		float kante = COLOR.g + hs * 0.1 + (kt.a - 0.5) * 0.12 + (n_hi - 0.8) * 0.25 + (kt.b - 0.5) * 0.08;   // + Bröckel (R8 P2)
		float r_core = smoothstep(0.5, 0.5 + max(0.02, a_px * 0.6), kante);
		float bank = smoothstep(0.2, 0.3, kante + (clamp((n_mid - 0.55) / 0.53, 0.0, 1.0) - 0.5) * 0.25) * (1.0 - r_core) * smoothstep(0.05, 0.3, wear + 0.2);
		vec3 bankett = mix(dirt * 1.1, vec3(0.15, 0.14, 0.12), 0.35 + 0.4 * clamp((n_mid - 0.55) / 0.53, 0.0, 1.0)) * (0.6 + 0.6 * kt.r) * 0.88 * (1.0 - 0.35 * smoothstep(0.86, 0.94, kt.b));
		c = mix(c, bankett, bank * 0.85 * (1.0 - 0.6 * edge_grass));
		road_m = r_core * (1.0 - edge_grass);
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
	ROUGHNESS = mix(mix(s_rough, 0.82 + 0.08 * wear + road_rau, road_m), mix(0.78, 0.42, road_m), wet);
	ROUGHNESS = mix(mix(ROUGHNESS, 0.3, pf_rand), 0.02, puddle);
	// Pflanzendecke glänzt kaum (sonst weißer Schleier im Streiflicht), Asphalt/Fels/Nässe wie bisher
	SPECULAR = mix(0.2, 0.35, max(road_m, max(rock_m, snow_m))) + 0.15 * wet * (0.3 + 0.7 * max(road_m, puddle));
	SPECULAR = mix(SPECULAR, 0.25, puddle);   // Wasser F0 = 0,02
	if (scans_aktiv) {
		// Gelände hat keine Tangenten: Scan-Normal in Weltkoordinaten aufsetzen (u = +x, v = +z)
		float nd = (1.0 - krone) * mix(1.0, 0.0, puddle) * (1.0 - snow_m * 0.8) * (1.0 - road_m) * (1.0 - rock_m * (1.0 - 0.7 * bb.g));
		vec3 wn = normalize(wnrm + vec3(s_n.x, 0.0, s_n.y) * nd + road_bump * road_m);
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
