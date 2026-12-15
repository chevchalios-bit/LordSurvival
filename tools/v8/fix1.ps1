
$enc = New-Object Text.UTF8Encoding($true)
$f='I:\LordSurvival\_tankstelle\game\src\World\Poi\TankstelleV8.cs'
$s=[IO.File]::ReadAllText($f)
$s=$s.Replace('q.name is "Teppich" or "Fliesen" or "Fußmatte" or "Estrich" or "Läufer");', 'q.name is "Teppich" or "Fliesen" or "Estrich" or "Läufer");   // Fußmatte an der Tür bleibt (S16)
        // Ruine: heruntergefallene Leuchtstoffwanne statt Deckenleuchte (S17)
        if (!p.Props.Concat(p.Litter).Any(t => t.name.StartsWith("Lampe")))
        {
            var m = fp.GetCenter();
            p.Litter.Add((new Vector3(m.X + 0.3f, g.Yg + 0.05f, m.Y - 0.4f), new Vector3(1.2f, 0.07f, 0.3f), "Lampe am Boden", Mat.Plaster));
        }')
[IO.File]::WriteAllText($f,$s,$enc)
$t='I:\LordSurvival\_tankstelle\game\src\Tests\PoiGewerbeTest.cs'
$s=[IO.File]::ReadAllText($t)
$o='if (f is "klima_wand" or "klima_wand_rost" or "zaehlerkasten" or "sat_schuessel")'
if(-not $s.Contains($o)){ 'T-ABBRUCH'; exit 1 }
$s=$s.Replace($o,'if (f is "klima_wand" or "klima_wand_rost" or "zaehlerkasten" or "sat_schuessel" or "spiegel_blind")   // Spiegel hängt an der Wand (Tankstelle v8 Kunden-WC)')
[IO.File]::WriteAllText($t,$s,$enc)
'ok'
