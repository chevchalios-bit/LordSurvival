// Waffe und Arme in der Hand (Waffen-Plan W1, Waffen-Rolle).
// Eigenes Sichtfeld (vm_fov, senkrecht), damit die Waffe bei breitem Spielsichtfeld nicht verzerrt,
// und zusammengedrückte Tiefe, damit sie nie in Wände ragt. Beleuchtung rechnet mit der echten Lage.
// Hinweis: Weil POSITION überschrieben wird, stimmen Bewegungsvektoren für TAA nur näherungsweise.
shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

uniform vec4 albedo : source_color = vec4(1.0);
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap_anisotropic, hint_default_white;
uniform sampler2D normal_tex : hint_normal, filter_linear_mipmap_anisotropic;
uniform bool use_normal = false;
uniform sampler2D rough_tex : filter_linear_mipmap, hint_default_white;
uniform float roughness : hint_range(0.0, 1.0) = 0.6;
uniform float metallic : hint_range(0.0, 1.0) = 0.0;
uniform float vm_fov = 55.0;
uniform float depth_scale = 0.06;

void vertex() {
	vec4 vp = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	mat4 p = PROJECTION_MATRIX;
	float f = 1.0 / tan(radians(vm_fov) * 0.5);
	// Vorzeichen behalten: Godot spiegelt Y je nach Grafikschnittstelle schon in der Projektion
	p[0][0] *= f / abs(p[1][1]);
	p[1][1] = f * sign(p[1][1]);
	POSITION = p * vp;
	// umgekehrte Tiefe (nah = 1): Abstand zur Nahebene stark verkleinern
	POSITION.z = mix(POSITION.w, POSITION.z, depth_scale);
}

void fragment() {
	vec4 a = texture(albedo_tex, UV) * albedo;
	ALBEDO = a.rgb;
	ROUGHNESS = roughness * texture(rough_tex, UV).g;
	METALLIC = metallic;
	if (use_normal) { NORMAL_MAP = texture(normal_tex, UV).rgb; }
}
