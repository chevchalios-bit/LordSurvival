// Zerstörungsstufen (Spiel-Thread: Structure.DamageStage). Kodierung: COLOR.a = 1 - Stufe / 4, also 1 = heil
// (auch Netze ohne Farbkanal), 0 = Stufe 4. Stufen 1–4 = 75/50/25/10 % Leben. Aufrufer übergibt stufe = 1 - COLOR.a.
// Gemeinsam für block.gdshader und building.gdshader. Alles in Weltkoordinaten, damit Risse über Blockkanten laufen.
// Risse: Kanten eines Zellmusters (Voronoi), je Stufe mehr und breiter. Abplatzer: Flecken, in denen das Innenmaterial
// (schaden_innen) frei liegt, etwas vertieft (dunkler Rand, rauer). Kosten nur auf beschädigten Flächen.

uniform vec3 schaden_innen : source_color = vec3(0.42, 0.40, 0.37); // freigelegtes Innenmaterial (Ziegel unter Putz, Beton, Splitterholz, Rost)
uniform float schaden_riss_dichte = 2.2;                             // Zellen je Meter
uniform float schaden_brett = 0.0;                                   // Brettbreite in m quer zur Faser (Holz 0,25): Risse enden an der Fuge
uniform vec2 schaden_faser = vec2(1.0, 1.0);                         // Streckung der Innenstruktur (Holz: Fasern entlang u)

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

// Feld der Abplatzer im gestreckten Raum: große Form, mittlere Ausbuchtungen, feine Fransen
float sch_ab_feld(vec2 q) {
	return sch_noise(q * 4.0 + 9.0) * 0.5 + sch_noise(q * 11.0 + 4.0) * 0.27 + sch_noise(q * vec2(40.0, 70.0)) * 0.23;
}

// stufe 0..1 (COLOR.a), fp = Flächenkoordinaten in m. Ändert Farbe, Rauheit und AO; gibt die Vertiefung 0..1 zurück.
float schaden_anwenden(float stufe, vec2 fp, inout vec3 col, inout float rough, inout float ao) {
	if (stufe < 0.01) return 0.0;
	// Gerichteter Raum: schaden_faser streckt das Muster (Holz: lang entlang u = Faser/Brett, schmal quer dazu).
	// Bei Stein, Putz und Beton ist schaden_faser = (1, 1), das Muster bleibt dort ungerichtet.
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.15));  // größte Achse = 1, Streckung höchstens 1:6.7
	vec2 fq = fp * fs;
	// Risse (QS A31): schmal, spitz auslaufend und gezackt. Zellkanten im gestreckten Raum, hochfrequent verzittert;
	// Breite schwankt entlang des Risses bis auf null (Enden), nur in Teilen der Fläche.
	vec2 w = vec2(sch_noise(fq * 2.3), sch_noise(fq * 2.3 + 5.0)) * 0.6;
	vec2 zitter = (vec2(sch_noise(fp * 23.0), sch_noise(fp * 23.0 + 3.1)) - 0.5) * 0.045;
	float k1 = sch_kante(fq * schaden_riss_dichte * 0.6 + w + zitter * 6.0);
	float k2 = sch_kante(fq * schaden_riss_dichte * 2.1 + w * 2.0 + zitter * 9.0 + 3.0);
	float maske1 = smoothstep(0.7 - stufe * 0.5, 0.8 - stufe * 0.4, sch_noise(fp * 0.7 + 2.0));
	float maske2 = maske1 * smoothstep(0.55, 0.8, sch_noise(fp * 1.9 + 7.0)) * step(0.4, stufe);
	float verlauf1 = smoothstep(0.25, 0.75, sch_noise(fq * 3.1 + 11.0));      // 0 = Rissende, 1 = volle Breite
	float verlauf2 = smoothstep(0.3, 0.8, sch_noise(fq * 7.3 + 13.0));
	float b1 = (0.002 + 0.009 * stufe) * verlauf1, b2 = (0.0015 + 0.004 * stufe) * verlauf2;
	float riss = max((1.0 - smoothstep(b1 * 0.35, b1 + 1e-4, k1)) * maske1 * step(0.0005, b1),
	                 (1.0 - smoothstep(b2 * 0.35, b2 + 1e-4, k2)) * maske2 * step(0.0005, b2) * 0.8);
	if (schaden_brett > 0.0) {
		// Holz: Risse liegen im Brett und laufen zur Fuge hin aus, keine Risse quer über Fugen
		float yb = fract(fp.y / schaden_brett);
		riss *= smoothstep(0.06, 0.2, yb) * smoothstep(0.06, 0.2, 1.0 - yb);
	}
	// Abplatzer: im gestreckten Raum (Holz: lange Splitter längs der Faser), ausgefranste Ränder durch feines,
	// gestrecktes Rauschen. Stufe 4 etwa ein Viertel der Fläche.
	float schwelle = 0.88 - stufe * 0.36;
	float ab_wert = sch_ab_feld(fq);
	float abpl = smoothstep(schwelle, schwelle + 0.01, ab_wert);
	// Tiefenstufe: Abplatzer liegt tiefer. Kante zur Lichtseite (oben links) im Schatten, gegenüber leicht hell.
	float ab_l = sch_ab_feld((fp + vec2(-0.012, 0.012)) * fs);
	float schatten = abpl * (1.0 - smoothstep(schwelle, schwelle + 0.01, ab_l));
	float licht = (1.0 - abpl) * smoothstep(schwelle, schwelle + 0.01, ab_l);
	float faser = sch_noise(fp * schaden_faser * 9.0) * 0.6 + sch_noise(fp * schaden_faser * 31.0) * 0.4;
	// Innen: etwas dunkler als die Grundfarbe, je Abplatzer leicht anders (Holzalter, Feuchte), mit Faser bzw. Körnung
	float je_fleck = sch_noise(fq * 1.3 + 21.0);
	vec3 innen = schaden_innen * (0.5 + 0.6 * faser) * (0.8 + 0.35 * je_fleck);
	col = mix(col, innen, abpl);
	col *= 1.0 - 0.55 * schatten;                    // Schattenkante im Abplatzer (Tiefe)
	col *= 1.0 + 0.18 * licht;                       // angestoßene Oberkante gegenüber
	float rand = schatten;
	col *= 1.0 - 0.55 * riss;                       // Riss
	col *= 1.0 - 0.18 * stufe * smoothstep(0.3, 0.8, sch_noise(fp * 0.6 + 4.0)); // Staub und Ruß
	rough = mix(rough, 0.95, max(abpl, riss));
	ao *= 1.0 - 0.5 * riss - 0.2 * abpl - 0.3 * rand;
	return max(abpl * 0.6, riss);
}
