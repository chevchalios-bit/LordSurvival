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
// Biomgrenzen-Verzahnung in m, gleiche Formel wie GrassField.BiomVersatz
vec2 biom_versatz(vec2 p) {
	return vec2(wr(p * 0.035 + vec2(3.1, 0.0)) - 0.5, wr(p * 0.035 + vec2(40.3, 17.0)) - 0.5) * 30.0
	     + vec2(wr(p * 0.11 + vec2(0.0, 7.7)) - 0.5, wr(p * 0.11 + vec2(23.0, 51.0)) - 0.5) * 9.0;
}

// Eine Lage mit Kachelbruch: zweite Abtastung gedreht und versetzt, Überblendung per Rauschen mit Kontrasterhalt.
// Ergebnis: Farbe (rgb) + Rauheit (a), Normal xy + Höhe + AO.
// Hex-Tiling (Lord 9.12.: keine sichtbare Kachelwiederholung im Weltboden): drei Abtastungen je Lage aus einem
// Sechseckraster, jede Zelle mit eigener Drehung und Verschiebung, Mischung nach Schwerpunktgewicht und Höhe.
// Ableitungen kommen von außen (textureGrad), sonst Mip-Nähte an den Zellgrenzen.
void hex_zellen(vec2 st, out vec2 v1, out vec2 v2, out vec2 v3, out vec3 w) {
	vec2 sk = mat2(vec2(1.0, -0.57735027), vec2(0.0, 1.15470054)) * st;
	vec2 b = floor(sk);
	vec3 t = vec3(fract(sk), 0.0); t.z = 1.0 - t.x - t.y;
	float s = step(0.0, -t.z), s2 = 2.0 * s - 1.0;
	w = vec3(-t.z * s2, s - t.y * s2, s - t.x * s2);
	v1 = b + vec2(s, s); v2 = b + vec2(s, 1.0 - s); v3 = b + vec2(1.0 - s, s);
}
mat2 hex_dreh(vec2 v) { float a = wr_hash(v + vec2(71.0, 3.0)) * 6.2831853; float c = cos(a), sn = sin(a); return mat2(vec2(c, sn), vec2(-sn, c)); }

// Variantenwahl je Hex-Zelle (Gitterkoordinate v ≈ 2,2 m): Wolke ~20 m plus Streuung je Zelle, eigene Lage je i
float boden_var(vec2 v, int i) { return wr(v * 0.11 + vec2(float(i) * 7.3, float(i) * 3.1)) + (wr_hash(v + vec2(float(i) * 11.0, 5.0)) - 0.5) * 0.35; }
void lage(int i, vec2 p, vec2 gx, vec2 gy, float fern, out vec4 alb, out vec4 nrm) {
	float L = float(i);
	vec2 u = p / scan_meter, ux = gx / scan_meter, uy = gy / scan_meter;
	vec2 v1, v2, v3; vec3 w;
	hex_zellen(p / (scan_meter * 0.9) + vec2(float(i) * 0.37, float(i) * 0.61), v1, v2, v3, w);
	mat2 R1 = hex_dreh(v1), R2 = hex_dreh(v2), R3h = hex_dreh(v3);
	vec2 o1 = vec2(wr_hash(v1), wr_hash(v1 + vec2(9.0, 2.0))), o2 = vec2(wr_hash(v2), wr_hash(v2 + vec2(9.0, 2.0))), o3 = vec2(wr_hash(v3), wr_hash(v3 + vec2(9.0, 2.0)));
	vec2 t1 = R1 * u + o1, t2 = R2 * u + o2, t3 = R3h * u + o3;
	// Varianten (Lord 9.12. 11:44: viele Texturen, sauber ineinander): jede Hex-Zelle nimmt die Grundlage L oder ihre Variante
	// L + 8 (anderer CC0-Scan, Farbmittel angeglichen). Wahl nach 15–25-m-Wolken mit Zellstreuung am Rand, Übergang über die
	// höhengewichtete Hex-Mischung: verzahnt statt Linie, ohne zusätzliche Abfrage.
	vec3 Lv = vec3(L) + 8.0 * step(vec3(0.5), vec3(boden_var(v1, i), boden_var(v2, i), boden_var(v3, i)));
	vec4 a1 = textureGrad(boden_alb, vec3(t1, Lv.x), R1 * ux, R1 * uy), n1 = textureGrad(boden_nrm, vec3(t1, Lv.x), R1 * ux, R1 * uy);
	vec4 a2 = textureGrad(boden_alb, vec3(t2, Lv.y), R2 * ux, R2 * uy), n2 = textureGrad(boden_nrm, vec3(t2, Lv.y), R2 * ux, R2 * uy);
	vec4 a3 = textureGrad(boden_alb, vec3(t3, Lv.z), R3h * ux, R3h * uy), n3 = textureGrad(boden_nrm, vec3(t3, Lv.z), R3h * ux, R3h * uy);
	// Gewicht: Schwerpunkt hoch 6 × Höhe (Steine/Halme liegen oben), die Fuge folgt der Struktur statt einer Linie
	vec3 ww = pow(w, vec3(6.0)) * (vec3(n1.b, n2.b, n3.b) * 1.5 + 0.25);
	ww /= max(dot(ww, vec3(1.0)), 1e-5);
	vec4 mean = textureLod(boden_alb, vec3(u, L), 12.0);
	float k = min(inversesqrt(max(dot(ww, ww), 1e-4)), 1.6);
	alb = mean + (a1 * ww.x + a2 * ww.y + a3 * ww.z - mean) * mix(1.0, k, 0.6);   // Kontrast der Mischzone teilweise wiederherstellen
	// Ferne: Kachelkontrast zum Mittel hin abbauen, großräumige Struktur kommt aus Biom- und Helligkeitswolken
	alb = mean + (alb - mean) * (1.0 - 0.5 * fern);
	// Einzelne helle Steine eines Scans begrenzen (Bild-QS R2/R3)
	alb.rgb = min(alb.rgb, mean.rgb * ((i == 5 || i == 7) ? 1.15 : 1.5));
	alb.rgb = max(alb.rgb, vec3(0.0)) * lage_ton[i];
	// Normale jeder Abtastung zurückdrehen
	vec2 d1 = transpose(R1) * (n1.rg * 2.0 - 1.0), d2 = transpose(R2) * (n2.rg * 2.0 - 1.0), d3 = transpose(R3h) * (n3.rg * 2.0 - 1.0);
	nrm = vec4(d1 * ww.x + d2 * ww.y + d3 * ww.z, dot(vec3(n1.b, n2.b, n3.b), ww), dot(vec3(n1.a, n2.a, n3.a), ww));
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

void fragment() {
	vec2 ggx = dFdx(wpos.xz), ggy = dFdy(wpos.xz);   // für textureGrad im Hex-Tiling (lage wird in Zweigen gerufen)
	float n_lo = texture(detail, wpos.xz * 0.013).r;
	float n_mid = texture(detail, wpos.xz * 0.09 + vec2(0.31, 0.77)).r;
	float n_hi = texture(detail, wpos.xz * 0.55).r;
	float slope = 1.0 - clamp(wnrm.y, 0.0, 1.0);

	// Die Rauschtextur liegt bei 0,55–1,08 (nicht 0–1): erst auf 0–1 bringen. Vorher stand überall das trockene Gras_b,
	// der Boden wirkte sandgelb (QS W5, Lords Regel Vorschau = Spiel).
	float g_lo = clamp((n_lo - 0.55) / 0.53, 0.0, 1.0), g_mid = clamp((n_mid - 0.55) / 0.53, 0.0, 1.0), g_hi = clamp((wr(vec2(0.8 * wpos.x - 0.6 * wpos.z, 0.6 * wpos.x + 0.8 * wpos.z) * 0.55 + vec2(3.0, 8.0)) * 0.65 + wr(mat2(vec2(0.966, 0.259), vec2(-0.259, 0.966)) * wpos.xz * 1.7 + vec2(41.0, 5.0)) * 0.35 - 0.5) * 2.2 + 0.5, 0.0, 1.0);   // vorher Rauschtextur ×0,55: Periode 1,8 m = Punktraster von oben
	vec3 grass_a = vec3(0.038, 0.068, 0.020);   // sattes Wiesengrün (Boden zwischen den Büscheln ist dichte Grasnarbe)
	vec3 grass_b = vec3(0.075, 0.095, 0.035);   // trockener, gelblicher
	vec3 grass = mix(grass_a, grass_b, smoothstep(0.45, 0.85, g_lo) * 0.7) * (0.8 + 0.4 * g_hi);
	// Fleckenmaske ohne Periode (R40: Leopardenmuster/Streuraster von oben, das Rauschbild wiederholt sich bei 0,09 alle 11 m):
	// zwei gedrehte Abtastungen mit unverwandten Maßstäben gemittelt, dazu großräumige Bündelung
	vec2 pr = mat2(vec2(0.825, 0.565), vec2(-0.565, 0.825)) * wpos.xz;
	vec2 pr2 = mat2(vec2(0.342, 0.940), vec2(-0.940, 0.342)) * wpos.xz;   // 70°
	// Wertrauschen hat ein Gitter; steil gestellt (×2,4) zeichnete die 1,6-m-Lage ein Schachbrett ins Laub (Lord 9.12.: Kachelwiederholung).
	// Deshalb zwei gedrehte Abtastungen mit verschiedenem Maßstab statt einer achsparallelen.
	float fl = wr(pr * 0.17 + vec2(5.0, 9.0)) * 0.6 + (wr(pr2 * 0.61 + vec2(9.0, 2.0)) + wr(pr * 0.47 + vec2(3.0, 14.0))) * 0.14 + wr(pr2 * 2.3) * 0.12;   // Flecken 2–6 m, organisch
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
		lage(i1, wpos.xz, ggx, ggy, fern_k, a1, n1);
		float f = w[i2] / max(w[i1] + w[i2], 1e-4);
		vec4 a = a1, n = n1;
		if (f > 0.02) {
			lage(i2, wpos.xz + vec2(13.7, 5.3), ggx, ggy, fern_k, a2, n2);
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
		vec3 a_makro = mix(c * scan_det, a.rgb, 0.4 * det_k);
		c = mix(c, a_makro, scan_m);
		s_rough = mix(s_rough, a.a, scan_m);
		// Ferne: Scan-Normale und -AO abschwächen; einzelne steile Kiesel im Normalbild glänzten von oben als Raster je Kachel
		s_n = vec3(n.rg * scan_m * (1.0 - 0.75 * fern_k), 1.0);
		s_ao = mix(1.0, n.a, scan_m * (1.0 - 0.6 * fern_k));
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
