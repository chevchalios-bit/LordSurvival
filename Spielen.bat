@echo off
rem LordSurvival Testversion starten
cd /d "%~dp0"
if exist "builds\LordSurvival.exe" (
  start "" "builds\LordSurvival.exe"
  exit /b
)
for /d %%G in ("tools\godot\Godot_v4.7.2-stable_mono_win64*") do (
  if exist "%%G\Godot_v4.7.2-stable_mono_win64.exe" (
    start "" "%%G\Godot_v4.7.2-stable_mono_win64.exe" --path "%~dp0game"
    exit /b
  )
)
echo Weder builds\LordSurvival.exe noch Godot in tools\godot gefunden.
pause
