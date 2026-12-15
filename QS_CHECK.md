# QS_CHECK – claude/hash-plattform (Master v19 Kap. 13d, Regel „alte Seeds bleiben bit-gleich“)

**Änderung (nur TestRunner.cs):** Hash-Referenzen plattformabhängig (Lord 15.12., Option B). Linux: 2.0 F7177D24607FA1B2, 2.5 02F5917BF13C9C20, 3.0 37ED131BE1B3426A. Windows: 2.0 DE448B7947810C36, 2.5 28A3D1D9257B409A, 3.0 80132D62BE0642D5. 1.9 überall 7C970C7CD697C253. Meldungen nennen die Plattform. Keine Weltcode-Änderung, eingefrorene Linux-Konstanten unverändert.

- **A:** Branch von claude/project-thread-yt8v8e, nicht nach main.
- **G:** Ursache: MathF.Sin/Cos/Pow/Exp (Water.cs ab ls-gen-2.0, Landscape.cs/LandWater.cs ab 2.5) liefern unter Windows (ucrt) andere letzte Bits als unter Linux (glibc). Beleg: Code von f4c1708 gibt auf diesem PC DE448B79…; Messung 200.000 Werte: Sin 275, Cos 269, Tan 45, Exp 22, Pow 15 Abweichungen vom korrekt gerundeten Wert.
- **M:** –
- **P:** keine Laufzeitänderung (nur Testkonstanten).
- **V:** Testlauf PoiBlocksTest + LandscapeOldWorldTest auf dem PC: siehe Nachtrag unten.
- **Master-Abgleich:** Regel „alte Seeds bit-gleich“ bleibt je Plattform geprüft. Plattformübergreifende Gleichheit ist damit nicht belegt (Weg A bleibt offen).
