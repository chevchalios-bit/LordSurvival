// Gebäudematerialien (Kapitel 04a/04b, M6): Muster aus Weltkoordinaten statt Wiederholkacheln,
// Verwitterung (Regenspuren, Schmutz, Moos), Farbvarianz je Gebäude, Nässe aus dem Wetter, Schaden über die Eckfarbe.
// kind: 0 Putz, 1 Ziegel, 2 Holz, 3 Dachziegel, 4 Beton, 5 Hochhausfassade
shader_type spatial;

uniform int kind = 0;
uniform vec3 base_color : source_color = vec3(0.62, 0.58, 0.52);
uniform sampler2D detail : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D detail_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D facade : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float tex_scale = 0.33;
uniform float roughness = 0.9;
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform float normal_depth = 0.35;

#include "res://shaders/schaden.gdshaderinc"

varying vec3 wpos;
varying vec3 wnrm;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash2(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float vnoise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash2(i), hash2(i + vec2(1, 0)), f.x), mix(hash2(i + vec2(0, 1)), hash2(i + vec2(1, 1)), f.x), f.y);
}

vec4 tri(sampler2D t, vec3 p, vec3 w) {
	return texture(t, p.zy * tex_scale) * w.x + texture(t, p.xz * tex_scale) * w.y + texture(t, p.xy * tex_scale) * w.z;
}

void fragment() {
	vec3 n = normalize(wnrm);
	vec3 w = pow(abs(n), vec3(4.0)); w /= (w.x + w.y + w.z);
	bool wall = abs(n.y) < 0.6;
	// Wandkoordinaten: u entlang der Wand, v nach oben
	vec2 uv = wall ? vec2(abs(n.x) > abs(n.z) ? wpos.z : wpos.x, wpos.y) : wpos.xz;
	float det = tri(detail, wpos, w).r;
	// Farbvarianz je Gebäude (12-m-Zellen) und je Fläche leicht
	float bh = hash2(floor(wpos.xz / 12.0) + 7.0);
	vec3 col = base_color * mix(0.82, 1.12, bh);
	if (kind == 0) col *= mix(vec3(1.0), vec3(1.06, 1.0, 0.9), hash2(floor(wpos.xz / 12.0) + 3.0));
	float rough = roughness;
	float mortar = 0.0;

	if (kind == 1) {
		// Ziegel im Läuferverband, 24 × 7,1 cm mit 1 cm Fuge, je Stein eigener Ton
		vec2 b = vec2(uv.x / 0.25, uv.y / 0.081);
		float row = floor(b.y);
		b.x += mod(row, 2.0) * 0.5;
		vec2 cell = floor(b), f = fract(b);
		// Gefiltert gegen Moiré (QS): Fugen weich nach Pixelgröße, in der Ferne Übergang zum Mittelwert (Fugenanteil 15,5 %)
		vec2 fw = fwidth(b);
		// je Achse getrennt ausblenden: die waagerechten Lagen bleiben weiter sichtbar als die Stoßfugen (QS)
		float fernx = smoothstep(0.22, 0.5, fw.x), ferny = smoothstep(0.2, 0.45, fw.y);
		float jx = mix(1.0 - smoothstep(0.04 - fw.x, 0.04 + fw.x, f.x), 0.04, fernx);
		float jy = mix(1.0 - smoothstep(0.12 - fw.y, 0.12 + fw.y, f.y), 0.12, ferny);
		float fern = max(fernx, ferny);
		float joint = 1.0 - (1.0 - jx) * (1.0 - jy);
		mortar = wall ? clamp(joint, 0.0, 1.0) : 0.0;
		float tone = mix(hash2(cell + 11.0), 0.5, fern);
		col *= mix(0.78, 1.18, tone) * mix(vec3(1.0), vec3(1.1, 0.92, 0.85), mix(hash2(cell + 5.0), 0.5, fern) * 0.6);
		// vertiefte Fugen liegen im Schatten: in der Ferne dunkler mischen, sonst kippt das Ziegelrot ins Rosa
		col = mix(col, mix(vec3(0.55, 0.53, 0.49), vec3(0.26, 0.24, 0.22), fern), mortar);
	} else if (kind == 2) {
		// Bretter, 14 cm, senkrecht an Wänden, mit Maserung und dunklen Fugen
		float pl = uv.x / 0.14;
		float f = fract(pl);
		float fwp = fwidth(pl), fernp = smoothstep(0.2, 0.5, fwp);
		col *= mix(0.8, 1.15, hash2(vec2(floor(pl), 3.0)));
		col *= 0.9 + 0.2 * vnoise(vec2(pl * 6.0, uv.y * 0.8 + floor(pl) * 3.1));
		mortar = mix(1.0 - smoothstep(0.05 - fwp, 0.05 + fwp, f), 0.05, fernp);
		col *= 1.0 - mortar * 0.55;
	} else if (kind == 3) {
		// Dachziegel: Reihen 33 cm, versetzte Stöße, Schattenkante unter jeder Reihe, Moos auf der Wetterseite
		float rowc = floor(wpos.y / 0.16);
		float along = (abs(n.x) > abs(n.z) ? wpos.z : wpos.x) / 0.21 + mod(rowc, 2.0) * 0.5;
		float fr = fract(wpos.y / 0.16);
		col *= mix(0.8, 1.15, hash2(vec2(floor(along), rowc)));
		col *= mix(0.62, 1.0, smoothstep(0.0, 0.35, fr));
		col *= 1.0 - step(fract(along), 0.04) * 0.3;
		float moss = smoothstep(0.62, 0.85, vnoise(wpos.xz * 0.45) * 0.75 + det * 0.35) * smoothstep(0.2, 0.7, n.y);
		col = mix(col, vec3(0.13, 0.14, 0.07), moss * 0.55);
	} else if (kind == 4) {
		// Beton: Schalungsstöße alle 2,5 m waagerecht, Ankerlöcher, poröse Flecken
		float sh = fract(uv.y / 1.25);
		float fws = fwidth(uv.y / 1.25);
		mortar = wall ? mix(1.0 - smoothstep(0.012 - fws, 0.012 + fws, sh), 0.012, smoothstep(0.02, 0.1, fws)) : 0.0;
		col *= 1.0 - mortar * 0.25;
		vec2 a = fract(vec2(uv.x / 0.9, uv.y / 1.25) + vec2(0.5, 0.5));
		col *= 1.0 - (wall ? step(length(a - 0.5), 0.02) * 0.4 : 0.0);
		col *= 0.88 + 0.24 * vnoise(uv * 3.0);
	} else if (kind == 5) {
		col = base_color * tri(facade, wpos, w).rgb * mix(0.85, 1.1, bh);
	}
	col *= mix(0.78, 1.08, det);

	// Verwitterung an Wänden: Regenläufer (senkrecht gestreckt), Schmutz am Sockel, Moos/Algen unten auf Nordseiten
	if (wall) {
		// Regenläufer gefiltert: feine Anteile laufen mit der Pixelgröße in ihren Mittelwert aus (keine Schlieren in der Ferne)
		float fs1 = smoothstep(0.15, 0.45, fwidth(uv.x * 3.0));
		float fs2 = smoothstep(0.15, 0.45, fwidth(uv.x * 9.0));
		float streak = smoothstep(0.55, 0.9, vnoise(vec2(uv.x * 3.0, uv.y * 0.25 + bh * 9.0)));
		streak = mix(streak, 0.12, fs1) * mix(0.6 + 0.4 * vnoise(vec2(uv.x * 9.0, uv.y * 0.6)), 0.8, fs2);
		col *= 1.0 - streak * (kind == 2 ? 0.18 : 0.26);
		float green = smoothstep(0.6, 0.85, vnoise(uv * 1.3 + 4.0)) * step(0.3, -n.z);
		col = mix(col, col * vec3(0.75, 0.85, 0.65), green * 0.6);
	}
	// Schaden (Eckfarbe dunkler), Nässe: dunkler und glatter, Wasser steht auf flachen Flächen
	col *= COLOR.rgb;
	float dmg_ao = 1.0;
	schaden_anwenden(1.0 - COLOR.a, wall ? uv : wpos.xz, col, rough, dmg_ao);
	float wet = wetness * (wall ? 0.75 : 1.0);
	col *= 1.0 - wet * 0.35;
	rough = mix(rough, 0.25 + mortar * 0.4, wet * (wall ? 0.6 : 0.9));
	ALBEDO = col;
	ROUGHNESS = rough;
	SPECULAR = 0.4;
	vec3 dn = tri(detail_normal, wpos, w).xyz;
	NORMAL_MAP = dn;
	NORMAL_MAP_DEPTH = normal_depth * (1.0 - mortar * 0.5);
	AO = (1.0 - mortar * 0.5) * dmg_ao;
	AO_LIGHT_AFFECT = 0.3;
}
