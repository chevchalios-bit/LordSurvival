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

float hash2(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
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
