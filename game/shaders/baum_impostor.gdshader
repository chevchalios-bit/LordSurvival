// Baum-Impostor (Stufe 5 Endgrafik, Kapitel 04a/13d): ein Rechteck je Baum, dreht sich um die Hochachse zur Kamera und
// zeigt die passende von 8 gebackenen Ansichten (tools/baeume/impostor_atlas.py), zwischen zwei Ansichten überblendet.
// Albedo + Baumraum-Normale → echte Beleuchtung wie beim vollen Baum. INSTANCE_CUSTOM.r = Zeile (Baumform).
shader_type spatial;
render_mode diffuse_burley, cull_disabled;

uniform sampler2D albedo_atlas : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D normal_atlas : hint_normal, filter_linear_mipmap, repeat_disable;
uniform float ansichten = 8.0;
uniform float zeilen = 8.0;
uniform vec2 masse[16];            // Bildbreite/-höhe je Zeile in Modellmetern
uniform float alpha_schwelle = 0.5;

varying vec2 uv0;
varying vec2 uv1;
varying float mischung;
varying vec3 var_col;

void vertex() {
	float zeile = INSTANCE_CUSTOM.r;
	vec2 m = masse[int(zeile + 0.5)];
	vec3 cam = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	vec2 d = cam.xz;
	d = length(d) > 1e-3 ? normalize(d) : vec2(0.0, 1.0);
	float f = mod(atan(d.x, d.y) / TAU * ansichten + ansichten, ansichten);
	float f0 = floor(f);
	mischung = f - f0;
	float f1 = mod(f0 + 1.0, ansichten);
	vec3 rechts = vec3(d.y, 0.0, -d.x);
	vec2 q = vec2(VERTEX.x + 0.5, 1.0 - VERTEX.y);
	VERTEX = rechts * (VERTEX.x * m.x) + vec3(0.0, VERTEX.y * m.y, 0.0);
	NORMAL = vec3(d.x, 0.0, d.y);
	uv0 = vec2((f0 + q.x) / ansichten, (zeile + q.y) / zeilen);
	uv1 = vec2((f1 + q.x) / ansichten, (zeile + q.y) / zeilen);
	var_col = COLOR.rgb;
}

void fragment() {
	vec4 a0 = texture(albedo_atlas, uv0), a1 = texture(albedo_atlas, uv1);
	vec4 a = mix(a0, a1, mischung);
	vec3 n = mix(texture(normal_atlas, uv0).rgb, texture(normal_atlas, uv1).rgb, mischung) * 2.0 - 1.0;
	ALBEDO = a.rgb * var_col * 0.79;   // an volle Birke angeglichen (R2 130 m: 13 % heller → 0,9; Folge 15.12. 128/152 m: noch 14 % heller, davon ~5 % Nebelstrecke → 0,79)
	ALPHA = a.a;
	ALPHA_SCISSOR_THRESHOLD = alpha_schwelle;
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz);
	ROUGHNESS = 0.85;
	SPECULAR = 0.2;   // wie Laub der vollen Birke
	AO = 0.7;
	BACKLIGHT = a.rgb * vec3(0.4, 0.5, 0.22);
}
