$ErrorActionPreference='Stop'
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo='true'
$env:ConnectionStrings__AirPlay='Server=(localdb)\MSSQLLocalDB;Database=AirPlayBrowser_'+[guid]::NewGuid().ToString('N')+';Integrated Security=true;TrustServerCertificate=true'
dotnet dev-certs https
dotnet ef database update -p src/AirPlay.Infrastructure --configuration Release --no-build
if($LASTEXITCODE){throw 'Cannot migrate'}
$app=Start-Process dotnet -ArgumentList 'bin/Release/net10.0/AirPlay.Web.dll','--urls','https://localhost:7265' -WorkingDirectory src/AirPlay.Web -RedirectStandardOutput .local/web.log -RedirectStandardError .local/error.log -WindowStyle Hidden -PassThru
try{Start-Sleep 4; node tests/Browser/Browser.cjs; if($LASTEXITCODE){throw 'Browser checks failed'}}finally{if(!$app.HasExited){Stop-Process -Id $app.Id}}
