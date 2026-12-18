// Waldboden-Scans (TreeModels.BodenScan): Scan-Material mit Bodenanschluss.
// Lord 18.12.: Stücke wirkten „aufgesetzt, nicht mit der Welt verbunden“ → drei Übergänge:
//  1) Fuß: unten (lokal y < fuss_m) geht der Scan in den Geländeboden über (gleicher Bodenscan wie terrain.gdshader, Weltkoordinaten), dunkler/feuchter;
//  2) Oberseiten: auf waagrechten Flächen liegt Streu (Nadeln/Laub) als gefleckte Schicht;
//  3) Kontaktdunkel: knapp über dem Boden etwas AO, damit nichts schwebt.
// Ursprung der Netze liegt unten mittig (tools/baeume/waldboden_scans_blender.py).
shader_type spatial;
render_mode cull_back, depth_draw_opaque;

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D orm_tex : hint_default_white, filter_linear_mipmap_anisotropic, repeat_enable;
uniform vec3 ton = vec3(1.0);

uniform sampler2DArray boden_alb : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform int boden_lage = 2;                 // 2 Waldboden (Nadel), 1 Buchenlaub (Laub), Lagen wie Art.GroundTone
uniform vec3 boden_ton = vec3(0.59, 0.70, 0.78);
uniform float scan_meter = 2.4;
uniform float fuss_m = 0.22;                // Höhe des Übergangs am Fuß
uniform float streu = 0.75;                 // Stärke der Streuschicht auf Oberseiten
uniform float streu_ab = 0.55;              // ab dieser Normalen-y beginnt Streu
uniform float angleich = 0.4;              // Lord 18.12. „setzen sich vom Boden ab“: Farbton des Bodens auf das ganze Stück übertragen (Helligkeitsdetail bleibt)

varying vec3 welt;
varying float hoehe;
varying float oben;

float rausch(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	float a = fract(sin(dot(i, vec2(127.1, 311.7))) * 43758.5453);
	float b = fract(sin(dot(i + vec2(1, 0), vec2(127.1, 311.7))) * 43758.5453);
	float c = fract(sin(dot(i + vec2(0, 1), vec2(127.1, 311.7))) * 43758.5453);
	float d = fract(sin(dot(i + vec2(1, 1), vec2(127.1, 311.7))) * 43758.5453);
	return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
	welt = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	hoehe = VERTEX.y * length(MODEL_MATRIX[1].xyz);
	oben = (MODEL_MATRIX * vec4(NORMAL, 0.0)).y / max(length((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz), 1e-4);
}

void fragment() {
	vec3 alb = texture(albedo_tex, UV).rgb * ton;
	vec3 orm = texture(orm_tex, UV).rgb;
	vec3 boden = texture(boden_alb, vec3(welt.xz / scan_meter, float(boden_lage))).rgb * boden_ton;
	// Farbangleich: Bodenmittel (hohe Mip-Stufe) liefert Farbton und Grundhelligkeit, der Scan nur noch das Detail
	vec3 bmit = textureLod(boden_alb, vec3(welt.xz / scan_meter, float(boden_lage)), 7.0).rgb * boden_ton;
	const vec3 W = vec3(0.2126, 0.7152, 0.0722);
	float l = dot(alb, W), lb = max(dot(bmit, W), 1e-3);
	vec3 alb_ang = bmit * mix(l / lb, 1.0, 0.35);
	alb = mix(alb, alb_ang, angleich);

	// Streu auf Oberseiten: gefleckt (zwei Rauschlagen), an Kanten auslaufend
	float fleck = rausch(welt.xz * 3.1) * 0.6 + rausch(welt.xz * 11.0) * 0.4;
	float s = smoothstep(streu_ab, 0.95, oben) * smoothstep(0.35, 0.65, fleck) * streu;

	// Fuß: Boden zieht am Stück hoch, unregelmäßige Kante
	float kante = fuss_m * (0.6 + 0.8 * rausch(welt.xz * 4.0 + welt.y));
	float f = 1.0 - smoothstep(0.0, kante, hoehe);
	float m = max(s, f);

	vec3 farbe = mix(alb, boden, m);
	// feucht/dunkel am Fuß + Kontakt-AO
	farbe *= mix(1.0, 0.72, f);
	float ao = orm.r * mix(0.55, 1.0, smoothstep(0.0, 0.35, hoehe));

	ALBEDO = farbe;
	ROUGHNESS = mix(orm.g, 0.92, m);
	METALLIC = 0.0;
	AO = ao;
	AO_LIGHT_AFFECT = 0.4;
	NORMAL_MAP = mix(texture(normal_tex, UV).rgb, vec3(0.5, 0.5, 1.0), m * 0.6);
}
