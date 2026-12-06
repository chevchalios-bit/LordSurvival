shader_type spatial;
// Wasser (Optik T7, Lord 6.12.: „realistisch, mit Wellen, Kaustik, dynamisch mit echter Physik“).
// Teiche, Seen und Flüsse. Eingänge:
//   UV.x   = Abstand zum Ufer 0..1 (1 = Uferlinie), instance depth = tiefste Stelle in m
//   UV2    = Strömung (vx, vz) in m/s (Flüsse, Welt-Designer LandWater.cs), Seen 0
//   welle_tex = Wellenfeld der Simulation um den Spieler (Render/WaterSim.cs): R = Höhe in m, Bereich welle_mitte ± welle_groesse/2
// Licht: Streufarbe über ALBEDO, durchscheinender Grund (Bildschirmtextur, gebrochen, Absorption nach Wasserdicke) über EMISSION,
// Spiegelung über SSR/Himmel (Roughness), Kaustik auf dem Grund, Schaum an Ufer und Hindernissen.
render_mode blend_mix, cull_disabled, depth_draw_opaque, specular_schlick_ggx;

uniform vec3 shallow_color : source_color = vec3(0.20, 0.22, 0.14);   // Streufarbe flach (Huminstoffe, Schwebstoff)
uniform vec3 deep_color : source_color = vec3(0.02, 0.06, 0.06);      // Streufarbe tief
uniform vec3 absorption = vec3(0.42, 0.24, 0.40);                     // Absorption je m: Waldgewässer mit Huminstoffen (rot und blau stark, grün schwach)
uniform float truebung = 0.35;                                       // Sichttiefe-Faktor: mehr = trüber
instance uniform float depth = 1.2;
uniform float rain : hint_range(0.0, 1.0) = 0.0;
uniform float wind = 1.0;                                            // Windstärke 0..2 (Wind.Global)
uniform vec2 wind_dir = vec2(0.8, 0.6);
uniform sampler2D normal_a : hint_normal, filter_linear_mipmap, repeat_enable;   // kachelbare Wellennormalen (NoiseTexture2D)
uniform sampler2D normal_b : hint_normal, filter_linear_mipmap, repeat_enable;
uniform sampler2D welle_tex : filter_linear, repeat_disable;
uniform vec2 welle_mitte = vec2(0.0);
uniform float welle_groesse = 48.0;
uniform float welle_aktiv = 0.0;
uniform float kaustik = 1.0;
uniform float schaum = 1.0;

uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;

varying vec3 wp;
varying vec2 flow;

void vertex() {
	wp = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	flow = UV2;
	// Wellenfeld der Simulation als echte Auslenkung (wo das Netz fein genug ist, z. B. Nahbereich um den Spieler)
	if (welle_aktiv > 0.5) {
		vec2 su = (wp.xz - welle_mitte) / welle_groesse + 0.5;
		if (all(greaterThan(su, vec2(0.0))) && all(lessThan(su, vec2(1.0)))) {
			float edge = smoothstep(0.0, 0.1, min(min(su.x, su.y), min(1.0 - su.x, 1.0 - su.y)));
			VERTEX.y += texture(welle_tex, su).r * edge;
		}
	}
}

float h21(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }

vec3 nmap(sampler2D t, vec2 uv) { vec3 n = texture(t, uv).xyz * 2.0 - 1.0; return vec3(n.x, n.z, n.y); } // Tangentenraum → Welt (y oben)

// Wellennormale an p: zwei Lagen nach Wind, bei Strömung zweiphasig mitgeführt (Flow-Map ohne Textur)
vec3 wellen(vec2 p, float t) {
	vec2 wd = normalize(wind_dir + 1e-4);
	float fl = length(flow);
	vec3 n;
	if (fl > 0.02) {
		float ph0 = fract(t * 0.25), ph1 = fract(t * 0.25 + 0.5);
		float w0 = 1.0 - abs(ph0 * 2.0 - 1.0);
		vec2 o0 = flow * ph0 * 4.0, o1 = flow * ph1 * 4.0;
		vec3 a = nmap(normal_a, (p - o0) * 0.22) + nmap(normal_b, (p - o0) * 0.61 + 0.37);
		vec3 b = nmap(normal_a, (p - o1) * 0.22 + 0.5) + nmap(normal_b, (p - o1) * 0.61 + 0.87);
		n = mix(b, a, w0);
		n.xz *= 0.6 + min(fl, 2.5) * 0.5;                      // schneller = unruhiger
	} else {
		vec2 s1 = wd * t * 0.05, s2 = vec2(-wd.y, wd.x) * t * 0.031 + wd * t * 0.02;
		n = nmap(normal_a, p * 0.13 + s1) + nmap(normal_b, p * 0.47 + s2) * 0.7 + nmap(normal_a, p * 1.7 - s1 * 3.0) * 0.35;
		n.xz *= 0.25 + wind * 0.6;
	}
	return normalize(vec3(n.x, 1.0, n.z));
}

// Kaustik: zwei verschobene Zellmuster (hell an Zellkanten), Minimum ergibt die typischen Lichtnetze
float kaustik_muster(vec2 p, float t) {
	float c = 1.0;
	for (int l = 0; l < 2; l++) {
		vec2 q = p * (l == 0 ? 0.9 : 1.37) + vec2(t * 0.11, -t * 0.07) * (l == 0 ? 1.0 : -1.3);
		vec2 i = floor(q), f = fract(q);
		float d1 = 8.0, d2 = 8.0;
		for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
			vec2 g = vec2(float(x), float(y));
			vec2 o = 0.5 + 0.45 * sin(t * 0.6 + 6.2831 * vec2(h21(i + g), h21(i + g + 7.1)));
			float d = length(g + o - f);
			if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
		}
		c = min(c, d2 - d1);
	}
	return pow(1.0 - smoothstep(0.0, 0.22, c), 4.0);
}

void fragment() {
	vec2 p = wp.xz;
	float t = TIME;
	vec3 n = wellen(p, t);

	// Wellenfeld der Simulation: Normale aus dem Höhengefälle (Spieler, Zombies, Tiere, Einschläge)
	if (welle_aktiv > 0.5) {
		vec2 su = (p - welle_mitte) / welle_groesse + 0.5;
		if (all(greaterThan(su, vec2(0.0))) && all(lessThan(su, vec2(1.0)))) {
			float tx = 1.0 / float(textureSize(welle_tex, 0).x);
			float texel_m = welle_groesse * tx;
			float hl = texture(welle_tex, su - vec2(tx, 0)).r, hr = texture(welle_tex, su + vec2(tx, 0)).r;
			float hd = texture(welle_tex, su - vec2(0, tx)).r, hu = texture(welle_tex, su + vec2(0, tx)).r;
			float edge = smoothstep(0.0, 0.1, min(min(su.x, su.y), min(1.0 - su.x, 1.0 - su.y)));
			vec2 gr = vec2(hr - hl, hu - hd) / (2.0 * texel_m) * edge;
			n = normalize(n + vec3(-gr.x, 0.0, -gr.y) * 1.5);
		}
	}
	// Regenringe in Zellen von 0,6 m
	if (rain > 0.01) {
		vec2 cell = floor(p / 0.6);
		vec2 g = vec2(0.0);
		for (int k = 0; k < 4; k++) {
			vec2 c = cell + vec2(float(k % 2), float(k / 2)) - 0.5;
			float ph = fract(t * 0.9 + h21(c) * 7.0);
			vec2 ctr = (c + vec2(h21(c + 1.3), h21(c + 2.7))) * 0.6;
			vec2 v = p - ctr;
			float r = length(v);
			float ring = sin((r - ph * 0.35) * 60.0) * smoothstep(0.03, 0.0, abs(r - ph * 0.35)) * (1.0 - ph);
			g += normalize(v + 1e-4) * ring * 0.25 * rain;
		}
		n = normalize(n + vec3(-g.x, 0.0, -g.y));
	}
	if (CAMERA_POSITION_WORLD.y < wp.y) n = -n;   // von unten (Tauchen): Normale nach unten, unabhängig von der Netz-Windung
	NORMAL = normalize((VIEW_MATRIX * vec4(n, 0.0)).xyz);

	// Grund hinter der Oberfläche: Tiefe → Weltlage, Wasserdicke entlang des Blicks
	float zraw = textureLod(depth_tex, SCREEN_UV, 0.0).r;
	vec4 vpos = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, zraw, 1.0);
	vpos.xyz /= vpos.w;
	float dicke = max(length(vpos.xyz) - length(VERTEX), 0.0);
	// Brechung: Versatz nach Normale, kleiner bei dünnem Wasser; nur übernehmen, wenn der versetzte Punkt hinter dem Wasser liegt
	vec2 off = n.xz * 0.05 * clamp(dicke, 0.0, 1.5);
	vec2 ruv = clamp(SCREEN_UV + off, vec2(0.002), vec2(0.998));
	float zr = textureLod(depth_tex, ruv, 0.0).r;
	vec4 vr = INV_PROJECTION_MATRIX * vec4(ruv * 2.0 - 1.0, zr, 1.0); vr.xyz /= vr.w;
	if (length(vr.xyz) < length(VERTEX)) { ruv = SCREEN_UV; vr = vpos; }
	else dicke = max(length(vr.xyz) - length(VERTEX), 0.0);
	vec3 grund = textureLod(screen_tex, ruv, 0.0).rgb;

	// Kaustik auf dem Grund (Weltlage des Grundes), schwächer mit Tiefe und bei bedecktem Himmel (Licht über LIGHT gibt es hier nicht)
	vec3 gw = (INV_VIEW_MATRIX * vec4(vr.xyz, 1.0)).xyz;
	float unter = max(wp.y - gw.y, 0.0);
	float ka = kaustik_muster(gw.xz * 2.6 + n.xz * 0.5, t) * kaustik * exp(-unter * 0.9) * smoothstep(0.02, 0.25, unter) * (1.0 - rain * 0.7);
	grund *= 1.0 + ka * 0.7;

	// Absorption und Streuung nach Weglänge im Wasser
	vec3 trans = exp(-absorption * dicke * (1.0 + truebung * 3.0));
	float streu = 1.0 - exp(-dicke * (0.35 + truebung));
	float s = clamp(UV.x, 0.0, 1.0);
	float dep = depth * (1.0 - s * s) * (1.0 - s * s);
	vec3 farbe = mix(shallow_color, deep_color, clamp(dep / 2.5, 0.0, 1.0));

	// Schaum: an der Uferlinie und wo Grund/Hindernis die Oberfläche fast berührt, von Wellen und Strömung zerrissen
	// schmaler Saum (wenige cm Wassertiefe), aufgerissen durch Rauschen; Strömung verbreitert ihn hinter Hindernissen etwas
	float sm = 1.0 - smoothstep(0.0, 0.06 + length(flow) * 0.05, unter);
	float sn = texture(normal_a, p * 1.3 - flow * t * 0.3).r * 0.6 + texture(normal_b, p * 3.1 + t * 0.07).g * 0.4;
	float fo = smoothstep(0.55, 0.8, sm * (0.5 + 0.7 * sn)) * schaum * 0.8 * (0.4 + 0.6 * min(wind + length(flow), 1.0));

	float fres = 0.02 + 0.98 * pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 5.0);
	ALBEDO = mix(farbe * streu, vec3(0.85), fo);
	EMISSION = grund * trans * (1.0 - fres) * (1.0 - fo);
	ALPHA = 1.0;
	ROUGHNESS = mix(0.03 + rain * 0.08 + wind * 0.02, 0.8, fo);
	METALLIC = 0.0;
	SPECULAR = 0.5;
}
