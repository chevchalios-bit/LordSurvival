// Verwitterung in WELTkoordinaten fuer Sichtbeton (Lord 16.12. "das muss besser"): Regenlaeufer und Wasserfahnen von der Oberkante,
// dunkle feuchte Krone. oben = Hoehe der Wandoberkante (sonst naechste 3-m-Geschosskante ueber dem Boden). Rueckgabe: Farbfaktor.
#include "res://assets/materials/welt_makro.gdshaderinc"
float vw_h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float vw_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(vw_h(i), vw_h(i + vec2(1.0, 0.0)), f.x), mix(vw_h(i + vec2(0.0, 1.0)), vw_h(i + vec2(1.0, 1.0)), f.x), f.y); }

vec3 verwitterung(float u, float y, float oben, float ebene) {
	float d = oben - y;                                  // Meter unter der Oberkante
	if (d < -0.02) return vec3(1.0);
	float lauf = 0.0;
	float mk = smoothstep(0.30, 0.68, wmk_mak(u, y, ebene + 3.0));      // Laeufer und Schleier nur in Weltflecken (2 bis 8 m), nicht an jedem Block gleich
	for (int k = -1; k <= 1; k++) {
		float i = floor(u / 0.55) + float(k);
		vec2 s = vec2(i, ebene + oben * 7.0);
		if (vw_h(s) < 0.12) continue;
		float x = (i + vw_h(s + 3.1)) * 0.55 + (vw_n(vec2(y * 2.3, i)) - 0.5) * 0.05;
		float br = 0.015 + 0.11 * pow(vw_h(s + 5.7), 2.0);
		float lang = 0.4 + 2.4 * vw_h(s + 9.2);
		float a = (1.0 - smoothstep(br * 0.25, br, abs(u - x))) * (1.0 - smoothstep(lang * 0.3, lang, d));
		a *= (0.55 + 0.45 * vw_n(vec2(u * 30.0, y * 2.0))) * (0.5 + 0.5 * vw_h(s + 1.3));
		lauf = max(lauf, a * (0.45 + 0.55 * mk));
	}
	float krone = 1.0 - smoothstep(0.05, 0.15, d + (vw_n(vec2(u * 5.0, ebene)) - 0.5) * 0.09 + (vw_n(vec2(u * 23.0, ebene)) - 0.5) * 0.03);
	float schleier = (1.0 - smoothstep(0.1, 0.9, d)) * smoothstep(0.35, 0.75, vw_n(vec2(u * 1.7, ebene + 4.0))) * (0.3 + 0.7 * mk);
	vec3 f = mix(vec3(1.0), vec3(0.46, 0.48, 0.40), lauf * 0.85);
	f *= mix(vec3(1.0), vec3(0.62, 0.64, 0.56), krone);
	f *= mix(vec3(1.0), vec3(0.80, 0.81, 0.76), schleier);
	return f;
}
