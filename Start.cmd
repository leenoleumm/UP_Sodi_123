@echo off
setlocal
cd /d "%~dp0"
dotnet build UP_Sodi_123.sln -c Debug --no-incremental || goto error
start "GG.MOW API" /D "%CD%\Server" dotnet "bin\Debug\net8.0\Server.dll"
for /l %%i in (1,1,60) do (
  curl.exe -fsS --noproxy "*" http://127.0.0.1:5094/ >nul 2>nul && goto ready
  timeout /t 1 /nobreak >nul
)
:error
echo Check README.md and the API window.
pause
exit /b 1
:ready
start "" "%CD%\UP_Sodi_123\bin\Debug\net48\UP_Sodi_123.exe"
