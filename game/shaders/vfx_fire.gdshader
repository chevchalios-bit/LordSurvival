// VFX-Rolle, Stufe V4 (Master v18 10f, Board M2-29): Flammen einer Feuerstelle (Kamin, später Lagerfeuer).
// Drei gekreuzte, senkrechte Flächen je Flammengruppe; die Flamme entsteht nur im Shader (kein Textur-Atlas):
// nach oben laufendes Rauschen, Zungen lösen sich ab, Farbe nach Temperatur (unten gelbweiß, außen orange, Spitzen dunkelrot).
// Additiv und unbeleuchtet: keine Schatten, keine Tiefe schreiben, die Kosten sind nur Überzeichnung auf kleiner Fläche.
shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

uniform float intensity = 1.0;      // 0..1 Feuerstärke (Brennstoffmenge): Höhe und Helligkeit
uniform float speed = 1.0;
uniform vec3 col_core : source_color = vec3(1.0, 0.86, 0.55);
uniform vec3 col_mid : source_color = vec3(1.0, 0.45, 0.08);
uniform vec3 col_tip : source_color = vec3(0.55, 0.08, 0.01);

varying float v_seed;

float f_hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float f_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(f_hash(i), f_hash(i + vec2(1, 0)), f.x), mix(f_hash(i + vec2(0, 1)), f_hash(i + vec2(1, 1)), f.x), f.y);
}
float f_fbm(vec2 p) { return f_noise(p) * 0.55 + f_noise(p * 2.1 + 3.7) * 0.3 + f_noise(p * 4.3 + 7.1) * 0.15; }

void vertex() {
	v_seed = fract(MODEL_MATRIX[0].x * 7.31 + MODEL_MATRIX[2].x * 3.17 + MODEL_MATRIX[3].x * 1.3 + MODEL_MATRIX[3].z * 2.1);
}

void fragment() {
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
	ALBEDO = c * m * mix(0.25, 0.85, intensity);
}
