@echo off
setlocal
cd /d "%~dp0"
if exist "%LOCALAPPDATA%\AirPlaySDK10\dotnet.exe" set "PATH=%LOCALAPPDATA%\AirPlaySDK10;%PATH%"
if not exist web\AirPlay.Web.dll goto fail
if not exist AirPlay.sql goto fail
if not exist DemoDatabase.txt (
    for /f %%D in ('powershell -NoProfile -Command "[guid]::NewGuid().ToString('N')"') do (
        sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -Q "CREATE DATABASE [AirPlayDemo_%%D]" || goto fail
        echo AirPlayDemo_%%D>DemoDatabase.txt
    )
)
findstr /r /x "AirPlayDemo_[a-f0-9][a-f0-9]*" DemoDatabase.txt >nul || goto fail
set /p DB=<DemoDatabase.txt
echo Testing database %DB%
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -I -d "%DB%" -i AirPlay.sql || goto fail
set "ConnectionStrings__AirPlay=Server=(localdb)\MSSQLLocalDB;Database=%DB%;Integrated Security=true;TrustServerCertificate=true"
set "ASPNETCORE_ENVIRONMENT=Development"
set "DOTNET_ENVIRONMENT=Development"
set "Demo=true"
set "SeedDemo=true"
set "Smtp__Host="
cd web
echo Open https://localhost:7264/login once the server starts.
dotnet AirPlay.Web.dll --urls https://localhost:7264 || goto fail
exit /b 0
:fail
echo Check the extracted package, LocalDB, sqlcmd, .NET 10 and HTTPS certificate.
pause
exit /b 1
