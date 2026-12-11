shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_opaque;
// Linse eines Zielfernrohrs (Master v19 S19.1): zeigt das Bild der zweiten Kamera nur innerhalb des Kreises, mit Absehen und Randabdunklung.
uniform sampler2D ansicht : source_color, filter_linear;
uniform float aktiv : hint_range(0.0, 1.0) = 0.0;   // 0 = dunkles Glas (Kamera aus), 1 = Bild
uniform int absehen = 1;                            // 0 Punkt, 1 Fadenkreuz, 2 Duplex
void fragment() {
	vec2 p = UV * 2.0 - 1.0;
	float r = length(p);
	if (r > 1.0) discard;
	vec3 glas = vec3(0.015, 0.02, 0.025);
	vec3 bild = texture(ansicht, UV).rgb;
	float rand = smoothstep(1.0, 0.82, r);
	vec3 col = mix(glas, bild * rand, aktiv);
	float a = 0.0;
	if (absehen == 0) {
		a = smoothstep(0.045, 0.03, r);
	} else {
		// Duplex: außen dick, innen dünn; Fadenkreuz: durchgehend dünn
		float dh = (absehen == 2 && abs(p.x) > 0.25) ? 0.014 : 0.004;
		float dv = (absehen == 2 && abs(p.y) > 0.25) ? 0.014 : 0.004;
		float h = step(abs(p.y), dh) * step(abs(p.x), 0.95);
		float v = step(abs(p.x), dv) * step(abs(p.y), 0.95);
		a = max(max(h, v), smoothstep(0.02, 0.012, r));
	}
	ALBEDO = mix(col, vec3(0.9, 0.05, 0.03), a * aktiv);
}
