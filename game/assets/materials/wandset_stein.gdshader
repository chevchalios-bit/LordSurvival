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
varying flat vec3 skey;
varying flat float ist_stein;

float h31(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

void vertex() {
	ist_stein = UV2.y > -0.5 ? 1.0 : 0.0;
	float k = UV2.x - 2.0;
	float lage = UV2.y;
	float off = mod(lage, 2.0) > 0.5 ? 0.125 : 0.0;
	vec3 loc = vec3(-0.75 + off + 0.25 * k, (lage + 0.5) / 12.0, 0.0);
	skey = (MODEL_MATRIX * vec4(loc, 1.0)).xyz;
}

void fragment() {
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
	vec2 dx = dFdx(UV);
	vec2 dy = dFdy(UV);
	ALBEDO = textureGrad(alb, uv, dx, dy).rgb;
	NORMAL_MAP = textureGrad(nrm, uv, dx, dy).xyz;
	vec3 o = textureGrad(orm, uv, dx, dy).rgb;
	AO = o.r;
	ROUGHNESS = o.g;
	METALLIC = o.b;
}
