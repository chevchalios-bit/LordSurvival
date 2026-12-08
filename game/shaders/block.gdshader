// Blockmaterialien (Master 04a/04d, Plan T2): Megascans-Fotoscans auf Blöcken, ohne Naht und ohne Kachelmuster.
// - Projektion aus Weltkoordinaten (triplanar): die Textur läuft über Blockkanten hinweg, echte Größe aus material.json.
//   Blockflächen sind meist achsparallel, dann wird nur eine Projektion gelesen (schnell); Schrägen mischen zwei oder drei.
// - muster = 0 (gewachsen: Beton, Putz, Erde): stochastisches Kacheln auf Dreiecksgitter, Zufallsversatz je Zelle,
//   weiche Übergänge, Kontrast danach wieder hergestellt (sonst wirkt die Mischung flau).
// - muster = 1 (gebaut: Ziegel, Bretter, Blech): harte Wechsel genau an den Kachelkanten (dort ist der Scan nahtlos),
//   je Kachel gespiegelt (an der Kante sind beide Seiten gleich, also keine Naht), Ton weich über mehrere Kacheln verschoben. Kein Überblenden, also keine Geisterbilder in Fugen.
// - Muster mit Fugen im 1-m-Raster (Kachel = Block, Fugen auf den Blockkanten): Weltkoordinaten ganzzahlig,
//   so passen Fugen an allen Seiten und zum Nachbarblock; Spiegeln je Block ändert nur das Innere.
// - Großräumige Farbvariation, Schmutz am Fuß von Wänden, Nässe aus dem Wetter, Schaden über die Eckfarbe.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 uv_je_meter = vec2(0.5, 0.5);
uniform int muster = 0;
uniform bool spiegeln_u = true;            // Blech/Stahl: aus, sonst kippt das Wellenprofil sichtbar
uniform bool spiegeln_v = false;
uniform float raster_schritt_v = 0.0;      // > 0: je Block um ganze Schritte (z. B. 0,25 = ein Brett) verschieben
uniform int versatz_achse = 0;
uniform float stoss_fuge = 0.0;           // > 0: Stoßfuge (dunkle Linie) an Kachelkanten entlang u, wo der Inhalt wechselt (Bretter), Breite in Kacheln
uniform float spalten_je_kachel = 0.0;     // > 0: senkrechte Bretter, je Brettspalte eigener Versatz längs und anderes Brett (Fugen bleiben auf dem Raster)
uniform float platten_je_kachel = 0.0;     // > 0: je Platte eigener Ton (Fertigteile), Platten je Kachel
uniform float platten_ton = 0.0;             // muster 1: 1 = jede Kachelreihe zufällig entlang u verschieben (waagerechte Rippen), 2 = jede Spalte entlang v (senkrechte Rippen)
// Eigene Oberseite (z. B. Mauerkrone auf Ziegeln): Deckflächen nutzen einen zweiten Scan
uniform bool eigene_oberseite = false;
uniform sampler2D albedo_oben : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_oben : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm_oben : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec2 uv_oben_je_meter = vec2(0.5);           // Ziegel/Bretter: nur waagerecht spiegeln, sonst steht der Schmutz oben
uniform float zellgroesse = 0.9;           // Zellen des Zufallsgitters in Kacheln (muster 0)
uniform vec3 farbe = vec3(1.0);            // linearer Faktor (keine Farbumrechnung)
uniform float ton_streuung = 0.07;         // weicher Helligkeitsverlauf über mehrere Kacheln (muster 1), ohne Stufen an Kachelkanten
uniform float makro_staerke = 0.10;
uniform float flecken = 0.18;
uniform float scan_flecken_weg = 0.0;      // 0..1: Flecken des Scans entfernen (Blech: Rost wiederholt sich sonst je Meter)              // Schmutz-/Fleckenebene in Weltkoordinaten, nicht am Raster: bricht sichtbare Wiederholung
uniform float schmutz = 0.35;              // Schmutz und Regenläufer an Wänden
uniform float normal_staerke = 1.0;
uniform float metall = 0.0;                // Scans ohne Metallkarte: Metallanteil von Hand (Stahl, Blech)
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform float tapete = 0.0;                // > 0: Tapete auf dem Putz-Scan (Muster je Raum, verblasst, Flecken, abgelöste Bahnen)
uniform float glanz = 1.0;                 // Faktor auf die Rauheit (< 1 = lasiert/lackiert)
uniform float stuelp = 0.0;                // > 0: gestrichene Stülpschalung an Wänden (Brett 0,18 m, Farbe je Haus, abblätternd auf graues Holz)
uniform float schindel = 0.0;              // > 0: Bitumenschindeln (Reihen waagerecht über die Dachneigung, Lappen versetzt, Moos)

#include "res://shaders/schaden.gdshaderinc"

varying vec3 wpos;
varying vec3 wnrm;
varying vec2 bruch;   // UV2 vom Netz: x = 1 frische Bruchfläche (Fracture.cs), y = Tiefe im Krater

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	bruch = UV2;
}

vec2 hash2(vec2 p) {
	p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)));
	return fract(sin(p) * 43758.5453);
}
float vnoise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash2(i).x, hash2(i + vec2(1, 0)).x, f.x), mix(hash2(i + vec2(0, 1)).x, hash2(i + vec2(1, 1)).x, f.x), f.y);
}

vec3 unpack_n(vec4 t) {
	vec2 xy = t.xy * 2.0 - 1.0;
	return vec3(xy * normal_staerke, sqrt(max(1.0 - dot(xy, xy), 0.0)));
}

// Ein Satz aus Albedo, ORM und Tangentennormale an uv (Kacheleinheiten).
void probe(vec2 uv, out vec3 alb, out vec3 orm, out vec3 tn) {
	vec2 dx = dFdx(uv), dy = dFdy(uv);
	if (muster == 1) {
		vec2 cell = floor(uv);
		// Versatz je Kachel entlang der Rippen (Blech/Stahl): das Profil bleibt durchgehend, Rost und Flecken wechseln
		if (versatz_achse == 1) uv.x += hash2(cell + 41.0).x * 7.0;
		else if (versatz_achse == 2) uv.y += hash2(cell + 43.0).x * 7.0;
		// Versatz je Block in ganzen Brettbreiten (Bretter im 1-m-Raster): Fugen bleiben auf den Kanten, Inhalt wechselt
		// Bretter: je Brettreihe (über die ganze Wand, nicht je Block) ein anderes Brett aus dem Scan und ein eigener Versatz
		// entlang der Reihe. Fugen laufen über Blockkanten durch, das 1-m-Muster stapelt sich nicht mehr zum Raster (QS Z.397).
		if (spalten_je_kachel > 0.0) {
			float sc = floor(uv.x * spalten_je_kachel);
			vec2 hs = hash2(vec2(sc, 59.0));
			uv.y += hs.y * 7.0;
			uv.x += floor(hs.x * spalten_je_kachel) / spalten_je_kachel;
			cell = floor(uv);
		}
		if (raster_schritt_v > 0.0) {
			float rr = floor(uv.y / raster_schritt_v);
			vec2 hr = hash2(vec2(rr, 53.0));
			uv.y += floor(hr.y / raster_schritt_v) * raster_schritt_v;
			uv.x += hr.x * 5.0;
			cell = floor(uv);
		}
		vec2 h = hash2(cell + 17.0);
		vec2 f = fract(uv);
		vec2 m = vec2((spiegeln_u && h.x > 0.5) ? -1.0 : 1.0, (spiegeln_v && h.y > 0.5) ? -1.0 : 1.0);
		vec2 u = vec2(m.x < 0.0 ? 1.0 - f.x : f.x, m.y < 0.0 ? 1.0 - f.y : f.y);
		alb = textureGrad(albedo_tex, u, dx * m, dy * m).rgb * (1.0 + (vnoise(uv * 0.6 + 3.0) - 0.5) * 2.0 * ton_streuung);
		if (platten_je_kachel > 0.0) alb *= 1.0 + (hash2(floor(uv * platten_je_kachel) + 71.0).x - 0.5) * 2.0 * platten_ton;
		if (stoss_fuge > 0.0) {
			// Stoßfuge an der Kachelkante (gefiltert): Bretter enden dort, der Nachbar zeigt ein anderes Brett
			float ex = min(f.x, 1.0 - f.x), wx = max(fwidth(uv.x), 1e-5);
			float j = (1.0 - smoothstep(stoss_fuge - wx, stoss_fuge + wx, ex)) * (1.0 - smoothstep(0.004, 0.02, wx));
			alb *= 1.0 - 0.55 * j;
		}
		if (scan_flecken_weg > 0.0) {
			// großflächige Flecken des Scans (wiederholen sich je Kachel) herausrechnen, Feinstruktur bleibt
			vec3 low = textureLod(albedo_tex, u, 5.0).rgb;
			vec3 mean = textureLod(albedo_tex, vec2(0.5), 12.0).rgb;
			alb = mix(alb, alb / max(low, vec3(0.03)) * mean, scan_flecken_weg);
		}
		orm = textureGrad(orm_tex, u, dx * m, dy * m).rgb;
		tn = unpack_n(textureGrad(normal_tex, u, dx * m, dy * m));
		tn.xy *= m;
		return;
	}
	// Dreiecksgitter (stochastisches Kacheln)
	vec2 s = mat2(vec2(1.0, 0.0), vec2(-0.57735027, 1.15470054)) * (uv * 3.4641016 / zellgroesse);
	vec2 base = floor(s);
	vec3 t = vec3(fract(s), 0.0); t.z = 1.0 - t.x - t.y;
	vec2 c1, c2, c3; vec3 w;
	if (t.z > 0.0) { w = vec3(t.z, t.y, t.x); c1 = base; c2 = base + vec2(0, 1); c3 = base + vec2(1, 0); }
	else { w = vec3(-t.z, 1.0 - t.y, 1.0 - t.x); c1 = base + vec2(1, 1); c2 = base + vec2(1, 0); c3 = base + vec2(0, 1); }
	w = w * w * w; w /= (w.x + w.y + w.z);
	vec2 u1 = uv + hash2(c1) * 5.3, u2 = uv + hash2(c2) * 5.3, u3 = uv + hash2(c3) * 5.3;
	vec3 a = w.x * textureGrad(albedo_tex, u1, dx, dy).rgb + w.y * textureGrad(albedo_tex, u2, dx, dy).rgb + w.z * textureGrad(albedo_tex, u3, dx, dy).rgb;
	// Kontrast wiederherstellen: Mittelwert aus der kleinsten Mip-Stufe
	vec3 mean = textureLod(albedo_tex, vec2(0.5), 11.0).rgb;
	alb = clamp(mean + (a - mean) * inversesqrt(dot(w, w)), 0.0, 1.0);
	orm = w.x * textureGrad(orm_tex, u1, dx, dy).rgb + w.y * textureGrad(orm_tex, u2, dx, dy).rgb + w.z * textureGrad(orm_tex, u3, dx, dy).rgb;
	tn = w.x * unpack_n(textureGrad(normal_tex, u1, dx, dy)) + w.y * unpack_n(textureGrad(normal_tex, u2, dx, dy)) + w.z * unpack_n(textureGrad(normal_tex, u3, dx, dy));
}

void fragment() {
	vec3 n = normalize(wnrm);
	// Harte Achswahl nach der stärksten Normalenkomponente (QS A31): Auch schräge Bruchflächen gebrochener Blöcke
	// (Structures.Batter) behalten Raster, Richtung und Maßstab der heilen Fläche, keine Doppelbilder durch Mischung.
	// Kleiner Vorzug oben > x > z, damit 45°-Flächen nicht zwischen zwei Projektionen flackern. Nur eine Abtastung je Pixel.
	vec3 an = abs(n) + vec3(0.001, 0.002, 0.0);
	vec3 bw = (an.x >= an.y && an.x >= an.z) ? vec3(1.0, 0.0, 0.0) : (an.y >= an.z ? vec3(0.0, 1.0, 0.0) : vec3(0.0, 0.0, 1.0));
	vec3 alb = vec3(0.0), orm = vec3(0.0), nw = vec3(0.0);
	vec3 a, o, t;
	// Bildrichtung „oben“ der Scans zeigt an Wänden nach oben (v = -y).
	if (bw.x > 0.5) {
		probe(vec2(wpos.z, -wpos.y) * uv_je_meter, a, o, t);
		alb += a * bw.x; orm += o * bw.x;
		nw += vec3(abs(t.z) * n.x, t.y + n.y, t.x + n.z) * bw.x;
	}
	if (bw.y > 0.5) {
		if (eigene_oberseite && n.y > 0.0) {
			vec2 uo = wpos.xz * uv_oben_je_meter;
			a = texture(albedo_oben, uo).rgb; o = texture(orm_oben, uo).rgb; t = unpack_n(texture(normal_oben, uo));
		} else probe(wpos.xz * uv_je_meter, a, o, t);
		alb += a * bw.y; orm += o * bw.y;
		nw += vec3(t.x + n.x, abs(t.z) * n.y, -t.y + n.z) * bw.y;
	}
	if (bw.z > 0.5) {
		probe(vec2(wpos.x, -wpos.y) * uv_je_meter, a, o, t);
		alb += a * bw.z; orm += o * bw.z;
		nw += vec3(t.x + n.x, t.y + n.y, abs(t.z) * n.z) * bw.z;
	}
	nw = normalize(nw);

	// Großräumige Variation (je Gebäude und Wandabschnitt) und Verwitterung an Wänden
	float mk = vnoise(wpos.xz * 0.06 + wpos.y * 0.02) - 0.5;
	vec3 col = alb * farbe * (1.0 + mk * 2.0 * makro_staerke);
	// Flecken: zwei Rauschlagen mit krummen Maßstäben (0,37 m und 1,7 m), unabhängig vom 1-m-Raster
	vec2 fp = bw.y > 0.5 ? wpos.xz : (bw.x > 0.5 ? vec2(wpos.z, wpos.y) : vec2(wpos.x, wpos.y));
	float fl = smoothstep(0.45, 0.85, vnoise(fp * 0.59 + 11.0) * 0.6 + vnoise(fp * 2.7) * 0.4);
	col = mix(col, col * vec3(0.72, 0.68, 0.62), fl * flecken);
	orm.g = mix(orm.g, min(orm.g + 0.15, 1.0), fl * flecken);
	bool wall = abs(n.y) < 0.6;
	if (tapete > 0.0 && wall) {
		// Tapete (Musterhaus 8.12., Zielbilder Z44/S13–S18): Muster je Raum über eine Zelle 5 m, ein Stück in den Raum
		// hinein abgetastet (beide Seiten einer Zwischenwand dürfen verschieden sein). Bahnen 0,53 m mit Stoß, Rapport versetzt.
		// POI 8.12.: keine Höhenstufe mehr (Geschossfuß liegt nicht bei y = 0, Muster sprang innerhalb einer Wand) und grobe
		// 16-m-Zelle, damit eine Wandfläche fast immer ein Muster hat. Echte Wahl je Raum kommt mit CUSTOM0.g (Belag je Fläche).
		vec2 raum = floor((wpos.xz + n.xz * 0.6 + 7.3) / 16.0);
		vec2 hr = hash2(raum + 91.0);
		int art = int(hr.x * 4.0);
		float u = fp.x, v = fp.y;
		float bahn = floor(u / 0.53);
		float vb = v + hash2(vec2(bahn, 5.0)).x * 0.04;            // Bahnen leicht verschoben geklebt
		vec3 grund_t[4] = vec3[](vec3(0.30, 0.24, 0.15), vec3(0.17, 0.20, 0.15), vec3(0.28, 0.20, 0.16), vec3(0.20, 0.21, 0.24));   // linear, gedeckt (Altbau 60er–80er)
		vec3 druck_t[4] = vec3[](vec3(0.14, 0.10, 0.06), vec3(0.08, 0.11, 0.07), vec3(0.34, 0.26, 0.20), vec3(0.09, 0.10, 0.14));   // Damast nur wenig heller
		vec3 grund = grund_t[art], druck = druck_t[art];
		float m = 0.0;
		float fw = max(length(fwidth(fp)), 1e-4);
		if (art == 0) {
			// Streifen: breit/schmal im Wechsel, feine Linie
			float x = fract(u / 0.09);
			m = smoothstep(0.62 - fw * 11.0, 0.62 + fw * 11.0, x) * 0.7 + (1.0 - smoothstep(0.0, 0.05 + fw * 11.0, abs(x - 0.31))) * 0.5;
		} else if (art == 1) {
			// Rautengitter mit Blütenpunkt (Rapport 0,16 × 0,2 m)
			vec2 q = vec2(u / 0.16, vb / 0.2);
			vec2 g = fract(vec2(q.x + q.y, q.x - q.y)) - 0.5;
			float linie = 1.0 - smoothstep(0.02, 0.05 + fw * 8.0, min(abs(g.x), abs(g.y)) * 0.16);
			vec2 c = fract(q) - 0.5;
			float punkt = 1.0 - smoothstep(0.07, 0.1 + fw * 8.0, length(c * vec2(0.16, 0.2)) * 2.5);
			m = max(linie * 0.6, punkt);
		} else if (art == 2) {
			// Damast (Bild-QS: keine harten Kreis-Icons): weiche, längliche Ornamente nur wenig heller als der Grund (Glanzdruck),
			// je Rapport leicht versetzt und ungleich gedruckt
			// POI 8.12.: kleiner (Rapport 0,13 × 0,18 m statt 0,26 × 0,36)
			vec2 q = vec2(u / 0.13, vb / 0.18);
			q.x += 0.5 * mod(floor(q.y), 2.0);
			vec2 id = floor(q);
			vec2 c = (fract(q) - 0.5 + (hash2(id + 3.0) - 0.5) * 0.03) * vec2(0.26, 0.36);
			float tropfen = length(c * vec2(1.0, 0.55) + vec2(0.0, 0.012 * sign(c.y))) ;
			float orn = 1.0 - smoothstep(0.045, 0.07 + fw, tropfen);
			float ranke = (1.0 - smoothstep(0.003, 0.012 + fw, abs(abs(c.x) - 0.05 - 0.04 * sin(c.y * 30.0)))) * step(abs(c.y), 0.16);
			m = max(orn * 0.55, ranke * 0.4) * (0.75 + 0.5 * vnoise(fp * 9.0));
		} else {
			// Raufaser/uni: nur Körnung
			m = 0.0;
		}
		// in der Ferne Mittelton statt Flimmern
		m = mix(m, 0.18, smoothstep(0.004, 0.012, fw));
		vec3 tp = mix(grund, druck, m * 0.8);
		float korn = vnoise(fp * 220.0) * 0.5 + vnoise(fp * 61.0) * 0.5;
		tp *= 0.92 + 0.12 * korn;
		// Alterung: verblasst/vergilbt, von oben Wasserflecken mit braunem Rand, Bahnstöße dunkel und leicht offen
		float alter = 0.5 + 0.5 * vnoise(fp * 0.4 + 3.0);
		tp = mix(tp, vec3(dot(tp, vec3(0.3, 0.59, 0.11))) * vec3(1.08, 1.0, 0.82), 0.35 * alter);
		// Wasserflecken laufen von der Decke herab (Geschosskante alle 3 m): nur an einzelnen Stellen der Wand, unterschiedlich
		// lang, unterer Rand ausgefranst (Bild-QS: keine freien Kleckse/„Propeller“)
		float oben = smoothstep(0.2, 0.9, fract(v / 3.0));
		float quelle = smoothstep(0.55, 0.75, vnoise(vec2(u * 0.9, floor(v / 3.0) * 3.1) + 17.0));
		float lang = (0.25 + 0.6 * vnoise(vec2(u * 2.2, 4.0))) * quelle;
		float wf = fract(v / 3.0) - (1.0 - lang) + (vnoise(fp * vec2(3.0, 5.0)) - 0.5) * 0.12 + (vnoise(fp * 13.0) - 0.5) * 0.03;
		float fleck = smoothstep(0.0, 0.015, wf) * step(0.01, quelle);
		float fleck_rand = fleck * (1.0 - smoothstep(0.015, 0.045, wf));
		// Wasserflecken braun-gelb (Bild-QS: grau wirkte wie Schattenwurf), Rand als dunklere Ablagerungslinie
		float lum = dot(tp, vec3(0.3, 0.59, 0.11));
		// innen zur Decke hin stärker, unten nur Rand; zweiter, schwächerer Wasserrand weiter oben (Trocknen in Schüben)
		float ring2 = 1.0 - smoothstep(0.004, 0.02, abs(wf - 0.07 - 0.03 * vnoise(fp * 4.0)));
		tp = mix(tp, vec3(lum) * vec3(1.12, 0.93, 0.62) + vec3(0.012, 0.008, 0.0), fleck * (0.25 + 0.4 * smoothstep(0.0, 0.35, wf)));
		tp = mix(tp, vec3(lum) * vec3(0.78, 0.58, 0.34), max(fleck_rand * 0.65, ring2 * fleck * 0.35));
		float st = min(fract(u / 0.53), 1.0 - fract(u / 0.53)) * 0.53;
		float stoss = 1.0 - smoothstep(0.0012, 0.0035 + fw, st);
		tp *= 1.0 - 0.35 * stoss;
		// abgelöste Stellen: an Stößen und unter Wasserflecken, darunter der Putz (Scan), Kante hell (Papierrand)
		float los = vnoise(fp * vec2(4.0, 3.0) + bahn * 3.7) * 0.7 + vnoise(fp * 11.0) * 0.3;   // isotrop: Fetzen statt Längsrisse
		float naht = (1.0 - smoothstep(0.0, 0.05, st)) * step(0.6, hash2(vec2(bahn, floor(v / 0.8))).x);   // nur einzelne Stöße lösen sich
		float ab_w = los * 0.7 + naht * 0.25 + fleck * 0.1 + oben * 0.05;
		float ab = smoothstep(0.74, 0.755, ab_w) * tapete;
		float kante = ab * (1.0 - smoothstep(0.755, 0.775, ab_w));
		col = mix(tp, col * 0.9, ab);
		col = mix(col, tp * 1.25, kante * 0.7);
		orm.g = mix(0.72, orm.g, ab);                                // Papier matt, Putz wie Scan
		nw = normalize(mix(nw, n, 0.8 * (1.0 - ab)));               // Papier glatt, Putzrelief nur in den Fehlstellen
	}
	if (stuelp > 0.0 && wall) {
		// Stülpschalung (POI Musterhaus 8.12., 7-Days-Vorbild ref_02/ref_06, Zielbild Z5/Z38): waagerechte, überlappende Bretter 0,18 m,
		// jedes unten dicker (Fläche leicht nach unten gekippt), Schattenkante unter der Überlappung, Stöße alle 2,4–4,8 m versetzt.
		// Farbe je Haus (16-m-Zelle) verblasst, blättert in Fetzen ab, darunter graues, längs gemasertes Holz.
		float u = fp.x, v = fp.y;
		float hb = 0.18;
		float reihe = floor(v / hb), t = fract(v / hb);
		float fw = max(length(fwidth(fp)), 1e-4);
		vec2 hh = hash2(floor((wpos.xz + n.xz * -0.6 + 7.3) / 16.0) + 37.0);
		vec3 farb_t[4] = vec3[](vec3(0.30, 0.36, 0.30), vec3(0.36, 0.44, 0.50), vec3(0.48, 0.48, 0.45), vec3(0.50, 0.42, 0.26));   // graugrün, blassblau, weiß, ocker (linear, verblasst)
		vec3 lack = farb_t[int(hh.x * 4.0)];
		float stl = 2.4 + 2.4 * hash2(vec2(reihe, 3.0)).x;
		float sx = u + hash2(vec2(reihe, 9.0)).y * stl;
		float brett = floor(sx / stl);
		float st = min(fract(sx / stl), 1.0 - fract(sx / stl)) * stl;
		vec2 hbr = hash2(vec2(brett, reihe) + 13.0);
		// Holz darunter: grau, Maserung längs
		float mas = vnoise(vec2(sx * 1.3, v * 60.0 + hbr.x * 9.0)) * 0.6 + vnoise(vec2(sx * 6.0, v * 140.0)) * 0.4;
		vec3 holz = vec3(0.19, 0.18, 0.16) * (0.65 + 0.7 * mas) * (0.85 + 0.3 * hbr.y);   // silbergrau verwittert
		// Lack: ausgebleicht nach oben/Sonne, je Brett leicht anders, kreidig
		vec3 lk = lack * (0.9 + 0.15 * hbr.x) * (0.92 + 0.1 * vnoise(fp * vec2(0.8, 3.0)));
		lk = mix(lk, vec3(dot(lk, vec3(0.33))) * 1.08, 0.25 * vnoise(fp * 0.5 + 5.0));
		// Abblättern: Fetzen längs der Bretter, an Unterkanten und Stößen mehr; Rand der Fehlstelle hell (aufgestellte Farbe)
		float bl = vnoise(vec2(sx * 1.6, v * 14.0) + hbr * 7.0) * 0.5 + vnoise(fp * vec2(7.0, 30.0)) * 0.3 + vnoise(fp * vec2(25.0, 70.0)) * 0.2;   // Fetzen längs der Bretter
		float rand_n = (1.0 - smoothstep(0.0, 0.25, t)) * 0.12 + (1.0 - smoothstep(0.0, 0.12, st)) * 0.15;
		float flaeche = vnoise(fp * vec2(0.35, 0.6) + hh * 13.0);           // großflächig: manche Wandteile stark verwittert
		float ab_w = bl + rand_n + (flaeche - 0.5) * 0.5;
		float ab = smoothstep(0.72, 0.735, ab_w) * stuelp;
		float kante = ab * (1.0 - smoothstep(0.735, 0.76, ab_w));
		col = mix(lk, holz, ab);
		col = mix(col, lk * 1.15, kante * 0.6);
		// Schattenkante: direkt unter jeder Überlappung (oberes Ende des Bretts) dunkel, Fuge selbst sehr dunkel
		float ueber = smoothstep(0.80, 1.0, t);
		col *= 1.0 - 0.45 * ueber * ueber;
		float fuge = 1.0 - smoothstep(0.0, 0.004 + fw * 1.5, (1.0 - t) * hb);
		col *= 1.0 - 0.6 * fuge;
		col *= 1.0 - 0.5 * (1.0 - smoothstep(0.001, 0.004 + fw, st));
		// Brett unten dicker: Fläche nach unten gekippt, Unterkante stumpf
		vec3 up = vec3(0.0, 1.0, 0.0);
		nw = normalize(n - up * 0.10 + up * 0.6 * (1.0 - smoothstep(0.0, 0.08, t)) * 0.3);
		orm.g = mix(0.62, 0.85, ab);
		orm.r = 1.0 - 0.3 * ueber;                                          // Scan-AO (senkrechte Bretter) nicht durchscheinen lassen
		float ferne = smoothstep(0.006, 0.02, fw);                          // fern: keine Fugenlinien flimmern lassen
		col = mix(col, mix(lk, holz, 0.25) * 0.85, ferne * 0.7);
	}
	if (schindel > 0.0 && n.y > 0.15) {
		// Bitumenschindeln (POI Musterhaus 8.12., ref_02/ref_06, Zielbild Z7 Moosdächer): Reihen waagerecht (gleiche Höhe), Reihenabstand
		// 0,14 m längs der Neigung, Lappen 0,33 m, je Reihe halb versetzt, Schlitze dunkel, untere Lappenkante als Stufe mit Schatten.
		vec2 dn = length(n.xz) > 0.05 ? normalize(n.xz) : vec2(0.0, 1.0);
		float sn = max(length(n.xz), 0.25);
		float lv = wpos.y / sn - dot(wpos.xz, dn) * (length(n.xz) > 0.05 ? 0.0 : 1.0);   // Weg längs der Neigung (flach: z)
		float la = dot(wpos.xz, vec2(-dn.y, dn.x));
		float rh = 0.14;
		float r = floor(lv / rh), t = fract(lv / rh);                       // t = 0 Unterkante der Reihe
		float ux = la / 0.33 + 0.5 * mod(r, 2.0) + hash2(vec2(r, 1.0)).x * 0.15;
		float lp = floor(ux), lu = fract(ux);
		float fw = max(fwidth(lv) + fwidth(la), 1e-4);
		vec2 hl = hash2(vec2(lp, r) + 51.0);
		float korn = vnoise(vec2(la, lv) * 90.0) * 0.6 + vnoise(vec2(la, lv) * 23.0) * 0.4;
		vec3 sch = vec3(0.030, 0.031, 0.032) * (0.8 + 0.45 * hl.x) * (0.85 + 0.3 * korn);
		sch = mix(sch, vec3(0.045, 0.040, 0.034), step(0.85, hl.y));      // einzelne ersetzte/ausgebleichte Lappen
		float schlitz = 1.0 - smoothstep(0.0, 0.006 + fw * 0.33, min(lu, 1.0 - lu) * 0.33) ;
		schlitz *= step(t, 0.55);                                           // Schlitz nur im sichtbaren unteren Teil
		float unter = smoothstep(0.0, 0.05, t) * (1.0 - smoothstep(0.05, 0.25, t));   // Lappenkante fängt Licht
		float oberkante = smoothstep(0.75, 1.0, t);                         // Schatten der nächsten Reihe
		float kante_u = 1.0 - smoothstep(0.0, 0.006 + fw, t * rh);           // Unterkante der Lappen: dunkle Stufe
		sch *= 1.0 - 0.6 * schlitz;
		sch *= 1.0 - 0.5 * oberkante * oberkante;
		sch *= 1.0 + 0.35 * unter;                                          // Kante fängt Licht
		sch *= 1.0 - 0.7 * kante_u;
		// Moos: in Polstern, an Schlitzen und Unterkanten, auf der kühlen Seite mehr; Flechten als helle Punkte
		float ms = vnoise(vec2(la, lv) * 0.9 + 3.0) * 0.55 + vnoise(vec2(la, lv) * 4.0) * 0.3 + vnoise(vec2(la, lv) * 15.0) * 0.15;
		float moos = smoothstep(0.60, 0.78, ms + schlitz * 0.12 + (1.0 - t) * 0.06 - dn.y * 0.05) * schindel;
		vec3 mfarbe = mix(vec3(0.030, 0.042, 0.012), vec3(0.070, 0.072, 0.030), vnoise(vec2(la, lv) * 7.0));   // gedeckt, nicht neon
		float flechte = step(0.93, vnoise(vec2(la, lv) * 38.0)) * 0.35;
		col = mix(sch, vec3(0.12, 0.12, 0.10), flechte * (1.0 - moos));
		col = mix(col, mfarbe * (0.8 + 0.4 * korn), moos);
		vec3 hang = normalize(vec3(dn.x, 0.0, dn.y));
		nw = normalize(n + hang * (0.12 * (1.0 - t)) );                    // Lappen liegt schräg: unten dicker
		orm.g = mix(0.78, 0.95, moos);
		orm.r = 1.0;
		float ferne = smoothstep(0.006, 0.02, fw);
		col = mix(col, mix(vec3(0.032), mfarbe, moos) , ferne * 0.6);
	}
	if (wall && schmutz > 0.0) {
		float along = abs(n.x) > abs(n.z) ? wpos.z : wpos.x;
		// Regenläufer wie in echt: schmale, leicht wandernde Spuren, die unter der Geschosskante (alle 3 m) beginnen und nach unten
		// unterschiedlich weit auslaufen. Keine breiten senkrechten Bänder (die lasen sich wie Nähte, QS 6.12.). In der Ferne Mittelwert.
		float a = along + (vnoise(vec2(along * 0.9, wpos.y * 0.6)) - 0.5) * 0.12;
		float lauf = smoothstep(0.6, 0.82, vnoise(vec2(a * 7.0, 1.3))) * (0.6 + 0.4 * vnoise(vec2(a * 23.0, wpos.y * 1.5)));
		float laenge = 0.25 + 0.75 * vnoise(vec2(a * 7.0, 9.1));                 // wie weit die Spur nach unten reicht (Anteil Geschoss)
		float yg = fract(wpos.y / 3.0);                                          // 0 Geschossfuß, 1 Geschosskante
		lauf *= smoothstep(1.0 - laenge, 1.0, yg) * (1.0 - smoothstep(0.985, 1.0, yg) * 0.5);
		float streak = mix(lauf, 0.06, smoothstep(0.08, 0.25, fwidth(a * 7.0)));
		// Vorerst AUS (Faktor 0): Der Shader weiß nicht, ob eine Wand außen liegt; innen lasen sich die Läufer als Vorhang
		// (Lords PC-Fund 0.40). Wieder an, sobald Außenflächen markiert sind (z. B. UV2.y < 0 an Außenseiten).
		float foot = 1.0 - smoothstep(0.0, 0.6, fract(wpos.y / 3.0) * 3.0); // Sockel je Geschoss (3 m)
		col *= 1.0 - schmutz * (0.0 * streak + 0.25 * foot * vnoise(vec2(along * 1.7, 3.0)));
	}
	col *= COLOR.rgb;
	float rough = orm.g * glanz;
	float ao = orm.r;
	float met = max(orm.b, metall);
	if (bruch.x > 0.5) {
		// Bruchfläche: Innenmaterial und eigene Bump-Normale (Faser/Körnung) statt Oberflächenscan
		schaden_bruchflaeche(fp, clamp(bruch.y, 0.0, 1.0), col, rough, ao, met);
		vec3 t1 = bw.y > 0.5 ? vec3(1, 0, 0) : (bw.x > 0.5 ? vec3(0, 0, 1) : vec3(1, 0, 0));
		vec3 t2 = bw.y > 0.5 ? vec3(0, 0, 1) : vec3(0, 1, 0);
		const float e = 0.004;
		float h0 = schaden_bruch_hoehe(fp);
		vec2 gr = vec2(schaden_bruch_hoehe(fp + vec2(e, 0)) - h0, schaden_bruch_hoehe(fp + vec2(0, e)) - h0) / e;
		nw = normalize(n - (gr.x * t1 + gr.y * t2) * 0.012);
	} else
		schaden_anwenden_m(1.0 - COLOR.a, fp, col, rough, ao, met);
	float wet = wetness * (wall ? 0.7 : 1.0);
	col *= 1.0 - wet * 0.3 * (1.0 - met);
	rough = mix(rough, rough * 0.35, wet);

	ALBEDO = col;
	AO = ao;
	AO_LIGHT_AFFECT = 0.25;
	ROUGHNESS = clamp(rough, 0.04, 1.0);
	METALLIC = met;
	NORMAL = normalize((VIEW_MATRIX * vec4(nw, 0.0)).xyz);
}
