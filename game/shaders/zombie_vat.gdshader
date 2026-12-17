// Zombies aus Modellen mit Vertex-Animations-Textur (VAT), gebündelt je Variante und Detailstufe (Kapitel 10e).
// INSTANCE_CUSTOM: r = Clip-Index + 32 × Variante (0 keine, 1 Feral, 2 Radiated, 3 Charged, 4 Infernal), g = Zeit im Clip (s),
// b = Art (ganzzahlig, Index in zombie_arten.json) + Farbabweichung × 0,96, a = Gore-Zustand (VfxSystem.PackedFor, vfx_gore.gdshaderinc).
// Platzhalter-Aussehen je Art (Lord 17.12., ZombieAussehen.cs): Teile-Maske teile_tex (Haut/Haare/Oberteil/Unterteil/Schuhe/Augen)
// färbt Kleidung je Art um (Muster Tarn, Karo, Hawaii, Leder …), Kopf kahl/Helm/Mütze/Maske/Kapuze, Haut verbrannt/mutiert/Frost, Zerfall,
// Augenglühen je Variante. Kein neues Netz, kein neuer Draw-Call: nur Rechnung im Fragment-Shader (EHRLICH: Formen fehlen, siehe docs/ZOMBIE_AUSSEHEN_PLAN.md).
// vat_pos: RGBH absolute Objektraum-Positionen (Y oben), vat_nrm: RG8 oktaedrische Normale; Spalte = UV2.x * Ecken, Zeile = Clip-Start + Bild.
shader_type spatial;
render_mode cull_disabled, depth_draw_opaque, diffuse_burley, specular_schlick_ggx;

uniform sampler2D vat_pos : filter_nearest, repeat_disable;
uniform sampler2D vat_nrm : filter_nearest, repeat_disable;
uniform int vat_vertices = 1;   // Spaltenbreite W (bei Bändern ceil(Punkte / Bänder))
uniform int vat_bands = 1;      // Bänder je Bild (Format wie AAB): Zeile = Bild × Bänder + Band, Band in UV2.y
uniform float vat_fps = 15.0;
uniform vec4 clips[32];   // x Startzeile, y Bildzahl, z Schleife (32 Plätze: 23 Clips der MakeHuman-Zombies mit Fall-/Aufsteh-Clips)

uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap;
uniform sampler2D rough_tex : hint_roughness_r, filter_linear_mipmap;
uniform float alpha_cut = 0.5;
varying float vtint;

// ---- Platzhalter-Aussehen je Art (Felder aus ZombieAussehen.ShaderFelder, 3 Farben je Art)
uniform sampler2D teile_tex : filter_nearest, repeat_disable;
uniform bool aussehen_an = false;
uniform vec4 art_oben[144];   // rgb linear, w = Muster
uniform vec4 art_unten[144];
uniform vec4 art_kopf[144];   // rgb, w = Kopfart
uniform vec4 art_haut[48];    // x Hautart, y Zerfall, z kurze Hose bis (Körperhöhen), w Reflexstreifen
uniform vec4 art_flag[48];    // x Schalter-Bits (ZombieAussehen.F*)
uniform float koerper_h = 1.7;   // Höhe der Ruhehaltung (m)
uniform float gesicht_z = 0.15;  // Vorderkante Gesicht in der Ruhehaltung
uniform float brust_z = 0.15;    // Vorderkante Brust
varying vec3 v_rest;             // Ruhehaltung: x, z in m, y in Körperhöhen
varying flat int v_art;
varying flat int v_var;
#include "res://shaders/vfx_gore.gdshaderinc"


// ---- Platzhalter-Aussehen: Hilfen
float za_hash(vec3 p) { p = fract(p * 0.3183099 + 0.1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float za_noise(vec3 x) {
	vec3 i = floor(x); vec3 f = fract(x); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(za_hash(i), za_hash(i + vec3(1, 0, 0)), f.x), mix(za_hash(i + vec3(0, 1, 0)), za_hash(i + vec3(1, 1, 0)), f.x), f.y),
		mix(mix(za_hash(i + vec3(0, 0, 1)), za_hash(i + vec3(1, 0, 1)), f.x), mix(za_hash(i + vec3(0, 1, 1)), za_hash(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
// Haut der Zombies (linear), Mittel des gemalten Hautatlas
const vec3 ZA_HAUT = vec3(0.21, 0.24, 0.17);

// Stoff je Muster: c = Grundfarbe, det = Faltenhelligkeit aus der Albedo (Mittel 1), p = Ruhehaltung in m
vec3 za_stoff(vec4 c, vec3 alb, float det, vec3 p, inout float rough) {
	int m = int(c.w + 0.5);
	vec3 col = c.rgb;
	if (m == 1) return mix(alb, c.rgb * det, 0.6);                       // original: gemalte Kleidung, getönt
	if (m == 2) {                                                         // Tarn: drei Töne aus Rauschen
		float n = za_noise(p * vec3(7.0, 5.0, 7.0)) * 0.7 + za_noise(p * 17.0) * 0.3;
		col = n < 0.38 ? c.rgb * vec3(0.55, 0.52, 0.45) : n < 0.62 ? c.rgb : c.rgb * vec3(1.45, 1.35, 1.05) + vec3(0.02, 0.015, 0.0);
	} else if (m == 3) {                                                  // Karo (Flanell)
		float a = step(0.5, fract(p.y * 11.0)), b = step(0.5, fract((p.x + p.z * 0.5) * 11.0));
		float fein = step(0.88, fract(p.y * 44.0)) + step(0.88, fract((p.x + p.z * 0.5) * 44.0));
		col = c.rgb * (a * b > 0.5 ? 0.18 : a + b > 0.5 ? 0.6 : 1.0) + vec3(0.06) * clamp(fein, 0.0, 1.0);
	} else if (m == 4) {                                                  // Hawaii/Blümchen: Blüten aus Rauschen
		float n = za_noise(p * 38.0), n2 = za_noise(p * 38.0 + 7.3);
		col = n > 0.74 ? vec3(0.42, 0.38, 0.28) : n2 > 0.76 ? c.rgb.gbr * 1.1 + 0.02 : c.rgb;
	} else if (m == 5) { rough *= 0.55; col = c.rgb * (0.85 + 0.3 * za_noise(p * 60.0)); }           // Leder
	else if (m == 6) { col = c.rgb * (0.82 + 0.3 * za_noise(p * vec3(200.0, 40.0, 200.0))); }       // Jeans
	else if (m == 7) { rough = 0.42; col = c.rgb * 0.8; }                                           // Schutzanzug (Gummi)
	else if (m == 8) { col = abs(p.x) < 0.065 ? vec3(0.55, 0.50, 0.40) : c.rgb; }                   // Bowling zweifarbig
	else if (m == 9) { col = vec3(0.02, 0.016, 0.012) * (0.6 + 0.8 * za_noise(p * 40.0)); }         // verkohlt
	// getragen und verdreckt (Lord: nicht fabrikneu): Farbe ausgeblichen, Schmutz von unten und in Flecken
	float grau = dot(col, vec3(0.333));
	float dreck = 0.22 + 0.25 * smoothstep(0.35, 0.0, p.y / 1.7) + 0.2 * smoothstep(0.55, 0.8, za_noise(p * 6.0));
	col = mix(mix(col, vec3(grau), 0.42), vec3(0.055, 0.045, 0.035), clamp(dreck, 0.0, 0.7));
	return col * det;
}

vec3 oct_dec(vec2 e) {
	e = e * 2.0 - 1.0;
	vec3 n = vec3(e.x, 1.0 - abs(e.x) - abs(e.y), e.y);
	if (n.y < 0.0) n.xz = (1.0 - abs(n.zx)) * vec2(n.x >= 0.0 ? 1.0 : -1.0, n.z >= 0.0 ? 1.0 : -1.0);
	return normalize(n);
}

void vertex() {
	int kv = int(floor(INSTANCE_CUSTOM.r + 0.5));
	int ci = clamp(kv & 31, 0, 31);
	v_var = clamp(kv >> 5, 0, 4);
	v_art = clamp(int(floor(INSTANCE_CUSTOM.b)), 0, 47);
	v_rest = vec3(VERTEX.x, VERTEX.y / koerper_h, VERTEX.z);
	vec4 c = clips[ci];
	float frames = max(c.y, 1.0);
	float f = max(INSTANCE_CUSTOM.g, 0.0) * vat_fps;
	bool loop = c.z > 0.5;
	float fr = loop ? mod(f, frames) : min(f, frames - 1.0);
	int f0 = int(floor(fr));
	int f1 = loop ? int(mod(float(f0 + 1), frames)) : min(f0 + 1, int(frames) - 1);
	float t = fr - float(f0);
	int col = clamp(int(UV2.x * float(vat_vertices)), 0, vat_vertices - 1);
	int band = clamp(int(UV2.y + 0.5), 0, vat_bands - 1);
	int r0 = (int(c.x) + f0) * vat_bands + band, r1 = (int(c.x) + f1) * vat_bands + band;
	VERTEX = mix(texelFetch(vat_pos, ivec2(col, r0), 0).rgb, texelFetch(vat_pos, ivec2(col, r1), 0).rgb, t);
	vec3 n = normalize(mix(oct_dec(texelFetch(vat_nrm, ivec2(col, r0), 0).rg), oct_dec(texelFetch(vat_nrm, ivec2(col, r1), 0).rg), t));
	// Tangente der Ruhehaltung grob mitdrehen (Normale ändert sich, Tangente senkrecht dazu halten)
	TANGENT = normalize(TANGENT - n * dot(n, TANGENT));
	BINORMAL = cross(n, TANGENT);
	NORMAL = n;
	vtint = clamp(fract(INSTANCE_CUSTOM.b) / 0.96, 0.0, 1.0);
	GORE_VERTEX
}

void fragment() {
	vec4 a = texture(albedo_tex, UV);
	if (a.a < alpha_cut) discard;
	// leichte Abweichung je Figur (Schmutz, Blässe), damit gleiche Varianten nicht identisch wirken
	vec3 col = a.rgb * mix(vec3(0.82, 0.80, 0.76), vec3(1.05, 1.02, 0.98), vtint);
	float rough = texture(rough_tex, UV).r;
	vec3 emis = vec3(0.0);
	if (aussehen_an) {
		int cls = int(textureLod(teile_tex, UV, 0.0).r * 255.0 / 30.0 + 0.5);
		vec3 p = vec3(v_rest.x, v_rest.y * koerper_h, v_rest.z);   // Ruhehaltung in m
		float y = v_rest.y, ax = abs(v_rest.x);
		int k = int(vtint * 255.0 + 0.5) / 8 % 3;                // Farbvariante je Figur
		int s3 = v_art * 3 + k;
		vec4 hA = art_haut[v_art];
		int fl = int(art_flag[v_art].x + 0.5);
		int haut = int(hA.x + 0.5), kopf = int(art_kopf[s3].w + 0.5), str = int(hA.w + 0.5);
		// Faltenhelligkeit ohne feines Stoffmuster (Streifen/Karo der alten Kleidung sollen nicht durchscheinen): mittlere Mip-Stufe
		float lum = dot(textureLod(albedo_tex, UV, 3.5).rgb, vec3(0.299, 0.587, 0.114));
		float mittel = dot(textureLod(albedo_tex, UV, 4.0).rgb, vec3(0.299, 0.587, 0.114));
		float det = clamp(lum / max(mittel, 0.03), 0.45, 1.6) * mix(0.85, 1.08, vtint);
		float blut = smoothstep(0.05, 0.16, a.r - max(a.g, a.b) * 1.25);
		// Klassen umlegen: Oberteil aus / kurze Ärmel / kurze Hose = Haut, Kittel = Oberteil, Handschuhe
		if (cls == 3 && ((fl & 1) != 0 || ((fl & 2) != 0 && ax > 0.25))) cls = 11;
		if (cls == 7 && y < hA.z) cls = 11;
		else if (cls == 7 && (fl & 8) != 0 && y > max(hA.z, 0.30)) cls = 3;
		bool gesicht = v_rest.z > gesicht_z - 0.055 && y < 0.955;
		bool kopfOben = y > 0.955 || (y > 0.87 && v_rest.z < gesicht_z - 0.075);
		if ((cls == 1 || cls == 11) && (fl & 16) != 0 && ax > 0.40) cls = 12;     // Handschuh
		if (cls == 1 && kopf == 4 && y > 0.85) cls = gesicht ? 13 : 14;           // Maske / Haube
		if ((cls == 1 || cls == 2) && (kopf == 2 || kopf == 3 || kopf == 5 || kopf == 6) && kopfOben) cls = 14;   // Helm, Mütze, Kapuze, Hut
		if (cls == 2 && kopf == 1) cls = 15;                                       // kahl: Haarkappe wird Kopfhaut
		if (cls == 2 && kopf == 4) cls = 14;
		vec3 haut_col = col;
		// Haut an Stellen ohne gemalte Haut (kurze Ärmel/Hose, kahl): fleckig wie der Hautatlas, nicht glatt
		if (cls == 11 || cls == 15) haut_col = ZA_HAUT * mix(0.85, 1.08, vtint) * (0.75 + 0.45 * za_noise(p * 23.0 + vtint * 5.0)) * mix(vec3(1.0), vec3(1.08, 0.95, 0.92), za_noise(p * 7.0));
		if (cls == 3) col = mix(za_stoff(art_oben[s3], a.rgb, det, p, rough), a.rgb, blut);
		else if (cls == 7) col = mix(za_stoff(art_unten[s3], a.rgb, det, p, rough), a.rgb, blut);
		else if (cls == 12) { col = vec3(0.025, 0.024, 0.022) * det; rough = 0.5; }
		else if (cls == 13) {                                                       // Atemschutzmaske mit Filter
			bool filt = y < 0.895 && v_rest.z > gesicht_z - 0.03;
			col = filt ? vec3(0.12, 0.12, 0.11) : vec3(0.02);
			rough = filt ? 0.4 : 0.55;
		} else if (cls == 14) {
			vec4 kc = art_kopf[s3];
			if (kopf == 2) { col = kc.rgb * mix(0.85, 1.05, clamp(det, 0.0, 1.2)); rough = 0.38; }               // Helm: Hartschale
			else if (kopf == 3) { col = kc.rgb * (0.8 + 0.25 * sin(p.y * 260.0)) * clamp(det, 0.7, 1.2); rough = 0.95; }  // Strick/Stoff
			else if (kopf == 6) { col = kc.rgb * (0.85 + 0.25 * za_noise(p * 90.0)); rough = 0.8; }               // Hut (Filz)
			else { col = kc.rgb * clamp(det, 0.6, 1.3); rough = kopf == 4 ? 0.42 : 0.9; }                         // Kapuze, Haube
		} else if (cls == 2 && kopf == 7) col = art_kopf[s3].rgb * clamp(det, 0.5, 1.6);
		if (cls == 11 || cls == 15) col = haut_col;
		bool istHaut = cls == 1 || cls == 11 || cls == 15;
		// Gürtel und Reflexstreifen (Feuerwehr, Arbeiter)
		if ((fl & 4) != 0 && (cls == 3 || cls == 7) && y > 0.552 && y < 0.585) { col = vec3(0.02); rough = 0.5; }
		if (str > 0 && (cls == 3 || cls == 7)) {
			bool band = (y > 0.62 && y < 0.645) || (y > 0.735 && y < 0.76) || (y > 0.17 && y < 0.195) || (y > 0.255 && y < 0.28) || (ax > 0.36 && ax < 0.39);
			if (band) { vec3 bc = str == 1 ? vec3(0.75, 0.62, 0.05) : vec3(0.62, 0.64, 0.6); col = bc; rough = 0.35; emis += bc * 0.06; }
		}
		// Brustladung (Demolition): Paket vorn auf der Brust, rote Leuchte blinkt
		if ((fl & 32) != 0 && cls == 3 && ax < 0.075 && y > 0.66 && y < 0.75 && v_rest.z > brust_z - 0.05) {
			col = vec3(0.18, 0.16, 0.1); rough = 0.7;
			if (abs(v_rest.x - 0.03) < 0.012 && abs(y - 0.735) < 0.008) emis += vec3(4.0, 0.15, 0.05) * step(0.5, fract(TIME * 1.6));
		}
		// Haut der Art: verbrannt, mutiert, Frost, blass; Zerfall (Blutergüsse, Adern) auf aller Haut
		float zer = hA.y;
		if (istHaut || haut == 1 || haut == 3) {
			float n = za_noise(p * 9.0 + vtint * 31.0), n2 = za_noise(p * 31.0 + vtint * 7.0);
			if (haut == 1) {                                                   // verbrannt: Kruste mit Glutrissen
				float riss = (1.0 - smoothstep(0.0, 0.022, abs(n2 - 0.5))) * smoothstep(0.45, 0.7, n);
				col = mix(vec3(0.015, 0.011, 0.009), vec3(0.09, 0.03, 0.015), n) * (0.6 + 0.6 * det);
				emis += vec3(1.6, 0.35, 0.05) * riss * (0.6 + 0.4 * sin(TIME * 2.0 + n * 9.0)) * 0.35;
				rough = mix(0.9, 0.35, n2);
			} else if (haut == 2 && istHaut) {                                // mutiert: gelbgrün, Geschwüre
				col = mix(col, col * vec3(1.15, 1.1, 0.55), 0.6);
				float beule = smoothstep(0.7, 0.85, n2);
				col = mix(col, vec3(0.32, 0.12, 0.08), beule * 0.8); rough = mix(rough, 0.3, beule);
			} else if (haut == 3) {                                            // Frost: Reif
				col = mix(col, vec3(0.30, 0.37, 0.45) * (0.7 + 0.5 * n2), (istHaut ? 0.55 : 0.3) * smoothstep(0.25, 0.6, n)); rough = mix(rough, 0.3, 0.5);
			} else if (haut == 4 && istHaut) col = mix(col, vec3(dot(col, vec3(0.33))) * vec3(0.85, 0.88, 0.95), 0.4);
			if (istHaut && haut != 1) {
				float fleck = smoothstep(0.55, 0.85, n) * zer;
				col = mix(col, col * vec3(0.45, 0.38, 0.42), fleck * 0.8);
				float ader = (1.0 - smoothstep(0.0, 0.035, abs(n2 - 0.5))) * zer * 0.5;
				col = mix(col, vec3(0.08, 0.07, 0.1), ader);
			}
		}
		// Varianten: Augen glühen (Feral orange, Radiated grün, Charged blau, Infernal rotorange), Radiated/Charged/Infernal auch Adern
		if (v_var > 0) {
			vec3 vc = v_var == 1 ? vec3(1.0, 0.5, 0.08) : v_var == 2 ? vec3(0.35, 1.0, 0.15) : v_var == 3 ? vec3(0.3, 0.6, 1.0) : vec3(1.0, 0.25, 0.04);
			if (cls == 5) { col = vc * 0.5; emis += vc * 6.0; }
			if (istHaut && v_var >= 2) {
				float ader = 1.0 - smoothstep(0.0, 0.04, abs(za_noise(p * 24.0) - 0.5));
				emis += vc * ader * (v_var == 3 ? step(0.8, za_hash(vec3(floor(TIME * 12.0), p.y * 10.0, 0.0))) * 2.0 : 0.6);
			}
		}
	}
	ALBEDO = col;
	EMISSION = emis;
	NORMAL_MAP = texture(normal_tex, UV).rgb;
	ROUGHNESS = rough;
	SPECULAR = 0.35;
	GORE_FRAGMENT
}
