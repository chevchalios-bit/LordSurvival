// Impostor-Backen (Stufe 5, nur Werkzeug BaumImpostorBacken): unbeleuchtet Albedo (modus 0) oder Normale im Baumraum (modus 1).
shader_type spatial;
render_mode unshaded, cull_disabled;

uniform int modus = 0;
uniform bool is_laub = false;
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap, repeat_enable;
uniform float alpha_schwelle = 0.42;
uniform float normal_staerke = 0.6;

void fragment() {
	vec4 a = texture(albedo_tex, UV);
	if (is_laub && a.a < alpha_schwelle) discard;
	if (modus == 0) {
		ALBEDO = a.rgb;
	} else {
		vec3 nm = texture(normal_tex, UV).rgb * 2.0 - 1.0;
		nm.xy *= normal_staerke;
		vec3 n = normalize(TANGENT * nm.x + BINORMAL * nm.y + NORMAL * nm.z);
		if (!FRONT_FACING) n = -n;
		vec3 w = normalize((INV_VIEW_MATRIX * vec4(n, 0.0)).xyz);
		ALBEDO = w * 0.5 + 0.5;   // linear gespeichert, Bild wird ohne Farbraumumrechnung gelesen
	}
}
