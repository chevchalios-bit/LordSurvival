// Baum-Impostor (Stufe 5 Endgrafik, Kapitel 04a/13d): ein Rechteck je Baum, dreht sich um die Hochachse zur Kamera und
// zeigt die passende von 8 gebackenen Ansichten je Höhenring (tools/baeume/impostor_atlas.py), zwischen Ansichten und Ringen überblendet.
// 17.12.: 3 Höhenringe (0/25/50°) und zur Kamera gekipptes Rechteck, damit der Wald vom Hügel nicht flach aussieht (Lord: „wie GTA VI“).
// Albedo + Baumraum-Normale → echte Beleuchtung wie beim vollen Baum. INSTANCE_CUSTOM.r = Zeile (Baumform).
shader_type spatial;
render_mode diffuse_burley, cull_disabled;

uniform sampler2D albedo_atlas : source_color, filter_linear_mipmap, repeat_disable;
uniform sampler2D normal_atlas : hint_normal, filter_linear_mipmap, repeat_disable;
uniform float ansichten = 8.0;
uniform float zeilen = 8.0;       // Baumformen im Atlas
uniform float ringe = 1.0;        // Höhenringe je Form (Zeile im Atlas = Form × ringe + Ring)
uniform float ring_grad = 25.0;   // Abstand der Ringe in Grad (0°, 25°, 50° von oben)
uniform float rahmen = 1.0;
uniform bool nur_waagerecht = false;   // LS_AUS=impostorringe: alter Stand (nur Ring 0, Rechteck senkrecht)       // Bildrahmen = rahmen × masse, um die halbe Baumhöhe
uniform vec2 masse[16];            // Baumbreite/-höhe je Form in Modellmetern
uniform float alpha_schwelle = 0.5;

varying vec4 uvA;   // Ring r0: Ansicht f0 (xy), f1 (zw)
varying vec4 uvB;   // Ring r1
varying vec2 mischung;   // x = zwischen Ansichten, y = zwischen Ringen
varying vec3 var_col;

void vertex() {
	float zeile = INSTANCE_CUSTOM.r;
	vec2 m = masse[int(zeile + 0.5)];
	vec3 mitte = vec3(0.0, m.y * 0.5, 0.0);
	vec3 cam = (inverse(MODEL_MATRIX) * vec4(CAMERA_POSITION_WORLD, 1.0)).xyz;
	vec3 v = cam - mitte;
	vec2 d = length(v.xz) > 1e-3 ? normalize(v.xz) : vec2(0.0, 1.0);
	float f = mod(atan(d.x, d.y) / TAU * ansichten + ansichten, ansichten);
	float f0 = floor(f);
	float f1 = mod(f0 + 1.0, ansichten);
	// Höhenwinkel der Kamera über dem Baum (unten nie negativ): Ring wählen und überblenden
	float el = degrees(atan(max(v.y, 0.0), max(length(v.xz), 1e-3)));
	float rf = nur_waagerecht ? 0.0 : clamp(el / ring_grad, 0.0, ringe - 1.0);
	float r0 = floor(rf), r1 = min(r0 + 1.0, ringe - 1.0);
	mischung = vec2(f - f0, rf - r0);
	// Rechteck steht senkrecht zur Blickrichtung (um die Baummitte gekippt), Breite/Höhe = rahmen × masse
	vec3 vn = nur_waagerecht ? vec3(d.x, 0.0, d.y) : normalize(v);
	vec3 rechts = vec3(d.y, 0.0, -d.x);
	vec3 oben = normalize(cross(vn, rechts));
	vec2 q = vec2(VERTEX.x + 0.5, 1.0 - VERTEX.y);
	VERTEX = mitte + rechts * (VERTEX.x * m.x * rahmen) + oben * ((VERTEX.y - 0.5) * m.y * rahmen);
	NORMAL = vn;
	float z0 = zeile * ringe + r0, z1 = zeile * ringe + r1, zz = zeilen * ringe;
	uvA = vec4((f0 + q.x) / ansichten, (z0 + q.y) / zz, (f1 + q.x) / ansichten, (z0 + q.y) / zz);
	uvB = vec4((f0 + q.x) / ansichten, (z1 + q.y) / zz, (f1 + q.x) / ansichten, (z1 + q.y) / zz);
	var_col = COLOR.rgb;
}

void fragment() {
	vec4 a = mix(mix(texture(albedo_atlas, uvA.xy), texture(albedo_atlas, uvA.zw), mischung.x),
	             mix(texture(albedo_atlas, uvB.xy), texture(albedo_atlas, uvB.zw), mischung.x), mischung.y);
	vec3 n = mix(mix(texture(normal_atlas, uvA.xy).rgb, texture(normal_atlas, uvA.zw).rgb, mischung.x),
	             mix(texture(normal_atlas, uvB.xy).rgb, texture(normal_atlas, uvB.zw).rgb, mischung.x), mischung.y) * 2.0 - 1.0;
	ALBEDO = a.rgb * var_col * 0.79;   // an volle Birke angeglichen (R2 130 m: 13 % heller → 0,9; Folge 15.12. 128/152 m: noch 14 % heller, davon ~5 % Nebelstrecke → 0,79)
	ALPHA = a.a;
	ALPHA_SCISSOR_THRESHOLD = alpha_schwelle;
	NORMAL = normalize((VIEW_MATRIX * MODEL_MATRIX * vec4(n, 0.0)).xyz);
	ROUGHNESS = 0.85;
	SPECULAR = 0.2;   // wie Laub der vollen Birke
	AO = 0.7;
	BACKLIGHT = a.rgb * vec3(0.4, 0.5, 0.22);
}
