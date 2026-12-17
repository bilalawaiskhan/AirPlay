# AirPlay | Final year project demonstration

Two groups want the same futsal court. One has a full squad and the other needs a goalkeeper. A paper register can record a time but cannot coordinate a simultaneous request, approval, recruitment and last-minute withdrawals. AirPlay gives the university one schedule and gives each organizer a separate roster. A confirmed booking reserves the court. Joining a game reserves a place on its roster.

## Prepare before the presentation

Start in a new PowerShell window at the extracted source root with the .NET 10 SDK and SQL Server LocalDB installed. Use a fresh database per rehearsal so tomorrow's match and yesterday's result move with the presentation date. The following commands preserve earlier rehearsals.

```powershell
$env:ConnectionStrings__AirPlay = "Server=(localdb)\MSSQLLocalDB;Database=AirPlayDemo_$([guid]::NewGuid().ToString('N'));Integrated Security=true;TrustServerCertificate=true"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:DOTNET_ENVIRONMENT = 'Development'
$env:Demo = 'true'
$env:SeedDemo = 'true'
dotnet restore
dotnet tool restore
dotnet build -c Release --no-restore
dotnet dev-certs https --trust
dotnet ef database update -p src/AirPlay.Infrastructure --configuration Release --no-build
dotnet run --project src/AirPlay.Web -c Release --no-build --no-launch-profile --urls https://localhost:7264
```

Keep the terminal open. Visit https://localhost:7264/login in separate browser profiles for Student, Admin and Player2. Two private windows can share cookies. Verify the names after switching. Use fictional details throughout. All scheduled times below are PKT. Stop with Ctrl+C and close the shell afterward.

## Eight-minute walkthrough

| Time | Presenter action | Evidence to point out |
| --- | --- | --- |
| 0–1 min | Sign in as Student. Open Profile and Recommendations. | The seeded winger prefers 15, 16 and 17. Explain a visible recommendation using the preferences. |
| 1–3 min | In Facilities choose South Court and an open hour two days ahead. Submit a match reservation. Check the same time as Player2. Approve in Admin → Bookings. | A pending hold already blocks competitors. The student can organize a match once confirmed. North Court uses immediate confirmation. |
| 3–4 min | As Student organize a private match on that reservation. Invite Player2. Accept in Player2's Inbox and open the match. | Show the joined roster and exchange a chat message. Separate this invitation from the Falcons club invitation in Student's Inbox. |
| 4–5 min | As Student join Player2's public Afternoon five on North Court tomorrow at 16:00. Switch to Player2 and balance the roster. | Contrast open discovery with the invitation flow. Identify the goalkeeper and compare side totals. |
| 5–6 min | As Student open Yesterday’s game. Mark attendance for Student and Player3 and enter a 2–2 result. Correct it to 3–2. | Attendance is recorded explicitly. Blue is listed first. No system clock changes are necessary. |
| 6–8 min | As Admin inspect Audit and Reports. Include yesterday through two days ahead, apply the filters and export Excel. | Trace the approval, inspect scheduled dates and explain why participant seats and booking counts differ. |

If a fixture is missing, check the database name and the two demo flags. Initialization skips databases with any existing users or venues. Start a new rehearsal to recreate fixtures. For first-time onboarding instead, omit seeding on a fresh database and follow the [manual walkthrough](Guide.md).

## Technical defense

- **Architecture and data.** Blazor Server handles interaction. Application policies score candidates and validate input. Infrastructure uses EF Core and SQL Server for transactions and history. A venue has many bookings. Each booking has at most one game. A seat belongs to a game or a persistent team. See the [relationships and workflow diagrams](Guide.md#data-model).
- **Correctness and privacy.** The server checks identity, current permissions, record status and ownership. SQL application locks serialize competing decisions even when a slot initially has no row. This limits throughput. Private game access and joined-only chat have separate checks.
- **AI methodology.** Eligibility comes first. With only sport and position known, a sport match and a position mismatch earn 25 of 45 possible points at default weights. Missing inputs reduce the denominator. Balancing evaluates 126 unique splits for ten players and prioritizes goalkeeper distribution, skill and then positions. These deterministic methods require no external model. A high score does not predict attendance.
- **Evaluation.** Show the [validation record](Validation.md) for automated role, overlap, race, roster and browser checks. The [ranking fixture](Guide.md#reproducing-the-ranking-evaluation) measures repeatability and local computation time. Student relevance, campus load and manual accessibility still need evaluation.
- **Next study.** Ask consenting students to judge their first five results independently. Compare relevance for new and returning users, then assess whether tuning the weights improves a held-out set. Before piloting, validate real Google callbacks, restore backups and measure concurrent booking latency on the intended host.
