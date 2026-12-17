@echo off
setlocal EnableExtensions
cd /d "%~dp0"
title Anime Duel - Godot Host

REM Start the local backend automatically if it is not already running.
powershell -NoProfile -Command "try { Invoke-WebRequest -UseBasicParsing http://127.0.0.1:8080/health -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }"
if not errorlevel 1 goto server_ready

echo Starting Anime Duel server...
start "Anime Duel Server" "%ComSpec%" /k ""%~dp0Start Anime Duel Server.bat""
set /a WAIT_COUNT=0

:wait_server
powershell -NoProfile -Command "try { Invoke-WebRequest -UseBasicParsing http://127.0.0.1:8080/health -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }"
if not errorlevel 1 goto server_ready
set /a WAIT_COUNT+=1
if %WAIT_COUNT% GEQ 30 goto server_timeout
timeout /t 1 /nobreak >nul
goto wait_server

:server_timeout
echo ERROR: The server did not start. Check the Anime Duel Server window.
pause
exit /b 1

:server_ready
set "GODOT_EXE=%GODOT_EXE%"
if not defined GODOT_EXE if exist "D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe" set "GODOT_EXE=D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe"
if not defined GODOT_EXE (
  echo Godot executable was not found automatically.
  set /p GODOT_EXE=Paste the full path to your Godot 4 executable: 
)
if not exist "%GODOT_EXE%" (
  echo ERROR: Could not find "%GODOT_EXE%"
  pause
  exit /b 1
)
start "Anime Duel - Godot Host" "%GODOT_EXE%" --path "%~dp0client\godot"
