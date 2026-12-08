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
uniform sampler2D schaden_stein_id : filter_nearest, repeat_enable, hint_default_black;   // Ziegel-Scan: Steine je Reihe (R = ID, G/B = Abstand linke/rechte Fuge in 0,5 m, A = Stein)
uniform vec2 schaden_stein_uv = vec2(0.0);                           // UV je Meter des Ziegel-Scans (wie uv_je_meter); 0 = Steinraster statt Karte
uniform float schaden_stein_reihen = 19.0;                           // Steinreihen je Scan-Kachel
uniform float schaden_metall = 0.0;                                  // Metallanteil des freigelegten Innenmaterials (Blech/Stahl: blankes Metall)
uniform float schaden_bewehrung = 0.0;                               // Stahlbeton: Abstand der Bewehrungsstäbe in m (0 = keine)

vec2 sch_hash(vec2 p) {
	p = vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)));
	return fract(sin(p) * 43758.5453);
}
// Ziegel-Scan (Bild-QS R6 P1): Die Steine im Scan sind unregelmäßig lang (Läufer und Binder gemischt). Ausbrüche im
// festen 25-cm-Raster schnitten deshalb mitten durch die Steine des Bildes und lasen sich als dunkle Bänder.
// Jetzt Fugenlage aus der ID-Karte: x = Abstand zur linken Fuge, y = zur rechten (m), z = Schlüssel je Stein.
bool sch_stein_scan(vec2 fp, out vec3 st) {
	st = vec3(0.0);
	if (schaden_stein_uv.x <= 0.0) return false;
	vec2 tuv = vec2(fp.x * schaden_stein_uv.x, -fp.y * schaden_stein_uv.y);
	float rz = floor(fract(tuv.y) * schaden_stein_reihen);
	vec4 si = textureLod(schaden_stein_id, vec2(fract(tuv.x), (rz + 0.5) / schaden_stein_reihen), 0.0);
	if (si.a < 0.5) return false;
	float dl = si.g * 0.5, dr = si.b * 0.5;
	float kachel = floor((fp.x - dl + 0.002) * schaden_stein_uv.x);   // Kachel der linken Fuge: Stein über der Kachelkante bleibt einer
	st = vec3(dl, dr, floor(si.r * 255.0 + 0.5) + kachel * 257.0);
	return true;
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

// Gedrehte Koordinaten: Rauschoktaven nicht am selben Achsraster ausrichten (QS Runde 26: L-Kästen/Pixeltreppe am Ausbruchrand)
vec2 sch_dreh1(vec2 q) { return vec2(0.80 * q.x - 0.60 * q.y, 0.60 * q.x + 0.80 * q.y); }
vec2 sch_dreh2(vec2 q) { return vec2(0.28 * q.x - 0.96 * q.y, 0.96 * q.x + 0.28 * q.y); }

// Feld der Abplatzer im gestreckten Raum: große Form, mittlere Ausbuchtungen, feine Fransen (gedreht, keine Achskanten)
// Zufallswert der nächsten Voronoi-Zelle: gerade Zellgrenzen geben eckige Bruchstücke statt runder Käselöcher (Bild-QS R3 P1)
float sch_zellwert(vec2 q) {
	vec2 i = floor(q), f = fract(q);
	float best = 9.0, wert = 0.0;
	for (int y = -1; y <= 1; y++)
		for (int x = -1; x <= 1; x++) {
			vec2 o = vec2(float(x), float(y));
			vec2 h = sch_hash(i + o);
			vec2 r = o + h - f;
			float d = dot(r, r);
			if (d < best) { best = d; wert = fract(h.x * 7.31 + h.y * 3.17); }
		}
	return wert;
}
// Gestaffelte Ausbruchtiefe: drei Terrassen mit steilen Kanten dazwischen (0 = Oberfläche, 1 = Grund).
// Die Schwellen liegen eng beieinander, damit die Kante schmal bleibt und als Bruchkante liest.
float sch_terrassen(float a, float schwelle) {
	float d = max(a - schwelle, 0.0);
	// Bild-QS R5: drei gleich steile Stufen lasen sich als eingeprägte Linien. Jetzt nur der Außenrand steil, innen
	// sanft abfallend zum Grund.
	return 0.55 * smoothstep(0.000, 0.010, d)
	     + 0.45 * smoothstep(0.02, 0.16, d);
}

float sch_ab_feld(vec2 q) {
	vec2 w = vec2(sch_noise(q * 9.0 + 1.3), sch_noise(q * 9.0 + 7.9)) * 0.12;   // Zellkanten leicht gebrochen
	return sch_noise(q * 4.0 + 9.0) * 0.3 + sch_zellwert(sch_dreh1(q) * 6.0 + w * 6.0) * 0.5 + sch_noise(sch_dreh1(q) * 11.0 + 4.0) * 0.1 + sch_noise(sch_dreh2(q) * 33.0 + 1.7) * 0.1;   // v3: noch rund → Zellanteil höher
}

// Dellen in Blech/Stahl (QS Runde 26: statt aufgemalter Kringel echte Mulden über die Normale). Je Zelle 0,4 m höchstens
// eine Mulde, Anteil und Tiefe wachsen mit der Stufe. Gibt die Höhe in m zurück, grad = Ableitung nach (u, v),
// loch = herausgerissenes Loch (nur Stufe 4, in den tiefsten Mulden), lochrand = aufgebogener Rand darum.
float sch_dellen(vec2 p, float stufe, out vec2 grad, out float loch, out float lochrand) {
	const float zg = 0.4;
	vec2 i = floor(p / zg);
	float h = 0.0;
	grad = vec2(0.0); loch = 0.0; lochrand = 0.0;
	for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
		vec2 c = i + vec2(float(x), float(y));
		vec2 hs = sch_hash(c + 31.0);
		if (hs.x > stufe * 0.85 + 0.05) continue;
		vec2 m = (c + 0.2 + 0.6 * sch_hash(c + 7.0)) * zg;
		float r = mix(0.07, 0.2, hs.y) * (0.75 + 0.4 * stufe);
		vec2 dv = p - m;
		float d = length(dv);
		if (d >= r) continue;
		float t = d / r;
		float dep = r * mix(0.06, 0.14, sch_hash(c + 3.0).x) * (0.5 + stufe);
		h -= dep * (1.0 - t * t * (3.0 - 2.0 * t));
		grad -= dep * (-6.0 * t + 6.0 * t * t) / r * dv / max(d, 1e-4);
		if (stufe > 0.9 && hs.y > 0.5) {
			// Loch mit gerissenem Rand: Radius je Richtung verrauscht (Zacken), darum ein heller, aufgebogener Saum
			float rh = 0.32 * (0.75 + 0.5 * sch_noise(dv / max(d, 1e-4) * 3.0 + c * 1.7 + d * 9.0));
			loch = max(loch, 1.0 - smoothstep(rh - 0.025, rh, t));
			lochrand = max(lochrand, smoothstep(rh - 0.02, rh, t) * (1.0 - smoothstep(rh, rh + 0.12, t)));
		}
	}
	return h;
}

// stufe 0..1 (COLOR.a), fp = Flächenkoordinaten in m. Ändert Farbe, Rauheit und AO; gibt die Vertiefung 0..1 zurück.
// vt = Blickrichtung (Fläche → Kamera) in Flächenkoordinaten (u, v, Normale); für die Tiefe herausgebrochener Ziegel.
// neig = Höhengradient (dh/du, dh/dv) für die Normale im Aufrufer (Ausbruchränder, Dellen): n' = n − u·neig.x − v·neig.y.
float schaden_anwenden_n(float stufe, vec2 fp, vec3 vt, inout vec3 col, inout float rough, inout float ao, inout float met, out vec2 neig) {
	neig = vec2(0.0);
	if (stufe < 0.01) return 0.0;
	bool ist_ziegel = schaden_stein.x > 0.0;
	bool ist_metall = schaden_metall > 0.5 && !ist_ziegel;
	// Gerichteter Raum: schaden_faser streckt das Muster (Holz: lang entlang der Faser, schmal quer dazu), höchstens 1:3,3
	// (QS Runde 26: Holz Stufe 4 sonst gestreckte Streifen). Stein, Putz, Beton: (1, 1), ungerichtet.
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.3));
	vec2 fq = fp * fs;
	vec2 fz = max(schaden_faser, vec2(0.25 * max(schaden_faser.x, schaden_faser.y)));   // Faserfrequenz, begrenzt gestreckt
	float pix = length(fwidth(fp));                                                       // Pixelgröße in m (Filter Ferne)
	float nah = 1.0 - smoothstep(0.004, 0.02, pix);                                      // Feinheiten nur nah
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

	if (ist_metall) {
		// Blech/Stahl (QS Runde 26): Dellen über die Normale, Kratzer bis aufs blanke Metall, Rost in Teilen der Fläche,
		// ab Stufe 2 Risse mit hellem, aufgebogenem Rand, in Stufe 4 herausgerissene Löcher. Keine Farbringe.
		vec2 g; float loch, lochrand;
		float h = sch_dellen(fp, stufe, g, loch, lochrand);
		neig = g * (1.0 - smoothstep(0.01, 0.04, pix));
		float mulde = clamp(-h / 0.015, 0.0, 1.0);
		// Kratzer: zwei Scharen feiner Linien, deren Richtung langsam über die Fläche wandert (keine Zellkanten)
		float kratz = 0.0;
		for (int s = 0; s < 2; s++) {
			float fsd = float(s);
			float wink = sch_noise(fp * 0.12 + fsd * 17.0) * 6.2832;   // Richtung wandert nur langsam (keine Bögen)
			vec2 dir = vec2(cos(wink), sin(wink));
			float quer = dot(fp, vec2(-dir.y, dir.x)) * 70.0;
			float laengs = dot(fp, dir);
			float fw = fwidth(quer);
			float linie = 1.0 - smoothstep(0.03, 0.03 + fw + 0.04, abs(fract(quer) - 0.5));
			float stueck = smoothstep(0.8, 0.86, sch_noise(vec2(laengs * 5.0, floor(quer) * 0.71 + fsd * 9.0)));
			kratz = max(kratz, linie * stueck * clamp(0.3 / max(fw, 1e-3), 0.0, 1.0));
		}
		// sparsam (Bild Stahl: Gitter aus hellen Linien wirkte aufgemalt): nur in Teilflächen, wächst mit der Stufe
		kratz *= smoothstep(0.1, 0.9, stufe) * smoothstep(0.55, 0.8, sch_noise(fp * 1.7 + 23.0) + 0.2 * mulde);
		// Rost: wolkig, weiche Ränder, sammelt sich in Mulden und an Rissen
		// Rost: senkrecht gelaufene Fahnen (Wasser läuft ab), dunkelbraun, weiche Ränder; nicht an die Mulden gebunden
		// (Bild-QS: runde helle Flecken lasen sich wieder als Kringel)
		float rost = smoothstep(0.58, 0.86, sch_noise(fp * vec2(2.6, 0.7) + 41.0) * 0.55 + sch_noise(sch_dreh1(fp) * 9.0) * 0.3 + riss * 0.4 + mulde * 0.08)
		           * smoothstep(0.3, 1.0, stufe);
		vec3 rostfarbe = mix(vec3(0.13, 0.065, 0.03), vec3(0.24, 0.12, 0.05), sch_noise(fp * 31.0));
		col = mix(col, rostfarbe, rost * 0.75);
		met = mix(met, 0.0, rost);
		rough = mix(rough, 0.9, rost);
		col = mix(col, max(col * 1.25, schaden_innen * 0.8), kratz * 0.4);   // blank gekratzt: heller als die Fläche
		met = mix(met, 0.6, kratz);
		rough = mix(rough, 0.5, kratz);
		rough = min(rough + 0.12 * mulde, 1.0);              // gestauchte Mulde matter (P2: Delle überstrahlt)
		ao *= 1.0 - 0.25 * mulde;
		// Risse im Blech: dunkler Spalt, daneben heller aufgebogener Rand (nur ab Stufe 2)
		float rs = step(0.45, stufe);
		float spalt = (1.0 - smoothstep(b1 * 0.3, b1 * 0.6 + 1e-4, k1)) * maske1 * rs * step(0.0005, b1);
		float lippe = (1.0 - smoothstep(b1 * 0.6, b1 * 2.5 + 0.002, k1)) * maske1 * rs * (1.0 - spalt);
		col = mix(col, schaden_innen * 1.1, lippe * 0.7 * nah);
		met = mix(met, schaden_metall, lippe * nah);
		col = mix(col, vec3(0.02), spalt);
		// Loch: dunkel (Hohlraum dahinter), Saum blank und verbogen
		col = mix(col, schaden_innen * 1.15, lochrand * 0.8);
		met = mix(met, schaden_metall, lochrand);
		rough = mix(rough, 0.5, lochrand);
		col = mix(col, vec3(0.012), loch);
		met = mix(met, 0.0, loch); rough = mix(rough, 1.0, loch); ao *= 1.0 - 0.9 * loch;
		neig *= 1.0 - loch;
		col *= 1.0 - 0.15 * stufe * smoothstep(0.3, 0.8, sch_noise(fp * 0.6 + 4.0));   // Staub
		return max(max(mulde * 0.5, spalt), loch);
	}

	if (ist_ziegel) {
		// Ziegel: Risse folgen den Fugen (Treppenriss), Steine selbst bleiben meist heil
		float reihe = floor(fp.y / schaden_stein.y);
		vec2 sp = vec2(fp.x / schaden_stein.x + 0.5 * mod(reihe, 2.0), fp.y / schaden_stein.y);
		vec2 l = fract(sp);
		float dfu = min(min(l.x, 1.0 - l.x) * schaden_stein.x, min(l.y, 1.0 - l.y) * schaden_stein.y);   // Abstand zur Fuge in m
		vec3 stz;
		bool scan_z = sch_stein_scan(fp, stz);
		if (scan_z) dfu = min(min(stz.x, stz.y), min(l.y, 1.0 - l.y) * schaden_stein.y);
		// R6: Das Rauschen lief in Zellkoordinaten (Schritt 0,35/0,6) → Nachbarsteine bekamen fast denselben Wert und
		// die Fugenrisse liefen als dunkle Bänder über ganze Reihen. Jetzt Hash je Stein plus Nest in Metern.
		vec2 zr = floor(sp);
		vec2 mr = vec2((zr.x + 0.5 - 0.5 * mod(reihe, 2.0)) * schaden_stein.x, (zr.y + 0.5) * schaden_stein.y);
		if (scan_z) { zr = vec2(stz.z, reihe); mr.x = fp.x - stz.x + 0.5 * (stz.x + stz.y); }
		float zw = sch_hash(zr + 17.0).x * 0.5 + sch_noise(mr * 2.3 + 9.0) * 0.5;
		float zug = smoothstep(0.55, 0.75, zw) * maske1;
		riss = max(riss * 0.25, (1.0 - smoothstep(0.003, 0.008, dfu)) * zug);
	}
	float schwelle = 0.88 - stufe * 0.36;
	float abpl;
	vec3 innen;
	float ab_wert = 0.0;
	if (ist_ziegel) {
		// Ziegel: Entscheidung je Stein (Läuferverband, jede zweite Reihe um einen halben Stein versetzt), Bruch an den Fugen.
		vec2 sz = schaden_stein;
		float reihe = floor(fp.y / sz.y);
		vec2 sp = vec2(fp.x / sz.x + 0.5 * mod(reihe, 2.0), fp.y / sz.y);
		vec2 zelle = floor(sp);
		// Bild-QS R4 P1: Die Entscheidung lief über ein Rauschen in ZELLkoordinaten mit Schrittweite 0,3 (y) bzw. 0,48 (x).
		// Benachbarte Reihen bekamen damit fast denselben Wert → treppenförmige Rechteckbänder über ganze Steinreihen.
		// Jetzt: Hash je Stein (keine Nachbarschaft) plus ein Schadensnest in METERN, also runde Nester statt Bänder.
		vec2 mitte = vec2((zelle.x + 0.5 - 0.5 * mod(reihe, 2.0)) * sz.x, (zelle.y + 0.5) * sz.y);
		float nest_z = sch_noise(mitte * 2.3 + 9.0) * 0.6 + sch_noise(sch_dreh1(mitte) * 6.1 + 3.0) * 0.4;
		vec2 lm = fract(sp) * sz;                                  // Lage im Stein in m
		float slen = sz.x;                                         // Länge dieses Steins
		vec2 zl = zelle + vec2(-1.0, 0.0), zrn = zelle + vec2(1.0, 0.0);
		vec3 st;
		if (sch_stein_scan(fp, st)) {
			slen = st.x + st.y;
			lm.x = st.x;
			zelle = vec2(st.z, reihe);
			mitte.x = fp.x - st.x + 0.5 * slen;
			nest_z = sch_noise(mitte * 2.3 + 9.0) * 0.6 + sch_noise(sch_dreh1(mitte) * 6.1 + 3.0) * 0.4;
			vec3 sn;
			zl = sch_stein_scan(fp - vec2(st.x + 0.012, 0.0), sn) ? vec2(sn.z, reihe) : zelle + vec2(-0.5, 0.0);
			zrn = sch_stein_scan(fp + vec2(st.y + 0.012, 0.0), sn) ? vec2(sn.z, reihe) : zelle + vec2(0.5, 0.0);
		}
		ab_wert = sch_hash(zelle + 4.0).x * 0.55 + nest_z * 0.45;
		// Bild-QS R5 P1: Nebeneinanderliegende Steine einer Reihe fielen gemeinsam aus und bildeten dunkle Bänder, durch
		// den Halbsteinversatz treppenförmig. Ein Stein fällt jetzt nur, wenn er in seiner Reihe stärker beschädigt ist als
		// beide Nachbarn (bis Stufe 3), erst in Stufe 4 dürfen zwei nebeneinander fehlen.
		float nl = sch_hash(zl + 4.0).x * 0.55 + nest_z * 0.45;
		float nr = sch_hash(zrn + 4.0).x * 0.55 + nest_z * 0.45;
		float einzeln = (ab_wert >= nl && ab_wert >= nr) || stufe > 0.9 ? 1.0 : 0.0;
		abpl = step(schwelle, ab_wert) * einzeln;
		// Herausgebrochener Stein mit Tiefe (QS Runde 26: 10 cm, sichtbare Laibung, gebrochener Rand): Kastenparallaxe.
		// Der Blickstrahl läuft bis zum Grund (hintere Steinlage); verlässt er vorher den Stein, trifft er die Laibung
		// (oben dunkel, unten hell, seitlich mittel), je tiefer desto dunkler.
		const float tief = 0.10;
		vec2 dv = -vt.xy / max(vt.z, 0.15) * tief;                 // Versatz bis zum Grund
		float tx = dv.x > 1e-5 ? (slen - lm.x) / dv.x : (dv.x < -1e-5 ? -lm.x / dv.x : 1e3);
		float ty = dv.y > 1e-5 ? (sz.y - lm.y) / dv.y : (dv.y < -1e-5 ? -lm.y / dv.y : 1e3);
		float te = min(min(tx, ty), 1.0);
		vec2 ph = fp + dv * te;                                    // Trefferpunkt (Flächenkoordinaten)
		float korn = sch_noise(ph * 140.0 + te * 13.0) * nah + 0.5 * (1.0 - nah);
		vec3 stein_bruch = mix(schaden_innen, vec3(dot(schaden_innen, vec3(0.3, 0.59, 0.11))), 0.3) * (0.75 + 0.45 * korn);   // Bruch matter, weniger orange
		if (te >= 1.0) {
			// Grund: hintere Steinlage um einen halben Stein versetzt, eigene Fugen, Kontaktschatten an den Rändern,
			// oben vom Sturz verschattet
			vec2 lg = lm + dv;
			float rd = min(min(lg.x, slen - lg.x), min(lg.y, sz.y - lg.y));
			vec2 spb = vec2(ph.x / sz.x + 0.5 * mod(floor(ph.y / sz.y) + 1.0, 2.0) + 0.25, ph.y / sz.y);
			vec2 lb = fract(spb);
			float fb = min(min(lb.x, 1.0 - lb.x) * sz.x, min(lb.y, 1.0 - lb.y) * sz.y);
			float fuge_h = 1.0 - smoothstep(0.003, 0.006, fb);
			vec3 hinten = schaden_innen * (0.85 + 0.3 * sch_hash(floor(spb) + 17.0).x) * (0.8 + 0.3 * korn);
			innen = mix(hinten, hinten * 0.35, fuge_h) * 0.85 * (0.6 + 0.4 * smoothstep(0.0, 0.025, rd))
			      * (0.6 + 0.4 * smoothstep(0.0, 0.05, sz.y - lg.y));
		} else {
			// Laibung: Die Körnung darf nicht aus der Wandebene abgetastet werden, sonst zieht sie mit dem Strahl in die
			// Tiefe (Bild-QS R4 P1: „Textur in den Löchern gestreckt“). Koordinaten = längs der Kante und in die Tiefe.
			float dep = te * tief;
			vec2 lk = ty < tx ? vec2(ph.x, dep) : vec2(ph.y, dep);
			float korn_l = sch_noise(lk * 150.0) * 0.55 + sch_noise(lk * 44.0 + 5.0) * 0.45;
			vec3 laib = mix(schaden_innen, vec3(dot(schaden_innen, vec3(0.3, 0.59, 0.11))), 0.3)
			          * (0.75 + 0.45 * mix(0.5, korn_l, nah));
			float hell = ty < tx ? (dv.y > 0.0 ? 0.45 : 0.9) : 0.65;   // Sturz unten dunkel, Sohlbank hell, Seiten mittel
			innen = laib * hell * (1.0 - 0.45 * te);
		}
		// Gebrochener Rand: an der Öffnung bleibt ein unregelmäßiger Rest der Steinfront stehen (frischer Bruch, heller)
		float dl = min(min(lm.x, slen - lm.x), min(lm.y, sz.y - lm.y));
		float randb = 0.002 + 0.006 * sch_noise(fp * 45.0 + 2.0);
		float rest = (1.0 - smoothstep(randb - 0.0015, randb, dl)) * nah;
		innen = mix(innen, mix(col, stein_bruch, 0.6), rest);
		neig = vec2(0.0);
	} else if (schaden_brett != 0.0) {
		// Holz (Bild-QS + Bau/Welt R3/R41: Abplatzer lasen sich als orange Wachstropfen mit Laufnasen): Splitter je Brett,
		// längs der Faser, als schmale Späne mit spitz und zackig auslaufenden Enden; frisches Holz hell-beige, Faserlinien.
		float bw = abs(schaden_brett);
		vec2 bq = schaden_brett > 0.0 ? fp : fp.yx;                 // x = längs der Faser, y = quer
		float brett = floor(bq.y / bw);
		float yq = fract(bq.y / bw);                                 // 0..1 quer im Brett
		float spur = floor(yq * 3.0);                                // drei Spanspuren je Brett
		float yl = fract(yq * 3.0);
		vec2 hs = sch_hash(vec2(brett, spur) + 3.7);
		float L = 0.12 + 0.45 * hs.x;                                // Spanlänge
		float xl = bq.x / L + hs.y * 7.0;
		float seg = floor(xl), t = fract(xl);
		vec2 hz = sch_hash(vec2(seg, brett * 3.0 + spur) + 11.0);
		// Späne gehäuft (Bild v3: gleichmäßig verteilte Blätter): nur in Schadensnestern, dort dicht
		float nest = smoothstep(0.58, 0.85, sch_noise(fp * 0.8 + 31.0) * 0.75 + sch_noise(fp * 3.7 + 5.0) * 0.25 + stufe * 0.12);
		float an = step(hz.x, (0.10 + 0.42 * stufe) * nest);   // Dichte wächst flacher, Stufe 4 bleibt lesbar
		// Breite des Spans: asymmetrisch (eine Seite länger ausgerissen), Enden spitz, Rand zackig längs der Faser
		vec2 hw = sch_hash(vec2(seg, brett) + 29.0);
		float ta = pow(t, 0.45 + 1.1 * hw.x);
		float spitz = pow(clamp(sin(ta * 3.14159), 0.0, 1.0), 0.5 + 0.9 * hz.y);
		float zack = (sch_noise(vec2(bq.x * 140.0, brett * 7.0 + spur)) - 0.5) * 0.7 + (sch_noise(vec2(bq.x * 37.0, spur * 3.0 + brett)) - 0.5) * 0.4;
		// Bau/Welt R45 P1: In Stufe 4 wurden die Späne breiter als ihre Spur, liefen zusammen und verschmierten.
		// Halbe Breite jetzt hart unter 0,46 Spurbreiten gedeckelt, Zuwachs mit der Stufe deutlich flacher.
		float halb = min((0.14 + 0.20 * stufe) * (0.55 + 0.65 * hw.y) * spitz + zack * 0.14, 0.46);
		yl = yl + (hw.x - 0.5) * 0.4 * (1.0 - spitz);   // Spanachse nicht mittig
		float d = halb - abs(yl - 0.5);                              // > 0 innerhalb des Spans (in Spurbreiten)
		float fwq = fwidth(yl) + 1e-4;
		abpl = an * smoothstep(-fwq, fwq, d);
		ab_wert = abpl;
		// Tiefe: 3..8 mm, Rand steil, Grund mit Faserrillen
		float tiefe_m = 0.003 + 0.005 * stufe;
		float rand = smoothstep(0.0, 0.12, d);
		neig = vec2(0.0, (yl > 0.5 ? 1.0 : -1.0) * tiefe_m / (0.12 * bw / 3.0)) * an * (1.0 - rand) * step(0.0, d)
		     * (1.0 - smoothstep(0.004, 0.015, pix));
		if (schaden_brett < 0.0) neig = neig.yx;
		// Faserrillen im Grund: vorher 6 Perioden/m längs → 16-cm-Streifen, die als Schmierer lasen.
		float rille = sch_noise(vec2(bq.x * 24.0, bq.y * 300.0)) * 0.5 + sch_noise(vec2(bq.x * 72.0, bq.y * 120.0 + 5.0)) * 0.3 + sch_noise(vec2(bq.x * 7.0, bq.y * 60.0 + 2.0)) * 0.2;
		innen = schaden_innen * (0.62 + 0.3 * rille) * (0.85 + 0.2 * hz.y);
		innen = mix(innen, col * 0.85, 0.2 + 0.25 * hw.y);                     // Staub/Altholz-Ton, nicht frisch geleimt
		innen *= 1.0 - 0.3 * (1.0 - rand) * an;                        // Kante im Schatten der stehenden Fasern
		ao *= 1.0 - 0.25 * abpl * (1.0 - rand);
	} else {
		// Ungerichtete Baustoffe (Beton, Putz, Stahlbeton) und Holz: zusammenhängende Ausbrüche mit weichem, aber
		// scharf gefiltertem Rand (Breite nach Pixelgröße, keine Pixeltreppe), Tiefe über die Normale statt Schwarzbalken.
		float sk = fs.x * fs.y > 0.9 ? 0.55 : 1.0;
		vec2 qa = fq * sk;
		ab_wert = sch_ab_feld(qa);
		float fw = fwidth(ab_wert);

		abpl = smoothstep(schwelle - fw, schwelle + fw + 0.004, ab_wert);
		// Höhe: gestaffelte Terrassen statt einer flachen Mulde (Bild-QS R4 P1: Abplatzer lasen sich als flache
		// Grauflecken wie ein Tarnmuster). Jede Terrasse hat eine eigene Bruchkante; der Gradient wird an den Kanten
		// steil, dazwischen fast null, so dass die Kante als Linie mit Schattenseite stehen bleibt.
		const float e = 0.004;
		float tiefe_m = 0.012 + 0.02 * stufe;
		float h0 = -tiefe_m * sch_terrassen(ab_wert, schwelle);
		float h1 = h0, h2 = h0;
		// Leistung (Liste P): Die beiden Nachbarproben kosten je 5 Rauschwerte und 9 Zellhashes. sch_terrassen ist
		// außerhalb des Kantenfensters konstant, dort ist der Gradient null. Über 4 mm kann sich ab_wert nicht um mehr
		// als ~0,05 ändern, deshalb ist das Fenster mit 0,1 Rand sicher und die Ersparnis qualitätsneutral.
		float dw = ab_wert - schwelle;
		if (dw > -0.1 && dw < 0.22) {
			float a1 = sch_ab_feld((fp + vec2(e, 0.0)) * fs * sk), a2 = sch_ab_feld((fp + vec2(0.0, e)) * fs * sk);
			h1 = -tiefe_m * sch_terrassen(a1, schwelle);
			h2 = -tiefe_m * sch_terrassen(a2, schwelle);
		}
		neig = vec2(h1 - h0, h2 - h0) / e * (1.0 - smoothstep(0.004, 0.015, pix));
		float faser = sch_noise(fp * fz * 9.0) * 0.6 + sch_noise(fp * fz * 31.0) * 0.4;
		float je_fleck = sch_noise(fq * 1.3 + 21.0);
		innen = schaden_innen * (0.55 + 0.5 * faser) * (0.8 + 0.35 * je_fleck);
		if (schaden_faser.x == schaden_faser.y) {
			// Grund mit Bruchkorn, Zuschlag und Poren statt flacher Sandfläche
			float korn = sch_noise(sch_dreh1(fp) * 140.0), grob = sch_noise(sch_dreh2(fp) * 38.0 + 3.0);
			innen *= mix(0.86 + 0.28 * korn, 0.72 + 0.5 * korn, nah);   // Korn auch aus mittlerer Entfernung
			innen = mix(innen, innen * vec3(1.25, 1.2, 1.1), smoothstep(0.68, 0.85, grob) * 0.7);
			innen *= 1.0 - 0.55 * smoothstep(0.82, 0.92, sch_noise(sch_dreh1(fp) * 90.0 + 11.0)) * nah;
		} else {
			float rille = sch_noise(fp * fz * 23.0 + 7.0);
			innen *= 1.0 - 0.45 * smoothstep(0.62, 0.85, rille);
		}
		// Tiefenstaffelung sichtbar machen: jede Terrasse dunkler, an jeder Bruchkante eine Schattenseite
		// (tieferliegende Seite) und eine helle Seite (frisch gebrochener Grat).
		float ter = -h0 / max(tiefe_m, 1e-4);   // = sch_terrassen(ab_wert, schwelle), schon berechnet
		innen *= 1.0 - 0.22 * ter;
		innen *= 0.9 + 0.2 * sch_noise(fq * 2.7 + 13.0);
		float hoeher = clamp((max(h1, h2) - h0) / max(tiefe_m, 1e-4), 0.0, 1.0);   // Nachbar höher → ich liege im Winkel
		innen *= 1.0 - 0.3 * hoeher;
		ao *= 1.0 - 0.35 * hoeher * abpl;
		// Kontaktschatten unten im Ausbruch (weich, kein Balken)
		ao *= 1.0 - 0.3 * abpl * (1.0 - smoothstep(schwelle, schwelle + 0.1, ab_wert));
	}
	col = mix(col, innen, abpl);
	met = mix(met, schaden_metall, abpl);
	col *= 1.0 - 0.55 * riss;                       // Riss
	col *= 1.0 - 0.18 * stufe * smoothstep(0.3, 0.8, sch_noise(fp * 0.6 + 4.0)); // Staub und Ruß
	rough = mix(rough, 0.95, max(abpl, riss));
	ao *= 1.0 - 0.5 * riss - 0.15 * abpl;
	return max(abpl * 0.6, riss);
}

float schaden_anwenden_v(float stufe, vec2 fp, vec3 vt, inout vec3 col, inout float rough, inout float ao, inout float met) {
	vec2 neig;
	return schaden_anwenden_n(stufe, fp, vt, col, rough, ao, met, neig);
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
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.3));
	float h = sch_noise(fp * fs * 9.0) * 0.6 + sch_noise(fp * fs * 31.0) * 0.4;
	if (schaden_metall > 0.5) return 0.15 * sch_noise(fp * 9.0);                   // Blech: glatt, leicht verbeult
	if (schaden_faser.x == schaden_faser.y) h += 0.25 * sch_noise(fp * 140.0);   // Bruchkorn spürbar
	return h;
}
void schaden_bruchflaeche(vec2 fp, float tiefe, inout vec3 col, inout float rough, inout float ao, inout float met) {
	vec2 fs = max(schaden_faser / max(max(schaden_faser.x, schaden_faser.y), 1e-3), vec2(0.3));
	// Faserfrequenz längs höchstens 1:4 gestreckt (QS Runde 26: Holz Stufe 4 zeigte meterlange glatte Streifen)
	vec2 fz = max(schaden_faser, vec2(0.25 * max(schaden_faser.x, schaden_faser.y)));
	float faser = sch_noise(fp * fz * 9.0) * 0.6 + sch_noise(fp * fz * 31.0) * 0.4;
	float je_fleck = sch_noise(fp * fs * 1.3 + 21.0);
	col = schaden_innen * (0.6 + 0.45 * faser) * (0.85 + 0.25 * je_fleck) * (1.0 - 0.35 * tiefe);
	if (schaden_faser.x != schaden_faser.y) {
		// Holz: Splitter und Spaltrillen längs der Faser (QS Runde 7: vorher glatt und beige)
		// Feine Spaltrillen als lange, dünne Linien (Splitter), keine dunklen Flecken (Bild Runde 26: Holz Stufe 4 fleckig)
		vec2 fr = fp * vec2(schaden_faser.x >= schaden_faser.y ? 140.0 : 5.0, schaden_faser.x >= schaden_faser.y ? 5.0 : 140.0);
		float rille = sch_noise(fr + 7.0) * 0.7 + sch_noise(fr * 2.3 + 3.0) * 0.3;
		col *= 1.0 - 0.35 * smoothstep(0.6, 0.8, rille) * (1.0 - smoothstep(0.002, 0.008, length(fwidth(fp))));
		col *= 0.9 + 0.2 * sch_noise(fp * fz * 70.0);
	} else {
		// Ziegel, Beton, Putz: Bruchkorn (Sand, Zuschlag) und Poren statt glatter Farbfläche
		float korn = sch_noise(fp * 140.0), grob = sch_noise(fp * 38.0 + 3.0);
		col *= 0.72 + 0.5 * korn;
		col = mix(col, col * vec3(1.25, 1.2, 1.1), smoothstep(0.7, 0.85, grob) * 0.6);   // helle Zuschlagkörner
		col *= 1.0 - 0.6 * smoothstep(0.82, 0.92, sch_noise(fp * 90.0 + 11.0));            // Poren
	}
	rough = 0.92;
	if (schaden_metall > 0.5) {
		// Blech/Stahl (Bild-QS R3 P4: umgeknickte Platte trug Betonkorn): Bruchfläche = Blechrückseite bzw. Schnittkante,
		// glatt, metallisch, mit Walzstreifen und Rostanflug in Teilflächen, kein Korn, keine Poren
		float walz = sch_noise(fp * vec2(2.0, 60.0)) * 0.6 + sch_noise(fp * 9.0 + 4.0) * 0.4;
		float rost = smoothstep(0.55, 0.85, sch_noise(fp * vec2(2.6, 0.8) + 41.0) * 0.7 + sch_noise(fp * 11.0) * 0.3);
		col = mix(schaden_innen * (0.8 + 0.25 * walz), vec3(0.16, 0.08, 0.04), rost * 0.8) * (1.0 - 0.25 * tiefe);
		rough = mix(0.42, 0.85, rost);
		met = schaden_metall * (1.0 - 0.8 * rost);
		ao *= 1.0 - 0.2 * tiefe;
		return;
	}
	ao *= 1.0 - 0.4 * tiefe;
	met = schaden_metall;
	if (schaden_bewehrung > 0.0 && tiefe > 0.3) {
		// Stahlbeton: Bewehrung als Geometrie liefert der Spiel-Thread (Fracture). Der Shader zeigt nur Rostfahnen im
		// Bruch entlang der Stablage, weich und unregelmäßig, keine aufgemalten Stäbe (QS Runde 26).
		vec2 g = abs(fract(fp / schaden_bewehrung) - 0.5) * schaden_bewehrung;
		float dmin = min(g.x, g.y);
		float fahne = (1.0 - smoothstep(0.01, 0.045, dmin + 0.02 * sch_noise(fp * 17.0))) * smoothstep(0.35, 0.7, sch_noise(fp * 3.3 + 5.0));
		col = mix(col, col * vec3(1.05, 0.72, 0.5), fahne * 0.6 * smoothstep(0.3, 0.7, tiefe));
	}
}
