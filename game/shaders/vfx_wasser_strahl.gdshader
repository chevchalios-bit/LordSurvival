// VFX: Wasserstrahl aus beschädigten Hydranten (Bogen unter Schwerkraft), AAA-Optik ohne Fluid-Simulation.
// Ein Schlauchnetz (Querschnitt x Länge) wird im Vertex-Shader auf die Wurfparabel gelegt: Ort = Start + Richtung*v*t + g*t²/2.
// Fragment: Lichtbrechung des Hintergrunds, Fresnel-Glanz, Luftblasen und Schaumstreifen, Zerfall in Tropfen zum Ende hin.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_back, specular_schlick_ggx, shadows_disabled;

instance uniform vec3 jet_dir = vec3(0.0, 0.0, 1.0);   // Weltrichtung (normiert)
instance uniform float speed = 5.0;                      // m/s
instance uniform float t_end = 0.8;                      // Flugzeit bis zum Boden (s)
instance uniform float radius0 = 0.03;                   // Strahlradius an der Öffnung (m)
instance uniform float seed = 0.0;
uniform float gravity = 9.81;
uniform float breakup_start = 0.5;      // ab hier zerfällt der Strahl in Tropfen (Anteil der Flugzeit)
uniform vec3 water_tint : source_color = vec3(0.66, 0.78, 0.84);
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform float refraction = 0.04;
uniform float shell = 0.0;             // 1 = äußere Hülle: fransiger Sprühnebel um den Kern

varying float v_t;
varying vec3 v_vel;

float h21(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float n21(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h21(i), h21(i + vec2(1, 0)), f.x), mix(h21(i + vec2(0, 1)), h21(i + vec2(1, 1)), f.x), f.y);
}

void vertex() {
	float u = UV.y;                         // 0 Öffnung .. 1 Aufprall
	float t = u * t_end;
	vec3 g = vec3(0.0, -gravity, 0.0);
	vec3 pos = jet_dir * speed * t + 0.5 * g * t * t;
	vec3 vel = jet_dir * speed + g * t;
	vec3 tang = normalize(vel);
	vec3 side = normalize(cross(tang, abs(tang.y) > 0.95 ? vec3(1, 0, 0) : vec3(0, 1, 0)));
	vec3 up2 = cross(side, tang);
	// Querschnitt in UV.x als Winkel; Strahl verjüngt sich kurz (Kontraktion), dann streut er auf
	float ang = UV.x * 6.2831853;
	float r = radius0 * (1.0 - 0.25 * smoothstep(0.0, 0.2, u)) * (1.0 + 1.3 * smoothstep(0.15, 1.0, u));
	r *= 1.0 + 0.12 * sin(t * 40.0 + seed * 9.0 + ang * 2.0) * smoothstep(0.1, 0.6, u);   // Wellen im Strahl
	r *= mix(1.0, 0.75 + 0.5 * n21(vec2(u * 14.0 + seed, 1.0)), shell);
	vec3 radial = side * cos(ang) + up2 * sin(ang);
	VERTEX = pos + radial * r;
	NORMAL = radial;
	v_t = u;
	v_vel = vel;
}

void fragment() {
	float u = v_t;
	float flow = length(v_vel);
	// Längsstreifen: Rauschen gestreckt entlang des Strahls, wandert mit der Strömung
	vec2 q = vec2(UV.x * 7.0 + seed, u * t_end * speed * 1.6 - TIME * speed * 0.9);
	float n1 = n21(q * vec2(1.0, 0.55));
	float n2 = n21(q * vec2(2.3, 1.4) + 4.7);
	float aer = smoothstep(0.32, 0.68, n1 * 0.6 + n2 * 0.4 + u * 0.35);        // Luftblasen und Schaum
	// Zerfall: nach breakup_start reißt der Strahl in Tropfen auf (Schwelle steigt mit u)
	float br = smoothstep(breakup_start, 1.0, u);
	float lump = n21(vec2(UV.x * 5.0 + seed, u * 46.0 - TIME * speed * 1.7));
	float mask = 1.0 - br * smoothstep(0.25, 0.75, lump + br * 0.35);
	mask *= 1.0 - smoothstep(0.96, 1.0, u);
	mask *= smoothstep(0.0, 0.03, u);
	// Fresnel und Brechung
	float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 3.0);
	vec2 off = (NORMAL.xy + vec2(n1 - 0.5, n2 - 0.5) * 0.4) * refraction;
	vec3 bg = textureLod(screen_tex, SCREEN_UV + off, 0.0).rgb;
	vec3 foam = vec3(0.92, 0.95, 0.97);
	ALBEDO = mix(water_tint * 0.6, foam, aer * 0.95);
	EMISSION = bg * water_tint * (1.0 - aer) * 0.7 + foam * aer * 0.18;
	ROUGHNESS = mix(0.04, 0.55, aer);
	SPECULAR = 0.9;
	METALLIC = 0.0;
	// Kern: dicht und weiß in der Mitte; Rand fransig und halbtransparent (Schwelle aus Rauschen), Auflösung in Nebel zum Ende
	float core = clamp(dot(NORMAL, VIEW), 0.0, 1.0);
	float frayN = n21(vec2(UV.x * 9.0 + seed, u * 30.0 - TIME * speed * 1.3));
	float edge = smoothstep(0.05 + u * 0.3, 0.5, core + (frayN - 0.5) * (0.4 + u));
	float a = (0.4 + 0.4 * fres + aer * 0.35) * mask * mix(edge, 1.0, 0.2);
	if (shell > 0.5) {
		float mist = smoothstep(0.35, 0.8, frayN + n21(vec2(UV.x * 4.0, u * 12.0 - TIME * 2.0)) * 0.4 - 0.2) * mask;
		ALBEDO = foam; EMISSION = foam * 0.2; ROUGHNESS = 0.9;
		a = mist * (0.10 + 0.34 * u) * (0.4 + 0.6 * core);
	}
	ALPHA = clamp(a, 0.0, 1.0);
}
