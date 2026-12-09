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
/// nur Küchenzeile, Oberschrank, Kühlschrank, Esstisch und Spiegel bleiben bis zur Lieferung als PoiFurniture-Teile.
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
        float X0 = p.X0, Z0 = p.Z0, fl = p.Yg, fu = p.Yg + StoreyCells + 0.25f;
        const float HE = 3.0f, HO = 2.75f;   // lichte Höhe EG / OG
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
        // Kamin am hinteren Giebel (Musterhaus), Sitzgruppe mit Blick zum Feuer: Sofa mit Rücken an der Innenwand z 5 zwischen den beiden
        // Türen (x 3–6 frei), Couchtisch davor, Sessel + Beistelltisch in der Westecke, Schreibecke an der Ostwand, Regal in der Ostecke
        // am Giebel. Laufweg Flurtür (x 6–7) → Gartentür (x 6–7 hinten) gerade durch, ≥ 1,2 m frei.
        M("sofa_stoff", 4.5f, fl, 5.375f - Wand - 0.504f, N);
        M("couchtisch_1", 4.5f, fl, 3.55f, N);
        D("teppich_gross_v01", 4.5f, fl, 3.3f, E);                                     // 3 × 2 m unter der Sitzgruppe (quer)
        M("sessel_alt", 1.2f, fl, 3.85f, Dir(1f, -0.55f));                             // schräg zur Ecke, Blick auf Kamin
        M("beistelltisch", 0.625f + Wand + 0.227f, fl, 5.375f - Wand - 0.282f, E);
        M("stehlampe_holz", 3.25f, fl, 0.95f, Dir(0.3f, 1f));                          // links neben dem Kaminmantel (x 3,6)
        M("regal_1", 8.375f - Wand - 0.318f, fl, 1.3f, Wd);                            // Ostwand am Giebel, Fenster z 2–3 bleibt frei
        M("schreibtisch_1", 8.375f - Wand - 0.457f, fl, 3.85f, Wd);                     // Rollladen-Sekretär an der Ostwand (z 3,1–4,6)
        M("stuhl_holz_alt", 7.05f, fl, 3.75f, Dir(1f, 0.45f));                         // zurückgeschoben, schräg
        // Kleinkram: aufgeschlagenes Buch, Tasse und halb leere Flasche auf dem Couchtisch, Bücher im Regal und davor am Boden
        D("buch_offen_v02", 4.3f, fl + 0.256f, 3.55f, Dir(0.2f, 1f));
        D("tasse", 4.78f, fl + 0.256f, 3.45f, Dir(-0.6f, 1f));
        D("wodkaflasche_stehend_v01", 4.9f, fl + 0.256f, 3.66f, S);
        D("buecherstapel_v03", 0.85f, fl + 0.755f, 5.07f, Dir(1f, 0.3f));
        D("tasse", 0.78f, fl + 0.755f, 4.88f, Dir(0.4f, 1f));
        D("buecherstapel_v01", 8.05f, fl + 0.53f, 0.95f, Wd);
        D("buch_liegend_v01", 8.05f, fl + 0.53f, 1.5f, Dir(-1f, 0.4f));
        D("buecherstapel_v02", 8.05f, fl + 1.13f, 1.05f, Wd);
        D("einmachglas", 8.1f, fl + 1.13f, 1.6f, Wd);
        D("topfpflanze_geranie", 8.05f, fl + 1.73f, 1.2f, Wd);
        D("buch_offen_v01", 7.35f, fl, 1.25f, Dir(-0.5f, 1f));                         // aus dem Regal gefallen
        D("buch_liegend_v02", 7.45f, fl, 0.85f, Dir(1f, 0.7f));
        D("buch_liegend_v04", 7.2f, fl, 1.7f, Dir(-1f, -0.2f));
        D("zeitung_offen", 2.3f, fl, 2.1f, Dir(0.5f, 1f));
        D("zeitungsstapel", 7.0f, fl, 4.95f, Dir(1f, 0.2f));                           // neben dem Sekretär
        D("dose_eingedrueckt", 5.6f, fl, 2.6f, E);
        D("bierflasche_liegend", 2.9f, fl, 3.2f, Dir(1f, 0.6f));
        D("topfpflanze_verwildert", 2.0f, fl, 0.625f + Wand + 0.445f, S);              // unter dem Rückfenster (Höhe 0,35 m < Brüstung 1 m)
        D("topfpflanze_trocken", 8.0f, fl, 5.05f, Wd);                                 // Ecke Ostwand/Innenwand
        Bild("bilderrahmen_gross_v12", 4.5f, fl, 1.65f, 0.703f, 5.375f, N);             // über dem Sofa
        Bild("bilderrahmen_mittel_v13", 4.5f, fl, 1.75f, 0.454f, 0.625f, S);            // über dem Kaminsims
        Bild("bilderrahmen_klein_v14", 0.625f, fl, 1.45f, 0.271f, 4.25f, E);            // Bildergruppe über dem Sessel
        Bild("bilderrahmen_klein_v17", 0.625f, fl, 1.78f, 0.275f, 4.62f, E);
        Bild("bilderrahmen_mittel_v26", 5.75f, fl, 1.5f, 0.547f, 0.625f, S);            // rechts vom Kamin
        D("bilderrahmen_gefallen_v18", 2.6f, fl, 4.6f, Dir(0.3f, 1f));                 // heruntergefallen
        M("haengeleuchte", 4.5f, fl + HE, 3.2f, S);

        // ============================================================ EG Küche/Essen (vorn links, x 0,625–4,375, z 5,625–10,375)
        // Zeile mit Spüle an der Westwand unter dem Fenster (z 7–8), Kühlschrank in der Ecke zur Innenwand, Herd vorn in der Ecke.
        // Esstisch längs (z) vor dem Fenster, Lauf­wege mit Stühlen (Maßstab R1 P1, auch für den gelieferten esstisch 1,60 × 0,90):
        // Tisch x 2,15–3,05, z 7,9–9,5; Zeile–Tisch 0,90 m, Ost-Stühle (bis x 3,45)–Innenwand 0,93 m, Tisch–Front 0,875 m.
        // Durchgang Flurtür (z 6–7) → Wohnzimmertür (x 2–3) bleibt frei (Tisch beginnt bei z 7,9).
        p.Props.Add((new Vector3(X0 + 0.95f, fl + 0.875f, Z0 + 5.975f), new Vector3(0.65f, 1.75f, 0.7f), "Kuehlschrank", Mat.Plaster));   // Modell folgt (Unreal-Thread)
        Furn("Küchenzeile", R(0.63f, 6.35f, 1.25f, 9.75f), 0.9f, Wd, fl);
        Furn("Schrank", R(0.63f, 6.35f, 0.98f, 6.97f), 0.7f, Wd, fl + 1.45f, "Oberschrank");
        M("ofen_alt_1", 0.625f + Wand + 0.234f, fl, 10.07f, E);
        Furn("Tisch", R(2.15f, 7.9f, 3.05f, 9.5f), 0.75f, Wd, fl, "Esstisch");
        M("stuhl_holz_alt", 2.6f, fl, 7.55f, S);                                      // Kopfende
        M("stuhl_holz_weiss", 3.25f, fl, 8.35f, Wd);
        M("stuhl_holz_alt", 3.27f, fl, 9.1f, Dir(-1f, 0.2f));
        M("stuhl_holz_weiss", 3.75f, fl + 0.2215f, 10.0f, Dir(1f, 0.3f), 0, 90);      // umgestürzt in der vorderen Ecke, liegt auf der Seite
        M("tellerregal", 4.375f - 0.01f - 0.0625f, fl + 1.45f, 9.0f, Wd);
        M("haengeleuchte", 2.6f, fl + HE, 8.7f, S);
        D("teppich_klein_v01", 2.6f, fl, 8.7f, S);
        // gedeckter Tisch (Tischplatte 0,75 m): Teller, Tasse, ein Teller zerbrochen am Boden; Topf auf dem Herd, Gläser und Dosen auf der Zeile
        D("teller", 2.6f, fl + 0.75f, 8.15f, S);
        D("teller", 2.85f, fl + 0.75f, 8.4f, Wd);
        D("teller", 2.85f, fl + 0.75f, 9.15f, Wd);
        D("tasse", 2.45f, fl + 0.75f, 8.5f, Dir(1f, 0.3f));
        D("bierflasche_stehend_v02", 2.4f, fl + 0.75f, 9.25f, S);
        D("teller_zerbrochen", 3.6f, fl, 7.75f, Dir(0.7f, 1f));
        D("topf_emailliert", 0.86f, fl + 0.826f, 10.07f, E);
        D("einmachglas", 0.85f, fl + 0.9f, 6.6f, E);
        D("einmachglas", 0.9f, fl + 0.9f, 6.75f, E);
        D("dose_heil_v02", 0.88f, fl + 0.9f, 8.3f, E);
        D("dose_heil_v05", 0.95f, fl + 0.9f, 8.45f, E);
        D("flasche_gruen", 0.9f, fl + 0.9f, 9.2f, E);
        D("dose_platt", 1.7f, fl, 7.3f, E);
        D("muellsack_prall", 1.6f, fl, 5.95f, S);                                      // neben dem Kühlschrank, außerhalb der Laufwege
        D("eimer_holz", 1.45f, fl, 10.1f, S);
        Bild("bilderrahmen_mittel_v15", 4.375f, fl, 1.55f, 0.464f, 7.6f, Wd);
        Raumspiegel(2.5f, fl + HE / 2, 8.0f, 3.75f, HE, 4.75f);                         // Metall: Herd, Topf, Dosen (TA 4ecd3eb2)

        // ============================================================ EG Flur (vorn rechts, x 4,625–8,375, z 5,625–10,375), Treppe x 7–8, z 7–10
        // Kommode an der Küchenwand, darüber Bild; Kartons halb gepackt bei der Haustür, Bretter zum Vernageln an den Treppenverschlag gelehnt.
        M("kommode_1", 4.625f + Wand + 0.226f, fl, 7.6f, E);
        D("laterne", 4.85f, fl + 1.031f, 7.35f, E);
        D("buch_liegend_v03", 4.9f, fl + 1.031f, 7.85f, Dir(1f, -0.3f));
        Bild("bilderrahmen_gross_v16", 4.625f, fl, 1.75f, 0.857f, 7.6f, E);
        Bild("bilderrahmen_klein_v25", 5.3f, fl, 1.5f, 0.229f, 5.625f, S);
        D("teppich_laeufer_v01", 5.85f, fl, 8.3f, S);
        D("karton", 5.3f, fl, 9.7f, Dir(1f, 0.25f));
        D("karton", 5.75f, fl, 9.95f, Dir(-0.3f, 1f));
        D("karton_platt", 6.2f, fl, 9.2f, Dir(1f, 0.6f));
        D("bretter_angelehnt", 7.0f - 0.2f, fl, 8.0f, Wd);                              // am Treppenverschlag (x 7)
        D("bilderrahmen_gefallen_v27", 5.4f, fl, 6.5f, Dir(-0.4f, 1f));
        D("muellsack_eingesunken", 6.55f, fl, 6.1f, S);
        M("haengeleuchte", 5.8f, fl + HE, 6.6f, S);

        // ============================================================ OG Schlafzimmer (hinten, x 0,625–8,375, z 0,625–5,375)
        // Bett mit Kopfende am Giebel zwischen den Fenstern, Nachttische beidseits, Kleiderschrank an der Innenwand, Kommode Westwand,
        // Bank unter dem Ostfenster, niedriges Regal an der Ostwand; Tür x 6–7 frei. Truhe (Beute) am Bettende.
        M("bett_doppel", 3.9f, fu, 0.625f + Wand + 0.985f, S);                         // Kopfteil an der Giebelwand (Ober-QS R5b), 1,55 × 1,97 mit Überwurf; Pfostenkappen frei
        M("nachttisch_3s", 2.88f, fu, 0.625f + Wand + 0.2f, S);
        M("nachttisch_3s", 4.92f, fu, 0.625f + Wand + 0.2f, S);
        M("schrank_gross", 1.85f, fu, 5.375f - Wand - 0.294f, N);
        M("kommode_1", 0.625f + Wand + 0.226f, fu, 3.65f, E);
        M("bank_holz", 8.375f - Wand - 0.144f, fu, 1.4f, Wd);
        M("regal_3", 8.375f - Wand - 0.148f, fu, 4.2f, Wd);
        M("haengeleuchte", 3.9f, fu + HO, 2.5f, S);
        D("teppich_gross_v02", 3.9f, fu, 3.0f, E);
        D("laterne", 2.88f, fu + 0.6f, 0.86f, S);
        D("buch_offen_v03", 4.9f, fu + 0.6f, 0.9f, Dir(-0.3f, 1f));
        D("wodkaflasche_stehend_v03", 5.03f, fu + 0.6f, 0.75f, S);
        D("buecherstapel", 0.87f, fu + 1.031f, 3.4f, E);
        D("topfpflanze_kaktus", 0.85f, fu + 1.031f, 3.95f, E);
        D("buch_liegend", 8.2f, fu + 0.36f, 4.0f, Wd);
        D("buecherstapel_v02", 8.2f, fu + 0.65f, 4.45f, Wd);
        D("einmachglas", 8.22f, fu + 1.0f, 3.95f, Wd);
        D("karton", 2.9f, fu, 4.55f, Dir(1f, -0.4f));                                   // vor dem offenen Schrank, halb gepackt
        D("zeitung_offen", 5.9f, fu, 3.7f, Dir(-1f, 0.5f));
        D("bilderrahmen_gefallen_v24", 6.4f, fu, 1.3f, Dir(0.5f, 1f));
        D("dose_heil_v04", 6.0f, fu, 2.9f, E);
        Bild("bilderrahmen_gross_v20", 3.9f, fu, 1.55f, 0.705f, 0.625f, S);              // über dem Bett
        Bild("bilderrahmen_mittel_v19", 0.625f, fu, 1.5f, 0.455f, 1.6f, E);

        // ============================================================ OG Bad (vorn links, x 0,625–4,375, z 5,625–10,375)
        // Wanne in der vorderen Ecke unter dem Fenster, Waschtisch mit Spiegel an der Westwand, WC an der Innenwand z 5, Wäscheregal an der Flurwand.
        M("badewanne", 0.625f + Wand + 0.9f, fu, 10.375f - Wand - 0.392f, N);
        M("waschbecken", 0.625f + Wand + 0.301f, fu, 6.35f, E);
        p.Props.Add((new Vector3(X0 + 0.68f, fu + 1.55f, Z0 + 6.35f), new Vector3(0.03f, 0.6f, 0.5f), "Spiegel", Mat.Glass));   // Modell folgt (Verteiler)
        M("wc", 2.7f, fu, 5.625f + Wand + 0.357f, S);
        M("regal_2", 4.375f - Wand - 0.163f, fu, 8.6f, Wd);
        M("haengeleuchte", 2.4f, fu + HO, 8.0f, S);
        D("teppich_klein_v02", 1.7f, fu, 8.6f, E);
        D("einmachglas", 4.2f, fu + 0.43f, 8.3f, Wd);
        D("flasche_gruen", 4.2f, fu + 0.76f, 8.9f, Wd);
        D("buch_liegend_v02", 4.2f, fu + 1.12f, 8.5f, Wd);
        D("dose_heil_v06", 0.85f, fu + 0.76f, 6.55f, E);
        D("eimer_holz", 3.4f, fu, 9.9f, S);
        D("zeitungsstapel", 3.4f, fu, 6.2f, Dir(1f, 0.4f));
        Bild("bilderrahmen_klein_v21", 4.375f, fu, 1.5f, 0.227f, 9.65f, Wd);
        Raumspiegel(2.5f, fu + HO / 2, 8.0f, 3.75f, HO, 4.75f);                          // Metall/Emaille: Wanne, Armaturen, Becken (TA 4ecd3eb2)

        // ============================================================ OG Flur (vorn rechts, x 4,625–8,375, z 5,625–10,375), Treppenloch x 7–8, z 7–10
        // Badtür (x 4, z 6–7) und Schlafzimmertür (z 5, x 6–7) frei; Waschtisch als Ablage an der Badwand, alte Kiste vorn unter dem Fenster.
        M("waschtisch", 4.625f + Wand + 0.219f, fu, 8.5f, E);
        M("kiste_holz_abgenutzt", 5.2f, fu, 10.375f - Wand - 0.337f, N);
        M("haengeleuchte", 5.6f, fu + HO, 8.0f, S);
        D("teppich_laeufer_v03", 5.75f, fu, 8.2f, S);
        D("topfpflanze_trocken", 4.85f, fu + 0.786f, 8.3f, E);
        D("dose_heil_v01", 4.9f, fu + 0.786f, 8.75f, E);
        D("muellsack", 6.5f, fu, 9.9f, S);
        Bild("bilderrahmen_mittel_v22", 4.625f, fu, 1.55f, 0.455f, 9.4f, E);
        Bild("bilderrahmen_gross_v23", 5.3f, fu, 1.6f, 0.714f, 5.625f, S);

        // Schläfer und Beute wie bisher (Spielablauf, nicht verschieben)
        p.Sleepers.Add((new Vector3(X0 + 6.0f, fl, Z0 + 3.0f), ""));
        p.Sleepers.Add((new Vector3(X0 + 5.6f, fu, Z0 + 2.4f), ""));
        p.ExtraCrates.Add((new Vector3(X0 + 3.9f, fu, Z0 + 3.5f), "haus"));   // Truhe am Bettende mit Abstand (Bett endet z 2,63)
    }
}
