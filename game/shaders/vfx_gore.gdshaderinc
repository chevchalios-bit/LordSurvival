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

// Wundfläche einer Stumpfkappe: rohes Muskelfleisch mit Fett- und Sehnenadern, Knochenkern, dunkles geronnenes Blut, nass glänzend.
void gore_wound(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, float rimv) {
	float n = g_fbm(gp * 38.0);
	float fib = g_noise(vec3(gp.x * 90.0, gp.y * 12.0, gp.z * 90.0));      // Muskelfasern
	float fat = smoothstep(0.62, 0.75, g_fbm(gp * 17.0 + 3.1));             // gelbliche Fettinseln
	float clot = smoothstep(0.55, 0.7, g_fbm(gp * 9.0 + 7.7));              // geronnene Stellen
	float bone = smoothstep(0.80, 0.86, g_fbm(gp * 6.0 + 11.0));            // Knochenquerschnitt (selten, hell)
	vec3 meat = mix(vec3(0.028, 0.006, 0.005), vec3(0.065, 0.014, 0.011), n * 0.7 + fib * 0.3);   // dunkel, wenig gesättigt (QS 09)
	meat = mix(meat, vec3(0.30, 0.20, 0.10), fat * 0.6);
	meat = mix(meat, vec3(0.035, 0.002, 0.002), clot);
	meat = mix(meat, vec3(0.42, 0.36, 0.28), bone);
	albedo = meat * mix(1.0, 0.35, rimv);   // fleckig dunkler (geronnenes Blut); Kappen haben keine Randinfo
	rough = mix(0.55, 0.75, clot * 0.6 + bone * 0.4);   // nass, aber Kappe ist grob vernetzt: kein Spiegelfächer
	spec = 0.22;
}

void gore_fragment(inout vec3 albedo, inout float rough, inout float spec, vec3 gp, float gb, float cap) {
	if (cap > 0.5) { gore_wound(albedo, rough, spec, gp, smoothstep(0.35, 0.7, g_fbm(gp * 14.0 + 5.0)) * 0.7); return; }
	if (gb <= 0.005) return;
	// Blut läuft von oben nach unten: Brust und Arme zuerst, Beine später; Rauschen für Flecken und Läufe
	// Höhe: Brust/Schultern am meisten, Kopf nur am Haaransatz und in Strähnen (QS 07)
	float h = smoothstep(0.2, 1.25, gp.y);
	float n = g_fbm(gp * vec3(7.0, 3.0, 7.0)) * 0.75 + g_fbm(gp * 22.0) * 0.25;
	float run = g_noise(vec3(gp.x * 30.0, gp.y * 2.0, gp.z * 30.0));   // senkrechte Läufe
	float head = smoothstep(1.3, 1.45, gp.y);   // Figuren 1,53–1,85 m: ab Kinn/Haaransatz
	float strand = g_noise(vec3(gp.x * 55.0, gp.y * 4.0, gp.z * 55.0));   // Strähnen, senkrecht
	float cover = mix(n + h * 0.35 + run * 0.12, n * 0.55 + strand * 0.55 + (1.0 - smoothstep(1.4, 1.6, gp.y)) * 0.2, head);
	// QS A32: abgestuft statt flächig – erst eingezogene Flecken im Stoff, nur bei viel Blut geschlossene nasse Stellen
	float thr = 1.34 - gb * 0.62;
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
#define GORE_FRAGMENT gore_fragment(ALBEDO, ROUGHNESS, SPECULAR, g_obj, g_blood, g_cap);
