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
	ist_stein = UV2.y > -0.5 ? 1.0 : 0.0;
	ist_kachel = ((UV2.y < -1.5 && UV2.y > -2.5) || laib_beton) ? 1.0 : 0.0;
	ist_rueck = (UV2.y < -2.5 && UV2.y > -3.5) ? 1.0 : 0.0;
	ist_laib = (laib && !laib_beton) ? (UV2.y < -4.5 ? 2.0 : 1.0) : 0.0;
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
	if (ist_kachel > 0.5 && tile_nv > 1) {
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
		float u = wpos.x, v = wpos.y;
		float kk = floor(u * 12.0);
		float lx = fract(u * 12.0), ly = fract(v * 4.0);
		float fx = (lx - 0.06) / 0.88;
		float fy = (ly * 0.25 - 0.005) / 0.24;
		vec3 key = mod(round(vec3(kk, floor(v * 4.0), skey.z) * 20.0), vec3(1024.0));
		float h = h31(key + vec3(7.0, 13.0, 3.0));
		float h2 = h31(key + vec3(31.0, 5.0, 17.0));
		int idx;
		if (h < dark_share && n_dark > 0) { idx = n_norm + min(int(h2 * float(n_dark)), n_dark - 1); }
		else { idx = min(int(h2 * float(n_norm)), n_norm - 1); }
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
	if (ist_rueck > 0.5) {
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
	if (laib_mort > 0.5) col_ = vec3(0.36, 0.34, 0.31) * (0.85 + 0.3 * h31(floor(wpos * 40.0)));      // Moertelfuge der Klinker-Laibung
	if (ist_kachel > 0.5 && tile_nv > 1) {
		// Anti-Kachel: zweite Probe der Grundkachel in Weltkoordinaten (anderer Massstab, gedreht) -> grosse Hell-/Dunkelstruktur ohne Blockraster
		vec3 an = abs(wnrm);
		vec2 w = an.z > 0.5 ? wpos.xy : (an.x > 0.5 ? wpos.zy : wpos.xz);
		float cs = cos(0.52), sn = sin(0.52);
		w = vec2(w.x * cs - w.y * sn, w.x * sn + w.y * cs) * 0.43;
		int c0 = int(tile_c0_f);
		vec2 org0 = vec2(float(c0 % tile_per_row), float(c0 / tile_per_row)) * tile_px + vec2(0.0, tile_y0) + vec2(8.0);
		vec2 uvd = (org0 + fract(w) * 256.0) / atlas_px;
		vec3 dt = textureGrad(alb, uvd, dFdx(w) * 256.0 / atlas_px, dFdy(w) * 256.0 / atlas_px).rgb;
		float l = dot(dt, vec3(0.333)) / 0.55;
		col_ *= mix(1.0, clamp(l, 0.72, 1.35), detail_stark);
	}
	if (ist_rueck > 0.5) {
		float nr = vn(wpos * 0.7) * 0.6 + vn(wpos * 2.3 + 3.0) * 0.4;
		float fl = vn(wpos * 0.4 + 9.0);
		col_ = vec3(0.74, 0.67, 0.55) * rueck_ton * (1.0 + (nr - 0.5) * 0.30) * (1.0 - 0.20 * smoothstep(0.55, 0.85, fl));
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
	}
	vec2 dn = vec2(0.0);      // Normalstoerung (Schalungsabdruck), tangentialer Raum
	float rgh_add = 0.0;
	if (ist_kachel > 0.5 && tile_nv > 1) {
		vec3 an2 = abs(wnrm);
		vec2 w2 = an2.z > 0.5 ? wpos.xy : (an2.x > 0.5 ? wpos.zy : wpos.xz);
		float c2_ = cos(-0.91), s2_ = sin(-0.91);
		w2 = vec2(w2.x * c2_ - w2.y * s2_, w2.x * s2_ + w2.y * c2_) * 0.19 + vec2(0.37, 0.61);
		int c0b = int(tile_c0_f);
		vec2 org0b = vec2(float(c0b % tile_per_row), float(c0b / tile_per_row)) * tile_px + vec2(0.0, tile_y0) + vec2(8.0);
		vec2 uvd2 = (org0b + fract(w2) * 256.0) / atlas_px;
		vec3 dt2 = textureGrad(alb, uvd2, dFdx(w2) * 256.0 / atlas_px, dFdy(w2) * 256.0 / atlas_px).rgb;
		col_ *= mix(1.0, clamp(dot(dt2, vec3(0.333)) / 0.55, 0.80, 1.25), 0.8 * detail_stark);
		// Grundton: Altbeton grau-beige, nicht kalt-hell
		col_ *= vec3(0.93, 0.88, 0.79) * 0.90;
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
				col_ *= mix(1.0, (1.0 + (hb - 0.5) * 0.12 + (gr - 0.5) * 0.11) * (0.80 + 0.20 * gj) * (1.0 + stoss * -0.25), schal_stark);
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
			// ---- Ankerloecher (Konus): Raster 1,0 x 0,75 m, runder Trichter 2,5 cm, Stopfen grau oder offen dunkel, Rostlaeufer
			{
				vec2 g = vec2((u - 0.4167) / 0.8333, (y - 0.3125) / 0.625);
				vec2 gi = floor(g + 0.5);
				vec2 c = vec2(0.4167 + gi.x * 0.8333, 0.3125 + gi.y * 0.625);
				float ha = h31(vec3(gi, 11.0));
				vec2 dv = vec2(u, y) - c;
				float r = length(dv);
				float rad = 0.014 + ha * 0.006;
				float trichter = 1.0 - smoothstep(rad * 0.7, rad, r);
				float ring = smoothstep(rad * 0.9, rad * 1.5, r) * (1.0 - smoothstep(rad * 1.5, rad * 2.2, r));
				bool offen = ha < 0.45;
				vec3 inn = offen ? vec3(0.10, 0.09, 0.08) : vec3(0.24, 0.23, 0.22);
				col_ = mix(col_, inn, trichter * 0.92);
				rgh_add += trichter * 0.9;       // Stopfen matt (keine weissen Spiegelkugeln)
				col_ *= 1.0 - ring * 0.12;
				float hr = h31(vec3(gi, 29.0)), hl = h31(vec3(gi, 41.0)), hs = h31(vec3(gi, 53.0));
				float rlen = 0.08 + hl * 0.5;                       // zufaellige Laenge
				float rust = (hr < 0.30 ? 1.0 : 0.0) * smoothstep(0.015, 0.0, abs(dv.x + (ha - 0.5) * 0.01)) * smoothstep(0.0, 0.03, -dv.y) * smoothstep(rlen, 0.0, -dv.y) * (0.5 + 0.5 * vn(vec3(u * 40.0, y * 3.0, 3.0))) * (0.35 + 0.65 * hs);
				col_ = mix(col_, col_ * vec3(0.78, 0.55, 0.38), clamp(rust, 0.0, 0.85));
				dn += normalize(dv + vec2(1e-5)) * (trichter * 0.9 * (offen ? 1.0 : 0.08));
			}
		}
	}
	if (ist_kachel > 0.5) {
		// Fleckenmuster in WELTkoordinaten (laufen ohne Kante ueber alle Bloecke)
		float n = vn(wpos * 0.8) * 0.6 + vn(wpos * 2.7 + 7.0) * 0.4;
		col_ *= 1.0 + (n - 0.5) * fleck_stark;
		if (tile_nv > 1) {
			vec3 an3 = abs(wnrm);
			float u3 = (an3.z > 0.5) ? wpos.x : wpos.z;
			float y3 = wpos.y;
			// Laufspuren von oben: lange, schmale Streifen, nach unten auslaufend
			float stn = vn(vec3(u3 * 11.0, y3 * 0.22, 2.0)) * 0.65 + vn(vec3(u3 * 29.0, y3 * 0.5, 9.0)) * 0.35;
			float lauf = smoothstep(0.55, 0.78, stn) * (0.5 + 0.5 * vn(vec3(u3 * 0.7, y3 * 0.15, 5.0)));
			col_ *= 1.0 - lauf * alter_stark * 0.20;
			// Kalkausbluehung: helle, krustige Flecken/Fahnen
			float kalk = smoothstep(0.72, 0.92, vn(vec3(u3 * 2.1, y3 * 0.7, 3.0)) * 0.6 + vn(vec3(u3 * 9.0, y3 * 3.0, 6.0)) * 0.4) * (0.4 + 0.6 * vn(vec3(u3 * 0.5, y3 * 0.3, 9.0)));
			col_ = mix(col_, vec3(0.80, 0.77, 0.69), clamp(kalk * 0.28 * alter_stark, 0.0, 0.3));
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
	nm.xy = clamp(nm.xy + dn * 0.5, 0.0, 1.0);
	NORMAL_MAP = nm;
	vec3 o = textureGrad(orm, uv, dx, dy).rgb;
	AO = ist_rueck > 0.5 ? mix(1.0, o.r, 0.3) : o.r;
	ROUGHNESS = ist_rueck > 0.5 ? max(0.88, clamp(o.g + rgh_add, 0.2, 1.0)) : clamp(o.g + rgh_add, 0.2, 1.0);
	METALLIC = ist_rueck > 0.5 ? 0.0 : o.b;
	if (laib_mort > 0.5) { NORMAL_MAP = vec3(0.5, 0.5, 1.0); ROUGHNESS = 0.95; METALLIC = 0.0; AO = 0.8; }
	SPECULAR = ist_rueck > 0.5 ? 0.25 : 0.5;
}
