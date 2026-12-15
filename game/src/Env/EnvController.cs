using System.Collections.Generic;
using System;
using Godot;
using LordSurvival.Core;

namespace LordSurvival.Env;

public enum WeatherKind { Klar, Bewoelkt, Regen, Nebel, Gewitter }

/// <summary>
/// Tageslicht, Himmel, Nebel und Wetter aus derselben Weltuhr (Kapitel 01, 03, 04b).
/// Der Wetterzustand ist spielrelevant und wird gespeichert; Übergänge laufen weich.
/// </summary>
public partial class EnvController : Node3D
{
    // LP-5 (Leistung): Parameternamen einmal als StringName anlegen statt je Bild neu umzuwandeln (GC-Ruckler)
    private static class SP
    {
        public static readonly StringName cloud_cover = "cloud_cover";
        public static readonly StringName daylight = "daylight";
        public static readonly StringName energy = "energy";
        public static readonly StringName ground_color = "ground_color";
        public static readonly StringName horizon_color = "horizon_color";
        public static readonly StringName rain = "rain";
        public static readonly StringName sun_tint = "sun_tint";
        public static readonly StringName top_color = "top_color";
        public static readonly StringName wetness = "wetness";
        public static readonly StringName wind_strength = "wind_strength";
        public static readonly StringName cloud_layers = "cloud_layers";
        public static readonly StringName sun_low = "sun_low";
        public static readonly StringName density = "density";
        public static readonly StringName ground_y = "ground_y";
        public static readonly StringName cam_pos = "cam_pos";
        public static readonly StringName detail = "detail";
        public static readonly StringName albedo_col = "albedo_col";
    }

    public WorldEnvironment WorldEnv;
    public Godot.Environment Env;
    public DirectionalLight3D Sun;
    public ShaderMaterial SkyMat;
    /// <summary>Blutmond: 0 = aus, 1 = roter Himmel und Nebel (Kapitel 10).</summary>
    public float BloodTint;
    public ShaderMaterial GrassMat;
    public float Mist { get; private set; }   // Bodennebel 0..1 (Morgennebel in Tälern, Nebelwetter)
    public GpuParticles3D Rain;
    public ShaderMaterial TerrainMat;

    public WeatherKind Weather = WeatherKind.Klar;
    public WeatherKind Target = WeatherKind.Klar;
    public double NextChangeHours;
    public float Wetness;              // 0..1, gespeichert
    public float Cloud, RainAmt, FogAmt; // aktuelle, weich überblendete Werte
    public float Daylight { get; private set; }
    public string WarningText;         // Sturmwarnung (Kapitel 03)
    private Rng _rng;
    private float _flash, _skyT;
    public float IndoorFactor;         // 0 draußen, 1 drinnen (Belichtungsanpassung)
    public float QualityShadowDistance = 140f;
    /// <summary>Aktuelles Umgebungslicht (Energie/Farbe), für örtliche Hohlraum-Proben (Render/HohlraumLicht), damit sie nachts mit abdunkeln.</summary>
    public static float AmbientJetzt = 1f;
    public static Color AmbientFarbeJetzt = new(0.5f, 0.5f, 0.5f);
    // Endgrafik (Master v19 04a/04b, Nachtrag M): Stufen aus dem Grafikmenü, beim Ändern neu angewendet
    private FogVolume _schwaden;
    private ShaderMaterial _schwadenMat;
    private ImageTexture3D _lut;
    private int _grade = -1, _wolken = -1, _schwadenStufe = -1;
    public bool Farbabstimmung => _grade > 0;
    public float AmbientFill = 4.3f;   // 3,4 → 4,3: Bodenschatten auf dunklem Laub 30 % → ≥ 35 % (QS-P2 Licht v2: auf dunklem Boden nachmessen)   // Füllicht-Stärke am Tag (abgeglichen auf Schattenseite ≥ 35 %)

    public void Init(ulong seed, double nowHours, ShaderMaterial terrainMat)
    {
        _rng = new Rng(seed ^ 0x5EA7);
        TerrainMat = terrainMat;
        NextChangeHours = nowHours + _rng.Range(2, 6);

        SkyMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/sky.gdshader") };
        Env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = SkyMat, ProcessMode = Sky.ProcessModeEnum.Incremental, RadianceSize = Sky.RadianceSizeEnum.Size256 },
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            TonemapExposure = 1.0f,
            SsaoEnabled = true, SsaoRadius = 1.2f, SsaoIntensity = 1.1f,   // 1.6 verschattete Gras im Schatten fast schwarz (QS: Bodenschatten ≥ 35 %)
            // SSIL: Licht, das von besonnten Flächen (Boden, Nachbarwände) auf Schattenseiten zurückfällt (QS Prüfliste A: Schattenseite ≥ 35 %)
            SsilEnabled = true, SsilRadius = 4f, SsilIntensity = 1.2f, SsilSharpness = 0.98f, SsilNormalRejection = 1f,
            GlowEnabled = true, GlowIntensity = 0.35f, GlowBloom = 0.02f,
            FogEnabled = true, FogDensity = 0.0006f, FogAerialPerspective = 0.6f, FogSkyAffect = 0.35f,
            VolumetricFogEnabled = true, VolumetricFogDensity = 0.002f, VolumetricFogLength = 120f, VolumetricFogAnisotropy = 0.6f,
            VolumetricFogTemporalReprojectionEnabled = true,
            FogHeight = 0f, FogHeightDensity = 0f, FogSunScatter = 0.12f,
            AdjustmentEnabled = true, AdjustmentSaturation = 0.92f, AdjustmentContrast = 1.04f,
        };
        // Fahrplan Licht/GI: Schalter für die PC-Messung (Lord 6.12. 18:52: PC-Tests frei). Standard aus, bis Kosten auf der
        // RTX 4080 belegt sind (Budget GI/AO/SSR 0,7 ms, docs/OPTIK_BUDGET.md). LS_SDFGI=1 echtes Mehrfachlicht (Hänge, Innenräume),
        // LS_AGX=1 AgX statt ACES (natürlichere Sättigung in Lichtern, Post-Stufe).
        if (OS.GetEnvironment("LS_SDFGI") == "1")
        {
            Env.SdfgiEnabled = true;
            Env.SdfgiCascades = 4; Env.SdfgiMinCellSize = 0.2f; Env.SdfgiUseOcclusion = true; Env.SdfgiReadSkyLight = true;
            Env.SdfgiEnergy = 1f; Env.SdfgiBounceFeedback = 0.5f;
        }
        if (OS.GetEnvironment("LS_AGX") == "1") Env.TonemapMode = Godot.Environment.ToneMapper.Agx;
        // Einzelschalter (Leistungsprüfer): im Normalfall einzelne Teile abschalten, um die Kosten zu messen
        if (Aus("ssil")) Env.SsilEnabled = false;
        if (Aus("ssao")) Env.SsaoEnabled = false;
        if (Aus("nebel")) Env.VolumetricFogEnabled = false;
        if (Aus("glow")) Env.GlowEnabled = false;
        if (Aus("ssr")) Env.SsrEnabled = false;
        WorldEnv = new WorldEnvironment { Environment = Env };
        AddChild(WorldEnv);
        EndgrafikAnwenden();

        Sun = new DirectionalLight3D
        {
            ShadowEnabled = true,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
            DirectionalShadowMaxDistance = QualityShadowDistance,
            ShadowBlur = 1.2f,
            // Übergänge der Schattenstufen weich überblenden und Normalenversatz etwas höher: sonst liegt auf hellen Wänden
            // eine senkrechte Helligkeitsstufe an der Stufengrenze (Selbstverschattung der gröberen Stufe, QS 6.12.)
            DirectionalShadowBlendSplits = true, ShadowNormalBias = 1.6f,
            LightAngularDistance = 0.5f,
            // Erste Stufe enger (Asset-/Bild-QS: Treppenkante am Schatten nah, z. B. Kistendeckel): 5 % der Schattenweite
            // statt 10 %, also bei 140 m etwa 7 m mit 2048 px (≈ 3,4 mm/px). Weitere Stufen entsprechend nachgezogen.
            DirectionalShadowSplit1 = 0.05f, DirectionalShadowSplit2 = 0.16f, DirectionalShadowSplit3 = 0.42f,
        };
        AddChild(Sun);

        Rain = new GpuParticles3D
        {
            Amount = 9000, Lifetime = 1.1f, Emitting = false, LocalCoords = false, VisibilityAabb = new Aabb(new Vector3(-30, -20, -30), new Vector3(60, 40, 60)),
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = new Vector3(28, 1, 28),
                Direction = new Vector3(0.12f, -1, 0.05f), Spread = 3f, InitialVelocityMin = 16f, InitialVelocityMax = 20f, Gravity = new Vector3(0, -9.8f, 0),
            },
            DrawPass1 = new QuadMesh { Size = new Vector2(0.015f, 0.55f), Material = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.75f, 0.8f, 0.86f, 0.32f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
            } },
        };
        AddChild(Rain);
        if (GrafikMax) GrafikMaxEinschalten();
    }

    /// <summary>
    /// Messschalter „Endgrafik maximal“ (Lord 7.12. 07:10, Leistungsstrecke L8 Hordennacht): alle teuren Effekte ein, auch
    /// solche, die erst mit späteren Optikstufen kommen (Platzhalter). LS_GRAFIK=max oder Startargument --grafik-max;
    /// LS_GRAFIK=max+gi schaltet zusätzlich SDFGI ein. Andere Rollen (VFX, Gegner) können das Flag abfragen.
    /// </summary>
    public static readonly bool GrafikMax =
        (OS.GetEnvironment("LS_GRAFIK") ?? "").StartsWith("max") || Array.IndexOf(OS.GetCmdlineUserArgs(), "--grafik-max") >= 0
        || Array.IndexOf(OS.GetCmdlineArgs(), "--grafik-max") >= 0;
    public static readonly bool GrafikMaxGi = (OS.GetEnvironment("LS_GRAFIK") ?? "").Contains("+gi");

    /// <summary>
    /// Einzelschalter zum Eingrenzen der Kosten (Leistungsprüfer 7.12. 08:09). Jeder Teil kann abgeschaltet werden,
    /// im Endgrafik-Lauf wie im Normalfall: LS_GRAFIK=max,-punktlichter,-nebel oder LS_AUS=ssil,nebel.
    /// Namen: agx, ssr, ssao, ssil, nebel (Volumennebel), glow, punktlichter, punktschatten, weichschatten,
    /// schattenweit (220 m), gewitter, scans (Bodenscans), sdfgi.
    /// </summary>
    private static readonly HashSet<string> _aus = Teile();
    private static HashSet<string> Teile()
    {
        var h = new HashSet<string>();
        foreach (var q in new[] { OS.GetEnvironment("LS_GRAFIK") ?? "", OS.GetEnvironment("LS_AUS") ?? "" })
            foreach (var t in q.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var n = t.Trim();
                if (n.StartsWith("-")) h.Add(n.Substring(1).ToLowerInvariant());
                else if (q == (OS.GetEnvironment("LS_AUS") ?? "") && q.Length > 0) h.Add(n.ToLowerInvariant());
            }
        if (h.Count > 0) GD.Print($"[Grafik] abgeschaltet: {string.Join(", ", h)}");
        return h;
    }
    /// <summary>true, wenn dieser Teil per LS_AUS bzw. LS_GRAFIK=...,-teil abgeschaltet ist.</summary>
    public static bool Aus(string teil) => _aus.Contains(teil);
    /// <summary>Nur für Tests: Teil wie mit LS_AUS ab- (true) oder wieder anschalten.</summary>
    internal static void SetzeAusFuerTest(string teil, bool aus) { if (aus) _aus.Add(teil); else _aus.Remove(teil); }
    private readonly List<OmniLight3D> _maxLichter = new();
    private float _maxLichtT;

    private void GrafikMaxEinschalten()
    {
        GD.Print("[Grafik] LS_GRAFIK=max: Endgrafik-Last fuer Messungen (Test, ungeprueft)");
        if (!Aus("agx")) Env.TonemapMode = Godot.Environment.ToneMapper.Agx;
        if (!Aus("ssr")) { Env.SsrEnabled = true; Env.SsrMaxSteps = 96; Env.SsrFadeIn = 0.15f; Env.SsrFadeOut = 2f; }
        if (!Aus("ssao")) { Env.SsaoEnabled = true; RenderingServer.EnvironmentSetSsaoQuality(RenderingServer.EnvironmentSsaoQuality.Ultra, false, 0.5f, 3, 50f, 300f); }
        if (!Aus("ssil")) { Env.SsilEnabled = true; RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.Ultra, false, 0.5f, 4, 50f, 300f); }
        if (!Aus("glow")) { Env.GlowEnabled = true; RenderingServer.EnvironmentGlowSetUseBicubicUpscale(true); }
        if (!Aus("nebel")) { Env.VolumetricFogEnabled = true; RenderingServer.EnvironmentSetVolumetricFogVolumeSize(192, 128); }
        if (!Aus("weichschatten"))
        {
            RenderingServer.DirectionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftHigh);
            RenderingServer.PositionalSoftShadowFilterSetQuality(RenderingServer.ShadowQuality.SoftHigh);
        }
        if (!Aus("schattenweit")) { QualityShadowDistance = 220f; Sun.DirectionalShadowMaxDistance = QualityShadowDistance; }
        if (GrafikMaxGi && !Aus("sdfgi"))
        {
            Env.SdfgiEnabled = true;
            Env.SdfgiCascades = 6; Env.SdfgiMinCellSize = 0.2f; Env.SdfgiUseOcclusion = true; Env.SdfgiReadSkyLight = true;
        }
        // Platzhalter für Feuer, Lampen, Mündungsfeuer: 16 Punktlichter mit Schatten im Umkreis der Kamera.
        // -punktlichter lässt sie ganz weg, -punktschatten lässt sie ohne Schatten laufen (Leistungsprüfer: 96 Schattenpässe).
        int nl = Aus("punktlichter") ? 0 : 16;
        for (int i = 0; i < nl; i++)
        {
            var l = new OmniLight3D
            {
                LightColor = new Color(1f, 0.62f, 0.32f), LightEnergy = 2.2f, OmniRange = 9f,
                // Messung 7.12.: 16 Würfelschatten = −17,5 ms. Nur die 4 nächsten (Ring 6 m) werfen Schatten, wie im Spiel geplant.
                ShadowEnabled = !Aus("punktschatten") && (i % 4 == 0 || Aus("schattenbegrenzung")),
                OmniShadowMode = OmniLight3D.ShadowMode.Cube, LightVolumetricFogEnergy = 1.5f,
            };
            AddChild(l); _maxLichter.Add(l);
        }
    }

    private void GrafikMaxTick(float dt, Vector3 camPos)
    {
        // Wetter auf das Teuerste: Gewitterregen, volle Nässe, Bodennebel
        if (!Aus("gewitter")) { Weather = WeatherKind.Gewitter; Target = WeatherKind.Gewitter; Wetness = 1f; }
        _maxLichtT += dt;
        for (int i = 0; i < _maxLichter.Count; i++)
        {
            float a = i * 0.3927f + _maxLichtT * 0.05f, r = 6f + (i % 4) * 6f;
            var l = _maxLichter[i];
            l.GlobalPosition = camPos + new Vector3(MathF.Cos(a) * r, 1.5f + (i % 3), MathF.Sin(a) * r);
            l.LightEnergy = 2.2f * (0.8f + 0.2f * MathF.Sin(_maxLichtT * (7f + i) + i));   // Flackern wie Feuer
        }
    }

    /// <summary>
    /// Endgrafik-Stufen aus dem Grafikmenü anwenden (nur wenn sich etwas geändert hat; je Bild drei int-Vergleiche, 0 B).
    /// Farbabstimmung: AgX-Tonkurve + Farb-LUT (Z4) + Sonnenfarbe nach Kelvin (Z1) + kühle Schatten (Z2).
    /// Wolken: geschichtet (Schleierwolken, warme Unterseiten, Z3). Schwaden: FogVolume mit Rauschdichte (04b Wetter).
    /// </summary>
    internal void EndgrafikAnwenden()
    {
        var gs = LordSurvival.UI.Menu.GameSettings.Current;
        int grade = Aus("agx") ? 0 : Math.Clamp(gs.Farbabstimmung, 0, 1);
        int wolken = Aus("wolkenschicht") ? 0 : Math.Clamp(gs.Wolken, 0, 1);
        int schw = Aus("schwaden") || Aus("nebel") ? 0 : Math.Clamp(gs.Schwaden, 0, 2);
        if (grade != _grade)
        {
            _grade = grade;
            Env.TonemapMode = grade > 0 || OS.GetEnvironment("LS_AGX") == "1" || (GrafikMax && !Aus("agx")) ? Godot.Environment.ToneMapper.Agx : Godot.Environment.ToneMapper.Aces;
            bool lut = grade > 0 && !Aus("farblut");
            if (lut) _lut ??= Endgrafik.LutTextur();
            Env.AdjustmentColorCorrection = lut ? _lut : null;
            Env.AdjustmentSaturation = lut ? 1f : 0.92f;   // die LUT entsättigt selbst (0,93 + Grün)
        }
        if (wolken != _wolken)
        {
            _wolken = wolken;
            SkyMat.SetShaderParameter(SP.cloud_layers, (float)wolken);
        }
        if (schw != _schwadenStufe)
        {
            _schwadenStufe = schw;
            if (schw > 0 && _schwaden == null)
            {
                _schwaden = Endgrafik.SchwadenErzeugen(out _schwadenMat);
                AddChild(_schwaden);
            }
            if (_schwaden != null)
            {
                _schwaden.Visible = schw > 0;
                _schwadenMat.SetShaderParameter(SP.detail, schw);
            }
        }
    }

    public static (float cloud, float rain, float fog) Params(WeatherKind k) => k switch
    {
        WeatherKind.Klar => (0.1f, 0f, 0f),
        WeatherKind.Bewoelkt => (0.75f, 0f, 0.1f),
        WeatherKind.Regen => (0.9f, 0.8f, 0.25f),
        WeatherKind.Nebel => (0.6f, 0f, 1f),
        WeatherKind.Gewitter => (1f, 1f, 0.3f),
        _ => (0, 0, 0),
    };

    public static string WeatherName(WeatherKind k) => k switch
    {
        WeatherKind.Klar => "Klar", WeatherKind.Bewoelkt => "Bewölkt", WeatherKind.Regen => "Regen",
        WeatherKind.Nebel => "Nebel", WeatherKind.Gewitter => "Gewitter", _ => k.ToString(),
    };

    /// <summary>Wetterwechsel über die Weltuhr. Gewitter wird eine Spielstunde vorher gewarnt.</summary>
    public string UpdateWeather(double nowHours)
    {
        string msg = null;
        if (Target == WeatherKind.Gewitter && Weather != WeatherKind.Gewitter && nowHours >= NextChangeHours - 0.0)
        {
            Weather = WeatherKind.Gewitter; WarningText = null; msg = "Das Gewitter ist da. Schutz suchen.";
            NextChangeHours = nowHours + _rng.Range(1, 3);
        }
        else if (nowHours >= NextChangeHours)
        {
            double x = _rng.Next();
            var next = x < 0.38 ? WeatherKind.Klar : x < 0.62 ? WeatherKind.Bewoelkt : x < 0.82 ? WeatherKind.Regen : x < 0.94 ? WeatherKind.Nebel : WeatherKind.Gewitter;
            if (Weather == WeatherKind.Gewitter) msg = "Entwarnung: Das Gewitter zieht ab.";
            if (next == WeatherKind.Gewitter)
            {
                Target = WeatherKind.Gewitter;
                NextChangeHours = nowHours + 1.0;
                WarningText = "Sturmwarnung: Gewitter in etwa einer Spielstunde.";
                return WarningText;
            }
            Target = next; Weather = next;
            NextChangeHours = nowHours + _rng.Range(2, 7);
            msg ??= next switch { WeatherKind.Regen => "Es beginnt zu regnen.", WeatherKind.Nebel => "Nebel zieht auf.", _ => null };
        }
        return msg;
    }

    public void Tick(float dt, WorldClock clock, Vector3 camPos, bool indoors)
    {
        if (GrafikMax) GrafikMaxTick(dt, camPos);
        LordSurvival.Render.RaumSpiegelung.Takt(dt, camPos, IsInsideTree() ? GetTree().CurrentScene : null);   // höchstens 1 Probe-Aufnahme je Bild
        var (tc, tr, tf) = Params(Weather);
        float k = Math.Clamp(dt * 0.08f, 0, 1);
        Cloud = Mathf.Lerp(Cloud, tc, k); RainAmt = Mathf.Lerp(RainAmt, tr, k); FogAmt = Mathf.Lerp(FogAmt, tf, k);
        Daylight = clock.Daylight;

        // Nässe: Regen durchfeuchtet, Sonne und Wind trocknen (Kapitel 11b)
        if (RainAmt > 0.2f) Wetness = MathF.Min(1, Wetness + dt * 0.004f * RainAmt * (float)clock.GameMinutesPerRealSecond);
        else Wetness = MathF.Max(0, Wetness - dt * 0.0012f * (0.3f + Daylight) * (float)clock.GameMinutesPerRealSecond);
        TerrainMat?.SetShaderParameter(SP.wetness, Wetness);
        foreach (var m in LordSurvival.World.Art.Weathered) m.SetShaderParameter(SP.wetness, Wetness);
        GrassMat?.SetShaderParameter(SP.wetness, Wetness);
        GrassMat?.SetShaderParameter(SP.wind_strength, 0.6f + 1.4f * Cloud + 1.5f * (Weather == WeatherKind.Gewitter ? 1f : 0f));

        // Sonne
        float elev = clock.SunElevation, az = clock.SunAzimuth;
        bool moon = elev < -0.02f;
        float le = moon ? MathF.Max(0.25f, -elev) : MathF.Max(0.02f, elev);
        float laz = moon ? az + MathF.PI : az;
        var dir = new Vector3(MathF.Cos(laz) * MathF.Sqrt(1 - le * le), le, 0.35f).Normalized(); // Richtung zur Lichtquelle
        Sun.LookAtFromPosition(Vector3.Zero, -dir, MathF.Abs(dir.Y) > 0.99f ? Vector3.Forward : Vector3.Up);
        float day = Daylight;
        float low = 1f - Math.Clamp(elev / 0.35f, 0, 1);
        var sunCol = Farbabstimmung ? Endgrafik.SonnenFarbe(elev) : new Color(1f, 0.96f - 0.25f * low, 0.9f - 0.45f * low);   // Z1: 3300 K am Horizont, 5600 K hoch
        if (moon)
        {
            // Blutmond (Beta-Hinweis: Bild fast schwarz): roter, deutlich hellerer Mond, damit Gegner sichtbar bleiben
            Sun.LightColor = new Color(0.55f, 0.62f, 0.8f).Lerp(new Color(0.95f, 0.5f, 0.4f), BloodTint);
            Sun.LightEnergy = (0.06f + 0.7f * BloodTint) * (1 - Cloud * 0.7f);
        }
        else
        {
            Sun.LightColor = sunCol;
            Sun.LightEnergy = (0.25f + 1.3f * day) * (1f - 0.68f * Cloud);
        }
        Sun.ShadowOpacity = 1f - 0.6f * Cloud;

        // Himmel: Farben nach Tageszeit und Bewölkung (nur alle 0,5 s, die Radiance-Map wird schrittweise erneuert)
        var top = new Color(0.20f, 0.36f, 0.62f).Lerp(new Color(0.42f, 0.45f, 0.48f), Cloud);
        if (Farbabstimmung) top = Endgrafik.AbendZenit(top, elev, day, Cloud);   // Z3: oben grau statt Blau+Orange = Mauve
        // Z1/Z3 mit Farbabstimmung: Abendhorizont goldener (Orange statt Rosa) und kräftiger
        var hor = new Color(0.66f, 0.70f, 0.74f).Lerp(Farbabstimmung ? new Color(0.98f, 0.62f, 0.28f) : new Color(0.85f, 0.55f, 0.35f),
                Farbabstimmung ? Endgrafik.AbendHorizont(elev, day, Cloud) : Math.Clamp(low * day * (1 - Cloud), 0f, 1f)).Lerp(new Color(0.55f, 0.57f, 0.58f), Cloud * 0.8f);
        var night = new Color(0.010f, 0.014f, 0.025f).Lerp(new Color(0.33f, 0.07f, 0.05f), BloodTint);   // gedämpftes Dunkelrot (04a: keine Bonbonfarben)
        hor = hor.Lerp(new Color(0.75f, 0.22f, 0.12f), BloodTint * 0.6f);
        _skyT -= dt;
        if (_skyT <= 0)
        {
            _skyT = 0.5f;
            SkyMat.SetShaderParameter(SP.top_color, night.Lerp(top, day));
            SkyMat.SetShaderParameter(SP.horizon_color, night.Lerp(hor, day));
            SkyMat.SetShaderParameter(SP.ground_color, night.Lerp(hor.Darkened(0.2f), day));   // Bodenreflexion als Umgebungslicht von unten (vorher 0.55: Schattenseiten zu dunkel)
            SkyMat.SetShaderParameter(SP.sun_tint, sunCol);
            // Z3: mit geschichteten Wolken auch bei klarem Wetter Wolken am Himmel (nur Optik; Sonnenlicht folgt weiter Cloud)
            SkyMat.SetShaderParameter(SP.cloud_cover, _wolken > 0 ? MathF.Max(Cloud, 0.3f) : Cloud);
            SkyMat.SetShaderParameter(SP.rain, RainAmt);
            SkyMat.SetShaderParameter(SP.daylight, day);
            SkyMat.SetShaderParameter(SP.energy, 0.35f + 0.65f * day + 0.4f * BloodTint * (1 - day));
            SkyMat.SetShaderParameter(SP.sun_low, moon ? 0f : low);
        }

        // Nebel mit räumlicher Tiefe (volumetrisch) + Fernnebel
        Env.FogLightColor = night.Lerp(hor.Darkened(0.05f), day).Lerp(new Color(0.55f, 0.58f, 0.62f) * (0.2f + 0.8f * day), Mist * 0.7f);
        // Morgennebel: nach feuchten Nächten zwischen 4:30 und 10 Uhr in Senken, bei Nebelwetter ganztags
        float hourOfDay = (float)(clock.GameMinutes % 1440.0) / 60f;
        float morning = Mathf.SmoothStep(4.5f, 6.0f, hourOfDay) * (1f - Mathf.SmoothStep(8.0f, 10.0f, hourOfDay));
        Mist = Math.Clamp(morning * (0.35f + 0.65f * Math.Clamp(Wetness + FogAmt, 0f, 1f)) + FogAmt * 0.6f, 0f, 1f);
        // Höhennebel wirkt unterhalb FogHeight unabhängig von der Entfernung: knapp unter Standhöhe ansetzen,
        // damit Senken und Täler im Dunst liegen und die eigene Wiese klar bleibt
        Env.FogHeight = camPos.Y - 1.7f - 2.5f + 3.5f * Mist;
        Env.FogHeightDensity = 0.09f * Mist;
        Env.FogSunScatter = 0.12f * day;
        Env.FogDensity = 0.00035f + 0.0045f * FogAmt + 0.0006f * RainAmt + 0.0016f * Mist;
        Env.VolumetricFogDensity = 0.004f + 0.045f * FogAmt + 0.012f * RainAmt + 0.025f * Mist;
        Env.VolumetricFogAlbedo = new Color(0.85f, 0.87f, 0.9f).Lerp(new Color(0.3f, 0.33f, 0.38f), 1 - day);
        EndgrafikAnwenden();
        if (_schwaden != null && _schwaden.Visible)
        {
            float gy = camPos.Y - 1.7f;
            _schwaden.GlobalPosition = new Vector3(camPos.X, gy + 10f, camPos.Z);
            _schwadenMat.SetShaderParameter(SP.density, Endgrafik.SchwadenDichte(Mist, FogAmt, RainAmt, moon ? 0f : low, day, _schwadenStufe));
            _schwadenMat.SetShaderParameter(SP.ground_y, gy);
            _schwadenMat.SetShaderParameter(SP.cam_pos, camPos);
            // Schwaden nehmen die Himmels-/Horizontfarbe an (abends warm, nachts dunkel), nicht reines Weiß
            _schwadenMat.SetShaderParameter(SP.albedo_col, Env.VolumetricFogAlbedo.Lerp(hor, 0.25f * day));
        }

        // weiche Belichtungsanpassung beim Betreten von Häusern (Kapitel 04b)
        IndoorFactor = Mathf.Lerp(IndoorFactor, indoors ? 1f : 0f, Math.Clamp(dt * 1.4f, 0, 1));
        float baseExp = 0.95f + (1 - day) * 0.55f;
        // AgX ohne den inneren 1,8-Faktor von ACES: gleiche Bildhelligkeit erst mit ×1,25 (Vorschau 11.12.: Mittel −20 %)
        Env.TonemapExposure = baseExp * (1f + 0.7f * IndoorFactor) * (Farbabstimmung ? 1.25f : 1f);
        // Drinnen fällt kein blaues Himmelslicht von allen Seiten ein (Lords PC-Fund 0.40: Innenräume blaugrau):
        // Himmelsanteil des Umgebungslichts senken, Rest neutral warm (Licht, das über Wände und Boden hereinkommt),
        // Himmelsspiegelung auf Böden und Wänden aus.
        // Godot nutzt ambient_light_energy NUR für den Farbanteil (sky_contribution < 1). Deshalb: draußen halb Himmel
        // (Richtung, Farbe), halb Füllicht aus Himmel + vom besonnten Boden zurückgeworfenem Licht (QS-Prüfmaß: Schattenseiten
        // von Objekten und Bodenschatten ≥ 35 % der Sonnenseite). Drinnen fast nur neutrales Restlicht (kein Blaustich).
        var bounce = new Color(0.50f, 0.50f, 0.42f) * sunCol;                       // Wiese/Erde besonnt, leicht warm-grün
        // Z2 (Schatten kühl, nie schwarz): mit Farbabstimmung trägt mehr Himmelsblau die Schatten, der warme Bodenabprall
        // nimmt bei tiefer Sonne ab (weniger besonnte Fläche). Helligkeit bleibt über AmbientFill gleich (Prüfregel ≥ 35 %).
        var fill = Farbabstimmung
            ? night.Lerp(top.Lerp(hor, 0.35f), day).Lerp(bounce, 0.5f * day * (1f - 0.5f * low))
            : night.Lerp(top.Lerp(hor, 0.5f), day).Lerp(bounce, 0.5f * day);
        fill = fill.Lerp(new Color(0.48f, 0.47f, 0.45f) * (0.25f + 0.75f * day), IndoorFactor);
        Env.AmbientLightSkyContribution = Mathf.Lerp(0.5f, 0.15f, IndoorFactor);
        Env.AmbientLightColor = fill;
        Env.AmbientLightEnergy = 0.15f + AmbientFill * Mathf.Lerp(1f, 0.55f, IndoorFactor) * day * (1 - 0.3f * Cloud) + 0.7f * BloodTint * (1 - day);
        AmbientJetzt = Env.AmbientLightEnergy; AmbientFarbeJetzt = fill;   // für HohlraumLicht (Brennräume u. ä., folgt der Tageszeit)
        LordSurvival.Render.RaumSpiegelung.Abgleich(fill, AmbientJetzt);   // Raumproben (Metall innen) folgen der Tageszeit
        Env.ReflectedLightSource = IndoorFactor > 0.5f ? Godot.Environment.ReflectionSource.Disabled : Godot.Environment.ReflectionSource.Sky;

        // Regen folgt der Kamera, im Inneren nicht sichtbar
        Rain.Emitting = RainAmt > 0.15f;
        Rain.AmountRatio = Math.Clamp(RainAmt * (1 - IndoorFactor), 0.01f, 1f);
        Rain.GlobalPosition = camPos + new Vector3(0, 14, 0);

        // Klang (Sound-Thread-API, Master v19 Kap. 03/12): Regen, Wind, Innenraum je Bild; ohne AudioHub (Tests, --ohne-klang) nichts
        var hub = LordSurvival.Audio.AudioHub.Instance;
        if (hub != null)
        {
            hub.Precip(RainAmt, 0f);
            hub.SetWind(WindFuer(Weather, Cloud, RainAmt));
            hub.Indoor(IndoorFactor);
        }

        // Blitze
        if (Weather == WeatherKind.Gewitter && _rng.Chance(dt * 0.08)) _flash = LordSurvival.Audio.AudioHub.Strike(0.8f);   // Blitzhelligkeit nach Entfernung, Donner nach d/343 s (Sound, Kap. 03)
        if (_flash > 0)
        {
            _flash -= dt * 4f;
            Env.AmbientLightEnergy += MathF.Max(0, _flash) * 3f;
        }
    }

    /// <summary>Windstärke 0..1 für den Klang aus Wetterlage, Bewölkung und Regen (Gewitter 0,8; sonst 0,12 + 0,3 Wolken + 0,35 Regen).</summary>
    public static float WindFuer(WeatherKind w, float cloud, float rain) => w == WeatherKind.Gewitter ? 0.8f : Math.Clamp(0.12f + 0.3f * cloud + 0.35f * rain, 0f, 1f);
}
