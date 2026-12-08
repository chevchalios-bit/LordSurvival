// Laub für Busch und Unkraut (Musterhaus 8.12., GEGEN_STERIL S6/S8/S12, Zielbilder Z34–Z37): Kreuzquads mit prozeduralen Blättern
// bzw. Halmen, Alpha-Ausschnitt (kein Blend), zweiseitig, Wind. UV: u quer 0..1, v 0 oben .. 1 unten; groesse = Quad in m.
// modus 0 = Busch (ovale Blätter in 3 Lagen, Kuppelform, innen dunkler), 1 = Unkraut (Halme verschiedener Höhe, dazu Brennnessel-Stängel
// mit gezähnten Blattpaaren und vertrocknete Halme).
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley;

instance uniform vec2 groesse = vec2(1.0, 1.0);
uniform int modus = 0;
instance uniform float saat = 0.0;
uniform float wind = 0.04;
uniform vec3 gruen_dunkel = vec3(0.030, 0.050, 0.016);
uniform vec3 gruen_hell = vec3(0.085, 0.120, 0.035);

varying vec3 lpos;

vec2 h2(vec2 p) { p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3))); return fract(sin(p) * 43758.5453); }
float vn(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h2(i).x, h2(i + vec2(1, 0)).x, f.x), mix(h2(i + vec2(0, 1)).x, h2(i + vec2(1, 1)).x, f.x), f.y);
}

void vertex() {
	lpos = VERTEX;
	vec3 w = (MODEL_MATRIX * vec4(0.0, 0.0, 0.0, 1.0)).xyz;
	float t = TIME * 1.6 + w.x * 0.5 + w.z * 0.37;
	float hoch = clamp(VERTEX.y / max(groesse.y, 0.1), 0.0, 1.0);
	VERTEX.xz += vec2(sin(t), sin(t * 1.3 + 1.0)) * wind * hoch * hoch;
}

void fragment() {
	vec2 p = UV * groesse;          // m, y nach unten
	float y_oben = groesse.y - p.y; // Höhe über dem Boden in m
	float a = 0.0; vec3 farbe = vec3(0.0); vec2 kipp = vec2(0.0);
	if (modus == 0) {
		// Kuppel: Umriss als Halbellipse mit ausgefranstem Rand
		vec2 c = vec2(UV.x - 0.5, 1.0 - UV.y) * vec2(2.0, 1.0);
		float rand = 0.85 + 0.25 * (vn(vec2(atan(c.y, c.x) * 3.0 + saat, saat)) - 0.5) * 2.0;
		float r = length(c * vec2(1.0, 1.05));
		float form = 1.0 - smoothstep(rand - 0.25, rand, r);
		float innen = 1.0 - smoothstep(0.0, 0.8, r);      // Kern dunkel (Eigenschatten)
		for (int k = 2; k >= 0; k--) {
			vec2 q = p / 0.06 + float(k) * vec2(0.41, 0.29) + saat;
			vec2 c0 = floor(q);
			float best = 1e5; vec2 bc = vec2(0.0); vec2 bb = vec2(0.0); float bl = 1.0;
			for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
				vec2 cc = c0 + vec2(float(i), float(j));
				vec2 h = h2(cc + float(k) * 13.0);
				if (h.x > form * (0.85 + 0.1 * float(k))) continue;
				vec2 f = q - cc - 0.5 - (h2(cc + 3.0) - 0.5) * 0.8;
				float w = h.y * 6.2832;
				vec2 rr = mat2(vec2(cos(w), sin(w)), vec2(-sin(w), cos(w))) * f;
				float s = 0.65 + 0.35 * h2(cc + 7.0).x;
				vec2 b = rr / s;
				float blatt = length(b * vec2(1.0, 0.62)) - 0.45;   // oval, spitz
				blatt = max(blatt, abs(b.x) - 0.42 + b.y * 0.12);
				float prio = h2(cc + 31.0).x;
				if (blatt < 0.0 && prio < best) { best = prio; bc = cc; bb = b; bl = blatt; }
			}
			if (best < 1e4) {
				a = 1.0;
				float ton = h2(bc + 17.0).x;
				vec3 g = mix(gruen_dunkel, gruen_hell, ton);
				g = mix(g, vec3(0.09, 0.075, 0.03), step(0.94, ton) * 0.7);       // einzelne vergilbte Blätter
				float ader = 1.0 - smoothstep(0.0, 0.04, abs(bb.x));
				float lage = 0.5 + 0.25 * float(2 - k);
				farbe = g * lage * (1.0 - 0.25 * ader) * mix(0.6, 1.0, smoothstep(0.0, 0.12, -bl)) * mix(1.0, 0.65, innen);
				kipp = (h2(bc + 53.0) - 0.5) * 1.0;
			}
		}
		// Zweige im Inneren
		if (a < 0.5) {
			float x = UV.x - 0.5 + sin(y_oben * 9.0 + saat) * 0.02;
			float zw = 1.0 - smoothstep(0.004, 0.009, abs(fract(x * groesse.x / 0.18) - 0.5) * 0.18);
			if (zw > 0.5 && form > 0.3 && y_oben < groesse.y * 0.6) { a = 1.0; farbe = vec3(0.05, 0.04, 0.03); }
		}
	} else {
		// Unkraut: Halme (2 cm Raster, je Halm eigene Höhe und Biegung), Brennnessel-Stängel mit Blattpaaren, trockene Halme
		float x_rel = abs(UV.x - 0.5) * 2.0;
		float huelle = (1.0 - x_rel * x_rel * 0.6);               // außen kürzer
		for (int k = 0; k < 3; k++) {
			float sp = 0.018 + 0.008 * float(k);
			float xs = p.x / sp + float(k) * 0.5 + saat;
			float id = floor(xs);
			vec2 h = h2(vec2(id, float(k) * 9.0 + saat));
			float hoehe = groesse.y * huelle * (0.45 + 0.55 * h.x);
			if (y_oben > hoehe) continue;
			float t = y_oben / hoehe;
			float bieg = (h.y - 0.5) * 2.0 * t * t * 0.35 / sp;           // Spitze neigt sich
			float breite = 0.18 * (1.0 - t * 0.9) + 0.02;
			if (abs(fract(xs - bieg) - 0.5) < breite) {
				a = 1.0;
				float trocken = step(0.8, h2(vec2(id, 5.0 + saat)).x);
				vec3 g = mix(gruen_dunkel * 1.2, gruen_hell * 1.3, t * 0.7 + 0.3 * h.x);
				g = mix(g, vec3(0.16, 0.13, 0.07), trocken);
				farbe = g * mix(0.55, 1.0, t);
				kipp = vec2((fract(xs - bieg) - 0.5) * 2.0, 0.0);
			}
		}
		// Brennnessel: wenige Stängel, gegenständige gezähnte Blätter alle 6–9 cm
		float ns = 0.16;
		float nid = floor(p.x / ns + saat * 0.7);
		vec2 nh = h2(vec2(nid, 77.0 + saat));
		if (nh.x > 0.4) {
			float nhoehe = groesse.y * (0.7 + 0.3 * nh.y) * huelle;
			float sx = (nid + 0.5) * ns - saat * 0.7 * ns + (nh.y - 0.5) * 0.04 + sin(y_oben * 5.0 + nid) * 0.01;
			float dx = p.x - sx;
			if (y_oben < nhoehe && abs(dx) < 0.004) { a = 1.0; farbe = vec3(0.04, 0.05, 0.02); }
			float st = 0.075;
			float ki = floor(y_oben / st);
			float yl = y_oben - (ki + 0.5) * st;
			if (y_oben < nhoehe && y_oben > 0.08) {
				for (int s = -1; s <= 1; s += 2) {
					vec2 b = vec2(dx * float(s) - 0.035, yl + 0.012) / vec2(0.035, 0.022);
					float zahn = 0.08 * sin(atan(b.y, b.x) * 9.0);
					float bl = length(b) - 1.0 - zahn;
					if (bl < 0.0) { a = 1.0; farbe = mix(gruen_dunkel, gruen_hell, 0.6) * (0.7 + 0.3 * smoothstep(-0.6, 0.0, bl)) * (1.0 - 0.3 * (1.0 - smoothstep(0.0, 0.08, abs(b.y)))); kipp = vec2(float(s) * 0.5, 0.3); }
				}
			}
		}
	}
	if (a < 0.5) discard;
	ALBEDO = farbe;
	ROUGHNESS = 0.6;
	SPECULAR = 0.3;
	NORMAL = normalize(NORMAL + TANGENT * kipp.x + BINORMAL * kipp.y);
	BACKLIGHT = vec3(0.10, 0.15, 0.04);
}
