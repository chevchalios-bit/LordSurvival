// Duenne Wandsets Holz/Wellblech (p47, Master v19 Kap. 04d/13d): was sich nicht je Meter wiederholen darf, kommt aus der WELTPOSITION.
// Die GLB liefert volle Bretter bzw. volle Tafeln und einen Atlas. Teilklasse = AO-Wert der ORM-Textur: 0,9 Brett, 0,8 Wellblech, 0,7 Sockelbeton, 1,0 Rest.
// Zustand 0 heil, 1 verwittert, 2 beschaedigt, 3 zerstoert. Luecken/Loecher per discard, Vorder- und Rueckseite gleich (nur Lage laengs der Wand und Hoehe).
shader_type spatial;
render_mode cull_back;
uniform sampler2D alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm : filter_linear_mipmap_anisotropic, repeat_enable;
#include "res://assets/materials/welt_makro.gdshaderinc"
uniform bool holz = true;
uniform int zustand = 0;
// Stoßwahrscheinlichkeit je Ständer (0,5 m): Bretter im Mittel ~4 m lang statt Holzziegel
const float STOSS = 0.12;
varying vec3 lokal;            // Blockkoordinaten
varying vec3 lokn;
varying vec3 welt;
varying flat vec3 ursprung;
varying flat vec3 laengs;      // Weltrichtung laengs der Wand

void vertex() {
	lokal = VERTEX;
	lokn = NORMAL;
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ursprung = MODEL_MATRIX[3].xyz;
	vec3 t = (abs(NORMAL.x) > 0.7 && abs(VERTEX.x) > 0.35) ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);      // Eckblock: Seitenwand laeuft in z
	laengs = abs(normalize((MODEL_MATRIX * vec4(t, 0.0)).xyz));
}

float hash1(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float rausch(vec2 p) {
	vec2 i = floor(p); vec2 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	float a = hash1(vec3(i, 7.0)), b = hash1(vec3(i + vec2(1.0, 0.0), 7.0));
	float c = hash1(vec3(i + vec2(0.0, 1.0), 7.0)), d = hash1(vec3(i + vec2(1.0, 1.0), 7.0));
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void fragment() {
	vec2 dx = dFdx(UV), dy = dFdy(UV);
	vec3 o = textureGrad(orm, UV, dx, dy).rgb;
	float klasse = o.r;
	bool brett = holz && abs(klasse - 0.9) < 0.04;
	bool blech = !holz && abs(klasse - 0.8) < 0.04;
	bool sockel = abs(klasse - 0.7) < 0.04;
	bool seite = laengs.z > 0.5;
	float u = dot(welt, laengs);                        // Meter laengs der Wand (Welt)
	float h = welt.y;
	float x = seite ? lokal.z : lokal.x;                // Meter im Block
	float tiefe = seite ? welt.x : welt.z;
	float wand = floor(tiefe * 2.0 + 0.25);             // parallele Waende verschieden
	bool haut = abs(lokn.y) < 0.5;                      // Bodenstuecke liegen flach: keine Loecher
	float px = max(fwidth(u), fwidth(h));

	vec2 uv = UV;
	vec3 ton = vec3(1.0);
	float dunkel = 0.0, rost = 0.0, rauh = -1.0, metall = -1.0;
	vec3 farbe = vec3(0.0);

	if (brett) {
		float zeile = floor((lokal.y - 0.007) * 8.0) + floor(h - lokal.y + 0.001) * 8.0;
		// Bretter enden auf Staendern (alle 0,5 m); je Stelle nach Welt, ob dort ein Stoss liegt
		float st = floor(u * 2.0 + 0.5);                 // naechster Staender
		float teil = floor(u * 2.0);
		float anfang = teil;
		for (int i = 0; i < 12; i++) {
			if (hash1(vec3(anfang, zeile, wand)) < STOSS) { break; }
			anfang -= 1.0;
		}
		float r1 = hash1(vec3(anfang + 11.0, zeile, wand)), r2 = hash1(vec3(anfang, zeile + 23.0, wand)), r3 = hash1(vec3(anfang + 5.0, zeile + 3.0, wand));
		// Maserung: je Brett eigener Ausschnitt, gespiegelt oder nicht, leicht gestreckt (Periode 1,25 m, nie im Blockraster)
		float richtung = r2 < 0.5 ? -1.0 : 1.0;
		uv.x = u * 0.8 * richtung + r1 + 0.04 * rausch(vec2(u * 1.3, zeile));
		dx = vec2(dx.x * 0.8 * richtung, dx.y); dy = vec2(dy.x * 0.8 * richtung, dy.y);
		ton *= 0.93 + 0.13 * r3;
		{   // Weltmakro (2 bis 8 m): Helligkeit und Waerme wandern grossflaechig, die Bretter springen nicht je Zelle; aus der Ferne etwas staerker, damit der Farbsprung je Block verschwimmt
			float mk = wmk_mak(u, h, wand + 5.0);
			ton *= 1.0 + (mk - 0.5) * 0.34;
			ton *= mix(vec3(1.0), vec3(1.06, 0.99, 0.92), smoothstep(0.45, 0.8, wmk_mak(u + 11.0, h, wand)) * 0.8);
		}
		if (zustand >= 1 && r2 > 0.80) { ton *= vec3(0.92, 0.98, 1.07) * 1.12; }        // einzelne vergraute Bretter
		float stoss_da = hash1(vec3(st, zeile, wand)) < STOSS ? 1.0 : 0.0;
		float fuge = abs(u - st * 0.5);
		dunkel = stoss_da * (1.0 - smoothstep(0.0015, 0.0015 + px, fuge)) * 0.8;
		// Naegel auf jedem Staender, je Brett etwas versetzt, mit Rostfahne
		float n1 = hash1(vec3(st, zeile + 41.0, wand)), n2 = hash1(vec3(st + 17.0, zeile, wand));
		float yb = fract((lokal.y - 0.007) * 8.0) * 0.125;                              // Hoehe im Brett
		for (int i = 0; i < 2; i++) {
			float s = i == 0 ? -1.0 : 1.0;
			if (stoss_da < 0.5 && i == 1) { break; }
			float nx = st * 0.5 + stoss_da * s * 0.016 + (n1 - 0.5) * 0.02;
			float ny = 0.028 + 0.05 * n2;
			float d = length(vec2(u - nx, yb - ny));
			float kopf = (1.0 - smoothstep(0.0045, 0.0045 + px, d)) * min(1.0, 0.006 / max(px, 0.0001));
			dunkel = max(dunkel, kopf * 0.85);
			float lang = (0.02 + 0.07 * n1) * (zustand == 0 ? 0.6 : 1.3);
			float fahne = (1.0 - smoothstep(0.002, 0.006 + px, abs(u - nx))) * step(yb, ny) * clamp(1.0 - (ny - yb) / lang, 0.0, 1.0);
			rost = max(rost, fahne * (zustand == 0 ? 0.35 : 0.65));
		}
		// Luecken: je Block und Brett nach Welt
		if (haut && zustand > 0) {
			float zahn = (rausch(vec2(yb * 140.0, zeile * 7.0 + floor(u))) - 0.5) * 0.09;
			if (zustand == 3) {
				// Grosse Oeffnung in Blockmitte (dort ist auch die Kollision offen), Rand je Brett anders
				float zb = floor((lokal.y - 0.007) * 8.0);
				float wo = hash1(floor(ursprung * 2.0) + vec3(3.0, 1.0, 9.0));
				float breite = zb < 0.5 ? 0.0 : (zb < 1.5 ? 0.18 : 0.22 + 0.62 * hash1(vec3(floor(x + 0.5), zeile, wand)));
				if (zb > 6.5) { breite *= 0.6; }
				float mitte = (wo - 0.5) * 0.14 + (hash1(vec3(zeile, wand, floor(u + 0.5))) - 0.5) * 0.30;
				if (abs(x - mitte) + zahn < breite * 0.5) { discard; }
			} else {
				float zelle = floor(u * 1.25 + hash1(vec3(zeile, wand, 2.0)));
				float p = hash1(vec3(zelle, zeile, wand + 31.0));
				float schwelle = zustand == 1 ? 0.07 : 0.17;
				if (p < schwelle) {
					float q = hash1(vec3(zelle + 9.0, zeile, wand));
					float cu = (zelle - hash1(vec3(zeile, wand, 2.0)) + 0.25 + 0.5 * q) / 1.25;
					float halb = zustand == 1 ? 0.025 + 0.07 * q * q : 0.07 + 0.2 * q;
					if (abs(u - cu) + zahn < halb && (zustand == 2 || yb < 0.04 + 0.085 * q)) { discard; }
				}
			}
		}
	} else if (blech) {
		float st = zustand == 0 ? 0.0 : 1.0;
		vec2 p = vec2(u + wand * 7.31, h);
		float grob = rausch(p * 2.3) * 0.65 + rausch(p * 6.1 + 13.0) * 0.35;
		float fein = rausch(p * 38.0) * 0.6 + rausch(p * 97.0) * 0.4;
		float lauf = rausch(vec2(p.x * 21.0, p.y * 1.7));
		float tafelnr = floor(p.x / 0.76);                  // Blechbahnen 0,76 m, nicht im Blockraster
		float tafel_ton = hash1(vec3(tafelnr, floor(p.y / 2.0), wand));
		farbe = mix(vec3(0.0887, 0.1144, 0.1248), vec3(0.0423, 0.0482, 0.0513), st);    // (84,95,99) heil, (58,62,63) alt, linear
		farbe *= 0.74 + 0.34 * grob + 0.22 * tafel_ton + 0.12 * (fein - 0.5);
		farbe *= 1.0 - 0.35 * smoothstep(0.60, 0.90, lauf) * smoothstep(0.35, 0.70, grob);
		float naht = abs(p.x - floor(p.x / 0.76 + 0.5) * 0.76);
		dunkel = (1.0 - smoothstep(0.003, 0.003 + px, naht)) * 0.55;
		// Rost: Felder (Welt), Laeufer unter den Schrauben, Fuss
		float feld = rausch(p * vec2(1.6, 1.1) + 31.0) * 0.6 + rausch(p * vec2(5.0, 3.0)) * 0.25 + rausch(p * 17.0) * 0.15;
		float schwelle = zustand == 0 ? 0.80 : (zustand == 1 ? 0.62 : 0.59);
		rost = smoothstep(schwelle, schwelle + 0.07, feld);
		float welle = floor((x + 0.5) * 13.0);
		if (mod(welle, 2.0) < 0.5) {
			float sx = -0.5 + (welle + 0.5) / 13.0;
			for (int i = 0; i < 3; i++) {
				float sy = i == 0 ? 0.09 : (i == 1 ? 0.50 : 0.91);
				float k = hash1(vec3(floor(u * 13.0), floor(h - lokal.y + 0.001) * 3.0 + float(i), wand));
				float dy_s = sy - lokal.y;
				float lang = 0.03 + (zustand == 0 ? 0.10 : 0.30) * k * k;
				float q = abs(x - sx + 0.012 * (fein - 0.5)) / 0.009;
				float fahne = (1.0 - smoothstep(0.4, 1.0, q)) * step(0.0, dy_s) * clamp(1.0 - dy_s / lang, 0.0, 1.0);
				float hof = 1.0 - smoothstep(0.006, 0.017, length(vec2(x - sx, lokal.y - sy)) + 0.012 * (fein - 0.5));
				rost = max(rost, max(fahne, hof) * step(zustand == 0 ? 0.45 : 0.1, k));
			}
		}
		if (zustand > 0) { rost = max(rost, (1.0 - smoothstep(0.03, 0.17, h - ursprung.y + 0.1 * (grob - 0.5))) * 0.85); }
		if (haut && zustand >= 2) {
			vec3 b = floor(ursprung * 2.0);
			float zack = (rausch(p * 14.0) - 0.5) * 0.55 + (rausch(p * 41.0) - 0.5) * 0.25 + (rausch(p * 4.3) - 0.5) * 0.9;
			float r1 = hash1(b + vec3(1.0, 2.0, 3.0)), r2 = hash1(b + vec3(5.0, 8.0, 13.0));
			vec2 c = zustand == 3 ? vec2((r1 - 0.5) * 0.12, 0.60 + (r2 - 0.5) * 0.12) : vec2((r1 - 0.5) * 0.5, 0.25 + 0.5 * r2);
			vec2 rad = zustand == 3 ? vec2(0.27 + 0.1 * r2, 0.33 + 0.1 * r1) : vec2(0.05 + 0.09 * r2, 0.04 + 0.08 * r1);
			float d = length((vec2(x, lokal.y) - c) / rad) + zack;
			if (zustand == 2 && hash1(b + vec3(21.0, 4.0, 2.0)) < 0.25) { d = 9.0; }      // nicht jede Tafel ist durchschlagen
			if (d < 1.0) { discard; }
			rost = max(rost, 1.0 - smoothstep(1.0, 1.45, d));
			dunkel = max(dunkel, (1.0 - smoothstep(1.0, 1.1, d)) * 0.6);
		}
		vec3 rfarbe = mix(vec3(0.0513, 0.0222, 0.0144), vec3(0.1620, 0.0595, 0.0222), smoothstep(0.2, 0.9, rausch(p * 9.0))) * (0.85 + 0.3 * fein);
		farbe = mix(farbe, rfarbe, clamp(rost, 0.0, 1.0));
		rauh = mix(0.42 + 0.22 * grob, 0.9, rost);
		metall = mix(0.55, 0.08, rost);
	}

	vec3 a = blech ? farbe : textureGrad(alb, uv, dx, dy).rgb * ton;
	if (brett) { a = mix(a, vec3(0.048, 0.018, 0.008), rost); }
	if (sockel) {
		vec2 p = vec2(u + wand * 7.31, h);
		a *= 0.80 + 0.40 * (rausch(p * vec2(1.7, 9.0)) * 0.7 + rausch(p * 11.0) * 0.3);
	}
	ALBEDO = a * (1.0 - dunkel);
	NORMAL_MAP = textureGrad(nrm, uv, dx, dy).rgb;
	ROUGHNESS = rauh >= 0.0 ? rauh : o.g;
	METALLIC = metall >= 0.0 ? metall : o.b;
}
