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
// Bild-QS Musterhaus R1m P1: Brettfugen im Scan (Albedo ~0, Scan-AO ~0) renderten reinschwarz. Fugen bleiben dunkel,
// streuen aber noch Licht: weiche Untergrenze für Scan-Albedo (linear, vor farbe) und Scan-AO.
uniform float fugen_albedo_min = 0.0;   // je Material (ScanDef.FugeMin), 0 = aus
uniform float fugen_ao_min = 0.0;
uniform float flecken = 0.18;
uniform float scan_flecken_weg = 0.0;      // 0..1: Flecken des Scans entfernen (Blech: Rost wiederholt sich sonst je Meter)              // Schmutz-/Fleckenebene in Weltkoordinaten, nicht am Raster: bricht sichtbare Wiederholung
uniform float schmutz = 0.35;              // Schmutz und Regenläufer an Wänden
uniform float normal_staerke = 1.0;
uniform float metall = 0.0;                // Scans ohne Metallkarte: Metallanteil von Hand (Stahl, Blech)
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
// Ortbeton (QS P2 „Beton innen wie Filz“): Schalungsfelder mit Ankerlöchern an Wänden, Poren, geglätteter Estrich auf Böden
uniform float beton_schalung = 0.0;
uniform float tapete = 0.0;                // > 0: Tapete auf dem Putz-Scan (Muster je Raum, verblasst, Flecken, abgelöste Bahnen)
uniform float glanz = 1.0;                 // Faktor auf die Rauheit (< 1 = lasiert/lackiert)
uniform float stuelp = 0.0;                // > 0: gestrichene Stülpschalung an Wänden (Brett 0,18 m, Farbe je Haus, abblätternd auf graues Holz)
uniform float haus_fest = 0.0;             // > 0: Haus-Kennung für Flächen ohne Mesher-CUSTOM0 (POI-Innenverkleidung als Deko, Musterhaus R1k)
uniform float schindel = 0.0;              // > 0: Bitumenschindeln (Reihen waagerecht über die Dachneigung, Lappen versetzt, Moos)

#include "res://shaders/schaden.gdshaderinc"

varying vec3 wpos;
varying vec3 wnrm;
varying flat float haus_id;   // CUSTOM0.g vom Mesher (Block-Designer): Haus-Hash 1–255 je POI-Gruppe, 0 = keine Gruppe (eigene Bauten)
varying float sockel_h;   // Stufe 6: CUSTOM0.b × 25,5 = Höhe über dem Gelände am Haus in m (FloorY)
varying float kante_d;   // Stufe 6: CUSTOM0.a × 25,5 = Abstand unter der nächsten Abtropfkante in m (≥ 25,4 = keine)
varying flat float aussen;   // Stufe 6: CUSTOM0.r = 1 Außenfläche (AussenFlaechen.cs), 0 innen/unbekannt
uniform float verwitterung : hint_range(0.0, 1.0) = 1.0;   // Stufe 6 Wetterspuren außen (Grafikmenü/LS_AUS=verwitterung)
varying vec2 bruch;   // UV2 vom Netz: x = 1 frische Bruchfläche (Fracture.cs), y = Tiefe im Krater

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	bruch = UV2;
	haus_id = haus_fest > 0.5 ? haus_fest : floor(CUSTOM0.g * 255.0 + 0.5);   // Netze ohne CUSTOM0 (Box) liefern keinen verlässlichen Wert
	aussen = haus_fest > 0.5 ? 0.0 : step(0.5, CUSTOM0.r);
	sockel_h = CUSTOM0.b * 25.5;
	kante_d = CUSTOM0.a * 25.5;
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

// Ziegel von oben (Lagerfläche): Steine 24 × 11,5 cm im Verband, 1-cm-Mörtelfugen, Mörtelreste, je Stein eigener Brand.
// fuge = Mörtelanteil (für Rauheit). Für heile Oberseiten und waagerechte Bruchflächen.
// mh = Helligkeit des Mörtels: 1 = frischer Mörtel (heile Oberseite), klein = dunkler Fugenspalt im Bruch
// (Bau/Welt R45 P1: auf den waagerechten Bruchplatten lasen sich die grauen Fugen als helle Streifen).
vec3 ziegel_lager(vec2 fp, vec3 basis, float mh, out float fuge) {
	vec2 sz = vec2(0.25, 0.125);
	float zr = floor(fp.y / sz.y);
	vec2 sp = vec2(fp.x / sz.x + 0.5 * mod(zr, 2.0), fp.y / sz.y);
	vec2 l = fract(sp);
	float dfu = min(min(l.x, 1.0 - l.x) * sz.x, min(l.y, 1.0 - l.y) * sz.y);
	float fw = length(fwidth(fp));
	float f = 1.0 - smoothstep(0.004, 0.006 + fw, dfu);
	vec3 stein = basis * (0.8 + 0.35 * hash2(floor(sp)).x) * (0.85 + 0.3 * vnoise(fp * 40.0));
	vec3 moertel = mix(vec3(0.20, 0.19, 0.175), stein * 0.45, 1.0 - mh) * (0.8 + 0.4 * vnoise(fp * 90.0)) * mix(0.35, 1.0, mh);
	float reste = smoothstep(0.62, 0.8, vnoise(fp * 9.0 + 3.0)) * 0.7 * mh;
	fuge = max(f, reste);
	return mix(mix(stein, moertel, reste), moertel * 0.8, f);
}

void fragment() {
	vec3 n = normalize(wnrm);
	if (COLOR.a < 0.99 && bruch.x < 0.5) {
		// Heile Flächen beschädigter Blöcke (Fracture, Surface Nets): Die Punkte liegen seit 0.41 auf der Blockhülle, die
		// Feldgradient-Normalen runden aber noch ab (dunkler Rahmen 5 cm vor jeder Kante, Bild Holz main). Ebene Dreiecksnormale.
		vec3 nf = normalize(cross(dFdy(wpos), dFdx(wpos)));
		n = nf * sign(dot(nf, n) + 1e-4);
	}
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
	if (fugen_albedo_min > 0.0) {   // Helligkeit statt Kanal anheben (Farbton bleibt, Code-QS P1), Faktor höchstens 4
		float l_alb = dot(alb, vec3(0.2126, 0.7152, 0.0722));
		alb *= clamp(fugen_albedo_min / max(l_alb, 1e-4), 1.0, 4.0);
		alb = max(alb, vec3(fugen_albedo_min * 0.5) * vec3(1.12, 1.0, 0.88));   // reinschwarze Texel: warm-dunkel
		orm.r = max(orm.r, fugen_ao_min);
	}

	// Großräumige Variation (je Gebäude und Wandabschnitt) und Verwitterung an Wänden
	float mk = vnoise(wpos.xz * 0.06 + wpos.y * 0.02) - 0.5;
	vec3 col = alb * farbe * (1.0 + mk * 2.0 * makro_staerke);
	// Stahl-Scan stark aufgehellt (farbe 2,4): die hellen Schraubenköpfe im Scan wurden zu weißen Punkten im 1-m-Raster
	// (Bild-QS R3 P1, Gegenlicht). Spitzlichter auf das 1,8-fache des Texturmittels begrenzen.
	if (farbe.g > 1.2) col = min(col, textureLod(albedo_tex, vec2(0.5), 11.0).rgb * farbe * 1.8);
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
		// Mit Haus-ID: ein Muster je Haus (Ober-QS 9.12.: Weltzelle wechselte mitten in der Wand); ohne (eigene Bauten): 16-m-Zelle
		vec2 raum = haus_id > 0.5 ? vec2(haus_id, 17.0) : floor((wpos.xz + n.xz * 0.6 + 7.3) / 16.0);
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
		// Bild-QS R1k (S-Vielfalt): Flecken hingen nur an u – parallele Wände gleicher Lage zeigten denselben Fleck. Versatz je Wandebene und Raum
		float ebene = bw.x > 0.5 ? wpos.x : wpos.z;
		float uf = u + hash2(vec2(floor(ebene * 2.0 + 0.5), haus_id + 7.0)).x * 61.0;
		float quelle = smoothstep(0.55, 0.75, vnoise(vec2(uf * 0.9, floor(v / 3.0) * 3.1) + 17.0));
		float lang = (0.25 + 0.6 * vnoise(vec2(uf * 2.2, 4.0))) * quelle;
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
		// Lackfarbe je Haus über die Haus-ID (Ober-QS 9.12.: 16-m-Weltzelle lief durch Häuser, Farbe sprang mitten in der Wand)
		vec2 hh = hash2((haus_id > 0.5 ? vec2(haus_id, 53.0) : floor((wpos.xz + n.xz * -0.6 + 7.3) / 16.0)) + 37.0);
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
	float rost_w = 0.0;   // Stufe 6: Rostanteil außen an Stahl/Blech (senkt Metall, raut auf)
	if (wall && (schmutz > 0.0 || aussen * verwitterung > 0.0)) {
		float along = abs(n.x) > abs(n.z) ? wpos.z : wpos.x;
		// Regenläufer wie in echt: schmale, leicht wandernde Spuren, die unter der Geschosskante (alle 3 m) beginnen und nach unten
		// unterschiedlich weit auslaufen. Keine breiten senkrechten Bänder (die lasen sich wie Nähte, QS 6.12.). In der Ferne Mittelwert.
		float a = along + (vnoise(vec2(along * 0.9, wpos.y * 0.6)) - 0.5) * 0.12;
		float lauf = smoothstep(0.6, 0.82, vnoise(vec2(a * 7.0, 1.3))) * (0.6 + 0.4 * vnoise(vec2(a * 23.0, wpos.y * 1.5)));
		float laenge = 0.25 + 0.75 * vnoise(vec2(a * 7.0, 9.1));                 // wie weit die Spur nach unten reicht (Anteil Geschoss)
		float yg = fract(wpos.y / 3.0);                                          // 0 Geschossfuß, 1 Geschosskante
		// außen: Läufer setzen unter der echten Abtropfkante an (Fensterbank, Traufe, Gesims; AussenFlaechen.KanteOben) und
		// laufen 0,5–2,7 m aus; ohne Kante (innen/unbekannt) wie bisher unter der Geschosskante
		float laufK = (1.0 - smoothstep(0.3, 0.5 + laenge * 2.2, kante_d)) * smoothstep(0.0, 0.04, kante_d);
		float laufG = smoothstep(1.0 - laenge, 1.0, yg) * (1.0 - smoothstep(0.985, 1.0, yg) * 0.5);
		lauf *= kante_d < 25.0 ? laufK : laufG;
		float streak = mix(lauf, 0.06, smoothstep(0.08, 0.25, fwidth(a * 7.0)));
		// Läufer nur auf Außenflächen (Stufe 6, AussenFlaechen.cs → CUSTOM0.r); innen lasen sie sich als Vorhang (Lords PC-Fund 0.40)
		float foot = 1.0 - smoothstep(0.0, 0.6, fract(wpos.y / 3.0) * 3.0); // Sockel je Geschoss (3 m)
		float aw = aussen * verwitterung;
		// Außen wirkt das Wetter auch auf Baustoffe ohne Innenschmutz (Putz hat schmutz 0 wegen der Innenräume)
		// R2b (Bild-QS P1: auf Ziegel/Stahl unsichtbar): Läufer nicht nur multiplizieren, sondern zur Schmutzfarbe mischen –
		// dunkle, kräftig gemusterte Baustoffe (Ziegel) und Metall verschluckten den reinen Faktor. Stahl/Blech: Rostfahnen.
		float rostig = smoothstep(0.2, 0.6, metall);
		// zusätzlich breite Schmutzfahne unter der Abtropfkante (0–1,4 m, wolkig), damit es auch zwischen den Läufern alt wirkt
		float fahne = kante_d < 25.0 ? (1.0 - smoothstep(0.0, 0.6 + 0.8 * vnoise(vec2(along * 0.8, 5.0)), kante_d)) * (0.5 + 0.5 * vnoise(vec2(along * 3.1, wpos.y * 2.0))) : 0.0;
		float st = clamp(max(schmutz, 0.5) * aw * (streak * 1.6 * (1.0 + 0.6 * rostig) + fahne * 1.4 * (1.0 - 0.65 * rostig)), 0.0, 0.9);
		float lum = dot(col, vec3(0.3, 0.59, 0.11));
		// Schmutz ist grau-braun: entsättigt und dunkel, so hebt er sich auch von rotem Ziegel ab
		vec3 grau = mix(vec3(lum), col, 0.35) * 0.38 + vec3(0.02, 0.018, 0.014);
		vec3 laufFarbe = mix(grau, vec3(0.19, 0.075, 0.03) * (0.7 + 0.6 * vnoise(vec2(a * 31.0, wpos.y * 4.0))), rostig);
		col = mix(col, laufFarbe, st);
		col *= 1.0 - 0.25 * schmutz * foot * vnoise(vec2(along * 1.7, 3.0));
		// Spritzwasser/Feuchte am Außensockel (Q4 Wasser: 30–60 cm über dem Hausfuß), unregelmäßige Oberkante;
		// feucht = dunkler und erdig (Erde spritzt mit), an Stahl Rost am Fuß
		float spritz = (1.0 - smoothstep(0.2, 0.7 + 0.25 * vnoise(vec2(along * 2.3, 7.0)), sockel_h)) * aw;
		float sp = spritz * (0.75 + 0.25 * vnoise(vec2(along * 6.0, wpos.y * 9.0)));
		float lumS = dot(col, vec3(0.3, 0.59, 0.11));
		vec3 nass = mix(mix(vec3(lumS), col, 0.5) * 0.45 + vec3(0.035, 0.028, 0.018), vec3(0.15, 0.07, 0.03), rostig * 0.7);
		col = mix(col, nass, sp);
		rost_w = rostig * max(st, sp * 0.7);
	}
	if (beton_schalung > 0.0) {
		// Poren (Lunker): kleine dunkle Punkte, an Wänden mehr als am Boden
		vec2 pz = fp * 38.0;
		vec2 pc = floor(pz), pf = fract(pz) - hash2(pc) * 0.6 - 0.2;
		float lunk = (1.0 - smoothstep(0.03, 0.09, length(pf))) * step(0.82, hash2(pc + 3.1).x);
		vec2 pz2 = fp * 140.0;
		vec2 pf2 = fract(pz2) - 0.5;
		float lunk2 = (1.0 - smoothstep(0.08, 0.2, length(pf2))) * step(0.9, hash2(floor(pz2)).x);
		float filt = 1.0 - smoothstep(0.02, 0.06, length(fwidth(fp)));   // in der Ferne ausblenden (kein Flimmern)
		if (wall) {
			col *= 1.0 - (0.55 * lunk + 0.35 * lunk2) * filt;
			// Schalungsfelder 2,5 × 1,25 m: feiner Grat an den Stößen, je Feld leicht anderer Ton (Schalhaut alt/neu)
			vec2 sf = vec2(fp.x / 2.5, fp.y / 1.25);
			vec2 sl = fract(sf);
			float grat = 1.0 - smoothstep(0.0, 0.004, min(min(sl.x, 1.0 - sl.x) * 2.5, min(sl.y, 1.0 - sl.y) * 1.25));
			col *= (0.94 + 0.12 * hash2(floor(sf) + 7.0).x) * (1.0 - 0.3 * grat * filt);
			// Ankerlöcher: Raster 0,625 × 0,625 m innerhalb der Felder, Kreis 2,2 cm mit dunklem Kern und hellem Rand (Konus)
			vec2 al = fract(fp / 0.625 + 0.5) - 0.5;
			float ad = length(al * 0.625);
			float anker = 1.0 - smoothstep(0.009, 0.012, ad);
			float konus = (1.0 - smoothstep(0.012, 0.016, ad)) * (1.0 - anker);
			col = mix(col, col * 0.35, anker * filt);
			col = mix(col, col * 1.12, konus * filt);
			orm.r *= 1.0 - 0.5 * anker * filt;
		} else if (n.y > 0.0) {
			// Estrich (Bau-QS P2: kaum vom Wandbeton zu unterscheiden): eigener, feinerer Zementton statt Scanstruktur,
			// dunkler und wärmer, deutlich glatter, Kellenbögen, Schwindfugen im 3-m-Raster
			float kelle = vnoise(fp * vec2(3.0, 9.0) + vnoise(fp * 1.3) * 2.0);
			vec3 estrich = vec3(0.30, 0.29, 0.27) * (0.92 + 0.12 * vnoise(fp * 0.8)) * (0.94 + 0.08 * kelle);
			col = mix(col, estrich, 0.65) * (1.0 - 0.25 * lunk2 * filt);
			vec2 sf = fract(fp / 3.0);
			float schwind = 1.0 - smoothstep(0.0, 0.0025, min(min(sf.x, 1.0 - sf.x), min(sf.y, 1.0 - sf.y)) * 3.0);
			col *= 1.0 - 0.45 * schwind * filt;
			orm.g = clamp(orm.g - 0.3 + 0.08 * kelle, 0.3, 1.0);
			nw = normalize(mix(nw, n, 0.6));   // geglättet: Scan-Relief stark gemindert
		} else {
			// Decke (Bau-QS P2: ohne Schalung): Brettschalung 0,15 m breit, Stöße versetzt, Holzmaserung abgeformt
			float bb = 0.15;
			float reihe = floor(fp.y / bb);
			float lauf = fp.x + hash2(vec2(reihe, 3.0)).x * 4.0;
			float stoss = fract(lauf / 4.0);
			float fuge = 1.0 - smoothstep(0.0, 0.006, min(fract(fp.y / bb), 1.0 - fract(fp.y / bb)) * bb);
			float sfuge = 1.0 - smoothstep(0.0, 0.004, min(stoss, 1.0 - stoss) * 4.0);
			float maser = vnoise(vec2(lauf * 1.5, fp.y * 60.0)) * 0.6 + vnoise(vec2(lauf * 0.4, fp.y * 25.0)) * 0.4;
			col *= (0.93 + 0.1 * hash2(vec2(reihe, floor(lauf / 4.0))).x) * (0.94 + 0.1 * maser * filt);
			col *= 1.0 - 0.35 * max(fuge, sfuge) * filt;
			col *= 1.0 - (0.4 * lunk + 0.3 * lunk2) * filt;
		}
	}
	if (schaden_stein.x > 0.0 && bw.y > 0.5 && n.y > 0.0 && !eigene_oberseite) {
		// Ziegel-Oberseite (Bau/Welt B41-4: glatte rote Platte): Lagerfläche mit Steinen im Verband und Mörtelfugen
		float fu;
		col = ziegel_lager(fp, textureLod(albedo_tex, vec2(0.5), 11.0).rgb * 1.15 * farbe, 1.0, fu);
		orm.g = mix(orm.g, 0.95, fu);
		nw = normalize(mix(nw, n, 0.7));
	}
	col *= COLOR.rgb;
	float rough = orm.g * glanz;
	float ao = orm.r;
	float met = max(orm.b, metall);
	met *= 1.0 - rost_w;
	rough = mix(rough, 0.85, rost_w);
	if (bruch.x > 0.5) {
		// Bruchfläche (QS Runde 7): Fracture-Facetten liegen schräg, die Achsprojektion streckte das Innenmaterial zu Streifen.
		// Jetzt eigene Flächenkoordinaten aus der Facettennormale: v läuft entlang der Holzfaser (senkrechte Bretter: Y,
		// waagerechte: waagerecht in der Fläche), u quer dazu. Ziegel/Beton: richtungslos, nur ohne Streckung.
		vec3 F = schaden_brett < 0.0 ? vec3(0.0, 1.0, 0.0) : normalize(cross(vec3(0.0, 1.0, 0.0), n) + vec3(1e-4, 0.0, 0.0));
		float hirn = abs(dot(n, F));                       // Hirnholz: Schnitt quer zur Faser
		vec3 T = cross(F, n);
		T = length(T) > 0.2 ? normalize(T) : normalize(cross(vec3(0.0, 0.0, 1.0), n) + vec3(1e-4, 0.0, 0.0));
		vec3 B = normalize(cross(n, T));
		vec2 bp = vec2(dot(wpos, T), dot(wpos, B));
		schaden_bruchflaeche(bp, clamp(bruch.y, 0.0, 1.0), col, rough, ao, met);
		bool faser = schaden_faser.x != schaden_faser.y;
		if (faser) {
			col *= mix(1.0, 0.78, smoothstep(0.6, 0.9, hirn));   // Hirnholz dunkler
			// Brettfugen auch im Bruch: der Bruch soll als gebrochene Bretter lesbar sein, nicht als glatte Holzfläche
			float bb = abs(schaden_brett) > 0.0 ? abs(schaden_brett) : 0.1667;
			float q = fract(dot(wpos, T) / bb);
			float fuge = 1.0 - smoothstep(0.0, 0.035, min(q, 1.0 - q));
			col *= 1.0 - 0.7 * fuge * (1.0 - hirn);
			ao *= 1.0 - 0.5 * fuge;
		}
		if (schaden_stein.x > 0.0) {
			// Ziegel im Bruch (QS Runde 26: weiße Kurvenfugen, gestreckte Steine): nur Lagerfugen, dunkel und dünn (Spalt,
			// kein heller Mörtel), nur auf steilen Facetten; Brennfarbe je Stein über Weltzellen statt Facettenkoordinaten.
			float ry = wpos.y / schaden_stein.y;
			float reihe = floor(ry);
			float dl = min(fract(ry), 1.0 - fract(ry)) * schaden_stein.y;
			float fwl = fwidth(ry) * schaden_stein.y;
			float fm = (1.0 - smoothstep(0.0015, 0.0035 + fwl, dl)) * (1.0 - smoothstep(0.35, 0.6, abs(n.y)));
			col *= 1.0 - 0.6 * fm;
			ao *= 1.0 - 0.4 * fm;
			// waagerechte Bruchflächen (Oberseite abgebrochener Mauerteile): Lagerfläche mit Steinen und Mörtelbett
			float waag = smoothstep(0.55, 0.8, abs(n.y));
			float fu;
			vec3 lager = ziegel_lager(wpos.xz, schaden_innen * 1.3, 0.12, fu) * (1.0 - 0.3 * clamp(bruch.y, 0.0, 1.0));
			col = mix(col, lager, waag);
			vec3 zelle = floor(vec3(wpos.x / schaden_stein.x + 0.5 * mod(reihe, 2.0), reihe, wpos.z / schaden_stein.x + 0.5 * mod(reihe, 2.0)));
			col *= 0.88 + 0.24 * sch_hash(zelle.xy + zelle.z * 7.31).x;
		}
		const float e = 0.004;
		float h0 = schaden_bruch_hoehe(bp);
		vec2 gr = vec2(schaden_bruch_hoehe(bp + vec2(e, 0)) - h0, schaden_bruch_hoehe(bp + vec2(0, e)) - h0) / e;
		nw = normalize(n - (gr.x * T + gr.y * B) * (faser ? 0.02 : 0.012));
	} else
	{
		vec3 V = normalize(CAMERA_POSITION_WORLD - wpos);
		vec3 au = bw.y > 0.5 ? vec3(1, 0, 0) : (bw.x > 0.5 ? vec3(0, 0, 1) : vec3(1, 0, 0));
		vec3 av = bw.y > 0.5 ? vec3(0, 0, 1) : vec3(0, 1, 0);
		vec3 vt = vec3(dot(V, au), dot(V, av), abs(dot(V, n)));
		vec2 neig;
		schaden_anwenden_n(1.0 - COLOR.a, fp, vt, col, rough, ao, met, neig);
		// Abplatzer und Dellen: Höhengradient in Flächenkoordinaten → Normale
		if (COLOR.a < 0.99) nw = normalize(nw - (au * neig.x + av * neig.y));
	}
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
