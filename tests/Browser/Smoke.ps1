param([switch]$Navigation)
$ErrorActionPreference='Stop'
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo='true'
$env:SeedDemo=if($Navigation){'true'}else{'false'}
$env:ConnectionStrings__AirPlay='Server=(localdb)\MSSQLLocalDB;Database=AirPlayBrowser_'+[guid]::NewGuid().ToString('N')+';Integrated Security=true;TrustServerCertificate=true'
dotnet dev-certs https
dotnet ef database update -p src/AirPlay.Infrastructure --configuration Release --no-build
if($LASTEXITCODE){throw 'Cannot migrate'}
$app=Start-Process dotnet -ArgumentList 'bin/Release/net10.0/AirPlay.Web.dll','--urls','https://localhost:7265' -WorkingDirectory src/AirPlay.Web -RedirectStandardOutput .local/web.log -RedirectStandardError .local/error.log -WindowStyle Hidden -PassThru
try {
    $deadline = (Get-Date).AddSeconds(60)
    do {
        if ($app.HasExited -or (Get-Date) -gt $deadline) { throw 'App failed to start. See .local/error.log and .local/web.log' }
        Start-Sleep -Milliseconds 500
    } until (Select-String -Path .local/web.log -SimpleMatch 'Application started.' -Quiet)
    if ($Navigation) { node tests/Browser/Navigation.cjs } else { node tests/Browser/Browser.cjs }
    if ($LASTEXITCODE) { throw 'Browser checks failed' }
} finally {
    if (!$app.HasExited) { Stop-Process -Id $app.Id }
}
