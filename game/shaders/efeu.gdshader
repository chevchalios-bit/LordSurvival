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

// Abstand (m) zum nächsten Trieb: Triebe alle 0,35 m, leicht gewunden (gleiche Formel wie die sichtbaren Ranken)
float trieb_abstand(vec2 p) {
	float x = p.x + sin(p.y * 2.3 + floor(p.x / 0.35) * 2.0) * 0.07 + (vn(vec2(p.y * 1.5, floor(p.x / 0.35))) - 0.5) * 0.12;
	return abs(fract(x / 0.35) - 0.5) * 0.35;
}

// Wuchsform 0..1 an einer Stelle in m (y nach unten): von unten dicht, oben ausgefranst; seitlich ausgefranst
float wuchs(vec2 p) {
	vec2 uv = p / groesse;
	float rand_o = 0.25 + 0.5 * vn(vec2(p.x * 1.3, 3.0));
	return smoothstep(rand_o, rand_o + 0.35, uv.y) * smoothstep(0.0, 0.3, uv.x + (vn(vec2(p.y * 2.5, 1.0)) - 0.5) * 0.25) * smoothstep(0.0, 0.3, 1.0 - uv.x + (vn(vec2(p.y * 2.5, 7.0)) - 0.5) * 0.25);
}

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float t = TIME * 1.3 + wpos.x * 0.7 + wpos.z * 0.5;
	VERTEX += NORMAL * (sin(t) * 0.6 + sin(t * 2.3) * 0.4) * wind * UV.y;
}

void fragment() {
	vec2 p = UV * groesse;                       // m, y nach unten
	// Wuchsform: von unten dicht, oben ausgefranst; seitlich ausgefranst (kein gerader Rand)
	float form = wuchs(p);
	float deck = dichte * form * (0.75 + 0.5 * vn(p * 1.7)) * step(0.06, form);   // kein Blatt ohne Trieb (Bild-QS R2)
	// Blätter (Bild-QS: Punktklecks): drei Lagen, hinten dunkler (Eigenschatten), Blatt dreilappig wie Efeu, 6–9 cm groß.
	// Blätter größer als die Zelle (3×3-Nachbarsuche), damit sie sich überlappen und eine geschlossene Decke bilden.
	float a = 0.0; vec3 farbe = vec3(0.0); vec2 kipp = vec2(0.0);
	for (int k = 2; k >= 0; k--) {                                   // hinten zuerst, vordere Lage überschreibt
		vec2 q = p / 0.055 + float(k) * vec2(0.37, 0.53);
		vec2 c0 = floor(q);
		float best = 1e5; vec2 bc = vec2(0.0); vec2 bb = vec2(0.0); float bl = 1.0;
		for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
			vec2 c = c0 + vec2(float(i), float(j));
			vec2 h = h2(c + float(k) * 17.0);
			// Bild-QS R2: keine frei schwebenden Blätter. Wo der Bewuchs licht wird (oben, Ränder), nur noch Blätter am Trieb.
			vec2 pc = (c + 0.5 - float(k) * vec2(0.37, 0.53)) * 0.055;
			float lose = 1.0 - smoothstep(0.15, 0.4, deck);
			float am_trieb = 1.0 - smoothstep(0.03, 0.07, trieb_abstand(pc));
			if (h.x > deck * (1.0 + 0.25 * float(k)) * mix(1.0, am_trieb * 1.6, lose)) continue;
			if (wuchs(pc) < 0.08) continue;                      // Entscheidung auch am Blattort (Zelle), nicht nur am Pixel: kein Blatt über dem Bewuchs
			vec2 f = q - c - 0.5 - (h2(c + 5.0) - 0.5) * 0.7;
			float w = (h.y - 0.5) * 2.2 + 3.14159;               // Spitze überwiegend nach unten
			vec2 r = mat2(vec2(cos(w), sin(w)), vec2(-sin(w), cos(w))) * f;
			float s = 0.62 + 0.3 * h2(c + 9.0).x;
			vec2 b = r / s;
			float l0 = length((b - vec2(0.0, 0.18)) * vec2(1.25, 0.8)) - 0.42;
			float l1 = length((b - vec2(0.33, -0.08)) * vec2(1.0, 1.25)) - 0.30;
			float l2 = length((b - vec2(-0.33, -0.08)) * vec2(1.0, 1.25)) - 0.30;
			float blatt = min(l0, min(l1, l2));
			blatt = max(blatt, -(length(b - vec2(0.0, -0.42)) - 0.12));
			float prio = h2(c + 41.0).x;                       // welches Blatt oben liegt
			if (blatt < 0.0 && prio < best) { best = prio; bc = c; bb = b; bl = blatt; }
		}
		if (best < 1e4) {
			a = 1.0;
			float ton = h2(bc + 23.0).x;
			vec3 gruen = mix(vec3(0.018, 0.036, 0.010), vec3(0.050, 0.082, 0.022), ton);
			gruen = mix(gruen, vec3(0.085, 0.072, 0.030), step(0.92, ton) * 0.6);
			float ader = (1.0 - smoothstep(0.0, 0.035, abs(bb.x))) + (1.0 - smoothstep(0.0, 0.03, abs(abs(bb.x) - 0.7 * (bb.y + 0.1))));
			float lage = 0.5 + 0.25 * float(2 - k) ;                // vordere Lage (k = 0) am hellsten
			// Rand zum darunterliegenden Blatt dunkel (Kontaktschatten)
			farbe = gruen * lage * (1.0 - 0.3 * min(ader, 1.0)) * mix(0.6, 1.0, smoothstep(0.0, 0.15, -bl));
			kipp = (h2(bc + 61.0) - 0.5) * 0.9 + vec2(bb.x * 0.6, 0.0);
		}
	}
	// Ranken: dünne, leicht gewundene Stängel von unten
	float ranke = (1.0 - smoothstep(0.004, 0.008, trieb_abstand(p))) * step(0.05, form);
	if (a < 0.5 && ranke > 0.5) { a = 1.0; farbe = vec3(0.06, 0.045, 0.03); }
	if (a < 0.5) discard;
	ALBEDO = farbe;
	ROUGHNESS = 0.55;
	SPECULAR = 0.35;
	NORMAL = normalize(NORMAL + TANGENT * kipp.x + BINORMAL * kipp.y);
	BACKLIGHT = vec3(0.12, 0.18, 0.05);
}
