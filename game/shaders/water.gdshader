shader_type spatial;
// Stehendes Wasser (M6-05): Wellen aus überlagerten Sinuszügen, Regenringe, Farbe nach Tiefe (UV.x = Abstand zum Ufer 0..1).
render_mode blend_mix, cull_disabled, depth_draw_opaque, specular_schlick_ggx;
uniform vec3 shallow_color = vec3(0.16, 0.15, 0.10);
uniform vec3 deep_color = vec3(0.025, 0.05, 0.05);
instance uniform float depth = 1.2;
uniform float rain : hint_range(0.0, 1.0) = 0.0;
uniform float wind = 1.0;
varying vec3 wp;

void vertex() { wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }

float h21(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

void fragment() {
	vec2 p = wp.xz;
	float t = TIME;
	vec2 g = vec2(0.0);
	// Wind: vier Wellenzüge
	vec2 d1 = normalize(vec2(0.8, 0.6)), d2 = normalize(vec2(-0.3, 0.95)), d3 = normalize(vec2(0.95, -0.25)), d4 = normalize(vec2(-0.7, -0.7));
	g += d1 * cos(dot(d1, p) * 1.9 + t * 1.3) * 0.018;
	g += d2 * cos(dot(d2, p) * 3.7 + t * 1.9) * 0.022;
	g += d3 * cos(dot(d3, p) * 6.3 + t * 2.6) * 0.018;
	g += d4 * cos(dot(d4, p) * 11.3 + t * 3.4) * 0.014;
	g *= wind;
	// Regenringe in Zellen von 0,6 m
	if (rain > 0.01) {
		vec2 cell = floor(p / 0.6);
		for (int k = 0; k < 4; k++) {
			vec2 c = cell + vec2(float(k % 2), float(k / 2)) - 0.5;
			float ph = fract(t * 0.9 + h21(c) * 7.0);
			vec2 ctr = (c + vec2(h21(c + 1.3), h21(c + 2.7))) * 0.6;
			vec2 v = p - ctr;
			float r = length(v);
			float ring = sin((r - ph * 0.35) * 60.0) * smoothstep(0.03, 0.0, abs(r - ph * 0.35)) * (1.0 - ph);
			g += normalize(v + 1e-4) * ring * 0.25 * rain;
		}
	}
	vec3 n = normalize(vec3(-g.x, 1.0, -g.y));
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);
	float s = clamp(UV.x, 0.0, 1.0);
	float dep = depth * (1.0 - s * s) * (1.0 - s * s);
	float k = clamp(dep / 1.2, 0.0, 1.0);
	ALBEDO = mix(shallow_color, deep_color, k);
	float fres = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 4.0);
	ALPHA = clamp(mix(0.45, 0.93, k) + fres * 0.3, 0.0, 1.0) * smoothstep(1.03, 0.96, s);
	ROUGHNESS = 0.04 + rain * 0.1;
	METALLIC = 0.0;
	SPECULAR = 0.6;
}
