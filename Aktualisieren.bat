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
echo [1/3] Neuesten Stand von GitHub holen ...
git pull
if not "%ERRORLEVEL%"=="0" (
  rem Meist blockieren von Godot erzeugte .import/.uid-Dateien unter game den Pull.
  rem Sie werden nur im Ordner game gesichert und beiseitegelegt (git stash, nichts wird geloescht), dann neuer Versuch.
  echo Lokale Godot-Dateien blockieren das Aktualisieren. Sichere sie im Stash "auto vor Aktualisierung" ...
  git stash push --include-untracked -m "auto vor Aktualisierung %DATE% %TIME%" -- game
  git pull
)
if not "%ERRORLEVEL%"=="0" (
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
echo [2/3] Neue Modelle und Texturen importieren (beim ersten Mal einige Minuten) ...
rem Godot stuerzt beim Import neuer Schriften manchmal ab (0xC0000005, negativer Fehlercode): bis zu 3 Versuche
set TRY=0
:import
set /a TRY+=1
"%GODOT%" --headless --verbose --path game --import >"%TEMP%\ls_import.log" 2>&1
if not "%ERRORLEVEL%"=="0" (
  echo Import abgebrochen mit Fehlercode %ERRORLEVEL%, Versuch %TRY% von 3.
  if %TRY% LSS 3 goto import
  echo Import ist dreimal abgestuerzt. Protokoll: %TEMP%\ls_import.log
  pause
  exit /b 1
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
  echo Export fehlgeschlagen. Protokoll: %TEMP%\ls_export.log
  echo Spielen.bat startet dann direkt aus dem Projekt. Bitte die letzten Zeilen des Protokolls an Claude schicken.
  pause
  exit /b 1
)
for %%F in (builds\LordSurvival.exe) do echo Neue Exe: %%~tF
echo.
git log -1 --format="Stand: %%h %%s"
echo Fertig. Jetzt Spielen.bat starten.
pause
