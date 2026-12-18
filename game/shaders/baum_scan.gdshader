// Scan-Bäume (Kapitel 04a/04b, Stufe 5 Endgrafik): Birken aus FC_BirchTreeSample. Rinde und Laub mit Atlas-Texturen,
// Wind wie foliage.gdshader (ganze Krone wiegt, Blattränder zittern). COLOR.a = Abstand von der Stammachse (0..1),
// Instanzfarbe (MultiMesh) = leichte Farbvarianz je Baum.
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
uniform float durchlicht = 1.0;     // Anteil Durchlicht (Birkenblatt 1; Fichtennadeln dick → weniger)
uniform float kante_aus = 0.0;      // >0: Karten, die fast kantig zur Kamera stehen, ausblenden (keine Schmierstreifen)   // Alpha-Zuschlag je Mip-Stufe (Birkenlaub 0,25; Astkarten weniger, sonst Kleckse)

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
	ALBEDO = a.rgb * (is_laub ? var_col * laub_ton : mix(vec3(1.0), var_col, 0.35));   // Rinde nur leicht getönt
	NORMAL_MAP = texture(normal_tex, uv).rgb;
	NORMAL_MAP_DEPTH = normal_staerke;
	ROUGHNESS = clamp(s.b, is_laub ? 0.55 : 0.35, 1.0);
	SPECULAR = is_laub ? 0.2 : 0.35;
	AO = s.a;
	AO_LIGHT_AFFECT = 0.25;
	if (is_laub) {
		// Alpha in kleinen Mips bleibt erhalten (sonst verschwinden die Blätter ab ~80 m, Bild-QS R2):
		// je Mip-Stufe +25 % Deckung, dazu am Kronenrand die Kante scharf halten
		float mip = max(0.0, textureQueryLod(albedo_tex, uv).x);
		ALPHA = a.a * (1.0 + mip * mip_deckung);
		ALPHA_SCISSOR_THRESHOLD = alpha_schwelle;
		ALPHA_ANTIALIASING_EDGE = alpha_schwelle;
		if (kante_aus > 0.0) {
			// Flächennormale aus der Geometrie (die Eckennormale ist nach außen gebogen): flach angesehene Karten blenden aus
			vec3 ng = normalize(cross(dFdx(VERTEX), dFdy(VERTEX)));
			ALPHA *= smoothstep(0.02, kante_aus, abs(dot(ng, VIEW)));
		}
		BACKLIGHT = a.rgb * vec3(0.55, 0.65, 0.3) * (0.4 + 0.6 * reach) * durchlicht;   // Licht scheint durch die Blätter
		AO = mix(0.55, 1.0, reach) * s.a;
	}
}
