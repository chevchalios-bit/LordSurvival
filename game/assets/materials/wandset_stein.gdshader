// Klinker-Wandsets: Steinauswahl nach WELTPOSITION (Koordinator 16.12., Lord 21:21 "Muster laufen nahtlos ueber Nachbarn").
// Die GLB liefert je Stein UV2 = (k + 2, Lage); UV bleibt wie im GLB (Atlaszelle des Standardsteins). Der Shader bildet aus Weltposition des Steinanfangs
// einen Hash und waehlt damit die Atlaszelle (Dunkelstein-Anteil dark_share). Grenzsteine: beide Haelften teilen denselben Weltpunkt -> gleicher Stein.
// Kachelflaechen (Moertel, Schnitt, Krone) haben UV2.y = -1 und bleiben unveraendert. PBR wie glTF (Albedo, Normal OpenGL, ORM).
shader_type spatial;
uniform sampler2D alb : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D orm : filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec2 atlas_px = vec2(2048.0, 800.0);
uniform vec2 cell_px = vec2(264.0, 88.0);
uniform int per_row = 7;
uniform int n_norm = 28;
uniform int n_dark = 10;
uniform float dark_share = 0.07;
uniform int tile_nv = 1;
uniform float tile_y0 = 0.0;
uniform float tile_px = 272.0;
uniform int tile_per_row = 7;
varying flat vec3 skey;
varying flat float ist_stein;
varying flat float ist_kachel;
varying flat float ist_rueck;
varying flat float ist_laib;      // Laibungs-Slot eines Fensterblocks, vom Lader mit dem Nachbar-Wandmaterial belegt (UV2.y = -4): Klinker = Ziegelverband nach Weltposition, Beton = Schalungskachel
varying vec3 wpos;
varying vec3 wnrm;
varying flat float tile_c0_f;
uniform float detail_stark = 1.0;
uniform float fleck_stark = 0.7;
uniform float streif_stark = 0.30;
uniform float schal_stark = 1.0;
uniform float brett_h = 0.25;
uniform float warp_stark = 0.10;
uniform float alter_stark = 1.0;
instance uniform float schalung_art = -1.0;   // -1 = Region (Hash ueber 8 x 8 m Weltzellen), 0 = Bretter, 1 = Grossflaechenschalung (Planer/POI setzbar)
instance uniform float sockel_y = 0.0;
// Klinker-Rueckseite als echter Innenputz (cc0-Scan, p51_innenputz.py), in Weltkoordinaten. Abplatzer werden je Weltposition gestreut.
// Dose und Leitungsschlitz sind Standard AUS; WandsetStein.Elektrik setzt dose_y nur an Wandsaeulen ohne Fenster/Tuer/Sturz daneben.
uniform bool ip_scan = false;
uniform sampler2D ip_alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ip_nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D ip_rgh : filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ip_mittel = vec3(0.4394, 0.4206, 0.3685);
instance uniform float dose_y = -1000.0;   // Geschossboden (Welt-y) einer Wandsaeule mit Dose und Schlitz; -1000 = keine
instance uniform float oben_y = -1000.0;   // Wandoberkante (Lader, WandsetStein.Oberkanten); -1000 = unbekannt
#include "res://assets/materials/verwitterung.gdshaderinc"
#include "res://assets/materials/beton_merkmale.gdshaderinc"

float h31(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

vec2 mirr(vec2 w) { return 1.0 - abs(1.0 - 2.0 * fract(w * 0.5)); }   // gespiegelte Wiederholung: nie eine Naht, auch bei nicht kachelbarer Zelle

float vn(vec3 p) {
	vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	float a = h31(i), b = h31(i + vec3(1,0,0)), c = h31(i + vec3(0,1,0)), d = h31(i + vec3(1,1,0));
	float e = h31(i + vec3(0,0,1)), g = h31(i + vec3(1,0,1)), h = h31(i + vec3(0,1,1)), k = h31(i + vec3(1,1,1));
	return mix(mix(mix(a, b, f.x), mix(c, d, f.x), f.y), mix(mix(e, g, f.x), mix(h, k, f.x), f.y), f.z);
}

// Sichtbeton aus Fotoscans (Poly Haven CC0, quellen_cloud/polyhaven_beton_16-12): in Weltmetern / Echtmass abgebildet, keine eigene Wolkentoenung
uniform bool beton_scan = false;
uniform float beton_verw = 0.0;      // 0 = heil, 1 = verwittert (Scan wall_007)
uniform sampler2D b_alb0 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;    // Brettschalung, 2,0 m
uniform sampler2D b_nrm0 : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D b_arm0 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D b_alb1 : source_color, filter_linear_mipmap_anisotropic, repeat_enable;    // Grossflaechenschalung mit Ankerloechern, 2,71 m
uniform sampler2D b_nrm1 : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D b_arm1 : filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D b_albv : source_color, filter_linear_mipmap_anisotropic, repeat_enable;    // verwittert/abgeplatzt, 2,16 m
uniform sampler2D b_nrmv : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D b_armv : filter_linear_mipmap_anisotropic, repeat_enable;

// Abplatzer: gestreutes Gitter (gedreht, je Zelle Zufallslage, -groesse, -streckung), Umriss durch Rauschen verzogen.
// x = Abdeckung, y = Kantenrichtung (+1 oben, -1 unten) im Randstreifen, z = Abstand zur Mitte (0..1), w = Saum aussen
vec4 ip_platz(vec2 p, float zelle, float anteil, float rmin, float rmax, float salz) {
	vec2 pw = p + (vec2(vn(vec3(p * 2.6 / rmax, salz)), vn(vec3(p * 2.6 / rmax, salz + 9.0))) - 0.5) * rmax * 0.8
		+ (vec2(vn(vec3(p * 9.0 / rmax, salz + 4.0)), vn(vec3(p * 9.0 / rmax, salz + 7.0))) - 0.5) * rmax * 0.22;
	mat2 dreh = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8));
	vec2 pr = dreh * pw;
	vec2 i0 = floor(pr / zelle);
	vec4 aus = vec4(0.0, 0.0, 1.0, 0.0);
	for (int j = -1; j <= 1; j++) {
		for (int i = -1; i <= 1; i++) {
			vec2 c = i0 + vec2(float(i), float(j));
			if (h31(vec3(c, salz)) > anteil) continue;
			vec2 m = (c + vec2(h31(vec3(c, salz + 1.0)), h31(vec3(c, salz + 2.0)))) * zelle;
			float rr = h31(vec3(c, salz + 3.0));
			float r = mix(rmin, rmax, rr * rr);
			vec2 d = (pr - m) * dreh;                 // zurueck in Wandrichtung (Zeilenvektor = transponiert)
			float a = h31(vec3(c, salz + 5.0)) * 6.2832;
			vec2 e = mat2(vec2(cos(a), sin(a)), vec2(-sin(a), cos(a))) * d;
			e.y *= 1.0 + 1.3 * h31(vec3(c, salz + 6.0));
			float q = length(e) / r;
			float cov = 1.0 - smoothstep(0.93, 1.03, q);
			aus.w = max(aus.w, smoothstep(1.28, 1.05, q) * (1.0 - cov));
			if (cov > aus.x) aus = vec4(cov, clamp(d.y / max(length(d), 1e-4), -1.0, 1.0) * smoothstep(0.55, 0.95, q), q, aus.w);
		}
	}
	return aus;
}

void vertex() {
	bool laib = UV2.y < -3.5;
	bool laib_beton = laib && (n_norm + n_dark) <= 0;
	if (laib_beton) {
		vec3 an = abs(NORMAL);
		float uu = an.x > 0.5 ? VERTEX.z : VERTEX.x;
		float vv = an.y > 0.5 ? VERTEX.z + 0.5 : 1.0 - VERTEX.y;
		UV = (vec2(8.0, 8.0 + tile_y0) + mirr(vec2(uu + 0.5, vv)) * 256.0) / atlas_px;
	}
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	ist_stein = (UV2.y > -0.5 && UV2.x > 0.5) ? 1.0 : 0.0;      // Flaechen ohne UV2 (Blockseiten/Laibungsrahmen) sind keine Einzelsteine, sonst faerbt EIN Zufallsstein den ganzen Rahmen
	ist_kachel = ((UV2.y < -1.5 && UV2.y > -2.5) || laib_beton) ? 1.0 : 0.0;
	bool laib_innen = UV2.y < -5.5;      // Innenfutter/Innenseite von Fenster und Sturz: wie die Rueckseite der Nachbarwand (Klinker Putz, Beton Schalung)
	ist_rueck = ((UV2.y < -2.5 && UV2.y > -3.5) || (laib_innen && !laib_beton)) ? 1.0 : 0.0;
	ist_laib = (laib && !laib_beton && !laib_innen) ? (UV2.y < -4.5 ? 2.0 : 1.0) : 0.0;
	{
		vec2 pp = UV * atlas_px;
		int cc = int(floor((pp.y - tile_y0) / tile_px)) * tile_per_row + int(floor(pp.x / tile_px));
		tile_c0_f = float((cc / max(tile_nv, 1)) * max(tile_nv, 1));
	}
	float k = UV2.x - 2.0;
	float lage = UV2.y;
	float off = mod(lage, 2.0) > 0.5 ? 0.125 : 0.0;
	vec3 loc = vec3(-0.75 + off + 0.25 * k, (lage + 0.5) / 12.0, 0.0);
	skey = (ist_kachel > 0.5 || ist_rueck > 0.5 || ist_laib > 0.5) ? MODEL_MATRIX[3].xyz : (MODEL_MATRIX * vec4(loc, 1.0)).xyz;
}

void fragment() {
	vec2 uv = UV;
	if (ist_stein > 0.5) {
		vec2 p = UV * atlas_px;
		vec2 q = p - floor(p / cell_px) * cell_px;
		vec3 key = mod(round(skey * 20.0), vec3(1024.0));
		float h = h31(key + vec3(7.0, 13.0, 3.0));
		float h2 = h31(key + vec3(31.0, 5.0, 17.0));
		int idx;
		if (h < dark_share && n_dark > 0) {
			idx = n_norm + min(int(h2 * float(n_dark)), n_dark - 1);
		} else {
			idx = min(int(h2 * float(n_norm)), n_norm - 1);
		}
		vec2 nc = vec2(float(idx % per_row), float(idx / per_row)) * cell_px;
		uv = (nc + q) / atlas_px;
	}
	if (ist_kachel > 0.5 && tile_nv > 1 && !beton_scan) {
		// Betonkacheln: Variante je Block nach Weltposition; Variantenraender = Grundkachel -> nahtlos an jeder Blockgrenze
		vec2 p = UV * atlas_px;
		float col = floor(p.x / tile_px);
		float row = floor((p.y - tile_y0) / tile_px);
		int c = int(row) * tile_per_row + int(col);
		int c0 = (c / tile_nv) * tile_nv;
		vec3 key = mod(round(skey * 20.0), vec3(1024.0));
		int v = min(int(h31(key + vec3(11.0, 23.0, 5.0)) * float(tile_nv)), tile_nv - 1);
		int c2 = c0 + v;
		vec2 org2 = vec2(float(c2 % tile_per_row), float(c2 / tile_per_row)) * tile_px + vec2(0.0, tile_y0);
		vec2 lp = p - vec2(col, row) * tile_px - vec2(0.0, tile_y0);
		// Domain-Warp: Weltnoise verschiebt Feinmotive je Block anders; Fenster = 0 an der Kachelkante -> Naht bleibt exakt
		vec2 lt = clamp((lp - vec2(8.0)) / 256.0, 0.0, 1.0);
		float wn = smoothstep(0.0, 0.14, lt.x) * smoothstep(0.0, 0.14, 1.0 - lt.x) * smoothstep(0.0, 0.14, lt.y) * smoothstep(0.0, 0.14, 1.0 - lt.y);
		vec3 wq = wpos * 2.3;
		lp += (vec2(vn(wq), vn(wq + 17.0)) - 0.5) * 46.0 * wn * warp_stark;
		uv = (org2 + lp) / atlas_px;
	}
	float laib_mort = 0.0;
	vec2 uvw = vec2(0.0);
	if (ist_laib > 1.5) {
		// Sturz als Grenadierschicht: hochkant gestellte Steine (Stirn 0,0733 x 0,24 sichtbar), Schicht 0,25 m = 3 Lagen, Breite je Stein 1/12 m
		float u = wpos.x, v = abs(wnrm.y) > 0.5 ? wpos.z : wpos.y;      // liegende Flaeche (Rollschicht-Sohlbank): Tiefe statt Hoehe
		float kk = floor(u * 12.0);
		float lx = fract(u * 12.0), ly = fract(v * 4.0);
		float fx = (lx - 0.06) / 0.88;
		float fy = (ly * 0.25 - 0.005) / 0.24;
		vec3 key = mod(round(vec3(kk, floor(v * 4.0), skey.z) * 20.0), vec3(1024.0));
		float h = h31(key + vec3(7.0, 13.0, 3.0));
		float h2 = h31(key + vec3(31.0, 5.0, 17.0));
		int idx;
		idx = min(int(h2 * float(n_norm)), n_norm - 1);      // Sturz: keine dunklen Steine
		laib_mort = (fx < 0.0 || fx > 1.0 || fy < 0.0 || fy > 1.0) ? 1.0 : 0.0;
		vec2 nc = vec2(float(idx % per_row), float(idx / per_row)) * cell_px;
		uv = (nc + vec2(4.0 + (0.04 + clamp(fy, 0.0, 1.0) * 0.92) * 256.0, 4.0 + (0.06 + clamp(fx, 0.0, 1.0) * 0.88) * 80.0)) / atlas_px;
		uvw = vec2(u, v);
	} else if (ist_laib > 0.5) {
		// Klinker-Laibung: Laeuferverband in Weltkoordinaten (Lage 1/12 m, Stein 0,25 m, jede 2. Lage um 0,125 versetzt), Stein nach Weltposition aus dem Atlas
		vec3 an = abs(wnrm);
		float u = an.x > 0.5 ? wpos.z : wpos.x;
		float v = an.y > 0.5 ? wpos.z : wpos.y;
		float lg = floor(v * 12.0);
		float off = mod(lg, 2.0) > 0.5 ? 0.125 : 0.0;
		float a = (u + 0.75 - off) / 0.25;
		float kk = floor(a);
		float us = kk * 0.25 - 0.75 + off;
		float lx = fract(a), ly = fract(v * 12.0);
		vec3 ko = skey;
		vec3 kp = an.x > 0.5 ? vec3(ko.x, (lg + 0.5) / 12.0, us) : (an.y > 0.5 ? vec3(us, ko.y, ko.z) : vec3(us, (lg + 0.5) / 12.0, ko.z));
		vec3 key = mod(round(kp * 20.0), vec3(1024.0));
		float h = h31(key + vec3(7.0, 13.0, 3.0));
		float h2 = h31(key + vec3(31.0, 5.0, 17.0));
		int idx;
		if (h < dark_share && n_dark > 0) { idx = n_norm + min(int(h2 * float(n_dark)), n_dark - 1); }
		else { idx = min(int(h2 * float(n_norm)), n_norm - 1); }
		// gleiche Lage wie die Wandgeometrie (p21): Stein beginnt an der Zellkante (0,24 von 0,25 m), Lage 1/12 m mit 5 mm Fuge oben und unten
		float fx = lx * 0.25 / 0.24;
		float fy = (ly / 12.0 - 0.005) / (1.0 / 12.0 - 0.01);
		laib_mort = (fx < 0.0 || fx > 1.0 || fy < 0.0 || fy > 1.0) ? 1.0 : 0.0;
		vec2 nc = vec2(float(idx % per_row), float(idx / per_row)) * cell_px;
		// Randsaum des Steinfotos (helle Kante) weglassen: Ausschnitt 4 % nach innen
		uv = (nc + vec2(4.0 + (0.04 + clamp(fx, 0.0, 1.0) * 0.92) * 256.0, 4.0 + (0.06 + (1.0 - clamp(fy, 0.0, 1.0)) * 0.88) * 80.0)) / atlas_px;
		uvw = vec2(u, v);
	}
	vec2 dx = dFdx(UV);
	vec2 dy = dFdy(UV);
	if (ist_laib > 1.5) {
		vec2 gu = dFdx(uvw), gv = dFdy(uvw);
		dx = vec2(gu.y * 4.1667 * 235.5, gu.x * 13.636 * 70.4) / atlas_px;
		dy = vec2(gv.y * 4.1667 * 235.5, gv.x * 13.636 * 70.4) / atlas_px;
	} else if (ist_laib > 0.5) {
		vec2 gu = dFdx(uvw), gv = dFdy(uvw);
		dx = vec2(gu.x * (256.0 / 0.24), -gu.y * (80.0 / 0.071)) / atlas_px;
		dy = vec2(gv.x * (256.0 / 0.24), -gv.y * (80.0 / 0.071)) / atlas_px;
	}
	float rueck_ton = 1.0;
	bool ip = ip_scan && ist_rueck > 0.5;
	vec3 an_ip = abs(wnrm);
	float u_ip = an_ip.x > an_ip.z ? wpos.z : wpos.x;
	vec2 ip_nxy = vec2(0.5);   // Normalkarte der staerksten Scan-Probe (Vorzeichen der Spiegelung beruecksichtigt)
	float ip_rau = 0.9;
	if (ist_rueck > 0.5 && !ip_scan) {
		// Rueckseite (Innenputz/Hintermauerwerk): Kachel in Weltkoordinaten abgebildet -> laeuft ueber Blockgrenzen, Periode ~3 m statt 1 m
		vec3 anr = abs(wnrm);
		vec2 wr = anr.z > 0.5 ? vec2(wpos.x, -wpos.y) : (anr.x > 0.5 ? vec2(wpos.z, -wpos.y) : vec2(wpos.x, wpos.z));
		// Hex-Tiling (stochastisch): 3 Proben mit zufaelligem Versatz je Dreieckszelle, weich ueberblendet -> keine Raute, keine Naht
		vec2 wq = wr * 0.62 + vec2(0.13, 0.57);
		int cr = int(tile_c0_f);
		vec2 orgr = vec2(float(cr % tile_per_row), float(cr / tile_per_row)) * tile_px + vec2(0.0, tile_y0) + vec2(8.0);
		vec2 sk = vec2(wq.x * 3.4641, wq.y * 3.4641);
		sk = vec2(sk.x, sk.y * 1.1547 - sk.x * 0.57735);
		vec2 bs = floor(sk); vec2 fr = fract(sk); vec3 bw = vec3(fr, 1.0 - fr.x - fr.y);
		vec2 v1, v2, v3; vec3 wt;
		if (bw.z > 0.0) { wt = vec3(bw.z, bw.y, bw.x); v1 = bs; v2 = bs + vec2(0.0, 1.0); v3 = bs + vec2(1.0, 0.0); }
		else { wt = vec3(-bw.z, 1.0 - bw.y, 1.0 - bw.x); v1 = bs + vec2(1.0, 1.0); v2 = bs + vec2(1.0, 0.0); v3 = bs + vec2(0.0, 1.0); }
		vec2 o1 = vec2(h31(vec3(v1, 1.0)), h31(vec3(v1, 2.0))) * 4.0;
		vec2 o2 = vec2(h31(vec3(v2, 1.0)), h31(vec3(v2, 2.0))) * 4.0;
		vec2 o3 = vec2(h31(vec3(v3, 1.0)), h31(vec3(v3, 2.0))) * 4.0;
		vec2 u1 = (orgr + vec2(24.0) + mirr(wq + o1) * 208.0) / atlas_px;
		vec2 u2 = (orgr + vec2(24.0) + mirr(wq + o2) * 208.0) / atlas_px;
		vec2 u3 = (orgr + vec2(24.0) + mirr(wq + o3) * 208.0) / atlas_px;
		dx = dFdx(wq) * 208.0 / atlas_px; dy = dFdy(wq) * 208.0 / atlas_px;
		float l0 = wt.x * dot(textureGrad(alb, u1, dx, dy).rgb, vec3(0.333)) + wt.y * dot(textureGrad(alb, u2, dx, dy).rgb, vec3(0.333)) + wt.z * dot(textureGrad(alb, u3, dx, dy).rgb, vec3(0.333));
		float lb = wt.x * dot(textureGrad(alb, u1, dx * 12.0, dy * 12.0).rgb, vec3(0.333)) + wt.y * dot(textureGrad(alb, u2, dx * 12.0, dy * 12.0).rgb, vec3(0.333)) + wt.z * dot(textureGrad(alb, u3, dx * 12.0, dy * 12.0).rgb, vec3(0.333));
		uv = wt.x > max(wt.y, wt.z) ? u1 : (wt.y > wt.z ? u2 : u3);
		rueck_ton = clamp(1.0 + (l0 - lb) * 1.6, 0.8, 1.2);
	}
	vec3 col_ = textureGrad(alb, uv, dx, dy).rgb;
	if (laib_mort > 0.5) col_ = vec3(0.17, 0.16, 0.14) * (0.85 + 0.3 * h31(floor(wpos * 40.0)));      // Moertelfuge der Klinker-Laibung
	if (ist_kachel > 0.5 && tile_nv > 1 && !beton_scan) {
		// Beton (Sichtbeton nach Foto): gleichmaessiger Grundton, aus der Aufnahme nur das Feindetail (keine Wolken, kein Blockraster)
		vec3 tief = textureLod(alb, uv, 4.0).rgb;
		float feindet = dot(col_ - tief, vec3(0.333));
		col_ = vec3(0.232, 0.224, 0.214) * (1.0 + clamp(feindet * 2.4, -0.35, 0.30) * detail_stark);
	}
	if (ist_rueck > 0.5) {
		float nr = vn(wpos * 0.7) * 0.6 + vn(wpos * 2.3 + 3.0) * 0.4;
		float fl = vn(wpos * 0.4 + 9.0);
		col_ = vec3(0.74, 0.67, 0.55) * rueck_ton * (1.0 + (nr - 0.5) * 0.30) * (1.0 - 0.20 * smoothstep(0.55, 0.85, fl));
		if (ip) {
			// Grundputz: nur der schadensfreie Teil des Scans (rechts), stochastisch (3 Proben mit Zufallsversatz je Dreieckszelle): keine Reihen
			vec2 tk = vec2(u_ip / 0.78, -wpos.y / 0.71);
			vec2 sk = vec2(u_ip, wpos.y) * 2.3;
			sk = vec2(sk.x, sk.y * 1.1547 - sk.x * 0.57735);
			vec2 bs = floor(sk); vec2 fr = fract(sk); float bz = 1.0 - fr.x - fr.y;
			vec2 v1, v2, v3; vec3 wt;
			if (bz > 0.0) { wt = vec3(bz, fr.y, fr.x); v1 = bs; v2 = bs + vec2(0.0, 1.0); v3 = bs + vec2(1.0, 0.0); }
			else { wt = vec3(-bz, 1.0 - fr.y, 1.0 - fr.x); v1 = bs + vec2(1.0, 1.0); v2 = bs + vec2(1.0, 0.0); v3 = bs + vec2(0.0, 1.0); }
			wt = wt * wt * wt; wt /= wt.x + wt.y + wt.z;
			vec3 t = vec3(0.0);
			float best = -1.0;
			vec2 dx_t = dFdx(tk) * vec2(0.53, 1.0), dy_t = dFdy(tk) * vec2(0.53, 1.0);
			for (int i = 0; i < 3; i++) {
				vec2 v = i == 0 ? v1 : (i == 1 ? v2 : v3);
				float g = i == 0 ? wt.x : (i == 1 ? wt.y : wt.z);
				vec2 w = tk + vec2(h31(vec3(v, 1.0)), h31(vec3(v, 2.0))) * 7.0;
				vec2 uvp = vec2(0.45 + mirr(vec2(w.x)).x * 0.53, mirr(vec2(w.y)).x);
				vec2 vz = vec2(fract(w.x * 0.5) < 0.5 ? 1.0 : -1.0, fract(w.y * 0.5) < 0.5 ? 1.0 : -1.0);
				t += g * textureGrad(ip_alb, uvp, dx_t * vz, dy_t * vz).rgb;
				if (g > best) {
					best = g;
					ip_nxy = (textureGrad(ip_nrm, uvp, dx_t * vz, dy_t * vz).xy - 0.5) * vz + 0.5;
					ip_rau = textureGrad(ip_rgh, uvp, dx_t * vz, dy_t * vz).r;
				}
			}
			col_ = vec3(0.70, 0.64, 0.53) * max(t / ip_mittel, vec3(0.2)) * (1.0 + (nr - 0.5) * 0.12) * (1.0 - 0.12 * smoothstep(0.55, 0.85, fl));
			// Abplatzer: wenige grosse (bis zum Ziegel), mehr kleine; Lage nach Weltposition, je Wandebene anders
			vec2 pa = vec2(u_ip, wpos.y) + vec2(37.3, 11.7) * floor((an_ip.x > an_ip.z ? wpos.x : wpos.z) * 2.0 + 0.5);
			float haeuf = smoothstep(0.30, 0.70, vn(vec3(pa * 0.6, 29.0)));
			vec4 gr = ip_platz(pa, 1.5, 0.28 + 0.45 * haeuf, 0.08, 0.28, 101.0);
			vec4 kl = ip_platz(pa, 0.40, 0.14 + 0.38 * haeuf, 0.010, 0.055, 131.0);
			vec4 ab = gr.x > kl.x ? gr : kl;
			col_ *= 1.0 + 0.09 * max(gr.w, kl.w);                                  // abstehender Farbrand
			vec3 innen = vec3(0.46, 0.39, 0.30) * (0.72 + 0.55 * vn(vec3(pa * 55.0, 3.0))) * (0.90 + 0.20 * vn(vec3(pa * 8.0, 5.0)));
			float ziegel = gr.x * (1.0 - smoothstep(0.35, 0.60, gr.z + (vn(vec3(pa * 19.0, 6.0)) - 0.5) * 0.5)) * step(0.55, vn(vec3(pa * 0.9, 41.0)));
			innen = mix(innen, vec3(0.38, 0.21, 0.15) * (0.8 + 0.4 * vn(vec3(pa * 40.0, 8.0))), ziegel);
			col_ = mix(col_, innen, ab.x);
			col_ *= 1.0 - ab.x * max(ab.y, 0.0) * 0.45;                            // oberer Rand wirft Schatten
			col_ = mix(col_, vec3(0.80, 0.74, 0.62), ab.x * max(-ab.y, 0.0) * 0.45);   // unterer Rand faengt Licht
			ip_rau = mix(ip_rau, 0.97, ab.x);
			ip_nxy = mix(ip_nxy, vec2(0.5 + (vn(vec3(pa * 45.0, 1.0)) - 0.5) * 0.5, 0.5 + (vn(vec3(pa * 45.0, 2.0)) - 0.5) * 0.5 - ab.y * 0.25), ab.x);
		}
		float ur = (abs(wnrm.z) > 0.5) ? wpos.x : wpos.z;
		float hy = wpos.y - sockel_y;
		float sn = vn(vec3(ur * 5.0, 0.0, 3.0)) * 0.6 + vn(vec3(ur * 17.0, 0.0, 6.0)) * 0.4;
		col_ *= 1.0 - smoothstep(0.30 + sn * 0.2, 0.0, hy) * 0.30;                    // Schmutzkante unten
		float wf = vn(wpos * vec3(1.3, 0.45, 1.3) + 5.0) * 0.7 + vn(wpos * vec3(4.0, 1.5, 4.0)) * 0.3;
		float ring = smoothstep(0.56, 0.60, wf) * (1.0 - smoothstep(0.60, 0.68, wf));  // Wasserfleck: dunklere Kante
		float flaeche = smoothstep(0.60, 0.70, wf);
		col_ = mix(col_, col_ * vec3(0.86, 0.80, 0.66), flaeche * 0.35 + ring * 0.35);
		float abr = smoothstep(0.78, 0.9, vn(wpos * vec3(12.0, 3.0, 12.0))) * smoothstep(1.6, 0.4, hy);   // Abrieb in Hand-/Schulterhoehe
		col_ = mix(col_, col_ * 0.82, abr * 0.5);
		// Spuren der Elektrik (nur wo dose_y gesetzt ist): Schlitz mit unruhigen Raendern und Spachtelresten, Dose mit Rand und Einsatz
		if (ip && dose_y > -999.0 && an_ip.y < 0.5) {
			float h_ = wpos.y - dose_y;
			vec3 sa = floor(vec3(skey.x, dose_y, skey.z) * 2.0 + 0.5);
			float du = u_ip - ((an_ip.x > an_ip.z ? skey.z : skey.x) + (h31(sa + 3.0) - 0.5) * 0.36);
			float aa = max(fwidth(u_ip), 0.001);
			float schief = (h31(sa + 5.0) - 0.5) * 0.05;
			float weg = (vn(vec3(h_ * 2.3, sa.x, sa.z)) - 0.5) * 0.045 + (vn(vec3(h_ * 11.0, sa.z, 7.0)) - 0.5) * 0.012 + (h_ - 0.30) * schief;
			float x = du - weg;
			float bl = 0.010 + 0.022 * vn(vec3(h_ * 5.3, sa.x, 11.0)) + 0.008 * vn(vec3(h_ * 27.0, sa.z, 12.0));
			float br = 0.010 + 0.022 * vn(vec3(h_ * 4.1, sa.z, 13.0)) + 0.008 * vn(vec3(h_ * 31.0, sa.x, 14.0));
			float hoch = 2.25 + (vn(vec3(x * 60.0, sa.x, 2.0)) - 0.5) * 0.14;
			float in_h = step(0.31, h_) * step(h_, hoch);
			float schlitz = smoothstep(-bl - aa, -bl + aa, x) * (1.0 - smoothstep(br - aa, br + aa, x)) * in_h;
			vec3 flick = mix(vec3(0.34, 0.32, 0.28), vec3(0.56, 0.51, 0.42), smoothstep(0.35, 0.65, vn(vec3(x * 30.0, h_ * 4.0, sa.z))))
				* (0.82 + 0.36 * vn(vec3(x * 90.0, h_ * 90.0, 4.0)));
			col_ = mix(col_, flick, schlitz);
			col_ *= 1.0 - 0.28 * schlitz * smoothstep(0.52, 0.62, vn(vec3(h_ * 3.7, sa.x + sa.z, 41.0)));     // Abschnitte offen und tiefer, andere zugespachtelt
			col_ *= 1.0 - 0.35 * schlitz * (1.0 - smoothstep(0.0, 0.007, br - x));       // Schlitzflanke im Schatten
			col_ = mix(col_, vec3(0.80, 0.75, 0.64), schlitz * (1.0 - smoothstep(0.0, 0.005, x + bl)) * 0.5);
			float rest = smoothstep(0.64, 0.78, 0.6 * vn(vec3(x * 38.0, h_ * 17.0, sa.x + 21.0)) + 0.4 * vn(vec3(x * 11.0, h_ * 3.1, sa.z + 23.0))) * (1.0 - smoothstep(0.03, 0.085, abs(x))) * step(0.25, h_) * step(h_, hoch + 0.05);
			col_ = mix(col_, vec3(0.82, 0.78, 0.68) * (0.9 + 0.2 * vn(vec3(x * 70.0, h_ * 70.0, 9.0))), rest * 0.55);     // Spachtelreste
			if (h31(sa + 7.0) < 0.35) {
				float kabel = (1.0 - smoothstep(0.004 - aa * 0.5, 0.004 + aa * 0.5, abs(x - 0.007 * sin(h_ * 8.0)))) * step(0.31, h_) * step(h_, 1.15);
				col_ = mix(col_, vec3(0.025, 0.025, 0.03), kabel);
			}
			vec2 p = vec2(du, h_ - 0.30);
			float rad = length(p);
			float hof = 0.052 + 0.022 * vn(vec3(atan(p.y, p.x) * 2.5, sa.x, 31.0));      // ausgebrochener Putz um die Dose
			col_ = mix(col_, flick * 0.85, 1.0 - smoothstep(hof - aa, hof + aa, rad));
			float oben_ = p.y / max(rad, 1e-4);
			col_ = mix(col_, vec3(0.72, 0.69, 0.60) * (1.0 - 0.28 * oben_), 1.0 - smoothstep(0.040 - aa, 0.040 + aa, rad));      // Dosenrand (Kunststoff)
			col_ = mix(col_, vec3(0.060, 0.048, 0.038) * (1.0 - 0.6 * oben_), 1.0 - smoothstep(0.032 - aa, 0.032 + aa, rad));   // Dosenraum
			if (h31(sa + 9.0) < 0.5) {
				// Einsatz: helle Platte mit zwei Stiftloechern
				float platte = 1.0 - smoothstep(0.021 - aa, 0.021 + aa, max(abs(p.x), abs(p.y)));
				col_ = mix(col_, vec3(0.66, 0.63, 0.54) * (0.9 + 0.2 * vn(vec3(p * 300.0, 5.0))), platte);
				col_ = mix(col_, vec3(0.03), platte * (1.0 - smoothstep(0.005 - aa, 0.005 + aa, length(vec2(abs(p.x) - 0.0095, p.y)))));
			} else {
				// leere Dose mit Tragring-Steg, zwei Schrauben und Aderenden
				float steg = (1.0 - step(0.005, abs(p.y + 0.008))) * (1.0 - step(0.031, abs(p.x)));
				col_ = mix(col_, vec3(0.34, 0.33, 0.31), steg);
				col_ = mix(col_, vec3(0.55, 0.53, 0.50), 1.0 - smoothstep(0.0045 - aa * 0.5, 0.0045 + aa * 0.5, length(vec2(abs(p.x) - 0.023, p.y + 0.008))));
				float ader = (1.0 - smoothstep(0.0025 - aa * 0.5, 0.0025 + aa * 0.5, abs(p.x + 0.008 - 0.35 * (p.y - 0.01)))) * step(0.0, p.y) * step(p.y, 0.026);
				col_ = mix(col_, vec3(0.05, 0.09, 0.22), ader);
				float ader2 = (1.0 - smoothstep(0.0025 - aa * 0.5, 0.0025 + aa * 0.5, abs(p.x - 0.008 + 0.5 * (p.y - 0.008)))) * step(-0.002, p.y) * step(p.y, 0.022);
				col_ = mix(col_, vec3(0.28, 0.12, 0.05), ader2);
			}
		}
	}
	vec2 dn = vec2(0.0);      // Normalstoerung (Schalungsabdruck), tangentialer Raum
	float rgh_add = 0.0;
	if (ist_kachel > 0.5 && tile_nv > 1 && !beton_scan) {
		vec3 an2 = abs(wnrm);
		if (an2.y < 0.5) {
			float u = (an2.z > 0.5) ? wpos.x : wpos.z;
			float y = wpos.y;
			// ---- Schalung: Typ 0 = Bretter (12,5 cm, Maserung als Normal), Typ 1 = Grossflaechenschalung 2,5 x 1,25 m
			float art = schalung_art;
			if (art < -0.5) art = h31(vec3(floor(wpos.x / 8.0), floor(wpos.z / 8.0), 21.0)) < 0.5 ? 0.0 : 1.0;
			if (art < 0.5) {
				// Bretter 10-15 cm: Fugenlage je Brett verschoben, einzelne Bretter leicht verzogen (wellige Kante)
				float k0 = floor(y / 0.125);
				float warp = (h31(vec3(k0, 8.0, 2.0)) < 0.3 ? 1.0 : 0.0) * 0.004 * sin(u * 1.7 + k0 * 2.0);
				float yy = y - warp;
				float bi = k0;
				float b0 = bi * 0.125 + (h31(vec3(bi, 5.0, 1.0)) - 0.5) * 0.03;
				if (yy < b0) { bi = k0 - 1.0; b0 = bi * 0.125 + (h31(vec3(bi, 5.0, 1.0)) - 0.5) * 0.03; }
				float b1 = (bi + 1.0) * 0.125 + (h31(vec3(bi + 1.0, 5.0, 1.0)) - 0.5) * 0.03;
				float bf = clamp((yy - b0) / (b1 - b0), 0.0, 1.0);
				float hb = h31(vec3(bi, 3.0, 9.0));
				float lvl = (hb - 0.5) * 0.9;                                           // Hoehenversatz je Brett
				float gr = vn(vec3(u * 1.1 + hb * 40.0, y * 52.0, 5.0)) * 0.55 + vn(vec3(u * 3.4 + hb * 7.0, y * 90.0, 8.0)) * 0.30 + vn(vec3(u * 0.35, y * 21.0 + hb * 5.0, 2.0)) * 0.15;
				float gj = smoothstep(0.0, 0.05, bf) * smoothstep(0.0, 0.05, 1.0 - bf);      // 0 an der Fuge
				float grat = (1.0 - smoothstep(0.0, 0.07, bf)) * 0.9;                        // Grat (Zementleim) an der Brettunterkante
				float ub = floor((u + hb * 3.0) / (1.6 + hb * 1.4));                         // Stoss im Brett
				float ubf = fract((u + hb * 3.0) / (1.6 + hb * 1.4));
				float stoss = 1.0 - smoothstep(0.0, 0.012, min(ubf, 1.0 - ubf));
				float H = lvl * 0.5 + gr * 0.9 + grat * 0.9 - stoss * 0.5 + (h31(vec3(bi, ub, 4.0)) - 0.5) * 0.4;
				float e = 0.004;
				float gr2 = vn(vec3(u * 1.1 + hb * 40.0, (y + e) * 52.0, 5.0)) * 0.55 + vn(vec3(u * 3.4 + hb * 7.0, (y + e) * 90.0, 8.0)) * 0.30 + vn(vec3(u * 0.35, (y + e) * 21.0 + hb * 5.0, 2.0)) * 0.15;
				float gr3 = vn(vec3((u + e) * 1.1 + hb * 40.0, y * 52.0, 5.0)) * 0.55 + vn(vec3((u + e) * 3.4 + hb * 7.0, y * 90.0, 8.0)) * 0.30 + vn(vec3((u + e) * 0.35, y * 21.0 + hb * 5.0, 2.0)) * 0.15;
				dn = vec2((gr3 - gr) * 0.9, (gr2 - gr) * 0.9) / e * 0.0035 * schal_stark + vec2(0.0, grat * 0.0 + (1.0 - gj) * 0.5 * schal_stark * (bf < 0.5 ? -1.0 : 1.0)) + vec2(-stoss * 0.0, 0.0);
				float fuge = 1.0 - smoothstep(0.012, 0.035, min(bf, 1.0 - bf));             // ca. 4 mm dunkle Brettfuge
				float kante = smoothstep(0.035, 0.05, bf) * (1.0 - smoothstep(0.07, 0.11, bf)); // heller Zementgrat darueber
				float maser = smoothstep(0.55, 0.75, vn(vec3(u * 2.2 + hb * 31.0 + sin(y * 40.0 + u * 3.0) * 0.25, y * 130.0, 4.0)));
				col_ *= mix(1.0, (1.0 + (hb - 0.5) * 0.17 + (gr - 0.5) * 0.14 - maser * 0.09) * (1.0 - fuge * 0.45) * (1.0 + kante * 0.13) * (1.0 + stoss * -0.3), schal_stark);
			} else {
				float px = floor(u / 2.5), py = floor(y / 1.25);
				float hp = h31(vec3(px, py, 6.0));
				vec2 pf = vec2(fract(u / 2.5) * 2.5, fract(y / 1.25) * 1.25);
				float dj = min(min(pf.x, 2.5 - pf.x), min(pf.y, 1.25 - pf.y));
				float joint = 1.0 - smoothstep(0.0, 0.012, dj);
				float grat2 = 1.0 - smoothstep(0.012, 0.03, dj);
				float pore = smoothstep(0.80, 0.86, vn(vec3(u * 38.0, y * 38.0, 1.0)) * 0.6 + vn(vec3(u * 91.0, y * 91.0, 7.0)) * 0.4);
				col_ *= mix(1.0, (1.0 + (hp - 0.5) * 0.10) * (1.0 - joint * 0.38) * (1.0 - pore * 0.22) * (1.0 + grat2 * 0.04), schal_stark);
				dn = vec2(0.0, (pf.y < 0.5 ? -1.0 : 1.0) * joint * 0.6) * schal_stark;
			}
			{
				vec2 q = vec2(u, y) * 55.0; vec2 zi = floor(q);
				float hz = h31(vec3(zi, 61.0));
				vec2 mitte = vec2(h31(vec3(zi, 62.0)), h31(vec3(zi, 63.0))) * 0.6 + 0.2;
				float rp = 0.10 + 0.22 * h31(vec3(zi, 64.0));
				float dichte = 0.10 + 0.22 * smoothstep(0.45, 0.75, vn(vec3(u * 1.3, y * 1.3, 12.0)));
				float pore = (hz < dichte ? 1.0 : 0.0) * (1.0 - smoothstep(rp * 0.7, rp, length(fract(q) - mitte))) * clamp(1.0 - fwidth(q.x) * 0.8, 0.0, 1.0);
				col_ *= 1.0 - pore * 0.55;
				dn += normalize(fract(q) - mitte + vec2(1e-5)) * pore * 0.7;
			}
			// ---- Ankerloecher (Konus): Raster 1,0 x 0,75 m, runder Trichter 2,5 cm, Stopfen grau oder offen dunkel, Rostlaeufer
			{
				vec2 g = vec2((u - 0.4167) / 0.8333, (y - 0.3125) / 0.625);
				vec2 gi = floor(g + 0.5);
				vec2 c = vec2(0.4167 + gi.x * 0.8333, 0.3125 + gi.y * 0.625);
				float ha = h31(vec3(gi, 11.0));
				vec2 dv = vec2(u, y) - c;
				float r = length(dv);
				float rad = 0.018 + ha * 0.002;
				float trichter = 1.0 - smoothstep(rad * 0.7, rad, r);
				float ring = smoothstep(rad * 0.9, rad * 1.5, r) * (1.0 - smoothstep(rad * 1.5, rad * 2.2, r));
				bool offen = ha < 0.8;
				vec3 inn = offen ? col_ * (0.22 + 0.45 * smoothstep(rad * 0.45, rad * 0.55, r) + 0.45 * clamp(-dv.y / rad, 0.0, 1.0)) : col_ * 0.72;
				col_ = mix(col_, inn, trichter * 0.92);
				rgh_add += trichter * 0.9;       // Stopfen matt (keine weissen Spiegelkugeln)
				col_ *= 1.0 - ring * 0.12;
				float hr = h31(vec3(gi, 29.0)), hl = h31(vec3(gi, 41.0)), hs = h31(vec3(gi, 53.0));
				float rlen = 0.08 + hl * 0.5;                       // zufaellige Laenge
				float rust = (hr < 0.30 ? 1.0 : 0.0) * smoothstep(0.015, 0.0, abs(dv.x + (ha - 0.5) * 0.01)) * smoothstep(0.0, 0.03, -dv.y) * smoothstep(rlen, 0.0, -dv.y) * (0.5 + 0.5 * vn(vec3(u * 40.0, y * 3.0, 3.0))) * (0.35 + 0.65 * hs);
				col_ = mix(col_, col_ * vec3(0.78, 0.55, 0.38), clamp(rust, 0.0, 0.85));
				dn += normalize(dv + vec2(1e-5)) * (trichter * 1.6 * (offen ? 1.0 : 0.15));
				col_ *= 1.0 + 0.22 * smoothstep(rad * 0.9, rad * 1.05, r) * (1.0 - smoothstep(rad * 1.1, rad * 1.35, r)) * clamp(-dv.y / r, 0.0, 1.0);
			}
		}
	}
	if (ist_kachel > 0.5 && !beton_scan) {
		// Fleckenmuster in WELTkoordinaten (laufen ohne Kante ueber alle Bloecke)
		float n = vn(wpos * 0.8) * 0.6 + vn(wpos * 2.7 + 7.0) * 0.4;
		col_ *= 1.0 + (n - 0.5) * fleck_stark * 0.35;
		if (tile_nv > 1) {
			vec3 an3 = abs(wnrm);
			float u3 = (an3.z > 0.5) ? wpos.x : wpos.z;
			float y3 = wpos.y;
			// Laufspuren von oben: lange, schmale Streifen, nach unten auslaufend
			float stn = vn(vec3(u3 * 11.0, y3 * 0.22, 2.0)) * 0.65 + vn(vec3(u3 * 29.0, y3 * 0.5, 9.0)) * 0.35;
			float lauf = smoothstep(0.55, 0.78, stn) * (0.5 + 0.5 * vn(vec3(u3 * 0.7, y3 * 0.15, 5.0)));
			col_ *= 1.0 - lauf * alter_stark * 0.12;
			// Kalkausbluehung: helle, krustige Flecken/Fahnen
			float kalk = smoothstep(0.72, 0.92, vn(vec3(u3 * 2.1, y3 * 0.7, 3.0)) * 0.6 + vn(vec3(u3 * 9.0, y3 * 3.0, 6.0)) * 0.4) * (0.4 + 0.6 * vn(vec3(u3 * 0.5, y3 * 0.3, 9.0)));
			col_ = mix(col_, vec3(0.55, 0.53, 0.48), clamp(kalk * 0.16 * alter_stark, 0.0, 0.18));
			rgh_add += kalk * 0.2;
			// Kiesnester: dunkle Poren mit hellem Korn
			float nest = smoothstep(0.80, 0.90, vn(wpos * 9.0) * 0.55 + vn(wpos * 21.0) * 0.45) * smoothstep(0.55, 0.75, vn(wpos * 0.9 + 4.0));
			col_ *= 1.0 - nest * 0.35 * alter_stark;
			dn += vec2(vn(wpos * 70.0) - 0.5, vn(wpos * 70.0 + 5.0) - 0.5) * nest * 0.9;
			// Feuchtesockel: dunkel, Moos/Algen darueber auslaufend (sockel_y = Bodenhoehe)
			float hy = y3 - sockel_y;
			float sn = vn(vec3(u3 * 6.0, 0.0, 1.0)) * 0.6 + vn(vec3(u3 * 21.0, 0.0, 4.0)) * 0.4;
			float dampf = smoothstep(0.55 + sn * 0.25, 0.0, hy) * alter_stark;
			col_ *= 1.0 - dampf * 0.42;
			float moos = smoothstep(0.30 + sn * 0.14, 0.0, hy) * smoothstep(0.35, 0.6, vn(vec3(u3 * 13.0, hy * 5.0, 8.0))) * alter_stark;
			col_ = mix(col_, vec3(0.17, 0.20, 0.10) * (0.8 + 0.4 * vn(vec3(u3 * 40.0, hy * 20.0, 2.0))), clamp(moos * 0.5, 0.0, 0.5));
			rgh_add -= dampf * 0.25;
		}
	}

	ALBEDO = col_;
	vec3 nm = textureGrad(nrm, uv, dx, dy).xyz;
	if (ist_rueck > 0.5) nm = mix(vec3(0.5, 0.5, 1.0), nm, 0.45);
	if (ist_kachel > 0.5 && tile_nv > 1 && !beton_scan) nm = mix(vec3(0.5, 0.5, 1.0), nm, 0.55);      // Beton: flachere Aufnahme-Normale, Form kommt aus Fugen/Lunkern/Konen
	nm.xy = clamp(nm.xy + dn * 0.5, 0.0, 1.0);
	NORMAL_MAP = nm;
	vec3 o = textureGrad(orm, uv, dx, dy).rgb;
	AO = ist_rueck > 0.5 ? mix(1.0, o.r, 0.3) : o.r;
	ROUGHNESS = ist_rueck > 0.5 ? max(0.88, clamp(o.g + rgh_add, 0.2, 1.0)) : clamp(o.g + rgh_add, 0.2, 1.0);
	METALLIC = ist_rueck > 0.5 ? 0.0 : o.b;
	if (laib_mort > 0.5) { NORMAL_MAP = vec3(0.5, 0.5, 1.0); ROUGHNESS = 0.95; METALLIC = 0.0; AO = 0.8; }
	SPECULAR = ist_rueck > 0.5 ? 0.25 : 0.5;
	if (ip) {
		// Relief in Weltrichtungen (die UV der Rueckseiten sind nicht einheitlich ausgerichtet)
		vec2 n = ip_nxy * 2.0 - 1.0;
		vec3 tw = an_ip.x > an_ip.z ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
		vec3 bw_ = an_ip.y > 0.7 ? vec3(0.0, 0.0, -1.0) : vec3(0.0, 1.0, 0.0);
		NORMAL_MAP = vec3(0.5, 0.5, 1.0);
		NORMAL = normalize(NORMAL + (VIEW_MATRIX * vec4(tw, 0.0)).xyz * n.x + (VIEW_MATRIX * vec4(bw_, 0.0)).xyz * n.y);
		AO = 1.0;
		ROUGHNESS = clamp(ip_rau, 0.82, 0.97);
	}
	if ((n_norm + n_dark) > 0 && ist_rueck < 0.5) {
		// Fernansicht (Lord 16.12. 12:46 "das muss besser"): Fugenrelief und Steinfoto erzeugen Baender/Moire, sobald eine Lage nur wenige Pixel hoch ist.
		// Ab ~8 m gleitet jede Flaeche auf die Mittelfarbe ihres Steins (Fuge = Wandmittel), ab ~25 m auf das Wandmittel.
		float px = max(length(dFdx(wpos)), length(dFdy(wpos)));
		float f1 = smoothstep(0.012, 0.030, px), f2 = smoothstep(0.035, 0.070, px);
		if (f1 > 0.0) {
			vec3 m = vec3(0.0);
			for (int i = 0; i < 6; i++) { int j = i * 5 % n_norm; m += textureLod(alb, (vec2(float(j % per_row), float(j / per_row)) + 0.5) * cell_px / atlas_px, 6.0).rgb; }
			m /= 6.0;
			vec3 wand = mix(m, vec3(0.14, 0.12, 0.10), 0.12) * 0.88;
			wand *= 0.94 + 0.12 * vn(wpos * 0.6);                                 // ruhige grosse Flecken, damit die Wand nicht einfarbig wird
			vec3 stein = wand;
			if (ist_stein > 0.5 || (ist_laib > 0.5 && laib_mort < 0.5)) stein = mix(wand, textureLod(alb, (floor(uv * atlas_px / cell_px) + 0.5) * cell_px / atlas_px, 6.0).rgb, 0.65);
			float fl = (vn(wpos * vec3(4.0, 6.0, 4.0)) - 0.5) * (1.0 - smoothstep(0.08, 0.16, px)) * 0.45 + (vn(wpos * vec3(1.6, 2.4, 1.6) + 11.0) - 0.5) * 0.36;      // Steingruppen: auch bei 50 m bleibt die Wand koernig
			vec3 fern_farbe = mix(stein, wand, f2 * 0.35) * (1.0 + fl * f2);
			if (abs(wnrm.y) < 0.5) {      // Lagerfugen (Raster 1/12 m) ueber den Pixel gefiltert: sichtbar, solange sie ohne Baender darstellbar sind
				float py = max(fwidth(wpos.y), 0.0005), w = 0.013, f = py * 1.35, p = 1.0 / 12.0;
				float a0 = (wpos.y - f * 0.5 + w * 0.5) / p, a1 = (wpos.y + f * 0.5 + w * 0.5) / p;
				float fuge = ((floor(a1) * w + min(fract(a1) * p, w)) - (floor(a0) * w + min(fract(a0) * p, w))) / f;
				float da = 1.0 - smoothstep(0.035, 0.060, py);
				fern_farbe = mix(fern_farbe, vec3(0.23, 0.20, 0.17), mix(w / p, fuge, da) * 0.85 * (ist_stein > 0.5 || ist_laib > 0.5 ? 1.0 : 0.4));
				fern_farbe *= 1.0 + (h31(vec3(floor(wpos.y * 3.0), 2.0, 9.0)) - 0.5) * 0.16 * (1.0 - da);      // ganz fern: Vierergruppen der Lagen leicht gestuft
			}
			ALBEDO = mix(ALBEDO, fern_farbe, f1);
			if (abs(wnrm.y) > 0.5 && fract(wpos.y + 0.02) > 0.05 && f1 > 0.5) {      // Ober-/Unterseiten der Einzelsteine (nicht die Blockoberkante): wie die Front beleuchten, sonst Strichelreihen
				vec3 vorn = normalize(vec3(CAMERA_POSITION_WORLD.x - wpos.x, 0.0, CAMERA_POSITION_WORLD.z - wpos.z));
				vorn = abs(vorn.x) > abs(vorn.z) ? vec3(sign(vorn.x), 0.0, 0.0) : vec3(0.0, 0.0, sign(vorn.z));
				NORMAL = normalize((VIEW_MATRIX * vec4(vorn, 0.0)).xyz);
			}
			NORMAL_MAP = mix(NORMAL_MAP, vec3(0.5, 0.5, 1.0), f1);
			AO = mix(AO, 1.0, f1);
			ROUGHNESS = mix(ROUGHNESS, 0.92, f1);
		}
	}

	if (beton_scan && ist_kachel > 0.5) {
		vec3 an = abs(wnrm);
		vec2 wm = an.z > 0.5 ? vec2(wpos.x, -wpos.y) : (an.x > 0.5 ? vec2(wpos.z, -wpos.y) : vec2(wpos.x, wpos.z));
		float art = schalung_art;
		if (art < -0.5) art = 0.0;      // ohne Vorgabe Brettschalung: ein Regionswechsel mitten in der Wand waere sichtbar
		float mass = beton_verw > 0.5 ? 2.16 : (art < 0.5 ? 2.0 : 2.71);
		vec2 t = wm / mass;
		vec2 tx = dFdx(t), ty = dFdy(t);
		if (beton_verw > 0.5) t.x += floor(h31(vec3(floor(t.y), 17.0, 3.0)) * 8.0) / 8.0;      // Brettreihen je Hoehenabschnitt versetzt
		vec3 ba, bn, bo;
		float fern = smoothstep(4.0, 9.0, distance(CAMERA_POSITION_WORLD, wpos));      // aus der Ferne ruhig: Poren und Feinrelief aus, Brettbahnen bleiben
		// Bretter laufen in Weltkoordinaten durch (keine Stoesse an Blockgrenzen); zweiter, nur waagrecht versetzter Ausschnitt weich eingemischt gegen die Kachelwirkung
		float misch = smoothstep(0.40, 0.60, vn(vec3(wpos.x * 0.4, wpos.y * 2.0, wpos.z * 0.4)));
		float stoss = 0.0;
		if (beton_verw < 0.5 && art < 0.5 && an.y < 0.5) {      // jedes Brett (Zeile zwischen zwei Scan-Fugen) waagrecht anders verschoben: kein Muster, das sich je 1-2 m wiederholt
			const float FU[9] = { 14.0, 249.0, 429.0, 653.0, 889.0, 1128.0, 1361.0, 1595.0, 1828.0 };
			float zz = fract(t.y) * 2048.0, br = floor(t.y) * 9.0;
			for (int i = 0; i < 9; i++) if (zz >= FU[i]) br += 1.0;
			float lauf = wm.x / 2.3 + h31(vec3(br, 3.0, 11.0));      // Brettlaenge 2,3 m, je Brett versetzt; jedes Brettstueck eigener Scan-Ausschnitt -> keine Wiederholung
			t.x += h31(vec3(br, floor(lauf), 19.0));
			if (zz >= 249.0 && zz < 429.0) t.y += 1112.0 / 2048.0;      // zwei Scan-Zeilen tragen ein auffaelliges Lunkernest: andere Bretter nehmen
			else if (zz >= 429.0 && zz < 653.0) t.y += 460.0 / 2048.0;
			misch = 0.0;
			stoss = (1.0 - smoothstep(0.0, max(0.004, fwidth(wm.x)), min(fract(lauf), 1.0 - fract(lauf)) * 2.3)) * clamp(0.006 / max(fwidth(wm.x), 0.0001), 0.0, 1.0);
		}
		vec2 t2 = t + vec2(0.437, 0.0);
		if (beton_verw > 0.5) { ba = textureGrad(b_albv, t, tx, ty).rgb; bn = textureGrad(b_nrmv, t, tx, ty).rgb; bo = textureGrad(b_armv, t, tx, ty).rgb; }
		else if (art < 0.5) { ba = mix(textureGrad(b_alb0, t, tx, ty).rgb, textureGrad(b_alb0, t2, tx, ty).rgb, misch); bn = mix(textureGrad(b_nrm0, t, tx, ty).rgb, textureGrad(b_nrm0, t2, tx, ty).rgb, misch); bo = mix(textureGrad(b_arm0, t, tx, ty).rgb, textureGrad(b_arm0, t2, tx, ty).rgb, misch); }
		else { ba = textureGrad(b_alb1, t, tx, ty).rgb; bn = textureGrad(b_nrm1, t, tx, ty).rgb; bo = textureGrad(b_arm1, t, tx, ty).rgb; }
		float nest = 0.0;
		if (beton_verw < 0.5 && art < 0.5) {      // Lunkernester (dunkle Ausreisser) flacher und heller: sie fielen je Brettstueck als dasselbe Muster auf
			vec3 weich = textureGrad(b_alb0, t, tx * 24.0, ty * 24.0).rgb;
			nest = smoothstep(0.02, 0.10, dot(weich - ba, vec3(0.333)));
			ba = mix(ba, max(ba, weich * 0.9), nest);
			// Kleckse des Scans (6-20 cm, kehren je Brettstueck wieder) herausrechnen: alles groesser ~2 cm zum Mittelwert ziehen; Korn und Poren bleiben
			ba = max(vec3(0.0), ba - (textureLod(b_alb0, t, 4.5).rgb - textureLod(b_alb0, t, 20.0).rgb) * 0.8);
			ba *= 1.0 + (vn(wpos * 1.1) - 0.5) * 0.12 + (vn(wpos * 0.37 + 7.0) - 0.5) * 0.12;      // Ersatz in Weltkoordinaten: wiederholt sich nie
		}
		float lum = dot(ba, vec3(0.299, 0.587, 0.114));
		vec3 c = mix(vec3(lum), ba, 0.5);                                      // Altbeton neutral-grau (Referenzfoto), Scan-Kontrast bleibt
		if (beton_verw < 0.5) c = max(vec3(0.0), (c - vec3(0.22)) * 1.28 + vec3(0.22));      // Brettbahnen kraeftig wie im Foto, auch aus der Ferne
		if (beton_verw < 0.5 && art < 0.5) {      // Brettmaserung: Relief kraeftiger, feine Zweitmaserung (wall_007, 0,5 m) als Detail-Normale
			vec2 td = wm / 0.5;
			bn.xy = clamp(vec2(0.5) + (bn.xy - vec2(0.5)) * 1.0 + (textureGrad(b_nrmv, td, dFdx(td), dFdy(td)).xy - vec2(0.5)) * 0.5, 0.0, 1.0);
		}
		if (max(an.x, max(an.y, an.z)) < 0.96) c *= 0.72 + 0.35 * vn(wpos * 60.0);      // Fase und Abplatzer: dunkle, koernige Bruchflaeche (keine weissen Punkte)
		bn.xy = mix(bn.xy, vec2(0.5), max(fern * 0.4, nest * 0.85)); bo.r = mix(bo.r, 1.0, nest * 0.8); bo.r = mix(bo.r, 1.0, fern * 0.5);
		if (beton_verw < 0.5 && art < 0.5 && an.y < 0.5) {      // Brettbahnen als ruhiges Makro: je Brett +-3,5 % Helligkeit, duenne Fuge genau auf den Fugen des Scans
			float zeile = fract(t.y) * 2048.0, brett = floor(t.y) * 9.0, ab = 2048.0;
			const float FUGEN[9] = { 14.0, 249.0, 429.0, 653.0, 889.0, 1128.0, 1361.0, 1595.0, 1828.0 };
			for (int i = 0; i < 9; i++) { if (zeile >= FUGEN[i]) brett += 1.0; ab = min(ab, abs(zeile - FUGEN[i])); }
			c *= 1.0 + (h31(vec3(brett, 5.0, 9.0)) - 0.5) * 0.28;                  // linear +-14 % = sichtbar etwa +-6 %
			float breite = max(4.0, fwidth(t.y) * 2048.0);
			c *= 1.0 - (1.0 - smoothstep(0.0, breite, ab)) * (0.26 + 0.10 * fern) * clamp(12.0 / breite, 0.35, 1.0);
				c *= 1.0 + smoothstep(0.6 * breite, 1.2 * breite, ab) * (1.0 - smoothstep(1.2 * breite, 2.4 * breite, ab)) * 0.10 * clamp(12.0 / breite, 0.35, 1.0);   // heller Grat neben der Fuge
		}
		c *= 1.0 - stoss * 0.22;                                              // Brettstoss
		if (beton_verw < 0.5 && art < 0.5 && an.y < 0.5) {
			// Ab ~8 m wird aus dem Scanrauschen eine klare Brettschalung: Bretter 12,5 cm (ganz fern 25 cm) mit Helligkeitsstufe je Brett und gefilterter Fuge
			float px = max(fwidth(wpos.y), 0.0005);
			float weit = smoothstep(0.012, 0.030, px);
			float hoehe = px > 0.06 ? 0.25 : 0.125;
			float yy = wpos.y / hoehe;
			float brett = floor(yy);
			vec3 ruhig = textureLod(b_alb0, t, 20.0).rgb;
			ruhig = mix(vec3(dot(ruhig, vec3(0.299, 0.587, 0.114))), ruhig, 0.5);
			ruhig = max(vec3(0.0), (ruhig - vec3(0.22)) * 1.28 + vec3(0.22));
			ruhig *= 1.0 + (h31(vec3(brett, 4.0, 13.0)) - 0.5) * 0.24 + (vn(vec3((wpos.x + wpos.z) * 1.3, brett * 7.0, 3.0)) - 0.5) * 0.16 + (vn(vec3((wpos.x + wpos.z) * 0.45, wpos.y * 0.9, 8.0)) - 0.5) * 0.14;
			float w = 0.010, f = px * 1.3;
			float a0 = (wpos.y - f * 0.5 + w * 0.5) / hoehe, a1 = (wpos.y + f * 0.5 + w * 0.5) / hoehe;
			float fuge = ((floor(a1) * w + min(fract(a1) * hoehe, w)) - (floor(a0) * w + min(fract(a0) * hoehe, w))) / f;
			ruhig *= 1.0 - fuge * (0.25 + 0.5 * vn(vec3((wpos.x + wpos.z) * 0.8, floor(wpos.y / hoehe + 0.5) * 3.0, 21.0)));      // Fugen ungleich kraeftig
			c = mix(c, ruhig, weit * 0.7);
		}
		if (art < 0.5 && an.y < 0.5) {      // Schaltafeln und Anker (beton_merkmale), nach der Fern-Beruhigung, damit sie sie nicht verwischt
			float au = an.x > 0.5 ? wpos.z : wpos.x;
			vec2 pxm = vec2(fwidth(au), fwidth(wpos.y));
			float px = max(pxm.x, pxm.y), dist = distance(CAMERA_POSITION_WORLD, wpos);
			vec4 tf = bm_tafel(au, wpos.y);
			c *= 1.0 - bm_fuge(tf.xy, pxm, dist) * 0.36;
			// Ankerkonen: je Tafel 2 oder 3 in einer Reihe, Randabstand und Hoehe je Tafel anders, Durchmesser 4,5 cm
			float spalten = 2.0 + floor(bm_h(tf.zw + 17.0) * 2.0), rand = 0.25 + 0.20 * bm_h(tf.zw + 11.0);
			float schritt = (BM_TAFEL.x - 2.0 * rand) / (spalten - 1.0);
			float sp = clamp(floor((tf.x - rand) / schritt + 0.5), 0.0, spalten - 1.0);
			float saat = bm_h(tf.zw + sp * 3.7);
			vec2 dv = vec2(tf.x - (rand + sp * schritt), tf.y - (0.68 + 0.22 * bm_h(tf.zw + 13.0)));
			dv += (vec2(bm_h(tf.zw + saat), bm_h(tf.zw + saat + 5.0)) - 0.5) * 0.03;
			float r = length(dv);
			float da = 1.0 - smoothstep(30.0, 55.0, dist);
			float loch = bm_scheibe(r, 0.023, px) * da;
			float unten = clamp(-dv.y / 0.022, -1.0, 1.0);
			c *= 1.0 - loch * (0.52 - 0.36 * unten) * (1.0 - 0.35 * fern);
			c *= 1.0 - 0.20 * bm_linie(abs(r - 0.029), 0.006, px) * da;
			bn.xy = mix(bn.xy, clamp(vec2(0.5) - vec2(dv.x, -dv.y) / 0.022 * 0.38, 0.0, 1.0), loch * (1.0 - fern));
			// Rostfahne (etwa 3 von 4 Ankern), sonst nur Schmutz; dazu ein Rosthof um das Loch
			float rost = step(0.25, saat);
			float fahne = bm_anker_fahne(dv, 0.023, 0.18 + 0.45 * bm_h(tf.zw + saat + 9.0), px, saat) * da;
			c *= mix(vec3(1.0), mix(vec3(0.74, 0.74, 0.70), vec3(0.80, 0.56, 0.36), rost), fahne * (0.55 + 0.40 * bm_h(tf.zw + saat + 2.0)));
			c *= mix(vec3(1.0), vec3(0.84, 0.66, 0.48), rost * bm_linie(abs(r - 0.028), 0.014, px) * 0.6 * da);
			c *= 1.0 - bm_kanten_fahne(au, tf, px) * 0.14;
		}
		{   // grosse unregelmaessige Fleckung +-8 % aus dem Scan wall_007 (keine prozeduralen Wolken), je Wandebene anderer Ausschnitt
			float ebene = floor(dot(wpos, abs(wnrm)) + 0.5);
			float u = an.z > 0.5 ? wpos.x : wpos.z;
			vec2 fuv = vec2(u, -wpos.y) / 7.0 + vec2(h31(vec3(ebene, 2.0, 5.0)), h31(vec3(ebene, 7.0, 1.0)));
			float fk = dot(textureGrad(b_albv, fuv, dFdx(fuv) * 3.0, dFdy(fuv) * 3.0).rgb - textureLod(b_albv, fuv, 20.0).rgb, vec3(0.333));
			c *= 1.0 + clamp(fk * 2.6, -0.20, 0.16) + (vn(wpos * 0.35) - 0.5) * 0.10;
			if (an.y < 0.5) {
				float oben = oben_y > -999.0 ? oben_y : sockel_y + ceil((wpos.y - sockel_y - 0.01) / 3.0) * 3.0;
				c *= verwitterung(u, wpos.y, oben, ebene);
			}
		}
		if (an.y < 0.5) {
			float u = an.z > 0.5 ? wpos.x : wpos.z;
			float nass = bm_sockel(u, wpos.y - sockel_y, max(fwidth(u), fwidth(wpos.y)));      // Spritzwassersockel: ausgefranst, mit Spritzern
			c *= 1.0 - nass * (beton_verw > 0.5 ? 0.38 : 0.24);
			float spur = smoothstep(0.80, 0.86, vn(vec3(u * 17.0, wpos.y * 0.35, 4.0))) * smoothstep(0.45, 0.6, vn(vec3(u * 0.9, wpos.y * 0.6, 9.0)));
			c *= 1.0 - spur * (beton_verw > 0.5 ? 0.22 : 0.10);                   // Tropfspuren: schmale Streifen
			float algen = 0.45 + 0.55 * smoothstep(0.35, 0.7, vn(vec3(u * 3.0, wpos.y * 9.0, 3.0)));
			c *= mix(vec3(1.0), vec3(0.78, 0.86, 0.68), nass * algen * 0.8);      // leicht gruenlich
		}
		if (wnrm.y < -0.5) c *= 1.22;                                          // Sturzunterseite im Schatten: Struktur lesbar halten
		ALBEDO = c * 0.74;      // Helligkeit an das Referenzfoto (mittleres Grau) angeglichen
		NORMAL_MAP = bn;
		NORMAL_MAP_DEPTH = 1.6;
		AO = bo.r;
		ROUGHNESS = bo.g;
		METALLIC = 0.0;
	}

}
