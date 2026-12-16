// Klinker-Wandsets: Steinauswahl nach WELTPOSITION (Koordinator 16.12., Lord 21:21 "Muster laufen nahtlos ueber Nachbarn").
// Die GLB liefert je Stein UV2 = (k + 2, Lage); UV bleibt wie im GLB (Atlaszelle des Standardsteins). Der Shader bildet aus Weltposition des Steinanfangs
// einen Hash und waehlt damit die Atlaszelle (Dunkelstein-Anteil dark_share). Grenzsteine: beide Haelften teilen denselben Weltpunkt -> gleicher Stein.
// Kachelflaechen (Moertel, Schnitt, Krone) haben UV2.y = -1 und bleiben unveraendert. PBR wie glTF (Albedo, Normal OpenGL, ORM).
shader_type spatial;
uniform sampler2D alb : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D nrm : hint_normal, filter_linear_mipmap_anisotropic, repeat_disable;
uniform sampler2D orm : filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec2 atlas_px = vec2(2048.0, 800.0);
uniform vec2 cell_px = vec2(264.0, 88.0);
uniform int per_row = 7;
uniform int n_norm = 28;
uniform int n_dark = 10;
uniform float dark_share = 0.07;
uniform int tile_nv = 1;
uniform float tile_y0 = 0.0;
uniform float tile_px = 272.0;
uniform int tile_per_row = 7;
varying flat vec3 skey;
varying flat float ist_stein;
varying flat float ist_kachel;
varying vec3 wpos;
varying vec3 wnrm;
varying flat float tile_c0_f;
uniform float detail_stark = 1.0;
uniform float fleck_stark = 0.7;
uniform float streif_stark = 0.30;

float h31(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float vn(vec3 p) {
	vec3 i = floor(p); vec3 f = fract(p); f = f * f * (3.0 - 2.0 * f);
	float a = h31(i), b = h31(i + vec3(1,0,0)), c = h31(i + vec3(0,1,0)), d = h31(i + vec3(1,1,0));
	float e = h31(i + vec3(0,0,1)), g = h31(i + vec3(1,0,1)), h = h31(i + vec3(0,1,1)), k = h31(i + vec3(1,1,1));
	return mix(mix(mix(a, b, f.x), mix(c, d, f.x), f.y), mix(mix(e, g, f.x), mix(h, k, f.x), f.y), f.z);
}

void vertex() {
	wpos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	wnrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
	ist_stein = UV2.y > -0.5 ? 1.0 : 0.0;
	ist_kachel = UV2.y < -1.5 ? 1.0 : 0.0;
	{
		vec2 pp = UV * atlas_px;
		int cc = int(floor((pp.y - tile_y0) / tile_px)) * tile_per_row + int(floor(pp.x / tile_px));
		tile_c0_f = float((cc / max(tile_nv, 1)) * max(tile_nv, 1));
	}
	float k = UV2.x - 2.0;
	float lage = UV2.y;
	float off = mod(lage, 2.0) > 0.5 ? 0.125 : 0.0;
	vec3 loc = vec3(-0.75 + off + 0.25 * k, (lage + 0.5) / 12.0, 0.0);
	skey = ist_kachel > 0.5 ? MODEL_MATRIX[3].xyz : (MODEL_MATRIX * vec4(loc, 1.0)).xyz;
}

void fragment() {
	float dbg_v = -1.0;
	vec2 uv = UV;
	if (ist_stein > 0.5) {
		vec2 p = UV * atlas_px;
		vec2 q = p - floor(p / cell_px) * cell_px;
		vec3 key = mod(round(skey * 20.0), vec3(1024.0));
		float h = h31(key + vec3(7.0, 13.0, 3.0));
		float h2 = h31(key + vec3(31.0, 5.0, 17.0));
		int idx;
		if (h < dark_share && n_dark > 0) {
			idx = n_norm + min(int(h2 * float(n_dark)), n_dark - 1);
		} else {
			idx = min(int(h2 * float(n_norm)), n_norm - 1);
		}
		vec2 nc = vec2(float(idx % per_row), float(idx / per_row)) * cell_px;
		uv = (nc + q) / atlas_px;
	}
	if (ist_kachel > 0.5 && tile_nv > 1) {
		// Betonkacheln: Variante je Block nach Weltposition; Variantenraender = Grundkachel -> nahtlos an jeder Blockgrenze
		vec2 p = UV * atlas_px;
		float col = floor(p.x / tile_px);
		float row = floor((p.y - tile_y0) / tile_px);
		int c = int(row) * tile_per_row + int(col);
		int c0 = (c / tile_nv) * tile_nv;
		vec3 key = mod(round(skey * 20.0), vec3(1024.0));
		int v = min(int(h31(key + vec3(11.0, 23.0, 5.0)) * float(tile_nv)), tile_nv - 1);
		int c2 = c0 + v;
		dbg_v = float(v);
		vec2 org2 = vec2(float(c2 % tile_per_row), float(c2 / tile_per_row)) * tile_px + vec2(0.0, tile_y0);
		uv = (org2 + (p - vec2(col, row) * tile_px - vec2(0.0, tile_y0))) / atlas_px;
	}
	vec2 dx = dFdx(UV);
	vec2 dy = dFdy(UV);
	vec3 col_ = textureGrad(alb, uv, dx, dy).rgb;
	if (ist_kachel > 0.5 && tile_nv > 1) {
		// Anti-Kachel: zweite Probe der Grundkachel in Weltkoordinaten (anderer Massstab, gedreht) -> grosse Hell-/Dunkelstruktur ohne Blockraster
		vec3 an = abs(wnrm);
		vec2 w = an.z > 0.5 ? wpos.xy : (an.x > 0.5 ? wpos.zy : wpos.xz);
		float cs = cos(0.52), sn = sin(0.52);
		w = vec2(w.x * cs - w.y * sn, w.x * sn + w.y * cs) * 0.43;
		int c0 = int(tile_c0_f);
		vec2 org0 = vec2(float(c0 % tile_per_row), float(c0 / tile_per_row)) * tile_px + vec2(0.0, tile_y0) + vec2(8.0);
		vec2 uvd = (org0 + fract(w) * 256.0) / atlas_px;
		vec3 dt = textureGrad(alb, uvd, dFdx(w) * 256.0 / atlas_px, dFdy(w) * 256.0 / atlas_px).rgb;
		float l = dot(dt, vec3(0.333)) / 0.55;
		col_ *= mix(1.0, clamp(l, 0.72, 1.35), detail_stark);
	}
	if (ist_kachel > 0.5) {
		// Fleckenmuster und Laufspuren in WELTkoordinaten: laufen ohne Kante ueber alle Bloecke (Koordinator 16.12.)
		float n = vn(wpos * 0.8) * 0.6 + vn(wpos * 2.7 + 7.0) * 0.4;
		float st = vn(vec3(wpos.x * 6.0 + wpos.z * 6.0, wpos.y * 0.25, 3.0));
		col_ *= 1.0 + (n - 0.5) * fleck_stark + (st - 0.5) * streif_stark;
	}

	ALBEDO = col_;
	NORMAL_MAP = textureGrad(nrm, uv, dx, dy).xyz;
	vec3 o = textureGrad(orm, uv, dx, dy).rgb;
	AO = o.r;
	ROUGHNESS = o.g;
	METALLIC = o.b;
}
