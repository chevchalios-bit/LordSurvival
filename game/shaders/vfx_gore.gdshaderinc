// VFX-Rolle, Stufe V2/V3 (Master v18 10f): Blut am Körper und Gore-Bereiche für die VAT-Zombies.
// Einbindung in zombie_vat.gdshader (Spiel-Thread):
//   #include "res://shaders/vfx_gore.gdshaderinc"      (nach den uniforms)
//   vertex():   am Ende  GORE_VERTEX
//   fragment(): nach ALBEDO/ROUGHNESS/SPECULAR  GORE_FRAGMENT
// INSTANCE_CUSTOM.a = VfxGore.Pack(maske, blut): ganzzahliger Teil Bitmaske der 12 Bereiche, Nachkomma Blutmenge 0–0,99.
// Bereichsnummer je Dreieck (ab V3) in COLOR.r * 255: 0–11 Körperbereich, 16–25 Stumpfkappe des Bereichs (n - 16),
// 32–43 Stumpfform der Schulter/Hüfte für Bereich n - 32 (nur sichtbar, wenn er ab ist; R12), 255 = keiner.

uniform bool gore_regions = true;           // Modelle ohne Vertexfarbe liefern COLOR.r = 1 (255) und bleiben unberührt
uniform vec3 gore_blood_wet = vec3(0.032, 0.0018, 0.0015);   // linear, dunkles altes Blut
uniform vec3 gore_blood_dry = vec3(0.022, 0.0065, 0.004);

// Elternbereich je Bereich (Asset-Thread 6.12.): 1→0, 0→11, 2/4→11, 3→2, 5→4, 6/8→10, 7→6, 9→8
const int GORE_PARENT[12] = int[](11, 0, 11, 2, 11, 4, 10, 6, 10, 8, -1, -1);

varying float g_blood;
varying vec3 g_obj;
varying float g_cap;   // 1 auf Stumpfkappen: Wundfläche wird prozedural gezeichnet (QS A32)
varying vec2 g_hole;   // Öffnungen in der Kappe: COLOR.g (Tiefe 0–1), COLOR.b (Art)
varying float g_creg;  // Bereich der Kappe (0 Hals … 9)
varying float g_mask;  // Bitmaske der abgetrennten Bereiche (für den Blutsaum am Schnitt). R7: nur als int(g_mask + 0.5) lesen –
                       // interpoliert wird aus 3,0 pixelweise 2,9999 → Bit fehlt → Blutsaum/Fransen flackerten im Raster (Bild-QS „Karogitter“)
varying float g_amp;   // R5: Reliefhöhe je Kappengröße (COLOR.a 0,8–1 auf Kappen: Hals/Arm/Bein)
varying float g_soak;  // MH R2: 1 = Haut am Halsstumpf blasser Figuren (COLOR.a 0,9 im Blutsaum): breit eingedunkelt
varying float g_cloth; // 1 = Stoff am Schnitt (COLOR.a 0,5): reißt in Fransen aus, statt als Dreieckszacken zu stehen

float g_hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float g_noise(vec3 x) {
	vec3 i = floor(x); vec3 f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(g_hash(i), g_hash(i + vec3(1,0,0)), f.x), mix(g_hash(i + vec3(0,1,0)), g_hash(i + vec3(1,1,0)), f.x), f.y),
	           mix(mix(g_hash(i + vec3(0,0,1)), g_hash(i + vec3(1,0,1)), f.x), mix(g_hash(i + vec3(0,1,1)), g_hash(i + vec3(1,1,1)), f.x), f.y), f.z);
}
float g_fbm(vec3 p) { return g_noise(p) * 0.55 + g_noise(p * 2.13) * 0.3 + g_noise(p * 4.7) * 0.15; }

// Varyings dürfen nur in vertex()/fragment() selbst gesetzt werden, daher die Makros unten.
float gore_is_cap(vec4 col) { int r = int(col.r * 255.0 + 0.5); return (r >= 16 && r < 28) ? 1.0 : 0.0; }

vec4 gore_vertex(float packed, inout vec3 vtx, vec4 col) {
	float m = floor(packed + 0.001);
	vec4 res = vec4(vtx, clamp(packed - m, 0.0, 0.99));
	if (gore_regions) {
		int region = int(col.r * 255.0 + 0.5);
		int mask = int(m);
		if (region < 12) {
			// Körperbereich verschwindet, wenn er abgetrennt ist
			if (((mask >> region) & 1) == 1) vtx = vec3(0.0, -1000.0, 0.0);
		} else if (region >= 32 && region < 44) {
			// R12: Stumpfform des Elternbereichs (Schulter/Hüfte mit Stumpfgewichten), nur wenn das Kind ab ist;
			// das Original liegt im Kindbereich und verschwindet dann. Heile Zombies behalten die unveränderte Form.
			int r = region - 32;
			if (((mask >> r) & 1) == 0) vtx = vec3(0.0, -1000.0, 0.0);
		} else if (region >= 16 && region < 28) {
			// Stumpfkappe r+16 nur zeigen, wenn r ab ist und sein Elternbereich nicht (sonst hängt sie in der Luft)
			int r = region - 16;
			int parent = GORE_PARENT[r];
			bool cut = ((mask >> r) & 1) == 1;
			bool parentCut = parent >= 0 && ((mask >> parent) & 1) == 1;
			if (!cut || parentCut) vtx = vec3(0.0, -1000.0, 0.0);
		}
	}
	return res;
}

// Wundfläche einer Stumpfkappe (QS P1 F2, Neubau 6.12.): Die Form steckt in der Geometrie (eingesunkenes Fleisch,
// vorstehender Knochen), der Shader malt nur das Gewebe. Von außen nach innen: schmaler Hautsaum, fleckiges Unterhautfett,
// Muskelbündel mit hellen Faszienlinien (Zellmuster, keine Ringe), Knochen mit Kortikalis und schwammigem Mark.
// Öffnungen (Luft-/Speiseröhre, Rückenmarkkanal) kommen als eigene Scheiben: hole.x = 0 Fleisch … 0,55 Wand … 1 Lumen,
// hole.y = Art (0 Luftröhre, 0,5 Speiseröhre, 1 Rückenmark). Alle Kappen liegen in UV auf derselben Scheibe.
const vec2 GORE_CAP_C = vec2(0.421, 0.098);
const float GORE_CAP_R = 0.088;
vec2 g_cell(vec2 p) {   // Abstand zur nächsten und zweitnächsten Zelle (Muskelbündel), x = F1, y = F2
	vec2 ip = floor(p); vec2 fp = fract(p); float f1 = 8.0, f2 = 8.0;
	for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
		vec2 o = vec2(float(x), float(y));
		vec2 h = vec2(g_hash(vec3(ip + o, 1.7)), g_hash(vec3(ip + o, 4.3)));
		float d = length(o + h * 0.8 + 0.1 - fp);
		if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) { f2 = d; }
	}
	return vec2(f1, f2);
}
// Muskelgruppen je Körperteil (gewichtetes Voronoi, Lage anatomisch, +y = vorn): x = Abstand zur nächsten, y = zur zweitnächsten, z = Gruppe
vec3 gore_groups(vec2 d, vec3 gp, float creg) {
	vec2 p = d;
	int creg_i = int(creg + 0.5);
	if (creg_i == 4 || creg_i == 5 || creg_i == 8 || creg_i == 9) p.x = -p.x;   // rechte Seite gespiegelt
	p += (vec2(g_noise(gp * 14.0), g_noise(gp * 14.0 + 9.0)) - 0.5) * 0.28;       // Grenzen geschwungen
	p += (vec2(g_noise(vec3(d * 2.3, creg * 1.7)), g_noise(vec3(d * 2.3 + 5.1, creg * 1.7))) - 0.5) * 0.75;   // QS R3: keine Tortenstücke, Grenzen krumm
	vec3 sd[7];
	int ns = 0;
	if (creg_i == 0) {        // Hals: Kopfwender beidseits vorn-seitlich, Zungenbeinmuskeln vorn, Nackenmuskeln hinten, tiefe Halsmuskeln am Wirbel
		sd[0] = vec3(-0.58, 0.28, 0.10); sd[1] = vec3(0.58, 0.28, 0.10); sd[2] = vec3(0.0, 0.78, -0.08);
		sd[3] = vec3(-0.36, -0.52, 0.14); sd[4] = vec3(0.36, -0.52, 0.14); sd[5] = vec3(0.0, -0.95, 0.02); sd[6] = vec3(0.0, 0.05, -0.04); ns = 7;
	} else if (creg_i == 2 || creg_i == 4) {   // Oberarm: Bizeps, Armbeuger, Trizeps (2 Köpfe)
		sd[0] = vec3(0.05, 0.58, 0.12); sd[1] = vec3(-0.15, 0.12, -0.02); sd[2] = vec3(-0.35, -0.5, 0.16); sd[3] = vec3(0.42, -0.42, 0.04); ns = 4;
	} else if (creg_i == 3 || creg_i == 5) {   // Unterarm: Beuger, Strecker, Oberarmspeichenmuskel
		sd[0] = vec3(-0.45, 0.32, 0.06); sd[1] = vec3(0.08, 0.6, 0.0); sd[2] = vec3(0.5, -0.18, 0.04); sd[3] = vec3(-0.12, -0.58, 0.02); sd[4] = vec3(0.62, 0.42, -0.04); ns = 5;
	} else if (creg_i == 6 || creg_i == 8) {   // Oberschenkel: Quadrizeps (3), Adduktoren, Beuger hinten
		sd[0] = vec3(0.0, 0.66, 0.06); sd[1] = vec3(0.58, 0.18, 0.14); sd[2] = vec3(-0.48, 0.34, 0.0); sd[3] = vec3(-0.58, -0.32, 0.1); sd[4] = vec3(0.12, -0.62, 0.12); sd[5] = vec3(0.55, -0.42, -0.02); ns = 6;
	} else {                  // Unterschenkel: Wade (2 Köpfe), Schollenmuskel, Schienbeinmuskel, tiefe Beuger
		sd[0] = vec3(-0.32, -0.62, 0.12); sd[1] = vec3(0.34, -0.6, 0.08); sd[2] = vec3(0.0, -0.22, 0.06); sd[3] = vec3(0.38, 0.46, -0.04); sd[4] = vec3(-0.22, 0.18, -0.06); ns = 5;
	}
	float f1 = 9.0, f2 = 9.0; int gi = 0;
	for (int k = 0; k < 7; k++) {
		if (k >= ns) break;
		float dd = length(p - sd[k].xy) - sd[k].z;
		if (dd < f1) { f2 = f1; f1 = dd; gi = k; } else if (dd < f2) { f2 = dd; }
	}
	return vec3(f1, f2, float(gi));
}

// Relief der Wundfläche in m (QS R3: Polster statt gemalter Scheibe): Gruppen ungleich hoch, zur Faszie abfallend,
// Gerinnsel als erhabene Klumpen; Knochen- und Hautrand bleiben fest (Geometrie).
float gore_relief(vec2 uv, vec3 gp, float creg, float mh) {
	vec2 d = (uv - GORE_CAP_C) / GORE_CAP_R; float r = length(d);
	vec3 g = gore_groups(d, gp, creg);
	// R7 (Bild-QS „Bein flach, einzelne Muskelbäuche mit echter Höhe“): jede Gruppe wölbt sich als Kuppel aus der
	// Schnittfläche (durchtrennter Muskel quillt vor), ungleich hoch, zur Faszie tief abfallend.
	float hb = 0.0045 + g_hash(vec3(g.z, creg, 7.0)) * 0.0065;
	float dome = smoothstep(0.0, 0.5, g.y - g.x);
	// MH R2 (Bild-QS „flache Fleischscheibe mit Zielscheibenringen“, MakeHuman-Glieder, COLOR.b 0,25 auf der Kappe):
	// Muskelbäuche deutlich ungleich hoch, Faszienrinnen schmaler und tiefer → einzelne Polster statt Scheibe
	if (mh > 0.5 && creg > 1.5) { hb = 0.006 + pow(g_hash(vec3(g.z, creg, 7.0)), 0.7) * 0.012; dome = smoothstep(0.0, 0.3, g.y - g.x); }   // R8: ohne Wurzel (steile Flanken gaben Kastenstufen am Polygonraster)
	float h = hb * dome - 0.0025 + (g_noise(gp * 22.0 + 1.7) - 0.5) * 0.002;
	float clot = smoothstep(0.58, 0.74, g_fbm(gp * 13.0 + 7.7)) * smoothstep(0.35, 0.8, r);
	h += clot * 0.0035 + (g_fbm(gp * 70.0) - 0.5) * 0.0015;
	if (mh > 0.5) h += (g_fbm(gp * 38.0 + 2.3) - 0.5) * 0.004 + (g_noise(gp * 120.0) - 0.5) * 0.0012;   // MH R3: klumpig-faserig statt glatter Seidenfalten
	h *= smoothstep(0.22, 0.34, r) * (1.0 - smoothstep(0.84, 0.93, r));
	// Knochenstumpf steht etwas vor (Röhrenknochen; Hals: Wirbelkörper bündig)
	if (creg > 0.5 && creg < 5.5) h += 0.003 * (1.0 - smoothstep(0.16, 0.25, r));   // R9: Bein ohne (Sternzacken am Kappenpol)
	// Hautwulst: Haut zieht sich zurück und rollt sich am Rand auf (unrunder Rand, Fettschicht darunter tiefer)
	float wn = g_noise(gp * 16.0 + 5.0);
	float ringK = (mh > 0.5 && creg > 1.5) ? 0.35 : 1.0;   // MH R2: Wulst/Fettrinne flacher (las sich als Zielscheibenring)
	h += (0.0025 + wn * 0.003) * smoothstep(0.9, 0.955, r) * (1.0 - smoothstep(0.975, 1.0, r)) * ringK;
	h -= 0.0015 * smoothstep(0.84, 0.88, r) * (1.0 - smoothstep(0.9, 0.93, r)) * ringK;
	// R8 (Bild-QS „Kamm über der Schulter“): am Oberarm ziehen sich die durchtrennten Muskeln in den Stumpf zurück,
	// die Fläche liegt als Mulde hinter dem Hautrand statt als Platte davor
	int cr_ = int(creg + 0.5);
	if (cr_ == 2 || cr_ == 4) h -= 0.009 * (1.0 - smoothstep(0.55, 0.93, r));
	// R9 (Bild-QS „Scheibe im Rohr“): am Bein quillt der Muskelquerschnitt als Ganzes über den Hautrand vor,
	// der Hautwulst tritt dahinter zurück → keine Rohrwand mit Ring
	if (cr_ >= 6) h += 0.009 * (1.0 - r * r) * smoothstep(0.98, 0.85, r) * smoothstep(0.17, 0.32, r) - 0.004 * smoothstep(0.88, 0.97, r) * (1.0 - smoothstep(0.97, 1.0, r));
	return h;
}
float gore_fine(vec3 gp) { return (g_noise(gp * 260.0) - 0.5) * 0.0004; }   // Faserkörnung, nur Schattierung
// Bump aus Höhe (Mikkelsen): Normale aus Bildschirmableitungen der Position und der Höhe
vec3 gore_bump(vec3 nrm, vec3 pos, float h) {
	vec3 dpdx = dFdx(pos), dpdy = dFdy(pos);
	float hx = dFdx(h), hy = dFdy(h);
	vec3 r1 = cross(dpdy, nrm), r2 = cross(nrm, dpdx);
	float det = dot(dpdx, r1);
	vec3 grad = sign(det) * (hx * r1 + hy * r2);
	return normalize(abs(det) * nrm - grad);
}

void gore_wound(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, vec2 uv, vec2 hole, float creg) {
	vec2 d = (uv - GORE_CAP_C) / GORE_CAP_R;
	float n = g_fbm(gp * 38.0);
	float r = min(length(d) + (n - 0.5) * 0.04, 1.0);
	// Muskel: wenige große Muskelgruppen je Körperteil (gewichtetes Voronoi, Lage anatomisch, +y = vorn),
	// Faszien als dünne, unregelmäßige, unterbrochene Säume; innerhalb der Gruppe feine Faserpunkte.
	vec3 gg = gore_groups(d, gp, creg); float f1 = gg.x, f2 = gg.y; int gi = int(gg.z + 0.5); int creg_i = int(creg + 0.5);
	bool mhc = hole.x < 0.02 && abs(hole.y - 0.25) < 0.1;   // MH R3: MakeHuman-Kappe (auch Hals)
	bool mh_ = mhc && creg > 1.5;   // MH R2: MakeHuman-Gliedkappe
	float fw = 0.035 + g_noise(gp * 40.0) * 0.045;   // R6: breiter, weicher Übergang (kein Strich)   // R5: breiter, Spalt mit hellen Faszienflanken statt schwarzer Linie                                         // ungleich breit
	float fascia = (1.0 - smoothstep(fw * 0.3, fw + 0.05, f2 - f1)) * mix(0.45, 1.0, smoothstep(0.35, 0.6, g_noise(gp * 26.0 + 4.0)));   // R5: durchgehend, stellenweise dünner
	float tint = g_hash(vec3(float(gi), creg, 3.0));
	float fib = g_noise(gp * 300.0);
	vec3 muscle = mix(vec3(0.09, 0.011, 0.008), vec3(0.28, 0.045, 0.034), tint * 0.85 + n * 0.15);   // R8: Bein las sich als dunkle Scheibe (Perzentile 5/9/22)   // R5: Gruppen deutlicher verschieden (Bein wirkte einfarbig)   // frisch, dunkelrot (QS R3: Hals ≤110 R bei Tageslicht)
	muscle *= 0.85 + fib * 0.25;
	// MH R3 (Bild-QS „Seide/Bonbon, Schlieren statt Fasern“): Faserbündel-Enden als feines Korn mit dunklen Zwischenräumen,
	// je Gruppe kurze gerichtete Faserstriche
	if (mhc) {
		float fe = g_noise(gp * 720.0 + vec3(tint * 5.0));
		float ang_ = tint * 6.283; vec2 fd = vec2(cos(ang_), sin(ang_));
		float st = g_noise(vec3(dot(d, fd) * 9.0, dot(d, vec2(-fd.y, fd.x)) * 140.0, tint * 3.0));
		muscle *= 0.78 + 0.22 * smoothstep(0.3, 0.7, fe) + 0.18 * smoothstep(0.45, 0.8, st);   // R3a: Korn wirkte wie Frottee → schwächer
	}
	// R5: Maserung im Muskelbauch (Faserbündel-Schatten + feine Fettstreifen), damit große Kappen nicht einfarbig wirken
	float marb = smoothstep(0.72, 0.84, g_noise(gp * 70.0 + vec3(tint * 9.0)));
	muscle = mix(muscle * (0.75 + 0.5 * g_noise(gp * 18.0 + 1.3)), vec3(0.19, 0.09, 0.065), marb * 0.35);
	float gap = 1.0 - smoothstep(0.0, 0.018, f2 - f1);
	float fasK = (creg_i == 3 || creg_i == 5) ? 0.18 : 0.45;   // R8 (Bild-QS „Zielscheibe/Speichen“ am Unterarm): Grenzen dort kaum sichtbar
	vec3 c = mix(muscle, vec3(0.19, 0.085, 0.075), fascia * fasK);   // Faszie: hell-rosa Haut der Muskelgruppe
	c = mix(c, vec3(0.075, 0.014, 0.011), gap * ((creg_i == 3 || creg_i == 5) ? 0.12 : 0.3));                 // Spaltgrund: dunkelrot, nicht schwarz (R7: Bild-QS „schwarze Konturen“)
	// R8 (Bild-QS „Kuppeln nur als dünne Linien“): Höhlung zur Faszie hin abdunkeln, Kuppelscheitel aufhellen –
	// im Schatten fehlt sonst jede Formwirkung (nur Umgebungslicht)
	float domeS = smoothstep(0.0, 0.5, f2 - f1);
	c *= mix(0.5, 1.12, domeS);
	// Unterhautfett: unregelmäßig dicke, blutig überzogene Schicht unter der Haut
	float fatW = 0.02 + g_noise(gp * 30.0) * 0.045;
	float fat = smoothstep(0.93 - fatW - 0.02, 0.93 - fatW, r) * (1.0 - smoothstep(0.935, 0.955, r)) * mix(0.55, 1.0, smoothstep(0.45, 0.7, g_noise(gp * 45.0 + 2.0)));   // R5 (QS-Referenz): gelbliche Fettschicht am Rand, ungleich dick
	c = mix(c, mix(vec3(0.26, 0.18, 0.1), vec3(0.14, 0.06, 0.04), n), fat * (mh_ ? 0.2 : 0.6));   // MH R2: kein heller Ring   // R7: blasser, blutig belegt (kein gelber Doppelrand)
	// Hautsaum
	c = mix(c, mix(vec3(0.21, 0.125, 0.1), vec3(0.13, 0.065, 0.05), n), smoothstep(0.95, 0.975, r));   // R7: Hautwulst hautfarben-blutig, dunkler als Fett   // R5: Hautsaum als eingerollte Hautkante in Hautton, blutig gesprenkelt
	// Knochen: Kortikalis (elfenbein, blutverschmiert) und Markraum (Röhrenknochen dunkelrot, Wirbelkörper schwammig hell)
	float br = 0.205 + g_noise(gp * 25.0) * 0.02;
	float isBone = 1.0 - smoothstep(br - 0.012, br + 0.004, r);
	float mr = 0.115 + (g_noise(gp * 55.0) - 0.5) * 0.07 + (g_noise(vec3(atan(d.y, d.x) * 2.0, creg, 1.0)) - 0.5) * 0.05;   // Kompakta ungleich dick
	float isMarrow = 1.0 - smoothstep(mr - 0.015, mr + 0.01, r);
	float spongy = g_noise(gp * 420.0);
	vec3 cortex = mix(vec3(0.14, 0.085, 0.06), vec3(0.08, 0.035, 0.025), n);   // R5: Knochen kein weißer Fleck
	vec3 marrow = (creg < 0.5) ? mix(vec3(0.2, 0.1, 0.065), vec3(0.11, 0.04, 0.03), spongy)       // Wirbelkörper: Spongiosa
	                           : mix(vec3(0.07, 0.01, 0.008), vec3(0.13, 0.03, 0.02), spongy);    // Markraum dunkelrot
	vec3 boneC = mix(cortex, marrow, isMarrow);
	boneC *= mix(1.0, 0.45, smoothstep(0.5, 0.75, g_fbm(gp * 18.0 + 3.0)) * 0.85);   // Blutflecken auf dem Knochen
	if (mh_) boneC = mix(boneC, vec3(0.06, 0.012, 0.009), smoothstep(0.3, 0.6, g_fbm(gp * 21.0 + 1.0)) * 0.7);   // MH R2: Knochenring blutverschmiert, keine helle Scheibe
	c = mix(c, boneC, isBone);
	// frisches Blut: Film zum Rand hin, Gerinnsel in Klumpen, läuft über den Hautsaum
	float film = smoothstep(0.55, 0.95, r + (g_fbm(gp * 9.0) - 0.5) * 0.5) * (1.0 - isBone * 0.7) * (1.0 - smoothstep(0.88, 0.95, r) * 0.6);   // R5: Fett und Hautsaum bleiben sichtbar
	float clot = smoothstep(0.58, 0.72, g_fbm(gp * 13.0 + 7.7)) * (1.0 - isBone) * smoothstep(0.35, 0.8, r);
	if (mhc) film *= 0.35;
	if (mhc && creg < 0.5) c *= vec3(0.78, 0.72, 0.72);   // MH R3: Halsfleisch las sich als Bonbon (R 104) → dunkler, weniger rosa   // MH R3: Blutfilm gab verwischte Schlieren
	c = mix(c, vec3(0.045, 0.004, 0.003), film * 0.45);
	c = mix(c, vec3(0.022, 0.002, 0.002), clot * 0.85);
	// Öffnungen
	if (hole.x > 0.02) {
		vec3 wall = hole.y < 0.25 ? vec3(0.11, 0.055, 0.05)   // R8: Luftröhre las sich als weißer Donut   // R5: Knorpel blutig-rosa statt weißer Unterlegscheibe
		                 // Luftröhre: Knorpelring
		          : hole.y < 0.75 ? vec3(0.16, 0.04, 0.035)        // Speiseröhre: Schleimhaut
		                          : vec3(0.17, 0.11, 0.08);       // Wirbelbogen um den Kanal
		vec3 lumen = hole.y > 0.75 ? mix(vec3(0.035, 0.008, 0.006), vec3(0.2, 0.13, 0.11), smoothstep(0.9, 0.98, hole.x))   // Rückenmark im dunklen Kanal
		                           : vec3(0.03, 0.006, 0.005);
		c = mix(c, wall, smoothstep(0.15, 0.55, hole.x) * 0.85);
		c = mix(c, lumen, smoothstep(0.6, 0.9, hole.x));
		clot *= 1.0 - smoothstep(0.1, 0.5, hole.x); film *= 1.0 - smoothstep(0.1, 0.5, hole.x);
	}
	albedo = c;
	// frische Wunde: nass glänzend, Gerinnsel und Blutfilm am glattesten, Faszie und Knochen etwas matter
	rough = mix(mix(mix(0.56, 0.46, max(film, clot)), 0.68, fascia * 0.6), 0.62, isBone);   // R9: weniger Spiegelscheibe   // R8: feuchter Glanz zeigt die Muskelkuppeln auch im Schatten
	spec = mix(mix(0.2, 0.12, max(film, clot)), 0.16, isBone);   // R7: Knochen spiegelte Himmel (las sich weiß)
	if (mhc) { rough = max(rough, mix(0.7, 0.82, g_noise(gp * 90.0))); spec = min(spec, 0.1); }   // MH R3: matt-feucht statt Lackglanz
}

float gore_fragment(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, float gb, float cap, vec2 uv, vec2 hole, float creg) {
	if (cap > 0.5) { gore_wound(albedo, rough, spec, gp, uv, hole, creg); return 0.0; }
	float cov = 0.0;   // R6b: Blutbedeckung → Stoff-Normalmap glätten (Webmuster-Glanz gab das Karogitter)
	if (hole.x > 0.02) {
		// Blutsaum am Schnittrand (Haut/Stoff des Elternbereichs): nur sichtbar, wenn das Kind abgetrennt ist
		int ch = int(hole.y * 16.0 + 0.5);
		if (((int(g_mask + 0.5) >> ch) & 1) == 1) {
			float soak = smoothstep(0.15, 0.85, hole.x + (g_fbm(gp * 24.0) - 0.5) * 0.6);
			float runs = smoothstep(0.55, 0.75, g_noise(vec3(gp.x * 60.0, gp.y * 6.0, gp.z * 60.0))) * smoothstep(0.0, 0.4, hole.x);
			float b = max(soak, runs);
			// R8 (Bild-QS „rote Platte über der Schulter“): Haut am Stumpf war 2–4 cm deckend blutrot und las sich als Scheibe.
			// Haut bleibt hautfarben, nur der letzte Zentimeter und einzelne Läufe sind blutig.
			if (g_cloth < 0.5) b = max(smoothstep(0.7, 0.97, hole.x + (g_fbm(gp * 24.0) - 0.5) * 0.25), runs * 0.7);
			// MH R2 (Bild-QS „blasse weiße Platte“ am Halsstumpf): sehr helle Zombiehaut wirkt über 5–6 cm als Scheibe.
			// Dort Haut gequetscht/verschmiert eindunkeln (Struktur bleibt), deckendes Blut auf den letzten 2 cm, mehr Läufe.
			if (g_cloth < 0.5 && g_soak > 0.01) {
				float sq_ = smoothstep(-0.12, 0.4, hole.x + (g_fbm(gp * 18.0) - 0.5) * 0.3) * g_soak;
				float l_ = dot(albedo, vec3(0.3, 0.55, 0.15));
				float skinW = smoothstep(0.16, 0.26, l_) * step(albedo.b, albedo.g * 1.08);   // MH R3: Risse nur in heller Haut, nicht im Hemd (gleiches Material)
				albedo = mix(albedo, vec3(l_) * vec3(0.5, 0.29, 0.25) * (0.7 + 0.5 * g_noise(gp * 26.0)), sq_ * 0.85);
				// MH R3 (Bild-QS „von unten glatte Hautkuppel ohne Wunde, getreppte Saumkante“): Haut am Rand aufgerissen –
				// zackige, nach unten auslaufende Risse (1–4 cm), darin rohes Fleisch mit Fasern, Rissränder dunkel
				float tn = g_noise(vec3(gp.x * 38.0, gp.y * 7.0, gp.z * 38.0)) * 0.7 + g_noise(gp * 95.0) * 0.3;
				float tear = smoothstep(0.5, 0.58, tn + hole.x * 0.85 - 0.28) * smoothstep(0.12, 0.4, hole.x) * g_soak * skinW;
				float tedge = smoothstep(0.4, 0.5, tn + hole.x * 0.85 - 0.28) * (1.0 - tear) * smoothstep(0.12, 0.4, hole.x) * g_soak * skinW;
				vec3 flesh = vec3(0.24, 0.035, 0.028) * (0.6 + 0.55 * g_noise(gp * 420.0)) * (0.8 + 0.3 * g_noise(vec3(gp.x * 300.0, gp.y * 20.0, gp.z * 300.0)));
				albedo = mix(albedo, vec3(0.05, 0.01, 0.008), tedge * 0.8);
				albedo = mix(albedo, flesh, tear);
				rough = mix(rough, 0.72, max(tear, tedge)); spec = mix(spec, 0.12, tear);
				cov = max(cov, tear);
				b = max(b, max(smoothstep(0.78, 0.95, hole.x + (g_fbm(gp * 24.0) - 0.5) * 0.3), runs * 0.9) * g_soak);
				b *= 1.0 - tear * 0.85;   // Risse bleiben als Fleisch lesbar
			}
			cov = max(cov, smoothstep(0.0, 0.35, b));
			// R5 (Bild-QS „Salamiende/Teller“): Saum war 6 cm deckend rot und glänzend → las sich als Fleischzylinder.
			// Jetzt: Gewebe dunkelt ein und behält seine Struktur, deckend frisch nur am letzten Zentimeter, matt-feucht.
			float wetEdge = smoothstep(0.84, 0.97, b);
			// R6 (Bild-QS Gitterdither): Multiplizieren hob das feine Webmuster der Hemdtextur als Karo hervor → Blut deckt die Webung weitgehend zu
			float lum_ = dot(albedo, vec3(0.3, 0.55, 0.15));
			albedo = mix(albedo, vec3(0.095, 0.02, 0.016) * (0.75 + 0.5 * lum_) * (0.8 + 0.4 * g_noise(gp * 30.0)), smoothstep(0.0, 0.35, b) * 0.9);
			albedo = mix(albedo, vec3(0.045, 0.005, 0.004), wetEdge * 0.75);
			rough = mix(rough, 0.55, wetEdge);
			spec = mix(spec, 0.2, wetEdge);
		}
	}
	if (gb <= 0.005) return cov;
	// QS P2: Blut sitzt örtlich um Wunden (Hals/Brust vorn, wohin Schläge meist gehen) und läuft nach unten;
	// die Kleidung bleibt sonst in ihrer Farbe. Mehr Blut = größerer Bereich und längere Läufe, nie flächig.
	vec3 gq = mat3(vec3(0.8, 0.36, -0.48), vec3(-0.6, 0.48, -0.64), vec3(0.0, 0.8, 0.6)) * gp;   // R8: Rauschgitter gedreht → keine eckigen Stufenränder
	vec3 wc = vec3(0.0, 1.36, 0.10);
	float dxz = length((gp.xz - wc.xz) * vec2(1.0, 1.6));
	float below = max(0.0, wc.y - gp.y), above = max(0.0, gp.y - wc.y);
	float reach = 0.25 + gb * 0.9;                                    // wie weit es herabläuft (m)
	// senkrechte Läufe: verzerrt, damit keine Rechteckbalken entstehen (Werterauschen ist sonst kantig)
	vec3 wq = gp + vec3(g_noise(gp * 9.0 + 3.0), 0.0, g_noise(gp * 9.0 + 9.0)) * 0.03;
	float run = g_noise(vec3(wq.x * 42.0, wq.y * 1.4, wq.z * 42.0)) * 0.7 + g_noise(wq * 60.0) * 0.3;
	float wide = exp(-dxz * dxz / (0.02 + gb * 0.05)) * exp(-above * above / 0.006) * exp(-below / reach);
	float runs = smoothstep(0.62, 0.78, run) * (0.6 + 0.4 * g_noise(gp * 20.0)) * exp(-dxz * dxz / 0.09) * exp(-below / (reach * 1.6)) * step(gp.y, wc.y + 0.02);
	float n = g_fbm(gq * vec3(7.0, 3.0, 7.0)) * 0.75 + g_fbm(gq * 22.0) * 0.25;
	float head = smoothstep(1.3, 1.45, gp.y);
	float strand = g_noise(vec3(gp.x * 55.0, gp.y * 4.0, gp.z * 55.0));
	float cover = mix(n * 0.45 + wide * 0.75 + runs * 0.55, n * 0.45 + strand * 0.5 + wide * 0.4, head) + gb * 0.15;
	// QS A32: abgestuft statt flächig – erst eingezogene Flecken im Stoff, nur bei viel Blut geschlossene nasse Stellen
	float thr = 0.95 - gb * 0.12;
	float stain = smoothstep(thr - 0.22, thr, cover);           // ins Gewebe gezogen, nur abgedunkelt
	float b = smoothstep(thr, thr + 0.1, cover);                // deckendes Blut
	cov = max(cov, max(b, stain * 0.8));
	float wet = smoothstep(thr + 0.16, thr + 0.3, cover) * smoothstep(0.35, 0.8, gb);   // frisch nur bei viel Blut
	vec3 blood = mix(gore_blood_dry, gore_blood_wet, wet);
	float lumb = dot(albedo, vec3(0.3, 0.55, 0.15));
	albedo = mix(albedo, mix(albedo, vec3(lumb) * vec3(0.55, 0.3, 0.27), 0.6) * 0.7, stain * (1.0 - b));   // R6: eingezogen = entsättigt-bräunlich, Webung bleibt schwach
	albedo = mix(albedo, blood * (0.85 + 0.3 * lumb), b);
	rough = mix(rough, mix(0.78, 0.42, wet), b);                // angetrocknet matt, frisch höchstens seidig
	spec = mix(spec, 0.35, b * wet);
	return cov;
}

#define GORE_MH ((g_hole.x < 0.02 && abs(g_hole.y - 0.25) < 0.1) ? 1.0 : 0.0)
#define GORE_VERTEX { vec4 _gv = gore_vertex(INSTANCE_CUSTOM.a, VERTEX, COLOR); g_obj = _gv.xyz; g_blood = _gv.w; g_cap = gore_is_cap(COLOR); g_hole = COLOR.gb; g_creg = float(int(COLOR.r * 255.0 + 0.5) - 16); g_mask = floor(INSTANCE_CUSTOM.a + 0.001); g_cloth = COLOR.a < 0.75 ? 1.0 : 0.0; g_soak = (COLOR.a > 0.86 && COLOR.a < 0.94) ? 1.0 : 0.0; float _rs = clamp((COLOR.a - 0.8) / 0.2, 0.0, 1.0); g_amp = 0.6 + 2.0 * _rs * _rs; if (g_cap > 0.5) VERTEX += NORMAL * gore_relief(UV, g_obj, g_creg, GORE_MH) * g_amp; }
// Kappen: echte Geometrie (Neubau 6.12.) → echte Normale; Körper-Normal-/AO-Karte gilt auf der Kappen-UV nicht
#define GORE_FRAGMENT if (g_cloth > 0.5 && g_hole.x > 0.02 && ((int(g_mask + 0.5) >> int(g_hole.y * 16.0 + 0.5)) & 1) == 1 && g_hole.x > 0.8 + (g_noise(g_obj * 14.0) * 0.65 + g_noise(g_obj * 31.0) * 0.35) * 0.2) discard; float _gcov = gore_fragment(ALBEDO, ROUGHNESS, SPECULAR, g_obj, g_blood, g_cap, UV, g_hole, g_creg); NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0), _gcov * 0.9); if (g_cap > 0.5) { NORMAL = gore_bump(NORMAL, VERTEX, gore_relief(UV, g_obj, g_creg, GORE_MH) * g_amp + gore_fine(g_obj) * (1.0 + 1.5 * GORE_MH)); NORMAL_MAP = vec3(0.5, 0.5, 1.0); AO = 1.0; }
