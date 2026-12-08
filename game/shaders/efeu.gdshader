// Efeu-Matte (Musterhaus 8.12., Zielbilder Z35): prozedurale Blätter auf einer Fläche vor der Fassade, Alpha-Ausschnitt
// (kein Blend, keine Sortierfehler), zweiseitig, leichter Wind. UV: u quer 0..1, v 0 oben .. 1 unten; groesse = Fläche in m.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley;

uniform vec2 groesse = vec2(2.0, 3.0);
uniform float dichte : hint_range(0.0, 1.0) = 0.8;
uniform float wind = 0.015;

varying vec3 wpos;

vec2 h2(vec2 p) { p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3))); return fract(sin(p) * 43758.5453); }
float vn(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h2(i).x, h2(i + vec2(1, 0)).x, f.x), mix(h2(i + vec2(0, 1)).x, h2(i + vec2(1, 1)).x, f.x), f.y);
}

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float t = TIME * 1.3 + wpos.x * 0.7 + wpos.z * 0.5;
	VERTEX += NORMAL * (sin(t) * 0.6 + sin(t * 2.3) * 0.4) * wind * UV.y;
}

void fragment() {
	vec2 p = UV * groesse;                       // m, y nach unten
	// Wuchsform: von unten dicht, oben ausgefranst; seitlich weich auslaufend
	float rand_o = 0.25 + 0.5 * vn(vec2(p.x * 1.3, 3.0));
	float form = smoothstep(rand_o, rand_o + 0.35, UV.y) * smoothstep(0.0, 0.12, UV.x) * smoothstep(0.0, 0.12, 1.0 - UV.x);
	float deck = dichte * form * (0.75 + 0.5 * vn(p * 1.7));
	// Blätter: drei versetzte Zellraster (7 cm), je Zelle ein Blatt mit Zufallsdrehung; Blatt = Ellipse mit Spitze und zwei Lappen
	float a = 0.0; vec3 farbe = vec3(0.0); float nk = 0.0;
	for (int k = 0; k < 3; k++) {
		vec2 q = p / 0.07 + float(k) * vec2(0.33, 0.61);
		vec2 c = floor(q), f = fract(q) - 0.5;
		vec2 h = h2(c + float(k) * 17.0);
		if (h.x > deck * 1.15) continue;
		float w = (h.y - 0.5) * 2.4 + 3.14159;                   // Blätter hängen überwiegend nach unten
		vec2 r = mat2(vec2(cos(w), sin(w)), vec2(-sin(w), cos(w))) * (f - (h2(c + 5.0) - 0.5) * 0.25);
		float s = 0.42 + 0.16 * h2(c + 9.0).x;
		vec2 b = r / s;
		float ell = length(b * vec2(1.0, 0.85)) - 0.55 - 0.18 * smoothstep(-0.2, 0.4, -b.y) * (1.0 - abs(b.x) * 1.2);
		float lappen = min(length(b - vec2(0.38, 0.05)), length(b - vec2(-0.38, 0.05))) - 0.28;
		float blatt = min(ell, lappen);
		if (blatt < 0.0) {
			a = 1.0;
			float ton = h2(c + 23.0).x;
			vec3 gruen = mix(vec3(0.018, 0.040, 0.010), vec3(0.050, 0.080, 0.022), ton);
			gruen = mix(gruen, vec3(0.08, 0.07, 0.03), step(0.92, ton) * 0.6);
			float ader = 1.0 - smoothstep(0.0, 0.04, abs(b.x));
			farbe = gruen * (1.0 - 0.3 * ader) * (0.75 + 0.45 * smoothstep(-0.4, 0.0, blatt));
			nk = b.x * 0.6;
		}
	}
	// Ranken: dünne, leicht gewundene Stängel von unten
	float x = p.x + sin(p.y * 3.0 + floor(p.x / 0.35) * 2.0) * 0.04;
	float ranke = (1.0 - smoothstep(0.004, 0.008, abs(fract(x / 0.35) - 0.5) * 0.35)) * form;
	if (a < 0.5 && ranke > 0.5) { a = 1.0; farbe = vec3(0.06, 0.045, 0.03); }
	if (a < 0.5) discard;
	ALBEDO = farbe;
	ROUGHNESS = 0.55;
	SPECULAR = 0.35;
	NORMAL = normalize(NORMAL + TANGENT * nk);
	BACKLIGHT = vec3(0.12, 0.18, 0.05);
}
