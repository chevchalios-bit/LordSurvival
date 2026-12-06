// Bäume (Kapitel 04a/04b, M6): Rinde und Laub mit Wind. Eckfarbe = Grundton (Alpha = Abstand vom Stamm 0..1),
// Instanzfarbe = Farbvarianz je Baum. Wind: langsames Wiegen der ganzen Krone, schnelles Zittern an den Spitzen.
shader_type spatial;
render_mode cull_disabled, diffuse_burley;

uniform bool is_bark = false;
uniform float wind_strength = 1.0;
uniform vec2 wind_dir = vec2(0.8, 0.6);

varying float reach;

void vertex() {
	vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 origin = MODEL_MATRIX[3].xyz;
	float h = max(0.0, VERTEX.y) / 12.0;
	reach = is_bark ? 0.0 : COLOR.a;
	float ph = dot(origin.xz, vec2(0.071, 0.053));
	float sway = sin(TIME * 0.9 + ph) * 0.6 + sin(TIME * 1.7 + ph * 1.3) * 0.3;
	float flutter = sin(TIME * 6.3 + dot(wp, vec3(1.7, 2.3, 1.1))) * 0.5 + sin(TIME * 9.1 + wp.y * 3.0) * 0.3;
	vec2 d = normalize(wind_dir);
	float bend = h * h * (0.18 + 0.1 * sway) * wind_strength;
	float tip = is_bark ? 0.0 : reach * h * 0.06 * flutter * wind_strength;
	VERTEX.xz += (inverse(mat3(MODEL_MATRIX)) * vec3(d.x, 0.0, d.y)).xz * (bend + tip);
	VERTEX.y += tip * 0.4;
}

void fragment() {
	vec3 c = COLOR.rgb;
	if (is_bark) {
		// Rinde: Längsrillen
		float g = 0.82 + 0.18 * sin(UV.x * 40.0);
		ALBEDO = c * 1.0;
		ROUGHNESS = 0.95;
		SPECULAR = 0.2;
	} else {
		ALBEDO = c * 2.1;
		ROUGHNESS = 0.82;
		SPECULAR = 0.3;
		BACKLIGHT = vec3(0.12, 0.16, 0.06) * (0.4 + reach);   // Licht scheint durch die Blätter
		AO = 0.55 + 0.45 * reach;
		AO_LIGHT_AFFECT = 0.4;
	}
}
