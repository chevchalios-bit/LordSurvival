// LordSurvival Gelände (Kapitel 04a/04b): Gras, Erde, Asphalt, Fels und Schnee nach Neigung, Höhe und Masken.
// Nässe senkt Rauheit und dunkelt offenen Boden ab; Asphalt spiegelt nass stärker.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform sampler2D detail : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D detail_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float wetness : hint_range(0.0, 1.0) = 0.0;
uniform float snow_line = 150.0;
// Biomkarten des Weltgenerators (WorldGen.BiomeMaps, Art.SetBiomes): a = Buchenwald, Aue/Moor, Bergwald, Brand;
// b = Tagebau/Dünen, Hochgebirge, Ödland, frei. Rest (1 − Summe) = offene Wiese.
uniform bool biome_aktiv = false;
uniform sampler2D biome_a : filter_linear, repeat_disable;
uniform sampler2D biome_b : filter_linear, repeat_disable;
uniform vec2 biome_ursprung = vec2(-1536.0);
uniform float biome_groesse = 3072.0;

varying vec3 wpos;
varying vec3 wnrm;

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
	float n_lo = texture(detail, wpos.xz * 0.013).r;
	float n_mid = texture(detail, wpos.xz * 0.09 + vec2(0.31, 0.77)).r;
	float n_hi = texture(detail, wpos.xz * 0.55).r;
	float slope = 1.0 - clamp(wnrm.y, 0.0, 1.0);

	// Die Rauschtextur liegt bei 0,55–1,08 (nicht 0–1): erst auf 0–1 bringen. Vorher stand überall das trockene Gras_b,
	// der Boden wirkte sandgelb (QS W5, Lords Regel Vorschau = Spiel).
	float g_lo = clamp((n_lo - 0.55) / 0.53, 0.0, 1.0), g_mid = clamp((n_mid - 0.55) / 0.53, 0.0, 1.0), g_hi = clamp((n_hi - 0.55) / 0.53, 0.0, 1.0);
	vec3 grass_a = vec3(0.038, 0.068, 0.020);   // sattes Wiesengrün (Boden zwischen den Büscheln ist dichte Grasnarbe)
	vec3 grass_b = vec3(0.075, 0.095, 0.035);   // trockener, gelblicher
	vec3 grass = mix(grass_a, grass_b, smoothstep(0.45, 0.85, g_lo) * 0.7) * (0.8 + 0.4 * g_hi);
	if (biome_aktiv) {
		vec2 bu = (wpos.xz - biome_ursprung) / biome_groesse;
		vec4 ba = texture(biome_a, bu), bb = texture(biome_b, bu);
		float wiese = clamp(1.0 - dot(ba, vec4(1.0)) - dot(bb.rgb, vec3(1.0)), 0.0, 1.0);
		// Laubboden (Buchenwald): braunes Altlaub, dazwischen Moos; Aue: sattes dunkles Grün; Bergwald: Nadelstreu;
		// Brand: Asche/Kohle; Tagebau: Sand; Hochgebirge: karges Gras und Geröll; Ödland: trockenes Gras/Erde
		vec3 laub = mix(vec3(0.062, 0.040, 0.022), vec3(0.095, 0.060, 0.030), g_hi) * mix(1.0, 0.7, smoothstep(0.6, 0.9, g_mid));
		laub = mix(laub, vec3(0.055, 0.075, 0.028), smoothstep(0.7, 0.95, g_lo) * 0.6);
		vec3 aue = vec3(0.045, 0.085, 0.028) * (0.85 + 0.3 * g_hi);
		vec3 nadel = mix(vec3(0.080, 0.060, 0.035), vec3(0.060, 0.070, 0.035), g_mid) * (0.85 + 0.3 * g_hi);
		vec3 brand = vec3(0.035, 0.032, 0.030) * (0.8 + 0.5 * g_hi);
		vec3 sand = vec3(0.34, 0.28, 0.19) * (0.85 + 0.25 * g_mid);
		vec3 alpin = mix(vec3(0.090, 0.100, 0.050), vec3(0.17, 0.16, 0.15), smoothstep(0.4, 0.8, g_mid));
		vec3 oed = mix(vec3(0.150, 0.135, 0.075), vec3(0.150, 0.115, 0.075), g_mid);
		grass = grass * wiese + laub * ba.r + aue * ba.g + nadel * ba.b + brand * ba.a + sand * bb.r + alpin * bb.g + oed * bb.b;
	}
	vec3 dirt = vec3(0.150, 0.115, 0.075) * (0.75 + 0.5 * g_mid);
	vec3 asphalt = vec3(0.045, 0.045, 0.047) * (0.8 + 0.4 * n_hi);
	vec3 rock = vec3(0.17, 0.16, 0.15) * (0.65 + 0.6 * n_mid);
	vec3 snow = vec3(0.78, 0.80, 0.84);

	// Straßenzustand (M2-25) in COLOR.b: 0 intakt .. 1 zerfallen
	float wear = COLOR.b;
	float n_crk = texture(detail, wpos.xz * 0.21 + vec2(0.57, 0.13)).r;
	float n_pot = texture(detail, wpos.xz * 0.17 + vec2(0.11, 0.62)).r;
	// Feldwege: mit der Zeit wächst Gras in der Mitte und von den Rändern herein
	float dirt_road = COLOR.r * (1.0 - COLOR.g);
	float dirt_m = clamp(COLOR.r + smoothstep(0.62, 0.8, g_mid) * 0.35 * (1.0 - COLOR.g), 0.0, 1.0);   // vorher roher Rauschwert: überall 35 % Erde
	dirt_m *= 1.0 - dirt_road * smoothstep(0.35, 1.0, wear + (n_mid - 0.5) * 0.5) * 0.85;
	vec3 c = mix(grass, dirt, dirt_m);
	// Asphalt: ausbleichen, Risse (Netz aus zwei Rauschlagen), Schlaglöcher (Erde, sammeln Wasser), Bewuchs aus Rändern und Rissen
	float n_crk2 = texture(detail, wpos.xz * 0.47 + vec2(0.29, 0.41)).r;
	float cw = 0.012 + 0.035 * wear;
	float crack = max(1.0 - smoothstep(0.0, cw, abs(n_crk - 0.5)), (1.0 - smoothstep(0.0, cw * 0.8, abs(n_crk2 - 0.5))) * smoothstep(0.4, 0.7, wear));
	crack *= smoothstep(0.12, 0.45, wear);
	float pothole = smoothstep(0.82 - 0.3 * wear, 0.85 - 0.3 * wear, n_pot) * smoothstep(0.3, 0.55, wear);
	float pot_rim = smoothstep(0.77 - 0.3 * wear, 0.82 - 0.3 * wear, n_pot) * smoothstep(0.3, 0.55, wear) * (1.0 - pothole);
	float edge_grass = smoothstep(1.0 - wear * 0.9, 1.05 - wear * 0.9, 1.0 - COLOR.g + (n_hi - 0.5) * 0.3) * smoothstep(0.3, 0.7, wear);
	vec3 worn = asphalt * mix(1.0, 2.1, smoothstep(0.1, 0.9, wear) * (0.6 + 0.4 * n_lo));   // ausgeblichen, grauer
	worn = mix(worn, vec3(0.012), crack);
	worn = mix(worn, grass * 0.8, crack * smoothstep(0.55, 0.9, wear) * smoothstep(0.4, 0.7, n_hi));   // Gras in den Rissen
	worn = mix(worn, vec3(0.02, 0.018, 0.016), pot_rim);
	worn = mix(worn, dirt * 0.65, pothole);
	float road_m = COLOR.g * (1.0 - edge_grass);
	c = mix(c, worn, road_m);
	float rock_m = smoothstep(0.32, 0.5, slope + (n_mid - 0.5) * 0.15) * (1.0 - COLOR.g);
	c = mix(c, rock, rock_m);
	float snow_m = smoothstep(snow_line - 15.0, snow_line + 10.0, wpos.y + n_lo * 20.0) * (1.0 - smoothstep(0.45, 0.65, slope));
	c = mix(c, snow, snow_m);

	// Nässe: offene, flache Flächen; in Senken stärker
	float wet = wetness * (1.0 - smoothstep(0.2, 0.5, slope)) * (1.0 - snow_m);
	// Rauschtextur liegt bei 0,55–1,08: Pfützen nur in den obersten Werten (Senken), nicht flächig
	float puddle = wet * max(smoothstep(1.0, 1.05, n_lo) * (COLOR.g * 0.6 + dirt_m * 0.5), pothole * COLOR.g);
	ALBEDO = c * (1.0 - 0.38 * wet);
	// nasses Gras bleibt matt (Halme streuen), nasser Asphalt glänzt
	ROUGHNESS = mix(mix(0.93, 0.82 + 0.08 * wear, road_m), mix(0.78, 0.42, road_m), wet);
	ROUGHNESS = mix(ROUGHNESS, 0.12, puddle);
	// Pflanzendecke glänzt kaum (sonst weißer Schleier im Streiflicht), Asphalt/Fels/Nässe wie bisher
	SPECULAR = mix(0.2, 0.35, max(road_m, max(rock_m, snow_m))) + 0.15 * wet * (0.3 + 0.7 * max(road_m, puddle));
	NORMAL_MAP = texture(detail_normal, wpos.xz * 0.35).rgb;
	NORMAL_MAP_DEPTH = mix(0.9, 0.2, puddle) * (1.0 - snow_m * 0.6);
}
