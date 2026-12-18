// Rinde der Scan-Bäume (Birken, Fichten; Kapitel 04a, Stufe 5/5b). Eigener Shader ohne jede ALPHA-Ausgabe:
// Im gemeinsamen baum_scan.gdshader schaltet das Laub-ALPHA (Schwelle/Kante) das ganze Material auf Alpha-Kante,
// der Stamm wurde dadurch in der Vorschau teils durchsichtig (17.12., Horizont durch den Stamm sichtbar).
shader_type spatial;
render_mode diffuse_burley;

uniform bool is_laub = false;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D smra_tex : hint_default_white, filter_linear_mipmap, repeat_enable;
uniform float normal_staerke = 0.8;
uniform float alpha_schwelle = 0.42;
uniform float baum_hoehe = 20.0;      // Bezugshöhe für das Wiegen (Modellmaß)
uniform float wind_strength = 1.0;
uniform vec2 wind_dir = vec2(0.8, 0.6);
uniform float uv_kachel = 1.0;
uniform vec3 laub_ton = vec3(1.0);
uniform float mip_deckung = 0.25;
uniform float farbe_anteil = 0.35;  // wie stark die Eckfarbe (Kronenschatten) die Rinde tönt   // Alpha-Zuschlag je Mip-Stufe (Birkenlaub 0,25; Astkarten weniger, sonst Kleckse)

varying float reach;
varying vec3 var_col;

void vertex() {
	vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 origin = MODEL_MATRIX[3].xyz;
	float h = max(0.0, VERTEX.y) / baum_hoehe;
	reach = is_laub ? COLOR.a : 0.0;
	var_col = COLOR.rgb;   // Eckfarbe 1 × Instanzfarbe (MultiMesh)
	float ph = dot(origin.xz, vec2(0.071, 0.053));
	float sway = sin(TIME * 0.8 + ph) * 0.6 + sin(TIME * 1.5 + ph * 1.3) * 0.3;
	float flutter = sin(TIME * 7.1 + dot(wp, vec3(1.7, 2.3, 1.1))) * 0.5 + sin(TIME * 10.3 + wp.y * 3.0) * 0.3;
	vec2 d = normalize(wind_dir);
	float bend = h * h * (0.35 + 0.2 * sway) * wind_strength;
	float tip = is_laub ? reach * (0.3 + h) * 0.05 * flutter * wind_strength : 0.0;
	VERTEX.xz += (inverse(mat3(MODEL_MATRIX)) * vec3(d.x, 0.0, d.y)).xz * (bend + tip);
	VERTEX.y += tip * 0.5;
}

void fragment() {
	vec2 uv = UV * uv_kachel;
	vec4 a = texture(albedo_tex, uv);
	vec4 s = texture(smra_tex, uv);
	ALBEDO = a.rgb * mix(vec3(1.0), var_col, farbe_anteil);   // Rinde nur leicht getönt (Eckfarbe = Kronenschatten)
	NORMAL_MAP = texture(normal_tex, uv).rgb;
	NORMAL_MAP_DEPTH = normal_staerke;
	ROUGHNESS = clamp(s.b, 0.35, 1.0);
	SPECULAR = 0.35;
	AO = s.a;
	AO_LIGHT_AFFECT = 0.25;
}
