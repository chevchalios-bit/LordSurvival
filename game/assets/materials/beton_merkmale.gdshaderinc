// Gemeinsame Beton-Merkmale in WELTkoordinaten (Master v19 Kap. 04d/13d, Muster p48): Schaltafeln 2,50 x 1,25 m mit Reihenversatz,
// Ankerloecher mit Schmutz-/Rostfahne, Fahnen unter den Tafelfugen, ausgefranster Spritzwassersockel.
// Nur Rechnen, keine Texturproben. Kanten sind ueber die Pixelgroesse (fwidth) gefiltert und flimmern nicht.
const vec2 BM_TAFEL = vec2(2.5, 1.25);

float bm_h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float bm_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(bm_h(i), bm_h(i + vec2(1.0, 0.0)), f.x), mix(bm_h(i + vec2(0.0, 1.0)), bm_h(i + vec2(1.0, 1.0)), f.x), f.y); }

// Box-Filter einer Linie der halben Breite "halb" im Abstand d: wird sie schmaler als ein Pixel, blasst sie aus statt zu flimmern.
float bm_linie(float d, float halb, float px) { px = max(px, 0.0001); return clamp((min(d + 0.5 * px, halb) - max(d - 0.5 * px, -halb)) / px, 0.0, 1.0); }
float bm_scheibe(float r, float rad, float px) { return (1.0 - smoothstep(rad - 0.5 * px - 0.001, rad + 0.5 * px + 0.001, r)) * min(1.0, 2.0 * rad / max(px, 0.0001)); }

// u = waagrecht, y = Welthoehe. xy = Lage in der Tafel (m), zw = Tafelnummer. Jede Reihe ist um 0 / 0,625 / 1,25 / 1,875 m versetzt.
vec4 bm_tafel(float u, float y) {
	float reihe = floor(y / BM_TAFEL.y);
	float uu = u + 0.35 + floor(bm_h(vec2(reihe, 5.3)) * 4.0) * 0.625;
	float sp = floor(uu / BM_TAFEL.x);
	return vec4(uu - sp * BM_TAFEL.x, y - reihe * BM_TAFEL.y, sp, reihe);
}

// Tafelfuge 8 mm (0..1); ab 20 m zurueckgenommen.
float bm_fuge(vec2 f, vec2 px, float dist) {
	vec2 d = min(f, BM_TAFEL - f);
	return max(bm_linie(d.x, 0.004, px.x), bm_linie(d.y, 0.004, px.y)) * (1.0 - 0.7 * smoothstep(20.0, 55.0, dist));
}

// Fahne unter einem Ankerloch. dv = Abstand zur Lochmitte (x waagrecht, y nach oben).
float bm_anker_fahne(vec2 dv, float rad, float laenge, float px, float saat) {
	float s = -dv.y;
	if (s < 0.0 || s > laenge) return 0.0;
	float quer = dv.x + (bm_n(vec2(s * 9.0, saat * 31.0)) - 0.5) * 0.025 * smoothstep(0.0, 0.1, s);
	float a = bm_linie(abs(quer), rad * 0.55 + s * 0.025, px);
	a *= smoothstep(0.0, rad, s) * (1.0 - smoothstep(laenge * 0.3, laenge, s));
	return a * mix(0.6 + 0.4 * bm_n(vec2(dv.x * 90.0 + saat * 17.0, s * 7.0)), 0.8, smoothstep(0.008, 0.025, px));
}

// Schmutzfahnen unter der oberen Tafelfuge (ungleich breit und lang); in der Ferne aus.
float bm_kanten_fahne(float u, vec4 tf, float px) {
	float s = BM_TAFEL.y - tf.y;
	if (s > 0.5) return 0.0;
	float a = smoothstep(0.58, 0.85, bm_n(vec2(u * 11.0, tf.w * 3.7 + 1.0)));
	float laenge = 0.06 + 0.42 * bm_n(vec2(u * 2.3, tf.w + 9.0));
	return a * (1.0 - smoothstep(laenge * 0.2, laenge, s)) * (1.0 - smoothstep(0.02, 0.07, px));
}

// Spritzwassersockel als Hoehenmaske: hy = Hoehe ueber dem Gelaende (sockel_y). Obergrenze im Mittel ~26 cm, 12 bis 42 cm, mit Spritzern darueber.
float bm_sockel(float u, float hy, float px) {
	if (hy > 0.75) return 0.0;
	float kante = 0.12 + 0.20 * bm_n(vec2(u * 0.9, 2.0)) + 0.08 * bm_n(vec2(u * 4.3, 7.0))
		+ 0.05 * (bm_n(vec2(u * 27.0, 4.0)) - 0.5) * (1.0 - smoothstep(0.01, 0.04, px));
	float w = 0.015 + px;
	float m = (1.0 - smoothstep(kante - w, kante + w, hy)) * (1.0 - 0.3 * smoothstep(kante - 0.14, kante, hy));
	float nah = 1.0 - smoothstep(0.008, 0.022, px);
	if (nah > 0.0 && hy > kante - w) {
		vec2 q = vec2(u, hy) * 28.0, zi = floor(q);
		if (bm_h(zi + 3.7) < 0.4 * (1.0 - smoothstep(kante, kante + 0.28, hy))) {
			vec2 mitte = 0.3 + 0.4 * vec2(bm_h(zi + 11.0), bm_h(zi + 23.0));
			float rad = 0.12 + 0.18 * bm_h(zi + 31.0);
			m = max(m, 0.7 * nah * (1.0 - smoothstep(rad - 0.08, rad + 0.08, length(fract(q) - mitte))));
		}
	}
	return m;
}
