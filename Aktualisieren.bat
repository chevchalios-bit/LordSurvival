@echo off
rem LordSurvival aktualisieren: neuesten Stand holen, Modelle importieren, Spiel neu bauen
cd /d "%~dp0"
echo [1/4] Neuesten Stand von GitHub holen ...
git pull
if errorlevel 1 (
  echo git pull ist fehlgeschlagen. Bitte die Meldung oben an Claude schicken.
  pause
  exit /b 1
)
set GODOT=
for /d %%G in ("tools\godot\Godot_v4.7.2-stable_mono_win64*") do (
  if exist "%%G\Godot_v4.7.2-stable_mono_win64_console.exe" set GODOT=%%G\Godot_v4.7.2-stable_mono_win64_console.exe
)
if "%GODOT%"=="" for /d %%G in ("tools\godot\Godot_v4.7.2-stable_mono_win64*") do (
  if exist "%%G\Godot_v4.7.2-stable_mono_win64.exe" set GODOT=%%G\Godot_v4.7.2-stable_mono_win64.exe
)
if "%GODOT%"=="" (
  echo Godot in tools\godot nicht gefunden.
  pause
  exit /b 1
)
echo [2/4] Neue Modelle und Texturen importieren (beim ersten Mal einige Minuten) ...
"%GODOT%" --headless --path game --import
echo [3/4] C#-Code bauen ...
"%GODOT%" --headless --path game --build-solutions --quit
echo [4/4] Spiel exportieren nach builds\LordSurvival.exe ...
if not exist builds mkdir builds
"%GODOT%" --headless --path game --export-release "Windows Desktop" "%~dp0builds\LordSurvival.exe"
if errorlevel 1 (
  echo Export fehlgeschlagen. Die alte .exe wird umbenannt, Spielen.bat startet dann direkt aus dem Projekt.
  if exist builds\LordSurvival.exe move /y builds\LordSurvival.exe builds\LordSurvival_alt.exe >nul
)
echo.
git log -1 --format="Stand: %%h %%s"
echo Fertig. Jetzt Spielen.bat starten.
pause
