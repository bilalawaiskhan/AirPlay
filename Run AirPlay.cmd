@echo off
setlocal
cd /d "%~dp0" || goto failed
title AirPlay - Local demo
if exist "%LOCALAPPDATA%\AirPlaySDK10\dotnet.exe" (
    set "DOTNET_ROOT=%LOCALAPPDATA%\AirPlaySDK10"
    set "PATH=%LOCALAPPDATA%\AirPlaySDK10;%PATH%"
)
set "ASPNETCORE_ENVIRONMENT=Development"
set "DOTNET_ENVIRONMENT=Development"
set "Demo=true"
set "SeedDemo=true"
set "ConnectionStrings__AirPlay=Server=(localdb)\MSSQLLocalDB;Database=AirPlayAU;Integrated Security=true;TrustServerCertificate=true"
set "URL=https://localhost:7264"
curl.exe -kfs --noproxy "*" --max-time 3 "%URL%/login" | findstr /C:"Development access" >nul
if not errorlevel 1 (
    start "" "%URL%/login"
    exit /b 0
)
echo Preparing AirPlay and checking the AirPlayAU database...
dotnet tool restore || goto failed
dotnet build src\AirPlay.Web -c Release -v:q || goto failed
dotnet ef database update -p src\AirPlay.Infrastructure --configuration Release --no-build || goto failed
echo Keep this window open. Press Ctrl+C to stop AirPlay.
echo Login: %URL%/login
start "" /b powershell.exe -NoProfile -Command "foreach ($i in 1..60) { Start-Sleep 1; if (curl.exe -kfs --noproxy localhost --max-time 2 '%URL%/login' | Select-String -SimpleMatch 'Development access') { Start-Process '%URL%/login'; break } }"
dotnet run --project src\AirPlay.Web -c Release --no-build --no-launch-profile --urls "%URL%" || goto failed
exit /b 0

:failed
echo AirPlay could not start. Check the error above.
pause
exit /b 1
