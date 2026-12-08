// Zombies aus Modellen mit Vertex-Animations-Textur (VAT), gebündelt je Variante und Detailstufe (Kapitel 10e).
// INSTANCE_CUSTOM: r = Clip-Index, g = Zeit im Clip (s), b = Farbabweichung 0..1, a = Gore-Zustand (VfxSystem.PackedFor, vfx_gore.gdshaderinc).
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
#include "res://shaders/vfx_gore.gdshaderinc"

vec3 oct_dec(vec2 e) {
	e = e * 2.0 - 1.0;
	vec3 n = vec3(e.x, 1.0 - abs(e.x) - abs(e.y), e.y);
	if (n.y < 0.0) n.xz = (1.0 - abs(n.zx)) * vec2(n.x >= 0.0 ? 1.0 : -1.0, n.z >= 0.0 ? 1.0 : -1.0);
	return normalize(n);
}

void vertex() {
	int ci = clamp(int(INSTANCE_CUSTOM.r + 0.5), 0, 31);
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
	vtint = INSTANCE_CUSTOM.b;
	GORE_VERTEX
}

void fragment() {
	vec4 a = texture(albedo_tex, UV);
	if (a.a < alpha_cut) discard;
	// leichte Abweichung je Figur (Schmutz, Blässe), damit gleiche Varianten nicht identisch wirken
	vec3 col = a.rgb * mix(vec3(0.82, 0.80, 0.76), vec3(1.05, 1.02, 0.98), vtint);
	ALBEDO = col;
	NORMAL_MAP = texture(normal_tex, UV).rgb;
	ROUGHNESS = texture(rough_tex, UV).r;
	SPECULAR = 0.35;
	GORE_FRAGMENT
}
