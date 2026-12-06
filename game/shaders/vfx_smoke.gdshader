// VFX-Rolle, Stufe V4 (Master v18 10f, Board M2-29): Rauchschwaden (Schornstein, später Brände) für GPUParticles3D.
// Billboard-Fläche je Partikel, Form aus Rauschen (keine Textur), beleuchtet (Sonne/Himmel färben den Rauch wie im Spiel),
// weich ausgeblendet an Geometrie (proximity fade), damit am Schornsteinkopf keine harte Schnittkante entsteht.
shader_type spatial;
render_mode blend_mix, depth_draw_never, cull_disabled, diffuse_lambert_wrap, specular_disabled, shadows_disabled;

uniform vec3 smoke_color : source_color = vec3(0.6, 0.62, 0.66);   // Holzrauch grau-bläulich (Bild-QS P2)
uniform float density = 1.0;
instance uniform float base_y = -10000.0;   // Weltshöhe des Schornsteinkopfs: darunter kein Rauch (Bild-QS: Rauch lag vor dem Mauerwerk)
uniform float fade_dist = 0.35;
uniform sampler2D depth_tex : hint_depth_texture, filter_linear_mipmap;

varying float v_seed;
varying float v_age;

float s_hash(vec2 p) { p = fract(p * vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x * p.y); }
float s_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(s_hash(i), s_hash(i + vec2(1, 0)), f.x), mix(s_hash(i + vec2(0, 1)), s_hash(i + vec2(1, 1)), f.x), f.y);
}
float s_fbm(vec2 p) { return s_noise(p) * 0.5 + s_noise(p * 2.03 + 1.7) * 0.3 + s_noise(p * 4.1 + 5.3) * 0.2; }

void vertex() {
	// Billboard wie StandardMaterial3D (Partikel), Drehung aus CUSTOM.x, Größe aus der Partikelmatrix
	mat4 mw = mat4(normalize(INV_VIEW_MATRIX[0]), normalize(INV_VIEW_MATRIX[1]), normalize(INV_VIEW_MATRIX[2]), MODEL_MATRIX[3]);
	float a = INSTANCE_CUSTOM.x;
	mw = mw * mat4(vec4(cos(a), -sin(a), 0.0, 0.0), vec4(sin(a), cos(a), 0.0, 0.0), vec4(0.0, 0.0, 1.0, 0.0), vec4(0.0, 0.0, 0.0, 1.0));
	MODELVIEW_MATRIX = VIEW_MATRIX * mw;
	MODELVIEW_MATRIX = MODELVIEW_MATRIX * mat4(vec4(length(MODEL_MATRIX[0].xyz), 0.0, 0.0, 0.0), vec4(0.0, length(MODEL_MATRIX[1].xyz), 0.0, 0.0), vec4(0.0, 0.0, length(MODEL_MATRIX[2].xyz), 0.0), vec4(0.0, 0.0, 0.0, 1.0));
	MODELVIEW_NORMAL_MATRIX = mat3(MODELVIEW_MATRIX);
	v_seed = fract(float(INSTANCE_ID) * 0.6180339);
	v_age = INSTANCE_CUSTOM.y;   // 0 → 1 über die Lebenszeit
}

void fragment() {
	vec2 q = UV - 0.5;
	float r = length(q) * 2.0;
	vec2 p = q * mix(2.2, 1.4, v_age) + vec2(v_seed * 13.0, v_seed * 7.0) + vec2(0.0, -TIME * 0.06);
	float n = s_fbm(p * 2.0);
	float puff = 1.0 - smoothstep(0.2, 0.85, r + (n - 0.5) * 1.1);
	puff *= smoothstep(0.32, 0.62, n + 0.2 * (1.0 - v_age));   // Ballen mit Lücken statt Nebelfleck
	// weich an Geometrie (Schornsteinkopf, Dach)
	float zd = texture(depth_tex, SCREEN_UV).r;
	vec4 wp = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, zd, 1.0);
	float sceneZ = -wp.z / wp.w;
	float soft = clamp((sceneZ + VERTEX.z) / fade_dist, 0.0, 1.0);
	// frisch dunkler und dichter (unverbranntes Holz), später heller und dünner
	ALBEDO = smoke_color * mix(0.62, 1.05, v_age) * COLOR.rgb;
	float wy = (INV_VIEW_MATRIX * vec4(VERTEX, 1.0)).y;
	float above = smoothstep(base_y - 0.02, base_y + 0.1, wy);
	ALPHA = clamp(puff * COLOR.a * density * soft * above, 0.0, 1.0);
	// Rauch ist innen beleuchtet und streut: Rückseite leicht mitbelichtet
	BACKLIGHT = vec3(0.35);
}
