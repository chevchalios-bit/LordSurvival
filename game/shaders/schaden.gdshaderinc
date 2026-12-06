// Zerstörungsstufen (Spiel-Thread: Structure.DamageStage). Kodierung: COLOR.a = 1 - Stufe / 4, also 1 = heil
// (auch Netze ohne Farbkanal), 0 = Stufe 4. Stufen 1–4 = 75/50/25/10 % Leben. Aufrufer übergibt stufe = 1 - COLOR.a.
// Gemeinsam für block.gdshader und building.gdshader. Alles in Weltkoordinaten, damit Risse über Blockkanten laufen.
// Risse: Kanten eines Zellmusters (Voronoi), je Stufe mehr und breiter. Abplatzer: Flecken, in denen das Innenmaterial
// (schaden_innen) frei liegt, etwas vertieft (dunkler Rand, rauer). Kosten nur auf beschädigten Flächen.

uniform vec3 schaden_innen : source_color = vec3(0.42, 0.40, 0.37); // freigelegtes Innenmaterial (Ziegel unter Putz, Beton, Splitterholz, Rost)
uniform float schaden_riss_dichte = 2.2;                             // Zellen je Meter
uniform float schaden_brett = 0.0;                                   // Brettbreite in m quer zur Faser: > 0 waagerechte Bretter, < 0 senkrechte Bretter (Holz −1/6): Risse enden an der Fuge
uniform vec2 schaden_faser = vec2(1.0, 1.0);
uniform vec2 schaden_stein = vec2(0.0);                              // Ziegel: Steinmaß (Länge, Reihenhöhe) in m; Ausbrüche ganzer Steine statt Flecken
uniform float schaden_metall = 0.0;                                  // Metallanteil des freigelegten Innenmaterials (Blech/Stahl: blankes Metall)
uniform float schaden_bewehrung = 0.0;                               // Stahlbeton: Abstand der Bewehrungsstäbe in m (0 = keine)                         // Streckung der Innenstruktur (Holz: Fasern entlang u)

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
// vt = Blickrichtung (Fläche → Kamera) in Flächenkoordinaten (u, v, Normale); für die Tiefe herausgebrochener Ziegel.
float schaden_anwenden_v(float stufe, vec2 fp, vec3 vt, inout vec3 col, inout float rough, inout float ao, inout float met) {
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
	if (schaden_brett != 0.0) {
		// Holz: Risse liegen im Brett und laufen zur Fuge hin aus, keine Risse quer über Fugen
		float yb = schaden_brett > 0.0 ? fract(fp.y / schaden_brett) : fract(fp.x / -schaden_brett);
		riss *= smoothstep(0.06, 0.2, yb) * smoothstep(0.06, 0.2, 1.0 - yb);
	}
	// Abplatzer: im gestreckten Raum (Holz: lange Splitter längs der Faser), ausgefranste Ränder durch feines,
	// gestrecktes Rauschen. Stufe 4 etwa ein Viertel der Fläche.
	if (schaden_stein.x > 0.0) {
		// Ziegel: Risse folgen den Fugen (Treppenriss), Steine selbst bleiben meist heil
		float reihe = floor(fp.y / schaden_stein.y);
		vec2 sp = vec2(fp.x / schaden_stein.x + 0.5 * mod(reihe, 2.0), fp.y / schaden_stein.y);
		vec2 l = fract(sp);
		float dfu = min(min(l.x, 1.0 - l.x) * schaden_stein.x, min(l.y, 1.0 - l.y) * schaden_stein.y);   // Abstand zur Fuge in m
		float zug = smoothstep(0.45, 0.7, sch_noise(floor(sp) * vec2(0.35, 0.6) + 5.0)) * maske1;
		riss = max(riss * 0.25, (1.0 - smoothstep(0.003, 0.008, dfu)) * zug);
	}
	float schwelle = 0.88 - stufe * 0.36;
	float ab_wert, ab_l;
	vec2 stein_lok = vec2(0.5);
	if (schaden_stein.x > 0.0) {
		// Ziegel: Entscheidung je Stein (Läuferverband, jede zweite Reihe um einen halben Stein versetzt), Bruch an den Fugen
		float reihe = floor(fp.y / schaden_stein.y);
		vec2 sp = vec2(fp.x / schaden_stein.x + 0.5 * mod(reihe, 2.0), fp.y / schaden_stein.y);
		vec2 zelle = floor(sp);
		stein_lok = fract(sp);
		ab_wert = sch_noise(zelle * vec2(0.5, 0.9) * schaden_stein * 4.0 + 9.0) * 0.75 + sch_hash(zelle).x * 0.25;
		// Nachbarstein darüber für den Schatten an der Oberkante der Lücke
		float reihe_o = reihe + 1.0;
		vec2 zo = floor(vec2(fp.x / schaden_stein.x + 0.5 * mod(reihe_o, 2.0), reihe_o));
		ab_l = (stein_lok.y > 0.75) ? sch_noise(zo * vec2(0.5, 0.9) * schaden_stein * 4.0 + 9.0) * 0.75 + sch_hash(zo).x * 0.25 : ab_wert;
	} else {
		// ungerichtete Baustoffe (Beton, Putz, Metall): größere, zusammenhängende Ausbrüche
		float sk = fs.x * fs.y > 0.9 ? 0.55 : 1.0;
		ab_wert = sch_ab_feld(fq * sk);
		ab_l = sch_ab_feld((fp + vec2(-0.012, 0.012)) * fs * sk);
	}
	float abpl = smoothstep(schwelle, schwelle + 0.01, ab_wert);
	// Tiefenstufe: Abplatzer liegt tiefer. Kante zur Lichtseite (oben links) im Schatten, gegenüber leicht hell.
	float schatten = abpl * (1.0 - smoothstep(schwelle, schwelle + 0.01, ab_l));
	float licht = (1.0 - abpl) * smoothstep(schwelle, schwelle + 0.01, ab_l);
	if (schaden_stein.x > 0.0) schatten = abpl * (smoothstep(0.55, 0.95, stein_lok.y) * 0.8 + 0.2);   // Lücke: oben verschattet
	float faser = sch_noise(fp * schaden_faser * 9.0) * 0.6 + sch_noise(fp * schaden_faser * 31.0) * 0.4;
	// Innen: etwas dunkler als die Grundfarbe, je Abplatzer leicht anders (Holzalter, Feuchte), mit Faser bzw. Körnung
	float je_fleck = sch_noise(fq * 1.3 + 21.0);
	vec3 innen = schaden_innen * (0.5 + 0.6 * faser) * (0.8 + 0.35 * je_fleck);
	if (schaden_stein.x > 0.0) {
		// Herausgebrochener Stein mit Tiefe (QS PR #15 P1): Kastenparallaxe. Der Blickstrahl läuft 6 cm in die Lücke;
		// landet er im selben Stein, sieht man den Grund (Mörtelbett, Steinbruch der hinteren Lage), sonst die Laibung.
		const float tief = 0.06;
		vec2 pg = fp - vt.xy / max(vt.z, 0.2) * tief;
		float reihe_g = floor(pg.y / schaden_stein.y);
		vec2 spg = vec2(pg.x / schaden_stein.x + 0.5 * mod(reihe_g, 2.0), pg.y / schaden_stein.y);
		float reihe_f = floor(fp.y / schaden_stein.y);
		vec2 zf = floor(vec2(fp.x / schaden_stein.x + 0.5 * mod(reihe_f, 2.0), fp.y / schaden_stein.y));
		bool grund = all(equal(floor(spg), zf));
		vec2 lg = fract(spg);
		float korn = sch_noise(pg * 140.0);
		vec3 moertel = vec3(0.30, 0.29, 0.27) * (0.75 + 0.5 * korn);
		vec3 stein_bruch = schaden_innen * (0.7 + 0.5 * korn);
		// Grund: Mörtelreste mit Abdrücken, an den Rändern Kontaktschatten
		float rd = min(min(lg.x, 1.0 - lg.x) * schaden_stein.x, min(lg.y, 1.0 - lg.y) * schaden_stein.y);
		// Grund = hintere Steinlage (rot) mit Mörtelresten; liegt 6 cm tief und bekommt weniger Licht (QS-Bild: graue Flecken)
		// Hintere Steinlage im Läuferverband um einen halben Stein versetzt: Steinfläche mit ihren eigenen Fugen statt Flecken
		vec2 spb = vec2(pg.x / schaden_stein.x + 0.5 * mod(reihe_g + 1.0, 2.0) + 0.25, pg.y / schaden_stein.y);
		vec2 lb = fract(spb);
		float fb = min(min(lb.x, 1.0 - lb.x) * schaden_stein.x, min(lb.y, 1.0 - lb.y) * schaden_stein.y);
		float fuge_h = 1.0 - smoothstep(0.004, 0.007, fb);
		vec3 hinten = schaden_innen * (0.85 + 0.3 * sch_hash(floor(spb) + 17.0).x) * (0.8 + 0.3 * korn);
		vec3 boden = mix(hinten, moertel * 0.8, fuge_h) * 0.6 * (0.45 + 0.55 * smoothstep(0.0, 0.03, rd));
		// Laibung: Bruchfläche des Nachbarsteins bzw. Mörtelfuge, je nach Seite hell (unten, zur Sonne) oder dunkel (oben)
		float oben = step(0.0, -vt.y);   // Blick von unten → man sieht die obere Laibung (im Schatten)
		vec3 laib = stein_bruch * mix(0.75, 0.38, oben);
		innen = grund ? boden : laib;
		schatten = 0.0;   // Tiefe kommt jetzt aus der Parallaxe
	}
	col = mix(col, innen, abpl);
	met = mix(met, schaden_metall, abpl);
	// Stahlbeton: Bewehrung in tiefen Ausbrüchen (ab Stufe 3), rostige Stäbe im Raster
	if (schaden_bewehrung > 0.0 && stufe > 0.6) {
		vec2 g = abs(fract(fp / schaden_bewehrung) - 0.5) * schaden_bewehrung;   // Abstand zum Stab in m
		float stab = (1.0 - smoothstep(0.006, 0.011, min(g.x, g.y))) * abpl * smoothstep(0.02, 0.06, ab_wert - schwelle);   // nur in tieferen Ausbrüchen
		col = mix(col, vec3(0.22, 0.13, 0.08) * (0.8 + 0.4 * sch_noise(fp * 40.0)), stab);
		met = mix(met, 0.5, stab);
		rough = mix(rough, 0.6, stab);
	}
	col *= 1.0 - 0.55 * schatten;                    // Schattenkante im Abplatzer (Tiefe)
	col *= 1.0 + 0.18 * licht;                       // angestoßene Oberkante gegenüber
	float rand = schatten;
	col *= 1.0 - 0.55 * riss;                       // Riss
	col *= 1.0 - 0.18 * stufe * smoothstep(0.3, 0.8, sch_noise(fp * 0.6 + 4.0)); // Staub und Ruß
	rough = mix(rough, 0.95, max(abpl, riss));
	ao *= 1.0 - 0.5 * riss - 0.2 * abpl - 0.3 * rand;
	return max(abpl * 0.6, riss);
}

float schaden_anwenden_m(float stufe, vec2 fp, inout vec3 col, inout float rough, inout float ao, inout float met) {
	return schaden_anwenden_v(stufe, fp, vec3(0.0, 0.0, 1.0), col, rough, ao, met);
}

float schaden_anwenden(float stufe, vec2 fp, inout vec3 col, inout float rough, inout float ao) {
	float met = 0.0;
	return schaden_anwenden_m(stufe, fp, col, rough, ao, met);
}

// Frische Bruchfläche aus dem Netz (Fracture.cs: UV2.x = 1, UV2.y = Tiefe im Krater 0 Rand … 1 Grund, falls geliefert).
// Ganze Fläche zeigt das Innenmaterial mit Faser bzw. Körnung, zum Grund hin dunkler; Bewehrung bei Stahlbeton.
// Gibt die Bump-Höhe zurück (für die Normale im Aufrufer).
float schaden_bruch_hoehe(vec2 fp) {
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.15));
	float h = sch_noise(fp * fs * 9.0) * 0.6 + sch_noise(fp * fs * 31.0) * 0.4;
	if (schaden_faser.x == schaden_faser.y) h += 0.25 * sch_noise(fp * 140.0);   // Bruchkorn spürbar
	return h;
}
void schaden_bruchflaeche(vec2 fp, float tiefe, inout vec3 col, inout float rough, inout float ao, inout float met) {
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.15));
	float faser = sch_noise(fp * schaden_faser * 9.0) * 0.6 + sch_noise(fp * schaden_faser * 31.0) * 0.4;
	float je_fleck = sch_noise(fp * fs * 1.3 + 21.0);
	col = schaden_innen * (0.5 + 0.6 * faser) * (0.8 + 0.35 * je_fleck) * (1.0 - 0.35 * tiefe);
	if (schaden_faser.x != schaden_faser.y) {
		// Holz: Splitter und Spaltrillen längs der Faser (QS Runde 7: vorher glatt und beige)
		float rille = sch_noise(fp * schaden_faser * 23.0 + 7.0);
		col *= 1.0 - 0.55 * smoothstep(0.62, 0.85, rille);
		col *= 0.85 + 0.3 * sch_noise(fp * schaden_faser * 70.0);
	} else {
		// Ziegel, Beton, Putz: Bruchkorn (Sand, Zuschlag) und Poren statt glatter Farbfläche
		float korn = sch_noise(fp * 140.0), grob = sch_noise(fp * 38.0 + 3.0);
		col *= 0.72 + 0.5 * korn;
		col = mix(col, col * vec3(1.25, 1.2, 1.1), smoothstep(0.7, 0.85, grob) * 0.6);   // helle Zuschlagkörner
		col *= 1.0 - 0.6 * smoothstep(0.82, 0.92, sch_noise(fp * 90.0 + 11.0));            // Poren
	}
	rough = 0.92;
	ao *= 1.0 - 0.4 * tiefe;
	met = schaden_metall;
	if (schaden_bewehrung > 0.0 && tiefe > 0.3) {
		vec2 g = abs(fract(fp / schaden_bewehrung) - 0.5) * schaden_bewehrung;
		float dmin = min(g.x, g.y);
		float stab = 1.0 - smoothstep(0.006, 0.011, dmin);
		// Rundung: Mitte heller (Glanz), Ränder dunkel, daneben Kontaktschatten im Beton; Rippen quer zum Stab
		float rund = sqrt(max(1.0 - pow(dmin / 0.008, 2.0), 0.0));
		float rippe = 0.85 + 0.15 * step(0.5, fract((g.x < g.y ? fp.y : fp.x) / 0.012));
		col *= 1.0 - 0.45 * (1.0 - smoothstep(0.008, 0.02, dmin)) * (1.0 - stab);
		col = mix(col, vec3(0.22, 0.13, 0.08) * (0.45 + 0.75 * rund) * rippe * (0.8 + 0.4 * sch_noise(fp * 40.0)), stab);
		met = mix(met, 0.5, stab);
		rough = mix(rough, 0.6, stab);
	}
}
