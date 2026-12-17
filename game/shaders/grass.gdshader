shader_type spatial;
// Gras (M6-04): Halmbüschel um den Spieler. Wind im Vertex-Shader, Ausblenden zum Rand, Farbe je Büschel.
render_mode cull_disabled, depth_draw_opaque;
uniform float wind_strength = 1.0;
uniform vec2 wind_dir = vec2(0.8, 0.6);
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform float fade_start = 30.0;
uniform float fade_end = 42.0;
// Spurrillen (Vehicles/SpurBild.cs): Halme in der Fahrspur flachgedrückt
global uniform sampler2D spur_tex : filter_linear, repeat_disable;
global uniform vec4 spur_rahmen;
varying float tip;
varying vec3 tint;
varying vec3 vnorm;

void vertex() {
	vec3 wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	vec3 cam = INV_VIEW_MATRIX[3].xyz;
	float dist = length(wp.xz - cam.xz);
	float keep = 1.0 - smoothstep(fade_start, fade_end, dist);
	tip = UV.y;
	float h = UV.y * UV.y;
	float gust = sin(TIME * 1.3 + wp.x * 0.11 + wp.z * 0.07) * 0.5 + 0.5;
	float sway = sin(TIME * 2.4 + wp.x * 0.9 + wp.z * 0.7 + INSTANCE_CUSTOM.r * 6.0) * 0.06 + gust * 0.12;
	if (spur_rahmen.w > 0.5) {
		vec2 su = (wp.xz - spur_rahmen.xy) / spur_rahmen.z;
		if (su.x > 0.0 && su.y > 0.0 && su.x < 1.0 && su.y < 1.0)
			keep *= 1.0 - 0.9 * smoothstep(0.003, 0.025, textureLod(spur_tex, su, 0.0).r * 0.255);
	}
	VERTEX.y *= keep;
	VERTEX.xz *= mix(0.4, 1.0, keep);
	vec3 off = vec3(wind_dir.x, 0.0, wind_dir.y) * sway * wind_strength * h * 0.5;
	VERTEX += (inverse(mat3(MODEL_MATRIX)) * off);
	NORMAL = normalize(mix(NORMAL, vec3(0.0, 1.0, 0.0), 0.85));
	vnorm = normalize((MODELVIEW_MATRIX * vec4(NORMAL, 0.0)).xyz);
	// Halme grüner als vorher (sie lasen sich im Spiel-Licht als Stroh, Boden grün darunter): Ton aus Wiesenfotos, linear
	vec3 green = mix(vec3(0.050, 0.100, 0.024), vec3(0.090, 0.120, 0.034), INSTANCE_CUSTOM.r);
	vec3 dry = vec3(0.19, 0.165, 0.085);
	tint = mix(green, dry, INSTANCE_CUSTOM.g);
}

void fragment() {
	NORMAL = normalize(vnorm);   // beide Seiten gleich beleuchtet
	vec3 c = tint * mix(0.6, 1.2, tip);
	c *= 1.0 - wetness * 0.25;
	ALBEDO = c;
	ROUGHNESS = mix(0.85, 0.45, wetness);
	SPECULAR = 0.25;
	BACKLIGHT = c * 0.6;
}
