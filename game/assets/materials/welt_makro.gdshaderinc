// Weltmakro (Master v19 Kap. 13d, Lauf 18.12.): grosse, unregelmaessige Variation in WELTkoordinaten, damit sich eine Wand aus 1-m-Bloecken
// aus 5 bis 20 m nicht als Raster liest. Zwei Oktaven (ca. 6 m und 2,5 m Periode), je Wandebene versetzt. Nur 8 Hashes, keine Textur, keine Belegung.
float wmk_h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float wmk_n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
	return mix(mix(wmk_h(i), wmk_h(i + vec2(1.0, 0.0)), f.x), mix(wmk_h(i + vec2(0.0, 1.0)), wmk_h(i + vec2(1.0, 1.0)), f.x), f.y); }
// 0..1, Mittel 0,5. u = Meter laengs der Wand (Welt), y = Welthoehe, ebene = Wandebene (parallele Waende verschieden)
float wmk_mak(float u, float y, float ebene) {
	vec2 o = vec2(wmk_h(vec2(ebene, 1.3)), wmk_h(vec2(ebene, 4.1))) * 61.0;
	float a = wmk_n(vec2(u / 6.0, y / 4.5) + o);
	float b = wmk_n(vec2(u / 2.5, y / 2.2) + o.yx + 17.0);
	return 0.62 * a + 0.38 * b;
}
// Helligkeitsfaktor etwa 0,87 bis 1,13
float wmk_ton(float u, float y, float ebene) { return 1.0 + (wmk_mak(u, y, ebene) - 0.5) * 0.26; }
