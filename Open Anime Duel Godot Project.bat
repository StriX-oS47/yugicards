@echo off
setlocal
cd /d "%~dp0"
set "GODOT_EXE=%GODOT_EXE%"
if not defined GODOT_EXE if exist "D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe" set "GODOT_EXE=D:\Godot_v4.8-stable_win64\Godot_v4.8-stable_win64.exe"
if not defined GODOT_EXE (
  echo Godot executable was not found automatically.
  echo.
  set /p GODOT_EXE=Paste the full path to your Godot 4 executable: 
)
if not exist "%GODOT_EXE%" (
  echo ERROR: Could not find "%GODOT_EXE%"
  pause
  exit /b 1
)
start "Anime Duel - Godot" "%GODOT_EXE%" --editor --path "%~dp0client\godot"
