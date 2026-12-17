@echo off
setlocal
cd /d "%~dp0"
title Anime Duel - Server

echo ============================================
echo             ANIME DUEL SERVER
echo ============================================
echo.
where dotnet >nul 2>nul
if errorlevel 1 (
  echo ERROR: .NET SDK was not found.
  echo Install the .NET 10 SDK, then run this launcher again.
  echo https://dotnet.microsoft.com/download/dotnet/10.0
  echo.
  pause
  exit /b 1
)

echo Checking .NET SDK...
dotnet --list-sdks
echo.
echo Starting the Anime Duel server...
echo Health check: http://127.0.0.1:8080/health
echo Keep this window open while the server is running.
echo Press Ctrl+C here to stop the server.
echo.
dotnet run --project "%~dp0server\AnimeDuel.Server\AnimeDuel.Server.csproj" --no-launch-profile
set EXITCODE=%ERRORLEVEL%
echo.
echo Server stopped (exit code %EXITCODE%).
pause
exit /b %EXITCODE%
