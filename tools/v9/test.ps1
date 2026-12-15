
$G='I:\LordSurvival\tools\godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe'
$O='I:\LordSurvival\_tankstelle\tools\v9'
cd I:\LordSurvival\_tankstelle\game
Remove-Item "$O\t_done.txt" -ErrorAction SilentlyContinue
dotnet build -c Debug 2>&1 | Out-File "$O\build.log"
$env:LS_TEST='PoiBlocksTest,PoiGewerbeTest,PoiTankstelleTest'
& $G --headless --path . -- --test 2>&1 | Out-File "$O\t_out.txt"
Remove-Item Env:LS_TEST
Copy-Item I:\LordSurvival\_tankstelle\tests\results\testbericht_M1.md "$O\t_bericht.md" -ErrorAction SilentlyContinue
'x' | Out-File "$O\t_done.txt"

