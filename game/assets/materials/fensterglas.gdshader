shader_type spatial;
// Fensterglas: durchsichtig, aber sichtbar. Spiegelt Himmel und Umgebung (Fresnel), leichter Gruenstich, Schmutz aus dem Scheibenbild (Master v19 04d).
render_mode blend_premul_alpha, cull_disabled, depth_draw_never;

uniform sampler2D alb : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D orm : filter_linear_mipmap, repeat_disable;
uniform vec4 uv_feld = vec4(0.0, 0.0, 1.0, 1.0);   // xy = Ecke, zw = Groesse der Scheiben-UV (WandsetStein.GlasFeld); die GLB-UVs sind Meter, v negativ

void fragment() {
	vec2 uv = (UV - uv_feld.xy) / uv_feld.zw;                                 // 0..1 ueber die Scheibe
	float dreck = clamp((texture(orm, uv).g - 0.118) / 0.784, 0.0, 1.0);      // Schmutzmaske aus der Rauheit (p22_fenster.glas)
	vec2 rand = min(uv, 1.0 - uv);
	float kante = 1.0 - smoothstep(0.0, 0.10, min(rand.x, rand.y));             // Schmutzrand an der Dichtung
	dreck = clamp(dreck + kante * 0.25, 0.0, 1.0);
	float f = pow(1.0 - clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0), 3.0);
	float a = clamp(mix(0.32 + 0.40 * f, 0.85, dreck), 0.0, 1.0);
	ALBEDO = mix(vec3(0.010, 0.028, 0.022), texture(alb, uv).rgb * 0.8, dreck);   // Gruenstich des Floatglases
	ALPHA = a;
	PREMUL_ALPHA_FACTOR = a;                                                    // nur die Streufarbe verblasst, die Spiegelung bleibt voll
	ROUGHNESS = mix(0.04, 0.75, dreck);
	METALLIC = 0.0;
	SPECULAR = 0.5;                                                             // 4 % frontal (Glas), sonst leuchtet es aus der Ferne hell
}
