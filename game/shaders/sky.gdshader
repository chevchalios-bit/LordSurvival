shader_type sky;
// Eigener Himmel (M6-03): Verlauf, Sonne mit Hof, ziehende Wolken nach Bewölkung, Sterne und Mond in der Nacht.
uniform vec3 top_color = vec3(0.20, 0.36, 0.62);
uniform vec3 horizon_color = vec3(0.66, 0.70, 0.74);
uniform vec3 ground_color = vec3(0.12, 0.12, 0.12);
uniform vec3 sun_tint = vec3(1.0, 0.95, 0.88);
uniform float cloud_cover : hint_range(0.0, 1.0) = 0.3;
uniform float rain : hint_range(0.0, 1.0) = 0.0;
uniform float daylight : hint_range(0.0, 1.0) = 1.0;
uniform float energy = 1.0;
uniform vec2 wind = vec2(0.006, 0.0025);
// Endgrafik (Master v19 04b Tageslicht, Nachtrag M Z3): geschichtete Wolken (hohe Schleierwolken über den Haufenwolken),
// tiefe Sonne färbt Wolkenunterseiten und Horizont warm. cloud_layers 0 = einfach (wie bisher), 1 = geschichtet.
uniform float cloud_layers : hint_range(0.0, 1.0) = 1.0;
uniform float sun_low : hint_range(0.0, 1.0) = 0.0;   // 0 Sonne hoch, 1 Sonne am Horizont

// Gitter-Hash als Ganzzahl-Hash (PCG2D). Vorher fract(p * 123.34): für ganzzahlige Gitterpunkte ist das i * 0,34 mod 1,
// also linear im Gitter → Rauschwerte entlang Geraden korreliert → Schleierwolken mit geraden Facettenkanten und
// sternförmigen Kreuzungen (Lords Fund 15.12. auf den Tageslauf-Bildern 515–518).
float hash2(vec2 p) {
	uvec2 v = uvec2(ivec2(floor(p)) + ivec2(32768));
	v = v * 1664525u + 1013904223u;
	v.x += v.y * 1664525u; v.y += v.x * 1664525u;
	v ^= v >> 16u;
	v.x += v.y * 1664525u; v.y += v.x * 1664525u;
	v ^= v >> 16u;
	return float(v.x ^ v.y) * (1.0 / 4294967296.0);
}
float vnoise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash2(i), hash2(i + vec2(1, 0)), f.x), mix(hash2(i + vec2(0, 1)), hash2(i + vec2(1, 1)), f.x), f.y);
}
float fbm(vec2 p, int oct) {
	float a = 0.5, s = 0.0;
	for (int i = 0; i < 6; i++) {
		if (i >= oct) break;
		s += a * vnoise(p);
		p = mat2(vec2(1.6, 1.2), vec2(-1.2, 1.6)) * p;
		a *= 0.5;
	}
	return s;
}

void sky() {
	vec3 d = EYEDIR;
	float night = 1.0 - daylight;
	float up = max(d.y, 0.0);
	vec3 col = mix(horizon_color, top_color, pow(up, 0.45));
	if (d.y < 0.0) col = mix(horizon_color * 0.85, ground_color, smoothstep(0.0, 0.2, -d.y));

	vec3 L = LIGHT0_DIRECTION;
	float cs = dot(d, L);
	// Abendhof: breiter warmer Schein um die tiefe Sonne, zum Zenit hin schwächer (Mie-Streuung im Dunst)
	// golden statt rotstichig: Rot über bläulichem Grau ergab Mauve/Rosa (Z3 „unten orange, oben grau“)
	vec3 warm = sun_tint * vec3(1.0, 0.74, 0.42);
	// (nur mit Endgrafik-Wolken, damit „einfach“ exakt der alte Himmel bleibt)
	col += warm * (pow(max(cs, 0.0), 3.0) * 0.9 + pow(max(cs, 0.0), 24.0) * 0.8) * sun_low * daylight * (1.0 - up * 0.7) * (1.0 - cloud_cover * 0.5) * cloud_layers;
	// Horizontband um die Sonnenseite warm (Z3: Himmel unten orange, oben grau)
	// sonnenwärts kräftiger (Gegenseite bleibt grauer, wie im echten Abendhimmel)
	col = mix(col, col * vec3(1.24, 0.97, 0.74), cloud_layers * sun_low * daylight * (1.0 - smoothstep(0.0, 0.35, abs(d.y))) * (0.25 + 0.75 * pow(max(cs, 0.0), 1.5)));
	if (cloud_layers > 0.5 && d.y > 0.0) {
		// hohe Schleierwolken: gestreckt in Windrichtung, dünn, von der tiefen Sonne angestrahlt
		vec2 uc = d.xz / (d.y * 0.6 + 0.04) * 0.32 + TIME * wind * 1.7;
		uc = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * uc;
		float ci = fbm(uc * vec2(0.55, 2.6), AT_CUBEMAP_PASS ? 2 : 4);
		float cir = smoothstep(0.52, 0.86, ci) * 0.5 * (1.0 - cloud_cover * 0.75) * smoothstep(0.02, 0.22, d.y);
		vec3 ccol = mix(vec3(0.96, 0.97, 1.0), warm * 1.15, sun_low * 0.8) * (0.15 + 0.85 * daylight);
		ccol += warm * pow(max(cs, 0.0), 8.0) * 0.5 * daylight;
		col = mix(col, ccol, cir);
	}
	float density = 0.0;
	vec3 cloud_col = vec3(0.0);
	if (d.y > 0.0) {
		vec2 uv = d.xz / (d.y * 0.85 + 0.1) * 1.1 + TIME * wind;
		int oct = AT_CUBEMAP_PASS ? 3 : 5;
		float n = fbm(uv, oct);
		float n2 = fbm(uv + L.xz * 0.12, 3);
		float thr = mix(0.66, 0.30, cloud_cover);
		density = smoothstep(thr, thr + 0.22 + cloud_cover * 0.2, n) * smoothstep(0.0, 0.14, d.y);
		float lit = clamp(0.55 + (n - n2) * 2.6, 0.15, 1.0);
		vec3 dark = mix(vec3(0.46, 0.48, 0.52), vec3(0.26, 0.27, 0.30), max(rain, cloud_cover * 0.6));
		vec3 bright = mix(vec3(1.0), sun_tint, 0.5) * mix(1.0, 0.7, cloud_cover);
		cloud_col = mix(dark, bright, lit) * (0.12 + 0.88 * daylight);
		// tiefe Sonne: horizontnahe Wolken unten orange angestrahlt, höhere grau (Z3), zur Sonne hin stärker
		float lowsky = 1.0 - smoothstep(0.04, 0.5, d.y);
		vec3 under = warm * (0.55 + 0.65 * lit);
		cloud_col = mix(cloud_col, under, clamp(cloud_layers * sun_low * daylight * (0.35 + 0.65 * lowsky) * (0.55 + 0.6 * max(cs, 0.0)) * (1.0 - rain), 0.0, 0.85));
		cloud_col = mix(cloud_col, horizon_color, 1.0 - smoothstep(0.0, 0.25, d.y));   // Dunst am Horizont
		// Silberrand nahe der Sonne
		cloud_col += sun_tint * pow(max(cs, 0.0), 24.0) * 0.6 * daylight * (1.0 - density);
	}

	if (daylight > 0.02 && L.y > -0.05) {
		float halo = pow(max(cs, 0.0), 10.0) * 0.22 + pow(max(cs, 0.0), 300.0) * 0.8;
		col += sun_tint * halo * daylight * (1.0 - cloud_cover * 0.6);
		float disk = smoothstep(0.99986, 0.99992, cs);
		col += sun_tint * disk * 16.0 * daylight * (1.0 - density);
	}
	if (night > 0.3) {
		// Mond (das Nachtlicht steht dort, wo der Mond ist)
		float mdisk = smoothstep(0.99978, 0.99984, cs);
		float shade = 0.75 + 0.25 * vnoise((d.xz - L.xz) * 900.0);
		col += vec3(0.75, 0.78, 0.85) * (mdisk * shade * 1.6 + pow(max(cs, 0.0), 200.0) * 0.08) * night * (1.0 - density * 0.85);
		if (!AT_CUBEMAP_PASS && d.y > 0.0) {
			vec2 sc = vec2(atan(d.x, d.z), asin(d.y)) * 110.0;
			vec2 cell = floor(sc);
			float h = hash2(cell);
			vec2 f = fract(sc) - 0.5 - (vec2(hash2(cell + 7.1), hash2(cell + 3.7)) - 0.5) * 0.6;
			float star = step(0.975, h) * smoothstep(0.14, 0.0, length(f)) * (0.4 + 0.6 * hash2(cell + 1.3));
			star *= 0.75 + 0.25 * sin(TIME * (2.0 + h * 5.0) + h * 40.0);
			col += vec3(0.9, 0.92, 1.0) * star * 7.0 * smoothstep(0.3, 0.9, night) * smoothstep(0.0, 0.15, d.y) * (1.0 - density);
		}
	}
	col = mix(col, cloud_col, density * 0.97);
	COLOR = col * energy;
}
