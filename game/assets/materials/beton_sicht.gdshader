// Sichtbeton (Beton-Wandset, Lords Wahl 16.12.: Poly Haven concrete_wall_006, CC0), komplett in WELTkoordinaten:
// Schaltafeln 2,50 x 1,25 m mit Reihenversatz (beton_merkmale), Fuge nur an Tafelgrenzen, je Tafel anderer Scan-Ausschnitt und +-4 % Helligkeit, 4 Ankerloecher je Tafel (0,30 m vom Rand).
shader_type spatial;
uniform sampler2D alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D arm : filter_linear_mipmap_anisotropic, repeat_enable;
uniform float mass = 2.0;
instance uniform float sockel_y = 0.0;
instance uniform float oben_y = -1000.0;
#include "res://assets/materials/verwitterung.gdshaderinc"
#include "res://assets/materials/beton_merkmale.gdshaderinc"
varying vec3 wpos;
varying vec3 wnrm;

float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

float vn(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(h(i), h(i + vec2(1.0, 0.0)), f.x), mix(h(i + vec2(0.0, 1.0)), h(i + vec2(1.0, 1.0)), f.x), f.y); }

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	vec3 n = abs(NORMAL);
	vec3 wn = abs(wnrm);
	// Tangenten passend zur Weltabbildung (u = waagrecht, v = nach unten)
	vec3 wt = wn.x > 0.5 ? vec3(0.0, 0.0, 1.0) : vec3(1.0, 0.0, 0.0);
	vec3 wb = wn.y > 0.5 ? vec3(0.0, 0.0, 1.0) : vec3(0.0, -1.0, 0.0);
	mat3 inv = inverse(mat3(MODEL_MATRIX));
	TANGENT = normalize(inv * wt);
	BINORMAL = normalize(inv * wb);
}

void fragment() {
	vec3 an = abs(wnrm);
	vec2 wm = an.z > 0.5 ? vec2(wpos.x, wpos.y) : (an.x > 0.5 ? vec2(wpos.z, wpos.y) : vec2(wpos.x, wpos.z));
	vec2 tafel = BM_TAFEL;
	vec4 tf = bm_tafel(wm.x, wm.y);
	vec2 id = tf.zw, f = tf.xy;                                     // f in Metern innerhalb der Tafel
	vec2 pxm = vec2(fwidth(wm.x), fwidth(wm.y));
	float dist = distance(CAMERA_POSITION_WORLD, wpos);
	vec2 t = vec2(wm.x, -wm.y) / mass;
	vec2 tx = dFdx(t), ty = dFdy(t);
	if (an.y >= 0.5) t += vec2(h(id), h(id + 7.0));                  // nur Deckflaechen je Tafel versetzt; Wandflaechen laufen ueber die Tafelgrenzen durch (sonst je Tafel ein anderer Scan-Ausschnitt = Plattenraster)
	vec2 t2 = t * 0.41 + vec2(0.37, 0.19);                          // zweiter Scan-Massstab (4,9 m): bricht die 2-m-Wiederholung der Laeuferstreifen
	float fern = smoothstep(4.0, 9.0, dist);      // aus der Ferne ruhig: Poren und Feinrelief aus
	tx *= 1.0 + fern; ty *= 1.0 + fern;
	vec3 c = textureGrad(alb, t, tx, ty).rgb;
	c = mix(c, textureGrad(alb, t2, tx * 0.41, ty * 0.41).rgb, 0.42 * (an.y < 0.5 ? 1.0 : 0.0));
	c = mix(c, max(c, textureGrad(alb, t, tx * 24.0, ty * 24.0).rgb * 0.92), 0.6 + 0.25 * fern);      // dunkle Poren daempfen
	c *= mix(1.0, dot(textureLod(alb, t, 20.0).rgb, vec3(0.333)) / max(dot(textureGrad(alb, t, tx * 24.0, ty * 24.0).rgb, vec3(0.333)), 0.02), 0.75);      // Wolkenflecken des Scans begrenzen
	vec3 bn = textureGrad(nrm, t, tx, ty).rgb;
	if (an.y < 0.5) bn = mix(bn, textureGrad(nrm, t2, tx * 0.41, ty * 0.41).rgb, 0.42);
	vec3 o = textureGrad(arm, t, tx, ty).rgb;
	float px = max(pxm.x, pxm.y);
	if (an.y < 0.5) {
		c *= 0.97 + 0.06 * h(id + 3.0);                              // Tafeln unterschiedlich hell
		vec2 d = min(f, tafel - f);
		c *= 1.0 - bm_fuge(f, pxm, dist) * 0.34;                                  // Box-gefiltert: aus der Ferne blasst sie aus
		float fase = 1.0 - clamp(px / 0.012, 0.0, 1.0);                        // 5-mm-Fase als Normale: eine Kante im Licht, die andere im Schatten
		if (f.x < 0.006) bn.x = mix(bn.x, 0.18, fase); else if (tafel.x - f.x < 0.006) bn.x = mix(bn.x, 0.82, fase);
		if (f.y < 0.006) bn.y = mix(bn.y, 0.18, fase); else if (tafel.y - f.y < 0.006) bn.y = mix(bn.y, 0.82, fase);
		float spalten = 2.0 + floor(h(id + 17.0) * 2.999), rand = 0.22 + 0.22 * h(id + 11.0);      // 4, 6 oder 8 Ankerloecher je Tafel
		float schritt = (tafel.x - 2.0 * rand) / (spalten - 1.0);
		float sp = clamp(floor((f.x - rand) / schritt + 0.5), 0.0, spalten - 1.0);
		float reihe = step(0.625, f.y), saat = h(id + vec2(sp, reihe) * 3.7);
		float hoehe = 0.22 + 0.20 * h(id + 13.0);
		vec2 dv = vec2(f.x - (rand + sp * schritt), f.y - (reihe < 0.5 ? hoehe : tafel.y - hoehe));
		dv += (vec2(h(id + saat), h(id + saat + 5.0)) - 0.5) * 0.03;                 // Loecher leicht aus der Flucht
		float r = length(dv);
		float da = 1.0 - smoothstep(25.0, 50.0, dist);
		float loch = bm_scheibe(r, 0.026, px) * (0.45 + 0.55 * saat) * (1.0 - 0.4 * fern) * da;
		float oben = clamp(dv.y / 0.026, -1.0, 1.0);
		c *= 1.0 - loch * (0.42 + 0.28 * oben);                       // Grund oben verschattet, unten heller
		c *= 1.0 - 0.16 * bm_linie(abs(r - 0.033), 0.006, px) * da;
		// Schmutzfahne unter jedem Anker (beide Reihen getrennt gerechnet, sonst wird die obere in Tafelmitte abgeschnitten), bei jedem dritten mit etwas Rost
		for (int z = 0; z < 2; z++) {
			float zs = h(id + vec2(sp, float(z)) * 3.7);
			vec2 zv = vec2(f.x - (rand + sp * schritt), f.y - (z == 0 ? hoehe : tafel.y - hoehe));
			zv += (vec2(h(id + zs), h(id + zs + 5.0)) - 0.5) * 0.03;
			float fahne = bm_anker_fahne(zv, 0.026, 0.10 + 0.30 * h(id + zs + 9.0), px, zs) * da;
			c *= mix(vec3(1.0), zs > 0.66 ? vec3(0.78, 0.66, 0.52) : vec3(0.76, 0.76, 0.72), fahne * (0.35 + 0.45 * h(id + zs + 2.0)));
		}
		c *= 1.0 - bm_kanten_fahne(wm.x, tf, px) * 0.15;
		// Spritzwasserzone: ausgefranste Hoehenmaske mit Spritzern, leicht gruenlich
		float u = an.z > 0.5 ? wpos.x : wpos.z, hy = wpos.y - sockel_y;
		float nass = bm_sockel(u, hy, px);
		float algen = 0.55 + 0.45 * smoothstep(0.35, 0.7, vn(vec2(u * 3.0, hy * 9.0)));
		c *= mix(vec3(1.0), vec3(0.60, 0.66, 0.52), nass * algen);
		float spur = smoothstep(0.80, 0.87, vn(vec2(u * 17.0, wpos.y * 0.35))) * smoothstep(0.45, 0.6, vn(vec2(u * 0.9, wpos.y * 0.6)));
		c *= 1.0 - spur * 0.14;
	}
	{   // grosse Fleckung aus dem Scan selbst (7 m, je Wandebene versetzt) und Verwitterung von der Oberkante
		float ebene = floor(dot(wpos, abs(wnrm)) + 0.5), u = an.z > 0.5 ? wpos.x : wpos.z;
		vec2 fuv = vec2(u, -wpos.y) / 7.0 + vec2(h(vec2(ebene, 2.0)), h(vec2(ebene, 7.0)));
		float fk = dot(textureGrad(alb, fuv, dFdx(fuv) * 3.0, dFdy(fuv) * 3.0).rgb - textureLod(alb, fuv, 20.0).rgb, vec3(0.333));
		c *= 1.0 + clamp(fk * 2.0, -0.12, 0.08);
		{   // zweite Oktave (2,6 m) aus demselben Scan und Weltmakro: aus 20 m kein Tafelraster
			vec2 gv = vec2(u, -wpos.y) / 2.6 + vec2(h(vec2(ebene, 9.0)), h(vec2(ebene, 13.0)));
			float gk = dot(textureLod(alb, gv, 5.0).rgb - textureLod(alb, gv, 20.0).rgb, vec3(0.333));
			c *= (1.0 + clamp(gk * 1.6, -0.08, 0.06)) * wmk_ton(u, wpos.y, ebene);
		}
		if (an.y < 0.5) c *= verwitterung(u, wpos.y, oben_y > -999.0 ? oben_y : sockel_y + ceil((wpos.y - sockel_y - 0.01) / 3.0) * 3.0, ebene);
	}
	if (max(an.x, max(an.y, an.z)) < 0.96) c *= 0.74 + 0.3 * vn(wm * 60.0);      // Fase und Abplatzer: dunkle, koernige Bruchflaeche
	if (wnrm.y < -0.5) { c *= 1.35; EMISSION = c * 0.07; }   // Sturzunterseite liegt im Schatten: Struktur lesbar halten
	bn.xy = mix(bn.xy, vec2(0.5), fern * 0.75); o.r = mix(o.r, 1.0, fern * 0.7);
	ALBEDO = c;
	NORMAL_MAP = bn;
	NORMAL_MAP_DEPTH = 0.45;      // glatter Sichtbeton: Scan-Relief zurueckhaltend (sonst liest es sich als Rauputz)
	ROUGHNESS = o.g * 0.95;
	AO = wnrm.y < -0.5 ? mix(1.0, o.r, 0.25) : o.r;
	METALLIC = 0.0;
}
