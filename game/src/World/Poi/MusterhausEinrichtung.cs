using System;
using Godot;
using LordSurvival.Core;
using static LordSurvival.World.PoiBlocks;

namespace LordSurvival.World;

/// <summary>
/// Inneneinrichtung des Musterhauses (Inneneinrichter-Thread 9.12., Lord: „Kann denn niemand beim Musterhaus helfen, ein Inneneinrichter …“).
/// Ersetzt die Einrichtung aus Musterhaus.Einrichtung (Kamin/Ruß bleibt dort, weil er zum Bau gehört). Alles mit echten Modellen:
/// Möbel aus game/assets/moebel_muster/ ("m:"), Kleinkram gezielt je Raum aus dem Deko-Satz PR #63 ("dm:<teil>"), damit jede Art
/// in jedem Raum eine andere Variante zeigt (Lord 9.12. 06:00 S-Vielfalt). Fehlt ein Modell, entfällt das Teil (keine Platzhalterkästen),
/// Kinderbett seit 9.12. als Modell (Ober-QS-Endfreigabe R2).
///
/// Leitbild „fluchtartig verlassen“ (GEGEN_STERIL S18, 7 Days, Zielbild 04): Der Tisch ist für drei gedeckt, ein Stuhl liegt um, im Flur
/// stehen Kartons halb gepackt, Bretter zum Vernageln lehnen an der Treppe, Bücher sind aus dem Regal gefallen, Bilder hängen schief
/// oder liegen am Boden, auf dem Couchtisch liegt das aufgeschlagene Buch neben der halb leeren Flasche.
///
/// Koordinaten örtlich (wie Musterhaus): x 0–8, z 0–10, vorn (Haustür) z = 10. Innenflächen x 0,625/8,375, z 0,625/10,375,
/// Innenwände x 4 (4,375/4,625) und z 5 (5,375/5,625). Wandmöbel Rückseite 2 cm vor der Wand (S-Stellung ≤ 5 cm).
/// </summary>
internal static class MusterhausEinrichtung
{
    const float Wand = 0.02f;   // Abstand Rückseite–Wand

    public static void Einrichten(Building b, Plan p, Rng r)
    {
        float X0 = p.X0, Z0 = p.Z0, fl = p.Yg, fu = p.Yg + Musterhaus.Geschoss;   // OG-Boden = Oberkante der 1-Block-Decke (S13)
        const float HE = 3.0f, HO = 3.0f;   // lichte Höhe EG / OG (S13: beide 3 Blöcke)
        var N = new Vector2(0, -1); var S = new Vector2(0, 1); var Wd = new Vector2(-1, 0); var E = new Vector2(1, 0);
        Vector2 Dir(float x, float z) => new Vector2(x, z).Normalized();
        Rect2 R(float x0, float z0, float x1, float z1) => new(X0 + x0, Z0 + z0, x1 - x0, z1 - z0);

        // Möbelmodell; kipp = (um x, um z) in Grad für umgestürzte Teile
        void M(string file, float x, float y, float z, Vector2 front, float kx = 0, float kz = 0)
        {
            if (!ResourceLoader.Exists($"res://assets/moebel_muster/{file}.glb")) return;
            string k = kx == 0 && kz == 0 ? "" : FormattableString.Invariant($":{kx:0.#}:{kz:0.#}");
            p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), front, "m:" + file + k));
        }
        // Deko-Teil (PR #63) mit fester Blickrichtung
        void D(string id, float x, float y, float z, Vector2 front) => p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), front, "dm:" + id));
        // Bild an der Wand: Mitte auf Höhe hm über dem Boden, h = Bildhöhe (Ursprung unten Mitte), 1,5 cm vor der Wand
        void Bild(string id, float x, float boden, float hm, float h, float z, Vector2 front) => D(id, x + front.X * 0.015f, boden + hm - h / 2, z + front.Y * 0.015f, front);
        // Ersatzteile aus PoiFurniture (nur wo noch kein Modell geliefert ist)
        void Furn(string name, Rect2 rr, float h, Vector2 back, float floor, string label = null)
        {
            var fake = back.X < 0 ? new Rect2(rr.Position.X - 0.01f, rr.Position.Y - 9, 30, 30) : back.X > 0 ? new Rect2(rr.End.X + 0.01f - 30, rr.Position.Y - 9, 30, 30)
                     : back.Y < 0 ? new Rect2(rr.Position.X - 9, rr.Position.Y - 0.01f, 30, 30) : new Rect2(rr.Position.X - 9, rr.End.Y + 0.01f - 30, 30, 30);
            foreach (var (c, sz, m) in PoiFurniture.Parts(new Furniture(rr, h, name), fake, floor, true)) p.Props.Add((c, sz, label ?? name, m));
        }
        void Raumspiegel(float x, float y, float z, float sx, float sy, float sz)
            => p.Deko.Add((new Vector3(X0 + x, y, Z0 + z), S, FormattableString.Invariant($"raumspiegel:{sx:0.###}:{sy:0.###}:{sz:0.###}")));

        // ============================================================ EG Wohnzimmer (hinten, x 0,625–8,375, z 0,625–5,375)
        // Blockraster (Lord 9.12. 13:30, MOEBEL_RASTER.md): jedes Möbel belegt ganze Zellen wie im 7-Days-Vorbild, Drehung in 90°-Schritten,
        // Wandmöbel mit der Rückseite 2 cm vor der Wandfläche (Zellen zählen ab der Wandfläche), quer zur Wand Mitte auf Zellmitte/-grenze.
        // Kamin am Giebel (x 3,6–5,4), Sofa 3×1 frei vor dem Kamin (S13: zwischen den Türen x 2 und x 5 nur 2 Zellen Wand; sofa_holz ist laut
        // Ober-QS nur Truhenbank) = Raumteiler: Zellen x 3–5, z 3, Blick zum Kamin, dahinter 1,37 m Gang Tür x 2 → Tür x 5 → Gartentür x 7, Couchtisch 1×1 davor, Sessel 1×1 +
        // Beistelltisch 1×1 an der Ostwand, Sekretär 2×1 + Stuhl 1×1 an der Westwand, Konsole 1×1 in der Ostecke, Stehlampe 1×1 Westecke.
        // Laufweg Wohnzimmertür (x 5, S13) → Gartentür (x 7 hinten, §12): Zellspalten x 6–7 vor der Tür frei (Sofa endet bei x 5,77, Sessel z 3, Konsole z 1 Ostwand).
        M("sofa_stoff", 4.5f, fl, 3.5f, N);                                           // 3×1, Zellen x 3–5, z 3, Raumteiler (Begründung oben)
        M("couchtisch_1", 4.5f, fl, 2.5f, N);                                          // 1×1, Zelle (4, 2), ≥ 1 m zur Brennzelle
        D("teppich_gross_v01", 4.5f, fl, 2.6f, E);                                     // 3 × 2 m unter der Sitzgruppe (quer)
        M("sessel_alt", 8.375f - Wand - 0.338f, fl, 3.5f, Wd);                          // 1×1 Ostwand, Zelle z 3
        M("beistelltisch", 8.375f - Wand - 0.227f, fl, 4.5f, Wd);                      // 1×1 Ostwand, Zelle z 4
        M("tisch_2", 8.375f - Wand - 0.207f, fl, 1.5f, Wd);                            // 1×1 Konsole Ostecke, Zelle z 1 (Fenster z 2–3 frei)
        M("stehlampe_holz", 2.5f, fl, 0.625f + Wand + 0.287f, S);                      // 1×1 am Giebel, Zelle x 2 (Rückfenster x 1)
        M("schreibtisch_1", 0.625f + Wand + 0.457f, fl, 4.0f, E);                      // 2×1 Westwand, Zellen z 3–4 (Fenster z 2–3 frei)
        M("stuhl_holz_alt", 0.625f + 1.5f, fl, 3.5f, Wd);                              // 1×1 vor dem Sekretär (2. Zelle ab Wand), Blick zum Tisch
        // Kleinkram: aufgeschlagenes Buch, Tasse und halb leere Flasche auf dem Couchtisch, Bücher auf Konsole und am Boden
        D("buch_offen_v02", 4.3f, fl + 0.256f, 2.5f, Dir(0.2f, 1f));
        D("tasse", 4.78f, fl + 0.256f, 2.4f, Dir(-0.6f, 1f));
        D("wodkaflasche_stehend_v01", 4.85f, fl + 0.256f, 2.62f, S);
        D("buecherstapel_v03", 8.12f, fl + 0.755f, 4.45f, Dir(-1f, 0.3f));
        D("tasse", 8.2f, fl + 0.755f, 4.65f, Dir(-0.4f, 1f));
        M("fernseher_roehre", 8.375f - Wand - 0.249f, fl + 0.73f, 1.5f, Wd);          // Röhren-TV 1×1 auf der Konsole (S14 Wohnen)
        D("topfpflanze_geranie", 8.17f, fl, 2.15f + 0.0f, Wd);                          // neben der Konsole am Boden
        D("buch_offen_v01", 6.35f, fl, 1.6f, Dir(-0.5f, 1f));                         // heruntergefallen
        D("buch_liegend_v02", 6.45f, fl, 1.2f, Dir(1f, 0.7f));
        D("buch_liegend_v04", 1.9f, fl, 4.4f, Dir(-1f, -0.2f));
        D("buch_liegend_v01", 1.0f, fl + 0.94f, 3.6f, Dir(1f, 0.4f));                  // auf der Schreibplatte
        D("zeitung_offen", 2.3f, fl, 2.1f, Dir(0.5f, 1f));
        D("zeitungsstapel", 3.4f, fl, 5.05f, Dir(1f, 0.2f));
        D("dose_eingedrueckt", 6.6f, fl, 2.6f, E);
        D("bretter_angelehnt", 7.15f, fl, 5.375f - Wand - 0.18f, N);                    // zum Vernageln an die Innenwand gelehnt (Zelle x 7)
        D("karton", 7.85f, fl, 5.05f, Dir(1f, 0.25f));                                 // halb gepackt in der Ecke
        D("karton_platt", 7.3f, fl, 4.35f, Dir(1f, 0.6f));
        D("bierflasche_liegend", 2.9f, fl, 3.2f, Dir(1f, 0.6f));
        D("topfpflanze_verwildert", 1.5f, fl, 0.625f + Wand + 0.445f, S);              // unter dem Rückfenster (0,35 m < Brüstung 1 m)
        D("topfpflanze_trocken", 1.2f, fl, 5.05f, E);                                  // Ecke Westwand/Innenwand
        Bild("bilderrahmen_gross_v12", 4.0f, fl, 1.65f, 0.703f, 5.375f, N);             // Innenwand zwischen den Türen
        Bild("bilderrahmen_mittel_v13", 4.5f, fl, 1.75f, 0.454f, 0.625f, S);            // über dem Kaminsims
        Bild("bilderrahmen_klein_v14", 8.375f, fl, 1.45f, 0.271f, 3.3f, Wd);            // Bildergruppe über dem Sessel
        Bild("bilderrahmen_klein_v17", 8.375f, fl, 1.78f, 0.275f, 3.7f, Wd);
        Bild("bilderrahmen_mittel_v26", 5.75f, fl, 1.5f, 0.547f, 0.625f, S);            // rechts vom Kamin
        D("bilderrahmen_gefallen_v18", 2.6f, fl, 4.6f, Dir(0.3f, 1f));                 // heruntergefallen
        M("haengeleuchte", 4.5f, fl + HE, 2.8f, S);

        // ============================================================ EG Küche/Essen (vorn links, x 0,625–4,375, z 5,625–10,375)
        // Raster: Kühlschrank 1×1 (Zelle z 6), Zeile in 1-m-Modulen an der Westwand (Spüle z 7 unter dem Fenster, Schubladen z 8), Herd 1×1 (z 9),
        // Oberschrank 1×1 über z 8 (UK 1,45). Esstisch 2×1 quer vor dem Fenster (Zellen x 2–3, z 9), zwei Stühle 1×1 davor (z 8), einer umgestürzt.
        // Laufwege: Zeile–Stühle 1,05 m, Durchgang Flurtür (z 6–7) → Wohnzimmertür (x 2–3) über die Zellen z 6–7 frei.
        M("kuehlschrank_alt", 0.625f + Wand + 0.34f, fl, 6.5f, E);                     // 1×1×2 (Ober-QS R5b), Rückseite an der Westwand, Zelle z 6
        M("k_spuele", 0.625f + Wand + 0.298f, fl, 7.5f, E);                           // 1×1 unter dem Westfenster (z 7–8), Küche R5c
        M("k_schubladen", 0.625f + Wand + 0.298f, fl, 8.5f, E);                       // 1×1, Zelle z 8
        M("k_oberschrank", 0.625f + Wand + 0.19f, fl + 1.45f, 8.5f, E);              // 1×1 über den Schubladen, UK 1,45 / OK 2,15
        M("ofen_alt_1", 0.625f + Wand + 0.234f, fl, 9.5f, E);                          // 1×1, Zelle z 9
        M("esstisch", 3.0f, fl, 9.5f, S);                                              // 2×1 (1,60 × 0,90, Ober-QS R5b), Zellen x 2–3, z 9
        M("stuhl_holz_alt", 2.5f, fl, 8.5f, S);                                        // Zelle (2, 8)
        M("stuhl_holz_weiss", 3.5f, fl, 8.5f, S);                                      // Zelle (3, 8)
        M("stuhl_holz_weiss", 1.9f, fl + 0.2215f, 10.05f, Wd, 0, 90);                  // dritter Stuhl umgestürzt zwischen Herd und Tisch
        M("tellerregal", 4.375f - 0.01f - 0.0625f, fl + 1.45f, 9.5f, Wd);
        M("haengeleuchte", 3.0f, fl + HE, 9.5f, S);
        D("teppich_klein_v01", 3.0f, fl, 9.1f, E);
        // gedeckter Tisch (Tischplatte 0,75 m) für drei, Topf auf dem Herd, Gläser und Dosen auf der Zeile
        D("teller", 2.5f, fl + 0.75f, 9.3f, S);
        D("teller", 3.5f, fl + 0.75f, 9.3f, S);
        D("teller", 3.0f, fl + 0.75f, 9.7f, N);
        D("tasse", 2.75f, fl + 0.75f, 9.25f, Dir(1f, 0.3f));
        D("bierflasche_stehend_v02", 3.65f, fl + 0.75f, 9.75f, S);
        D("teller_zerbrochen", 2.2f, fl, 8.0f, Dir(0.7f, 1f));
        D("topf_emailliert", 0.86f, fl + 0.826f, 9.5f, E);
        D("einmachglas", 0.85f, fl + 0.85f, 8.2f, E);
        D("einmachglas", 0.9f, fl + 0.85f, 8.35f, E);
        D("dose_heil_v02", 0.88f, fl + 0.85f, 8.65f, E);
        D("dose_heil_v05", 0.95f, fl + 0.85f, 8.8f, E);
        D("flasche_gruen", 0.8f, fl + 0.85f, 8.92f, E);
        D("dose_platt", 1.7f, fl, 7.3f, E);
        D("muellsack_prall", 1.6f, fl, 5.95f, S);                                      // neben dem Kühlschrank
        D("eimer_holz", 1.1f, fl, 10.1f, S);
        Bild("bilderrahmen_mittel_v15", 4.375f, fl, 1.55f, 0.464f, 7.6f, Wd);
        Raumspiegel(2.5f, fl + HE / 2, 8.0f, 3.75f, HE, 4.75f);                         // Metall: Herd, Topf, Dosen (TA 4ecd3eb2)

        // ============================================================ EG Flur (vorn rechts, x 4,625–8,375, z 5,625–10,375), Treppe x 7–8, z 7–10
        // S13: U-Treppe x 6–7 / z 6–8 massiv, frei nur Spalte x 5 (Haustür → Küchentür z 6, Wohnzimmertür x 5) und Antritt x 6–7 / z 9.
        // Deshalb keine Möbel im Flur, nur Wandbilder, Läufer und flacher Kleinkram.
        Bild("bilderrahmen_gross_v16", 4.625f, fl, 1.75f, 0.857f, 7.6f, E);
        Bild("bilderrahmen_klein_v25", 4.81f, fl, 1.5f, 0.229f, 5.625f, S);            // neben der Wohnzimmertür (x 5)
        D("teppich_laeufer_v01", 5.5f, fl, 7.8f, S);
        D("bilderrahmen_gefallen_v27", 5.4f, fl, 6.5f, Dir(-0.4f, 1f));
        M("haengeleuchte", 5.5f, fl + HE, 7.5f, S);

        // ============================================================ OG (Grundriss POI-Designer 0bf87f00): Eltern hinten links, Kinder hinten rechts,
        // Querflur vorn links (z 5,625–7,375), Bad vorn links (z 7,625–10,375), Treppenflur vorn rechts. Nicht eingesetzt (Maßstab M-47, bis
        // Nachlieferung): regal_1/2/3, schrank_gross.

        // ---- Elternschlafzimmer (x 0,625–4,375, z 0,625–5,375), Tür z 5 bei x 2–3, Fenster West z 2–3, Giebel x 2–3
        // Doppelbett 2×2 mit dem Kopfteil an der Innenwand x 4 (Zellen ab Wand x 2,4–4,4, z 2–4), Nachttische 1×1 beidseits (z 1 und z 4),
        // Kommode 1×1 an der Westwand (z 3), Truhe 1×1 am Giebel (x 1). Gang vor dem Bettende 1,75 m, Tür frei.
        M("bett_doppel", 4.375f - Wand - 0.985f, fu, 3.0f, Wd);
        M("nachttisch_3s", 4.375f - Wand - 0.2f, fu, 1.5f, Wd);
        M("nachttisch_3s", 4.375f - Wand - 0.2f, fu, 4.5f, Wd);
        M("kommode_1", 0.625f + Wand + 0.226f, fu, 3.5f, E);
        M("haengeleuchte", 2.5f, fu + HO, 3.0f, S);
        D("teppich_gross_v02", 2.6f, fu, 3.0f, S);
        D("laterne", 4.12f, fu + 0.6f, 1.5f, Wd);
        D("buch_offen_v03", 4.1f, fu + 0.6f, 4.45f, Dir(-1f, 0.3f));
        D("wodkaflasche_stehend_v03", 4.22f, fu + 0.6f, 4.62f, Wd);
        D("buecherstapel", 0.87f, fu + 1.031f, 3.3f, E);
        D("topfpflanze_kaktus", 0.85f, fu + 1.031f, 3.8f, E);
        D("karton", 1.4f, fu, 4.6f, Dir(1f, -0.4f));                                   // halb gepackt
        D("zeitung_offen", 1.8f, fu, 2.2f, Dir(-1f, 0.5f));
        D("bilderrahmen_gefallen_v24", 1.6f, fu, 1.4f, Dir(0.5f, 1f));
        Bild("bilderrahmen_gross_v20", 4.375f, fu, 1.55f, 0.705f, 3.0f, Wd);             // über dem Bett
        Bild("bilderrahmen_mittel_v19", 0.625f, fu, 1.5f, 0.455f, 1.5f, E);

        // ---- Kinderzimmer (x 4,625–8,375, z 0,625–5,375), Tür z 5 bei x 5 (S13), Fenster Ost z 2–3, Giebel x 6–7
        // Einzelbett 1×2 an Innenwand und Giebel (Platzhalter, bett_einzel gesperrt), Spielzeugtruhe 1×1 am Giebel (x 7), Schreibtisch 2×1 an der
        // Ostwand (z 3–4) mit Hocker 1×1 davor, Bank 1×1 an der Ostwand (z 1). Laufweg Tür (x 6–7) → Bett über die Zellen x 5–6, z 4–3 frei.
        M("kinderbett", 4.625f + Wand + 0.49f, fu, 1.625f, E);                         // 1×2 (bunkBed), Längsseite an der Wand x 4, Zellen z 0–1
        M("kiste_holz_intakt", 7.5f, fu, 0.625f + Wand + 0.337f, S);
        M("schreibtisch_2", 8.375f - Wand - 0.349f, fu, 4.0f, Wd);
        M("hocker", 8.375f - 1.5f, fu, 3.5f, E);
        M("bank_holz", 8.375f - Wand - 0.144f, fu, 1.5f, Wd);
        M("haengeleuchte", 6.5f, fu + HO, 2.8f, S);
        D("teppich_klein_v02", 6.3f, fu, 2.6f, E);
        D("buecherstapel_v02", 8.15f, fu + 0.807f, 3.6f, Wd);
        D("buch_offen", 8.0f, fu + 0.807f, 4.3f, Dir(-1f, 0.2f));
        D("einmachglas", 8.2f, fu + 0.807f, 4.65f, Wd);
        D("buch_liegend", 5.9f, fu, 3.9f, Dir(0.6f, 1f));
        D("dose_heil_v04", 6.0f, fu, 1.5f, E);
        Bild("bilderrahmen_mittel_v01", 4.625f, fu, 1.5f, 0.554f, 3.5f, E);
        Bild("bilderrahmen_klein_v01", 8.375f, fu, 1.55f, 0.277f, 4.0f, Wd);

        // ---- Bad (x 0,625–4,375, z 7,625–10,375), Tür z 7 bei x 3–4, Fenster West z 8–9, Front x 2–3
        // Wanne 1×2 an der Frontwand (Zellen x 1–2), WC 1×1 an der Flurwand (z 9). Waschbecken 1×1 an der Querflurwand z 7 (Zelle x 1), Tür x 3 und Weg zur Wanne frei.
        M("badewanne", 2.0f, fu, 10.375f - Wand - 0.392f, N);
        M("wc", 4.375f - Wand - 0.357f, fu, 9.5f, Wd);
        M("waschbecken", 1.5f, fu, 7.625f + Wand + 0.30f, S);                          // 1×1 (R2, Ober-QS frei), Rückseite an der Wand z 7
        M("spiegel_blind", 1.5f, fu + 1.60f - 0.45f, 7.625f + 0.01f, S);               // über dem Becken, Mitte 1,60 m, ohne Lücke an der Wand (Ober-QS)
        M("haengeleuchte", 2.4f, fu + HO, 9.0f, S);
        D("teppich_klein_v02", 2.0f, fu, 8.7f, E);
        D("eimer_holz", 0.95f, fu, 9.3f, S);
        D("dose_heil_v06", 3.4f, fu, 8.1f, E);
        Bild("bilderrahmen_klein_v21", 0.625f, fu, 1.5f, 0.227f, 9.6f, E);
        Raumspiegel(2.5f, fu + HO / 2, 9.0f, 3.75f, HO, 2.75f);                          // Metall/Emaille: Wanne, Armaturen (TA 4ecd3eb2)

        // ---- Querflur (x 0,625–4,375, z 5,625–7,375): frei lassen, nur Läufer und ein Bild
        D("teppich_laeufer_v02", 2.4f, fu, 6.5f, E);
        Bild("bilderrahmen_klein_v02", 1.5f, fu, 1.5f, 0.276f, 5.625f, S);

        // ---- Treppenflur (S13): Treppenloch x 6–7 / z 6–7 und x 6 / z 8, Laufweg Spalte x 5 (z 6–9) + Austritt x 6 / z 9 frei, Nische x 7 / z 8–9
        M("kiste_holz_abgenutzt", 7.5f, fu, 10.375f - Wand - 0.337f, N);               // 1×1 in der Nische, Zelle x 7 / z 9
        M("haengeleuchte", 5.5f, fu + HO, 8.0f, S);
        D("teppich_laeufer_v03", 5.5f, fu, 7.8f, S);
        D("dose_heil_v01", 7.3f, fu + 0.0f, 8.4f, E);
        D("muellsack", 7.55f, fu, 8.6f, S);
        Bild("bilderrahmen_mittel_v22", 4.625f, fu, 1.55f, 0.455f, 9.4f, E);
        Bild("bilderrahmen_gross_v23", 7.2f, fu, 1.6f, 0.714f, 5.625f, S);            // über dem Treppenloch, Kinderzimmertür x 5 frei

        // Schläfer und Beute (Truhe im Elternschlafzimmer am Giebel, Zelle x 1)
        p.Sleepers.Add((new Vector3(X0 + 6.0f, fl, Z0 + 2.5f), ""));
        p.Sleepers.Add((new Vector3(X0 + 6.5f, fu, Z0 + 2.0f), ""));
        p.ExtraCrates.Add((new Vector3(X0 + 1.5f, fu, Z0 + 0.98f), "haus"));
    }
}
