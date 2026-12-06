// VFX-Rolle, Stufe V4 (Master v18 10f, Board M2-29): Flammen einer Feuerstelle (Kamin, später Lagerfeuer).
// Flammenkarten drehen sich um die Hochachse zur Kamera (nie hochkant sichtbar, Bild-QS P1 „Kartenkante als Strich“) und
// blenden bei steilem Blick von oben aus; dann übernimmt eine Draufsicht-Karte (top = 1) mit radialen Zungen (P1 „Fächer von oben“).
// Die Flamme entsteht nur im Shader (kein Textur-Atlas):
// nach oben laufendes Rauschen, Zungen lösen sich ab, Farbe nach Temperatur (unten gelbweiß, außen orange, Spitzen dunkelrot).
// Additiv und unbeleuchtet: keine Schatten, keine Tiefe schreiben, die Kosten sind nur Überzeichnung auf kleiner Fläche.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform float intensity = 1.0;      // 0..1 Feuerstärke (Brennstoffmenge): Höhe und Helligkeit
uniform float speed = 1.0;
uniform float top = 0.0;          // 0 = seitliche Flammenkarte (Hochachsen-Billboard), 1 = Draufsicht-Karte (volles Billboard)
uniform vec3 col_core : source_color = vec3(1.0, 0.86, 0.55);
uniform vec3 col_mid : source_color = vec3(1.0, 0.45, 0.08);
uniform vec3 col_tip : source_color = vec3(0.55, 0.08, 0.01);

varying float v_seed;
varying float v_vis;

float f_hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float f_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(f_hash(i), f_hash(i + vec2(1, 0)), f.x), mix(f_hash(i + vec2(0, 1)), f_hash(i + vec2(1, 1)), f.x), f.y);
}
float f_fbm(vec2 p) { return f_noise(p) * 0.55 + f_noise(p * 2.1 + 3.7) * 0.3 + f_noise(p * 4.3 + 7.1) * 0.15; }

void vertex() {
	v_seed = fract(MODEL_MATRIX[3].x * 7.31 + MODEL_MATRIX[3].z * 3.17 + MODEL_MATRIX[3].y * 1.3);
	vec3 view = normalize(CAMERA_POSITION_WORLD - NODE_POSITION_WORLD);
	float up = abs(view.y);
	vec3 o = MODEL_MATRIX[3].xyz;
	if (top < 0.5) {
		vec3 z = normalize(vec3(view.x, 0.0, view.z) + vec3(1e-4, 0.0, 0.0));
		vec3 x = normalize(cross(vec3(0.0, 1.0, 0.0), z));
		MODELVIEW_MATRIX = VIEW_MATRIX * mat4(vec4(x, 0.0), vec4(0.0, 1.0, 0.0, 0.0), vec4(z, 0.0), vec4(o, 1.0));
		v_vis = 1.0 - smoothstep(0.62, 0.9, up);
	} else {
		MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0], INV_VIEW_MATRIX[1], INV_VIEW_MATRIX[2], vec4(o, 1.0));
		v_vis = smoothstep(0.5, 0.85, up);
	}
	MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
}

float top_flame(vec2 uv, float t, float s) {
	// Draufsicht: Glutkern hell, Zungen laufen radial nach außen und reißen ab
	vec2 q = (uv - 0.5) * 2.0; float r = length(q); float a = atan(q.y, q.x);
	float n = f_fbm(vec2(a * 2.2 + s, r * 2.5 - t * 2.4));
	float n2 = f_fbm(vec2(a * 4.5 - s, r * 5.0 - t * 3.6));
	return (1.0 - smoothstep(0.25, 0.95, r + (n - 0.5) * 0.8)) * smoothstep(0.35, 0.6, n + n2 * 0.4 + (1.0 - r) * 0.45 - 0.2);
}

void fragment() {
	if (top > 0.5) {
		float tm = top_flame(UV, TIME * speed, v_seed * 17.0);
		float r = length(UV - 0.5) * 2.0;
		float temp = clamp(tm * (1.25 - r), 0.0, 1.0);
		vec3 c = mix(col_tip, col_mid, smoothstep(0.08, 0.45, temp));
		c = mix(c, col_core, smoothstep(0.55, 0.95, temp));
		ALBEDO = c * tm * mix(0.25, 0.85, intensity) * v_vis;
	} else {
	vec2 uv = vec2(UV.x, 1.0 - UV.y);           // y = 0 unten (Glutbett), 1 oben
	float t = TIME * speed;
	float s = v_seed * 17.0;
	// Bewegung: Rauschen steigt auf, seitlich leicht verwirbelt
	float wob = (f_noise(vec2(uv.y * 3.0 - t * 1.3, s)) - 0.5) * 0.22 * uv.y;
	float n = f_fbm(vec2(uv.x * 3.2 + wob * 4.0 + s, uv.y * 2.4 - t * 2.1));
	float n2 = f_fbm(vec2(uv.x * 6.0 - s, uv.y * 5.0 - t * 3.3));
	// Umriss: unten breit, nach oben schmal; Höhe flackert mit dem Rauschen
	float h = mix(0.45, 1.0, intensity) * (0.72 + 0.28 * f_noise(vec2(t * 0.9, s)));
	float y = uv.y / h;
	float w = 0.4 * pow(max(1.0 - y, 0.0), 0.8) + 0.015;
	float dx = abs(uv.x - 0.5 + wob) / w;
	float body = (1.0 - smoothstep(0.55, 1.0, dx + (n - 0.5) * 0.7));
	// Zungen: oben löst sich die Flamme in einzelne Fetzen auf
	float tongues = smoothstep(0.42, 0.66, n + n2 * 0.45 + (1.0 - y) * 0.5 - 0.25);
	float m = body * tongues * smoothstep(0.0, 0.06, uv.y) * (1.0 - smoothstep(0.7, 1.0, y));
	// Temperatur: Kern unten-mitte heiß, außen und oben kühler
	float temp = clamp(m * (1.15 - y * 0.8) * (1.2 - dx * 0.6), 0.0, 1.0);
	vec3 c = mix(col_tip, col_mid, smoothstep(0.08, 0.45, temp));
	c = mix(c, col_core, smoothstep(0.55, 0.95, temp));
	ALBEDO = c * m * mix(0.25, 0.85, intensity) * v_vis;
	}
}
