# AirPlay
Air University futsal booking, player discovery and administration. .NET 10 Blazor Interactive Server, ASP.NET Core Identity, EF Core and SQL Server. The complete requirements are in PROJECT_SPEC.md. See PROGRESS.md for tested scope and known gaps.

## Windows quick start
Use the .NET 10 SDK, a current .NET 10 runtime and SQL Server LocalDB (MSSQLLocalDB). Open PowerShell at the solution root.

```powershell
dotnet restore
dotnet tool restore
dotnet build
dotnet dev-certs https --trust
dotnet ef database update -p src/AirPlay.Infrastructure
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Demo='true'
dotnet run --project src/AirPlay.Web --no-build --urls https://localhost:7264
```

For optional fictional data set `$env:SeedDemo='true'` before launching with Demo enabled. This only seeds when both users and venues are empty. It creates three fictional students, two venues, a team invitation, a public game tomorrow and a completed game for testing attendance and results. Skip it to demonstrate onboarding manually. Roles are initialized at startup after migrations.

Open https://localhost:7264. Development sign-in is opt-in and intended for loopback on a disposable database only. Use Admin first, then Facilities and Manage facility. Set a name and save the defaults to create a ten-player futsal venue. Use separate browser profiles for Student and Player2. Each needs a department, degree and semester. See [demo and design notes](docs/Guide.md). Remove Demo from the environment when done. Never share a demo database with production.

LocalDB defaults to AirPlayAU. To use another instance set ConnectionStrings__AirPlay before both migration and launch. For example with local Express and Windows authentication use `Server=.\SQLEXPRESS;Database=AirPlayAU;Integrated Security=true;TrustServerCertificate=true` for development. The EF design factory uses this environment variable or LocalDB. Do not put passwords in tracked settings. If SQL startup fails check SqlLocalDB info, database permissions and the connection used for migrations. If assets are missing restore again after adding Razor files. Check /health for database connectivity.

## Google
Create a Google Cloud OAuth web client, configure the consent screen and allow email and profile scopes. Use https://localhost:7264/signin-google as the exact development redirect and register the production HTTPS equivalent separately. Set Google:ClientId, Google:ClientSecret and Admins:0 in the Web project's .NET user secrets (dotnet user-secrets set with --project src/AirPlay.Web). Use an explicit owner-approved verified address per Admins index. With no entries there is no Google administrator. All verified accounts, including administrators, must use the exact @students.au.edu.pk domain and matching Google hosted domain when supplied. An administrator allowlist entry never overrides this check. External provider keys bind logins. Duplicate email identities are refused. Role changes apply at login. For immediate revocation suspend the account, invalidate sessions and restart outstanding circuits. Credentials and consent remain external.

## Verify and deploy
Run `dotnet test` with LocalDB available. Integration runs migrate a new AirPlayTest_GUID database each time. Browser smoke runs use AirPlayBrowser_GUID. These are retained for inspection. No automated deletion of databases. See docs/Guide.md for the browser test.
Generate reviewed SQL with `dotnet ef migrations script --idempotent -p src/AirPlay.Infrastructure -o AirPlay.sql`. Back up the target and test restoration before applying with a separate migration principal. Publish with `dotnet publish src/AirPlay.Web -c Release -o .local/publish`. Install the matching patched IIS Hosting Bundle, enable WebSockets, bind TLS and configure a dedicated app pool identity. Set ASPNETCORE_ENVIRONMENT=Production, ConnectionStrings__AirPlay with encrypted SQL and trusted certificate, Google__ClientId, Google__ClientSecret and Admins__0 from protected host configuration. Grant runtime database rights only for application reads and writes and application locks. Persist protected ASP.NET data protection keys under the app identity with its profile loaded. Restrict access to keys and backups. Keep IIS running for scheduled work, monitor logs and /health, and schedule SQL backups. Use one instance with persistent storage. Keep App_Data persistent and accessible only to the app identity for PNG uploads. HTTPS image URLs also work. No public deployment has been performed.

## Optional mail
Set Smtp__Host, Smtp__Port (default 587), Smtp__From and, when required, Smtp__Username and Smtp__Password via secrets. STARTTLS is required. The worker checks once per minute for opted-in users with confirmed email and new notifications less than one hour old. Development identities are excluded. Mail carries a generic inbox alert. The database records the SMTP handoff, not downstream delivery. Inspect Failed and Claimed records manually after an outage. They are not retried automatically to avoid duplicate sends.

## Test environment notes
PowerShell can block local scripts. After reviewing tests/Browser/Smoke.ps1 a process-only invocation is `powershell -NoProfile -ExecutionPolicy Bypass -File tests/Browser/Smoke.ps1`. This does not change machine policy. Tests use isolated databases and retain uploaded test images in the ignored App_Data folder. The server requires a running LocalDB instance and a free HTTPS port 7264. The demo user names are fixed for local testing only.


See [validation coverage and test instructions](docs/Validation.md) for the latest Release checks.
Interface previews include the [sign-in page](docs/previews/signin.jpg), [desktop dashboard](docs/previews/desktop.jpg), [mobile dashboard](docs/previews/mobile.jpg) and [reservation review](docs/previews/calendar.jpg). Secondary navigation is under More. The bundled DM Sans font license is in src/AirPlay.Web/wwwroot/dm-sans-license.txt.

## Final delivery
See the [local test checklist](docs/TestIt.md) and [FYP demo](docs/Demonstration.md). Run `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/VerifyDelivery.ps1` from a clean checkout with LocalDB, sqlcmd, curl, a development HTTPS certificate and free port 7266. Output goes to .local/delivery-* . Use sqlcmd with `-b -I` for filtered indexes. Deploy only the web directory. Keep RunDemo.cmd local.

## Sports Office workflows
All submitted court requests remain Pending for a Sports Court Manager decision. Students register one unique university card number in Profile. Futsal owners add group card numbers to the pending request. Managers verify every card and can approve only after eight distinct cards are on file. Table Tennis and Badminton each require one verified card. Basketball is equipment issued at the Sports Office, not a court booking. An Admin authorizes manager accounts in Players and manages inventory in Equipment. Existing installations receive additive migrations on startup. Take a database backup before upgrading.
