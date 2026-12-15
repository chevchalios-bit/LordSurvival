@echo off
rem LordSurvival aktualisieren: neuesten Stand holen, Modelle importieren, Spiel neu bauen
rem git pull kann diese Datei waehrend des Laufs ersetzen; deshalb laeuft sie aus einer Kopie im Temp-Ordner.
if /i not "%~1"=="--kopie" (
  copy /y "%~f0" "%TEMP%\LordSurvival_Aktualisieren.bat" >nul
  call "%TEMP%\LordSurvival_Aktualisieren.bat" --kopie "%~dp0"
  exit /b
)
set "ROOT=%~2"
cd /d "%ROOT%"
title LordSurvival aktualisieren
color 07
echo [0/3] Spielstaende sichern ...
powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%tools\aktualisieren_hilfe.ps1" -Sichern
echo [1/3] Neuesten Stand von GitHub holen ...
rem Nur-lokale Ordner/Dateien gehoeren in .git\info\exclude (nicht versioniert), nicht in .gitignore.
rem So blockiert eine lokale .gitignore-Aenderung kuenftig nicht mehr den Pull.
rem Endet exclude ohne Zeilenumbruch, wuerde der erste neue Eintrag an die letzte Zeile angehaengt: vorher Umbruch sicherstellen.
powershell -NoProfile -Command "$p='.git\info\exclude'; if ((Test-Path $p) -and ((Get-Content $p -Raw) -notmatch '\n$')) { Add-Content -Encoding ascii $p '' }"
for %%E in (/_geheim/ /_werkzeug/ /_claude_code/ /CLAUDE.local.md /_sicherung_git/ /builds/ /game/.godot/) do (
  findstr /x /c:"%%E" ".git\info\exclude" >nul 2>&1 || echo %%E>>".git\info\exclude"
)
git pull
if "%ERRORLEVEL%"=="0" goto pull_ok
rem Pull blockiert: lokale Aenderungen beiseitelegen (git stash, nichts wird geloescht), dann neuer Versuch.
rem a) geaenderte versionierte Dateien im ganzen Projekt (z. B. .gitignore, export_presets.cfg, project.godot)
rem Nicht versionierte Dateien (eigene Arbeit, neue Quelltexte, Godot-Dateien) werden NIE beiseitegelegt (Ober-QS 10.12.).
rem Blockiert eine davon den Pull, bricht das Skript mit der Dateiliste ab und aendert nichts.
echo Lokale Aenderungen blockieren das Aktualisieren. Sichere sie im Stash "auto vor Aktualisierung" ...
git stash push -m "auto vor Aktualisierung %DATE% %TIME% (geaenderte Dateien)"
git pull
if "%ERRORLEVEL%"=="0" goto pull_ok
set "FEHLER=git pull ist fehlgeschlagen. Bitte die Meldung oben an Claude schicken. Gesicherte Aenderungen: git stash list"
goto fehler
:pull_ok
set GODOT=
for /d %%G in ("tools\godot\Godot_v4.7.2-stable_mono_win64*") do (
  if exist "%%G\Godot_v4.7.2-stable_mono_win64_console.exe" set GODOT=%%G\Godot_v4.7.2-stable_mono_win64_console.exe
)
if "%GODOT%"=="" for /d %%G in ("tools\godot\Godot_v4.7.2-stable_mono_win64*") do (
  if exist "%%G\Godot_v4.7.2-stable_mono_win64.exe" set GODOT=%%G\Godot_v4.7.2-stable_mono_win64.exe
)
if "%GODOT%"=="" (
  set "FEHLER=Godot in tools\godot nicht gefunden."
  goto fehler
)
echo [2/3] Neue Modelle und Texturen importieren (beim ersten Mal einige Minuten) ...
rem Godot stuerzt beim Import neuer Schriften manchmal ab (0xC0000005, negativer Fehlercode): bis zu 3 Versuche
set TRY=0
:import
set /a TRY+=1
"%GODOT%" --headless --verbose --path game --import >"%TEMP%\ls_import.log" 2>&1
if not "%ERRORLEVEL%"=="0" (
  echo Import abgebrochen mit Fehlercode %ERRORLEVEL%, Versuch %TRY% von 3.
  if %TRY% LSS 3 goto import
  set "FEHLER=Import ist dreimal abgestuerzt. Protokoll: %TEMP%\ls_import.log"
  goto fehler
)
echo [3/3] Code bauen und Spiel exportieren nach builds\LordSurvival.exe ...
if not exist builds mkdir builds
rem alte Exe beiseite legen, damit nie unbemerkt ein alter Stand startet
if exist builds\LordSurvival.exe move /y builds\LordSurvival.exe builds\LordSurvival_alt.exe >nul
set TRY=0
:export
set /a TRY+=1
"%GODOT%" --headless --verbose --path game --export-release "Windows Desktop" "%ROOT%builds\LordSurvival.exe" >"%TEMP%\ls_export.log" 2>&1
if not "%ERRORLEVEL%"=="0" (
  echo Export abgebrochen mit Fehlercode %ERRORLEVEL%, Versuch %TRY% von 3.
  if %TRY% LSS 3 goto export
)
if not exist builds\LordSurvival.exe (
  powershell -NoProfile -Command "Get-Content '%TEMP%\ls_export.log' -Tail 15"
  set "FEHLER=Export fehlgeschlagen (letzte Zeilen oben, ganzes Protokoll: %TEMP%\ls_export.log). Spielen.bat startet dann direkt aus dem Projekt."
  goto fehler
)
for /f "usebackq delims=" %%V in (`powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%tools\aktualisieren_hilfe.ps1" -Version`) do set "VERSION=%%V"
color 2F
echo.
echo ==============================================================
echo   FERTIG: LordSurvival Version %VERSION%
for %%F in (builds\LordSurvival.exe) do echo   Neue Exe vom %%~tF
git log -1 --format="  Stand: %%h %%s"
echo ==============================================================
echo.
rem Aenderungen dieser Version zeigen und einmal je Version an Discord schicken
powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%tools\aktualisieren_hilfe.ps1" -Aenderungen
echo.
echo Jetzt Spielen.bat starten.
pause
exit /b 0

:fehler
color 4F
echo.
echo ==============================================================
echo   FEHLER: %FEHLER%
echo ==============================================================
echo.
pause
exit /b 1
