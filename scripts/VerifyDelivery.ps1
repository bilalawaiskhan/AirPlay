# Run in a new PowerShell process from a clean source checkout.
$ErrorActionPreference = 'Stop'
Set-Location "$PSScriptRoot\.."
function Invoke-Checked([scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE) { throw "Command failed: $Command" }
}

$id = [guid]::NewGuid().ToString('N')
$database = "AirPlayDelivery_$id"
$env:ConnectionStrings__AirPlay = "Server=(localdb)\MSSQLLocalDB;Database=$database;Integrated Security=true;TrustServerCertificate=true"
$out = (New-Item -ItemType Directory -Path ".local\delivery-$id").FullName
$web = "$out\web"
Write-Host "Delivery directory $out"
Invoke-Checked { dotnet restore }
Invoke-Checked { dotnet tool restore }
Invoke-Checked { dotnet build -c Release --no-restore -m:1 -v:q }
Invoke-Checked { dotnet test -c Release --no-build -m:1 }
$ef = @('-p','src/AirPlay.Infrastructure','--configuration','Release','--no-build')
Invoke-Checked { dotnet ef migrations has-pending-model-changes @ef }
Invoke-Checked { dotnet ef migrations script --idempotent @ef -o "$out\AirPlay.sql" }
# Only ever create a new database. Exercise the shipped SQL twice, then verify EF agrees.
Invoke-Checked { sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -Q "CREATE DATABASE [$database]" }
1..2 | ForEach-Object {
    Invoke-Checked { sqlcmd -S '(localdb)\MSSQLLocalDB' -d $database -E -b -I -i "$out\AirPlay.sql" }
}
Invoke-Checked { dotnet ef database update @ef }
Invoke-Checked { dotnet publish src/AirPlay.Web -c Release --no-build -o $web }
if (Get-ChildItem $web -Recurse -Force -Include App_Data,*.pfx,*.pem,*.key,*.mdf,*.ldf,.env*,secrets.json,appsettings.Local.json) {
    throw 'Unexpected private files in publish directory'
}

$env:ASPNETCORE_ENVIRONMENT = $env:DOTNET_ENVIRONMENT = 'Production'
# Prove that even stale local demo flags cannot enable development access.
$env:Demo = $env:SeedDemo = 'true'
foreach ($key in 'Google__ClientId','Google__ClientSecret','Smtp__Host') {
    [Environment]::SetEnvironmentVariable($key, $null, 'Process')
}
$url = 'https://localhost:7266'
Invoke-Checked { dotnet dev-certs https --check }
$app = Start-Process dotnet -ArgumentList 'AirPlay.Web.dll','--urls',$url -WorkingDirectory $web -RedirectStandardOutput "$out\host.log" -RedirectStandardError "$out\error.log" -WindowStyle Hidden -PassThru
try {
    $deadline = (Get-Date).AddSeconds(60)
    do {
        if ($app.HasExited -or (Get-Date) -gt $deadline) { throw "Check host.log and error.log in $out" }
        Start-Sleep -Milliseconds 500
    } until (Select-String -Path "$out\host.log" -SimpleMatch -Pattern 'Application started.' -Quiet)
    Invoke-Checked { curl.exe -kfsS "$url/health" }
    $login = Invoke-Checked { curl.exe -kfsS "$url/login" }
    if ($login -match 'Development access' -or !($login -match 'awaiting configuration')) { throw 'Unexpected login options' }
    $status = Invoke-Checked { curl.exe -ksS -o NUL -w '%{http_code}' -X POST "$url/demo" }
    if ($status -ne '404') { throw "Unexpected demo response $status" }
    Invoke-Checked { sqlcmd -S '(localdb)\MSSQLLocalDB' -d $database -E -b -Q "IF EXISTS (SELECT 1 FROM AspNetUsers) THROW 51000, 'Unexpected users', 1" }
    Write-Host "Production checks passed on $database"
} finally {
    if (!$app.HasExited) { Stop-Process -Id $app.Id }
}
