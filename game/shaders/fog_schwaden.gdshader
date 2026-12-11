shader_type fog;
// Nebelschwaden (Master v19 04b „Wetter“: unregelmäßige Schwaden mit räumlicher Tiefe, keine gleichförmige graue Sichtwand;
// Nachtrag M Z3: leichter Ferndunst über Wald und Tal). Eine Box folgt der Kamera (EnvController), Dichte aus einer
// 3D-Rauschtextur, die mit dem Wind zieht. Unten dichter, in Senken unter dem Standort noch dichter, nah an der Kamera frei
// (04a: die Spielansicht bleibt klar). Kosten: 1–2 Texturabfragen je Nebelzelle (Froxel), nur im Volumennebel.
uniform sampler3D noise_tex : repeat_enable, filter_linear;
uniform float density = 0.0;
uniform float ground_y = 0.0;      // Bodenhöhe unter der Kamera
uniform float top = 16.0;          // Obergrenze der Schwaden über ground_y
uniform vec3 cam_pos = vec3(0.0);
uniform vec2 wind = vec2(0.5, 0.2);
uniform float near_clear = 22.0;   // bis hier bleibt die Sicht frei
uniform int detail = 1;            // 1 = eine Abfrage (niedrig), 2 = mit Feinstruktur (hoch)
uniform vec3 albedo_col : source_color = vec3(0.86, 0.88, 0.9);

void fog() {
	vec3 p = WORLD_POSITION;
	float h = p.y - ground_y;
	float hf = 1.0 - smoothstep(top * 0.15, top, h);
	float valley = 1.0 + 1.6 * smoothstep(0.0, -14.0, h);
	vec3 q = vec3(p.x + TIME * wind.x, p.y * 2.2, p.z + TIME * wind.y) / vec3(90.0, 45.0, 90.0);
	float n = texture(noise_tex, q).r;
	if (detail > 1) {
		n = n * 0.72 + 0.28 * texture(noise_tex, q * 3.3 + vec3(0.37, 0.11, 0.71)).r;
	}
	float banks = smoothstep(0.40, 0.78, n);
	float d = distance(p.xz, cam_pos.xz);
	float nearf = smoothstep(near_clear * 0.45, near_clear, d);
	DENSITY = density * banks * hf * valley * nearf;
	ALBEDO = albedo_col;
}
