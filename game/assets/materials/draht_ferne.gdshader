// Maschendraht/Geflecht (Master v19 Kap. 13d, Lauf 18.12.): nah die Drahtmaske selbst, ab 8 m weich in einen Schleier mit Deckung = mittlere Alpha der Maske.
// Kein Alpha-Hash (flimmert ohne MSAA ab ~8 m als Punktrauschen), keine Mip-Auswaschung der Drahtmaske zu Nichts. Ein Textur-Zugriff nah, zwei fern.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_disabled;
uniform sampler2D alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec4 farbe : source_color = vec4(1.0);
uniform float rau = 0.6;
uniform float met = 0.0;
varying float dist;

void vertex() {
	dist = distance(CAMERA_POSITION_WORLD, (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz);
}

void fragment() {
	vec4 t = texture(alb, UV);
	float fern = smoothstep(8.0, 16.0, dist);
	float mittel = textureLod(alb, UV, 9.0).a;                   // mittlere Alpha der Maske (Mip-Ende)
	float a = mix(t.a, mittel, fern);
	ALBEDO = mix(t.rgb, textureLod(alb, UV, 9.0).rgb, fern) * farbe.rgb;
	ALPHA = a * farbe.a;
	ROUGHNESS = rau;
	METALLIC = met;
}
