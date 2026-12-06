// Zerstörungsstufen (Spiel-Thread: Structure.DamageStage). Kodierung: COLOR.a = 1 - Stufe / 4, also 1 = heil
// (auch Netze ohne Farbkanal), 0 = Stufe 4. Stufen 1–4 = 75/50/25/10 % Leben. Aufrufer übergibt stufe = 1 - COLOR.a.
// Gemeinsam für block.gdshader und building.gdshader. Alles in Weltkoordinaten, damit Risse über Blockkanten laufen.
// Risse: Kanten eines Zellmusters (Voronoi), je Stufe mehr und breiter. Abplatzer: Flecken, in denen das Innenmaterial
// (schaden_innen) frei liegt, etwas vertieft (dunkler Rand, rauer). Kosten nur auf beschädigten Flächen.

uniform vec3 schaden_innen : source_color = vec3(0.42, 0.40, 0.37); // freigelegtes Innenmaterial (Ziegel unter Putz, Beton, Splitterholz, Rost)
uniform float schaden_riss_dichte = 2.2;                             // Zellen je Meter

vec2 sch_hash(vec2 p) {
	p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)));
	return fract(sin(p) * 43758.5453);
}
float sch_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(sch_hash(i).x, sch_hash(i + vec2(1, 0)).x, f.x), mix(sch_hash(i + vec2(0, 1)).x, sch_hash(i + vec2(1, 1)).x, f.x), f.y);
}
// Abstand zur nächsten Zellkante (F2 - F1)
float sch_kante(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	float d1 = 8.0, d2 = 8.0;
	for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
		vec2 g = vec2(float(x), float(y));
		vec2 o = sch_hash(i + g) * 0.85;
		float d = length(g + o - f);
		if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
	}
	return d2 - d1;
}

// stufe 0..1 (COLOR.a), fp = Flächenkoordinaten in m. Ändert Farbe, Rauheit und AO; gibt die Vertiefung 0..1 zurück.
float schaden_anwenden(float stufe, vec2 fp, inout vec3 col, inout float rough, inout float ao) {
	if (stufe < 0.01) return 0.0;
	// Risse: wenige lange Linien (grobes Zellmuster, stark verzerrt) plus feine Verästelung, nur in Teilen der Fläche
	vec2 w = vec2(sch_noise(fp * 2.3), sch_noise(fp * 2.3 + 5.0)) * 0.9;
	float k1 = sch_kante(fp * schaden_riss_dichte * 0.6 + w);
	float k2 = sch_kante(fp * schaden_riss_dichte * 2.1 + w * 2.0 + 3.0);
	float maske1 = smoothstep(0.7 - stufe * 0.5, 0.8 - stufe * 0.4, sch_noise(fp * 0.7 + 2.0));
	float maske2 = maske1 * smoothstep(0.55, 0.8, sch_noise(fp * 1.9 + 7.0)) * step(0.4, stufe);
	float b1 = 0.007 + 0.02 * stufe, b2 = 0.004 + 0.008 * stufe;
	float riss = max((1.0 - smoothstep(b1 * 0.3, b1, k1)) * maske1, (1.0 - smoothstep(b2 * 0.3, b2, k2)) * maske2 * 0.8);
	// Abplatzer ab Stufe 2: unregelmäßige Flecken, die mit der Stufe wachsen; Innenmaterial mit Struktur der Oberfläche
	float ab_wert = sch_noise(fp * 1.3 + 9.0) * 0.55 + sch_noise(fp * 4.7) * 0.3 + sch_noise(fp * 13.0) * 0.15;
	float schwelle = 0.9 - stufe * 0.5;
	float abpl = smoothstep(schwelle, schwelle + 0.02, ab_wert);
	float rand = smoothstep(schwelle - 0.05, schwelle, ab_wert) * (1.0 - abpl);
	float lum = dot(col, vec3(0.3, 0.59, 0.11));
	vec3 innen = schaden_innen * (0.55 + 0.9 * lum) * (0.85 + 0.3 * sch_noise(fp * 11.0));
	col = mix(col, innen, abpl);
	col *= 1.0 - 0.3 * rand;                        // Bruchkante, leicht verschattet
	col *= 1.0 - 0.55 * riss;                       // Riss
	col *= 1.0 - 0.18 * stufe * smoothstep(0.3, 0.8, sch_noise(fp * 0.6 + 4.0)); // Staub und Ruß
	rough = mix(rough, 0.95, max(abpl, riss));
	ao *= 1.0 - 0.5 * riss - 0.2 * abpl - 0.3 * rand;
	return max(abpl * 0.6, riss);
}
