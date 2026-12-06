// Zombie-Darstellung (Kapitel 10, Grafik): Gliederbewegung je Figur im Vertex-Shader, Kleidung, Haut, Schmutz und Blut.
// INSTANCE_CUSTOM: r = Gang-Phase, g = Tempo 0..1, b = Zustand (ganzzahlig: 1 Jagd, 2 Schlaf) + Angriffsphase (Bruchteil), a = Variante 0..1
shader_type spatial;
render_mode cull_back;

varying vec3 mpos;
varying flat float region;
varying flat float variant;

const vec3 HIP_L = vec3(-0.095, 0.93, 0.0), HIP_R = vec3(0.095, 0.93, 0.0);
const vec3 KNEE_L = vec3(-0.10, 0.50, 0.01), KNEE_R = vec3(0.10, 0.50, 0.01);
const vec3 SH_L = vec3(-0.205, 1.43, 0.0), SH_R = vec3(0.205, 1.43, 0.0);
const vec3 EL_L = vec3(-0.235, 1.15, 0.0), EL_R = vec3(0.235, 1.15, 0.0);
const vec3 NECK = vec3(0.0, 1.52, 0.0), WAIST = vec3(0.0, 1.0, 0.0);

mat3 rx(float a) { float c = cos(a), s = sin(a); return mat3(vec3(1, 0, 0), vec3(0, c, s), vec3(0, -s, c)); }
mat3 ry(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, 0, -s), vec3(0, 1, 0), vec3(s, 0, c)); }
mat3 rz(float a) { float c = cos(a), s = sin(a); return mat3(vec3(c, s, 0), vec3(-s, c, 0), vec3(0, 0, 1)); }

float h1(float n) { return fract(sin(n * 127.1) * 43758.5453); }

void rot(inout vec3 v, inout vec3 n, vec3 pivot, mat3 m) { v = m * (v - pivot) + pivot; n = m * n; }

void vertex() {
	float part = floor(UV.y);
	region = floor(UV.x) + 0.5;   // Mitte der Stufe: keine Rundungsfehler beim Vergleich
	mpos = VERTEX;
	vec4 c = INSTANCE_CUSTOM;
	float ph = c.r * 2.2;
	float mv = clamp(c.g, 0.0, 1.0);
	float st = floor(c.b + 0.001);
	float atk = fract(c.b);
	variant = c.a;
	bool chase = mod(st, 2.0) > 0.5;
	bool sleep = st >= 1.5;
	float vr = c.a * 251.0;
	float limp = step(0.7, h1(vr + 1.0));            // Hinken: ein Bein schleift
	float armHang = step(0.75, h1(vr + 2.0));        // ein Arm hängt schlaff
	float headTilt = (h1(vr + 3.0) - 0.5) * 0.7;
	float hunch = 0.1 + h1(vr + 4.0) * 0.18 + (chase ? 0.22 : 0.0);
	float stride = (chase ? 0.62 : 0.42) * mv;

	vec3 v = VERTEX, n = NORMAL;
	float sw = sin(ph), cw = cos(ph);
	float idle = sin(c.r * 0.9 + vr) * (1.0 - mv);

	// Beine: Knie zuerst, dann Hüfte
	if (part > 2.5 && part < 6.5) {
		bool left = part < 4.5;
		float s = left ? sw : -sw;
		float cc = left ? cw : -cw;
		float amp = (left && limp > 0.5) ? 0.35 : 1.0;
		float hip = -s * stride * amp;
		float knee = max(0.0, -cc) * (0.25 + 0.75 * stride) * amp + 0.08 + (sleep ? 0.25 : 0.0);
		if (part == 4.0 || part == 6.0) rot(v, n, left ? KNEE_L : KNEE_R, rx(knee));
		rot(v, n, left ? HIP_L : HIP_R, rx(hip - (sleep ? 0.12 : 0.0)) * rz(left ? 0.03 : -0.03));
	}
	// Arme: Ellbogen, dann Schulter (vorgestreckt, beim Angriff ausholen)
	if (part > 6.5) {
		bool left = part < 8.5;
		bool hang = (left && armHang > 0.5) || sleep;
		float swing = (left ? -sw : sw) * 0.18 * mv;
		float reach = hang ? 0.15 : (chase ? -1.45 : -1.05 - h1(vr + (left ? 5.0 : 6.0)) * 0.35);
		float strike = atk > 0.4 ? sin((atk - 0.4) / 0.6 * 3.14159) : 0.0;
		reach -= strike * 0.9;
		float elbow = hang ? -0.1 : -0.25 - h1(vr + 7.0) * 0.35;
		float sway = idle * 0.12;
		if (part == 8.0 || part == 10.0) rot(v, n, left ? EL_L : EL_R, rx(elbow));
		rot(v, n, left ? SH_L : SH_R, rx(reach + swing + sway) * rz(left ? -0.12 : 0.12));
	}
	// Kopf
	if (part == 2.0) rot(v, n, NECK, rz(headTilt + idle * 0.1) * rx(0.15 + sin(ph * 0.5) * 0.08 * mv + (sleep ? 0.55 : 0.0)));
	// Oberkörper beugt und dreht sich mit allem darüber
	if (part > 0.5 && part < 2.5 || part > 6.5) rot(v, n, WAIST, ry(sw * 0.12 * mv) * rx(hunch + (sleep ? 0.3 : 0.0)) * rz(idle * 0.05 + sw * 0.04 * mv));
	// Hüfte senkt sich beim Gehen, Schläfer sacken zusammen
	v.y -= abs(cw) * 0.03 * mv + (sleep ? 0.1 : 0.0);
	VERTEX = v;
	NORMAL = normalize(n);
}

vec3 pick(float i, vec3 a, vec3 b, vec3 c, vec3 d) { return i < 1.0 ? a : i < 2.0 ? b : i < 3.0 ? c : d; }

float h3(vec3 p) { p = fract(p * 0.1031); p += dot(p, p.yzx + 33.33); return fract((p.x + p.y) * p.z); }
float noise3(vec3 p) {
	vec3 i = floor(p), f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(mix(h3(i), h3(i + vec3(1, 0, 0)), f.x), mix(h3(i + vec3(0, 1, 0)), h3(i + vec3(1, 1, 0)), f.x), f.y),
	           mix(mix(h3(i + vec3(0, 0, 1)), h3(i + vec3(1, 0, 1)), f.x), mix(h3(i + vec3(0, 1, 1)), h3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}

void fragment() {
	float vr = variant * 251.0;
	float k1 = floor(h1(vr + 11.0) * 4.0), k2 = floor(h1(vr + 12.0) * 4.0), k3 = floor(h1(vr + 13.0) * 4.0), k4 = floor(h1(vr + 14.0) * 4.0);
	vec3 shirt = mix(pick(k1, vec3(0.34, 0.36, 0.40), vec3(0.52, 0.46, 0.36), vec3(0.28, 0.32, 0.24), vec3(0.50, 0.22, 0.18)),
	                 pick(k2, vec3(0.20, 0.24, 0.34), vec3(0.62, 0.60, 0.55), vec3(0.38, 0.28, 0.20), vec3(0.24, 0.24, 0.24)), step(0.5, h1(vr + 15.0)));
	vec3 pants = pick(k3, vec3(0.20, 0.23, 0.32), vec3(0.28, 0.27, 0.24), vec3(0.16, 0.16, 0.17), vec3(0.36, 0.32, 0.24));
	vec3 skin = pick(k4, vec3(0.40, 0.41, 0.33), vec3(0.36, 0.37, 0.32), vec3(0.33, 0.29, 0.24), vec3(0.44, 0.42, 0.37));
	vec3 hair = pick(floor(h1(vr + 16.0) * 4.0), vec3(0.08, 0.07, 0.06), vec3(0.26, 0.18, 0.11), vec3(0.42, 0.40, 0.37), skin * 0.9);
	float rg = floor(region);
	vec3 col = rg < 0.5 ? skin : rg < 1.5 ? shirt : rg < 2.5 ? pants : rg < 3.5 ? vec3(0.12, 0.10, 0.09) : rg < 4.5 ? hair : vec3(0.05, 0.02, 0.02);
	float off = fract(variant * 7.13) * 40.0;
	float n1 = noise3(mpos * 7.0 + off), n2 = noise3(mpos * 14.0 + off * 1.7);
	// Risse in der Kleidung zeigen Haut, Schmutz von unten, Blut an Mund, Brust und Händen
	if (rg > 0.5 && rg < 2.5 && n1 * 0.7 + n2 * 0.3 > 0.74) col = skin * 0.8;
	float dirt = smoothstep(0.6, 0.0, mpos.y) * 0.45 + n2 * 0.18;
	col *= 1.0 - dirt * 0.6;
	float blood = smoothstep(0.62, 0.8, noise3(mpos * 5.0 + off * 2.3)) * (rg < 2.5 ? 1.0 : 0.3);
	blood = max(blood, rg < 0.5 && mpos.y > 1.55 && mpos.y < 1.64 && mpos.z > 0.06 ? 0.7 : 0.0);
	col = mix(col, vec3(0.22, 0.03, 0.02), blood * 0.85);
	// Haut fahl mit dunklen Adern
	if (rg < 0.5) col *= 0.85 + 0.15 * smoothstep(0.3, 0.7, n2);
	ALBEDO = col;
	ROUGHNESS = rg < 0.5 ? 0.6 + blood * -0.3 : 0.9;
	SPECULAR = 0.3;
}
