// VFX-Rolle, Stufe V2/V3 (Master v18 10f): Blut am Körper und Gore-Bereiche für die VAT-Zombies.
// Einbindung in zombie_vat.gdshader (Spiel-Thread):
//   #include "res://shaders/vfx_gore.gdshaderinc"      (nach den uniforms)
//   vertex():   am Ende  GORE_VERTEX
//   fragment(): nach ALBEDO/ROUGHNESS/SPECULAR  GORE_FRAGMENT
// INSTANCE_CUSTOM.a = VfxGore.Pack(maske, blut): ganzzahliger Teil Bitmaske der 12 Bereiche, Nachkomma Blutmenge 0–0,99.
// Bereichsnummer je Dreieck (ab V3) in COLOR.r * 255: 0–11 Körperbereich, 16–25 Stumpfkappe des Bereichs (n - 16), 255 = keiner.

uniform bool gore_regions = true;           // Modelle ohne Vertexfarbe liefern COLOR.r = 1 (255) und bleiben unberührt
uniform vec3 gore_blood_wet = vec3(0.032, 0.0018, 0.0015);   // linear, dunkles altes Blut
uniform vec3 gore_blood_dry = vec3(0.022, 0.0065, 0.004);

// Elternbereich je Bereich (Asset-Thread 6.12.): 1→0, 0→11, 2/4→11, 3→2, 5→4, 6/8→10, 7→6, 9→8
const int GORE_PARENT[12] = int[](11, 0, 11, 2, 11, 4, 10, 6, 10, 8, -1, -1);

varying float g_blood;
varying vec3 g_obj;
varying float g_cap;   // 1 auf Stumpfkappen: Wundfläche wird prozedural gezeichnet (QS A32)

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

// Wundfläche einer Stumpfkappe (QS P1): Schichten von außen nach innen – ausgefranster Hautrand, gelbliches Fett,
// dunkles Muskelfleisch mit Fasern, mittig heller Knochen mit dunklem Mark; Rand radial abgedunkelt.
// Alle Kappen des AAB-Modells liegen in UV auf derselben Scheibe (Mitte 0,421/0,098, Radius ≈ 0,09).
const vec2 GORE_CAP_C = vec2(0.421, 0.098);
const float GORE_CAP_R = 0.088;
void gore_wound(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, vec2 uv) {
	vec2 d = (uv - GORE_CAP_C) / GORE_CAP_R;
	// konzentrisch (QS): nur der Abstand zur Mitte zählt, Rand nur leicht unruhig, nichts ragt über den Rand
	float r = min(length(d) + (g_noise(gp * 70.0) - 0.5) * 0.03, 1.0);   // neue Kappen: Rand = 1, Ringe 0,95/0,78/0,58/0,38, Knochen 0,22
	float n = g_fbm(gp * 38.0);
	float fib = g_noise(vec3(gp.x * 90.0, gp.y * 12.0, gp.z * 90.0));
	vec3 muscle = mix(vec3(0.022, 0.0045, 0.0035), vec3(0.048, 0.009, 0.007), n * 0.6 + fib * 0.4);
	vec3 fat = mix(vec3(0.11, 0.06, 0.035), vec3(0.17, 0.11, 0.06), n);   // dünn, blutig überzogen, kein gelber Ring
	vec3 skin = mix(vec3(0.075, 0.016, 0.012), vec3(0.17, 0.11, 0.07), smoothstep(0.965, 0.998, r + (n - 0.5) * 0.04));   // nur ein schmaler, unruhiger Hautsaum, davor blutgetränkt
	vec3 bone = mix(vec3(0.20, 0.16, 0.11), vec3(0.27, 0.22, 0.15), n);   // blutverschmiert, kein Weiß   // blutverschmiert, nicht weiß
	vec3 marrow = vec3(0.06, 0.012, 0.008);
	// Tiefe ohne Geometrie: Hautrand liegt höher (Schatten innen davor), Muskel quillt leicht, Knochen steht vor
	// (helle Oberkante, dunkle Fuge rundherum). Licht grob von oben (UV-y klein = oben).
	float br = 0.215 + g_noise(gp * 25.0) * 0.02;   // vorstehender Knochen (Kappe neu, VFX 6.12.) reicht bis r≈0.24
	vec3 c = muscle * (0.85 + 0.35 * (1.0 - smoothstep(0.3, 0.75, r)));                  // Mitte gewölbt, heller
	c = mix(c, fat, smoothstep(0.84, 0.88, r) * (1.0 - smoothstep(0.92, 0.95, r)) * smoothstep(0.35, 0.65, g_fbm(gp * 60.0)) * 0.7);
	c = mix(c, skin, smoothstep(0.93, 0.96, r));
		c *= mix(1.0, 0.35, smoothstep(br, br + 0.04, r) * (1.0 - smoothstep(br + 0.04, br + 0.12, r)));   // Fuge um den Knochen
	float lit = clamp(0.75 - d.y * 0.6, 0.4, 1.2);                                         // Knochen: Oberkante heller
	c = mix(c, bone * lit, 1.0 - smoothstep(br - 0.03, br, r));
	c = mix(c, marrow, (1.0 - smoothstep(0.045, 0.07, r)) * 0.8);
	float clot = smoothstep(0.58, 0.72, g_fbm(gp * 11.0 + 7.7)) * step(br + 0.1, r) * (1.0 - step(0.7, r));
	c = mix(c, vec3(0.018, 0.002, 0.002), clot * 0.7);
	albedo = c;
	float isBone = 1.0 - smoothstep(br - 0.03, br, r);
	rough = mix(mix(0.5, 0.7, clot), 0.55, isBone);
	spec = mix(0.28, 0.4, isBone);
}

void gore_fragment(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, float gb, float cap, vec2 uv) {
	if (cap > 0.5) { gore_wound(albedo, rough, spec, gp, uv); return; }
	if (gb <= 0.005) return;
	// QS P2: Blut sitzt örtlich um Wunden (Hals/Brust vorn, wohin Schläge meist gehen) und läuft nach unten;
	// die Kleidung bleibt sonst in ihrer Farbe. Mehr Blut = größerer Bereich und längere Läufe, nie flächig.
	vec3 wc = vec3(0.0, 1.36, 0.10);
	float dxz = length((gp.xz - wc.xz) * vec2(1.0, 1.6));
	float below = max(0.0, wc.y - gp.y), above = max(0.0, gp.y - wc.y);
	float reach = 0.25 + gb * 0.9;                                    // wie weit es herabläuft (m)
	// senkrechte Läufe: verzerrt, damit keine Rechteckbalken entstehen (Werterauschen ist sonst kantig)
	vec3 wq = gp + vec3(g_noise(gp * 9.0 + 3.0), 0.0, g_noise(gp * 9.0 + 9.0)) * 0.03;
	float run = g_noise(vec3(wq.x * 42.0, wq.y * 1.4, wq.z * 42.0)) * 0.7 + g_noise(wq * 60.0) * 0.3;
	float wide = exp(-dxz * dxz / (0.02 + gb * 0.05)) * exp(-above * above / 0.006) * exp(-below / reach);
	float runs = smoothstep(0.62, 0.78, run) * (0.6 + 0.4 * g_noise(gp * 20.0)) * exp(-dxz * dxz / 0.09) * exp(-below / (reach * 1.6)) * step(gp.y, wc.y + 0.02);
	float n = g_fbm(gp * vec3(7.0, 3.0, 7.0)) * 0.75 + g_fbm(gp * 22.0) * 0.25;
	float head = smoothstep(1.3, 1.45, gp.y);
	float strand = g_noise(vec3(gp.x * 55.0, gp.y * 4.0, gp.z * 55.0));
	float cover = mix(n * 0.45 + wide * 0.75 + runs * 0.55, n * 0.45 + strand * 0.5 + wide * 0.4, head) + gb * 0.15;
	// QS A32: abgestuft statt flächig – erst eingezogene Flecken im Stoff, nur bei viel Blut geschlossene nasse Stellen
	float thr = 0.95 - gb * 0.12;
	float stain = smoothstep(thr - 0.22, thr, cover);           // ins Gewebe gezogen, nur abgedunkelt
	float b = smoothstep(thr, thr + 0.1, cover);                // deckendes Blut
	float wet = smoothstep(thr + 0.16, thr + 0.3, cover) * smoothstep(0.35, 0.8, gb);   // frisch nur bei viel Blut
	vec3 blood = mix(gore_blood_dry, gore_blood_wet, wet);
	albedo *= mix(1.0, 0.55, stain * (1.0 - b));
	albedo = mix(albedo, blood * (0.8 + 0.4 * albedo), b);
	rough = mix(rough, mix(0.78, 0.42, wet), b);                // angetrocknet matt, frisch höchstens seidig
	spec = mix(spec, 0.35, b * wet);
}

#define GORE_VERTEX { vec4 _gv = gore_vertex(INSTANCE_CUSTOM.a, VERTEX, COLOR); g_obj = _gv.xyz; g_blood = _gv.w; g_cap = gore_is_cap(COLOR); }
// Kappen: Fächernetz würde in Tortenstücken schattieren → Normale fast zur Kamera, Normalkarte neutral (QS 09)
#define GORE_FRAGMENT gore_fragment(ALBEDO, ROUGHNESS, SPECULAR, g_obj, g_blood, g_cap, UV); if (g_cap > 0.5) { NORMAL = normalize(mix(NORMAL, vec3(0.0, 0.0, 1.0), 0.85)); NORMAL_MAP = vec3(0.5, 0.5, 1.0); }
