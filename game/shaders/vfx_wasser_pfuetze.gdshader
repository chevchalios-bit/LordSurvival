// VFX: nasser Fleck mit Wellen unter Hydranten-Wasser. Waagerechte Fläche (PlaneMesh), unregelmäßiger Rand aus Rauschen,
// dunkler spiegelnder Film, Ringwellen (stark: Dauerwellen um den Aufprallpunkt mit Schaumring; leicht: zufällige Tropfenringe).
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, specular_schlick_ggx, shadows_disabled;

instance uniform float grow = 1.0;      // 0..1 Ausbreitung des Flecks
instance uniform float strong = 1.0;    // 1 Strahl, 0 Tropfen
instance uniform float seed = 0.0;
instance uniform vec2 flow_dir = vec2(1.0, 0.0);   // Fließrichtung des Aufpralls (Welt x,z), Schaum und Fleck laufen davon weg
uniform float radius_m = 1.4;           // Halbmesser bei grow = 1 (die PlaneMesh ist 2*radius_m breit)
uniform vec3 wet_color : source_color = vec3(0.035, 0.04, 0.045);

float h21(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float n21(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y);
}
// Höhe einer Ringwelle: Mitte c (Meter), Alter a (s)
float ring(vec2 p, vec2 c, float a, float amp) {
	float d = length(p - c);
	float front = a * 0.55;
	float w = exp(-pow((d - front) * 6.0, 2.0));
	return sin((d - front) * 24.0) * w * amp * exp(-a * 1.1) * step(0.0, a);
}

void fragment() {
	vec2 p = (UV - 0.5) * 2.0 * radius_m;      // Meter, Mitte = Aufprallpunkt
	vec2 fd = normalize(flow_dir + vec2(0.0001));
	vec2 fp = vec2(dot(p, fd), dot(p, vec2(-fd.y, fd.x)));   // längs / quer zum Fluss
	float d = length(vec2((fp.x - 0.12 * strong) * 0.8, fp.y));       // Ellipse, in Fließrichtung gestreckt
	float d0 = length(p);
	float R = radius_m * 0.8 * mix(0.25, 1.0, grow);
	float edge = n21(p * 3.1 + seed) * 0.45 + n21(p * 7.7 + seed * 2.0) * 0.2;
	float wet = 1.0 - smoothstep(R * 0.55, R * (1.0 + edge * 0.55), d * (1.0 + edge * 0.35));
	// Wellen
	float h = 0.0;
	if (strong > 0.5) {
		h += ring(p, vec2(0.0), mod(TIME, 0.9), 1.0) + ring(p, vec2(0.0), mod(TIME + 0.45, 0.9), 1.0);
		h += ring(p + vec2(0.1, 0.0), vec2(0.0), mod(TIME * 1.3 + 0.2, 0.7), 0.5);
	} else {
		for (int i = 0; i < 4; i++) {
			float per = 1.1 + float(i) * 0.35;
			float k = floor(TIME / per + float(i) * 3.0);
			vec2 c = (vec2(h21(vec2(k, float(i) + seed)), h21(vec2(float(i) + 7.0, k + seed))) - 0.5) * R * 1.0;
			h += ring(p, c, fract(TIME / per + float(i) * 3.0) * per, 0.8);
		}
	}
	vec2 gr = vec2(dFdx(h), dFdy(h)) * 5.0;
	NORMAL = normalize(mat3(VIEW_MATRIX) * normalize(vec3(-gr.x * 0.5, 1.0, -gr.y * 0.5)));
	// Schaumring am Aufprall (nur stark): weiß, körnig, pulsierend
	float fr = 0.0;
	if (strong > 0.5) {
		float rr = 0.14 + 0.03 * sin(TIME * 7.0);
		fr = (1.0 - smoothstep(0.0, 0.1, abs(d0 - rr))) * n21(p * 22.0 + TIME * 3.0) * 0.6;
		// breite weiße Schaumfläche, die sich flach ausbreitet (Referenzfotos: Schaumteppich am Aufprall)
		float sheet = 1.0 - smoothstep(0.05, 0.34 + 0.04 * sin(TIME * 2.0), d);
		fr += sheet * smoothstep(0.25, 0.6, n21(vec2(fp.x * 3.0 - TIME * 1.6, fp.y * 14.0)) * 0.65 + n21(vec2(fp.x * 9.0 - TIME * 2.5, fp.y * 31.0 + seed)) * 0.45);
	}
	fr = clamp(fr, 0.0, 1.0) * wet * 0.75;
	ALBEDO = mix(wet_color, vec3(0.9, 0.93, 0.95), fr);
	ROUGHNESS = mix(0.08, 0.7, fr);
	SPECULAR = 0.8;
	ALPHA = clamp(wet * 0.4 + fr * 0.55, 0.0, 0.85) * (1.0 - smoothstep(0.85, 1.0, d / radius_m));
}
