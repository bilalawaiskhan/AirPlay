# AirPlay validation record

The Phase 12 Release build passed with zero warnings and zero errors. The local run passed 82 unit tests and 54 SQL Server integration tests with no skips. The headless Edge journey passed using the Development provider on port 7265. Each run migrates fresh LocalDB databases. No existing application records are required.

| Area | Verified cases |
| --- | --- |
| University accounts | Verified exact students.au.edu.pk domain, case handling, hosted domain, missing data, malformed addresses, lookalikes, duplicates, external email updates and Identity persistence |
| Profile and images | Required fields, skills, semester bounds, days, hour normalization, recognized sports and positions, image URL schemes, fake PNG rejection and valid upload |
| Facilities and reservations | Invalid hours, slot duration and limits, maintenance, blocked periods, pending holds, concurrent reservations, ownership, cancellation cutoff, release, expiry, self-approval rejection, unavailable and valid moves |
| Matches and teams | Eligible organizer, duplicate publication, capacity, concurrent joins, private access, approvals, expiry, conflicts, full invites, waitlist promotion, captain authority and transfer |
| Communication | Chat participation, blank messages, length and rate limits, private support tickets, empty announcements and replies, reminder worker repeat processing |
| Administration | Required decision reasons, separate action fields, invalid registration corrections, suspension, session invalidation, blocked login, reactivation, report download content |
| Phase 10 SQL | Joined-seat attendance corrections, result ownership and timing, personal totals, dashboard and history authorization, booking pauses, case closure, generated audit keys, audit edit and deletion rejection |
| Phase 10 Edge | Campus overview, student history, private case assignment and closure, booking pause and early restoration |
| Phase 11 reports | Admin authorization, daily and weekly charts, combined filters, monthly totals, feedback scope, utilization, CSV escaping, typed workbook round trip and filtered downloads in Edge |
| Recommendations and results | Weight bounds, preference ranking, goalkeeper split and team sizes, score syntax, CSV and XML encoding |
| Phase 12 authorization | Missing and expired claims, changed security stamps, revoked administrator access, private chat reports after removal, hidden messages and cancelled bookings |
| Phase 12 contention | One winner among six booking contenders, one remaining match place among five invitation acceptances and four unique expiry notices after three concurrent worker ticks |
| Phase 12 seeded Edge | Public join and leave, draft retention, loss of chat access after leaving, team invitation decline, notification reads, announcement publish and withdrawal, report reset, organizer attendance changes and score entry, administrator corrections |
| Sports Office identity integrity | Canonical card formats, malformed and overlength cards, futsal lookup despite separators, changed student card refused at manager verification, owner identity stability during active requests |
| Equipment contention | Two concurrent manager issue actions compete for one basketball; one commits and stock remains zero |
| Transition authority | A forged caller-supplied admin flag cannot mark a booking no-show; backend re-reads the actor's persisted role |
| SQL equipment integrity | Database check constraints reject negative/inconsistent basketball stock and unrecognized issue states |

The SQL fixture in `AccuracyAcrossLocalMidnightAndMonthEnd` covers 28 February and 1 March 2026 PKT. It places one booking before the range and one at the exclusive end. The five included bookings total 300 minutes. One cancellation and one no-show leave 180 confirmed or completed minutes. A recorded one-hour closure leaves 2,820 available minutes, producing 6.38% utilization. The Completed filter retains two bookings and 120 minutes. Separate unit tests cover overlapping closures and a zero denominator.

## Database and performance review

Booking overlap checks run under a transaction-owned application lock in the write paths. The unique booking per match and player per roster indexes complement the interval and single-roster check constraints. The lock serializes unrelated writes too. Measure contention under representative traffic before increasing deployment size.

The additive ScheduleIndexes migration indexes booking start and end plus non-null seat expiration times. Verify index selection with actual SQL execution plans on deployment data. EF reported no outstanding model changes. No database reset was used.

The reminder worker now loads due match memberships in a single projection. WorkerQueryTests uses an EF command interceptor on a fresh LocalDB database. The first tick issued five reader commands for both one and twenty due matches with one joined member each. A second tick produced no duplicates. This scenario excludes announcements and pending reservation expiry. Command counts do not measure production latency. The 12-second portal refresh still reloads multiple lists and administrative reports.

The browser suite caught a closure reason reused in a booking rejection. It now checks that the second action refuses a blank reason after a successful closure.

## Sports Office audit follow-up

University card numbers are stored in canonical uppercase alphanumeric form (formatting separators are ignored), with a 32-character limit. Futsal submissions resolve cards to exactly one active STUDENT account. Managers must re-check that account and card still match when verifying. Students cannot change their card while it is attached to a pending/confirmed booking or an open/issued basketball request. The application lock serializes equipment issue operations; the concurrent final-item test confirms exactly one issue succeeds.

Latest run: .NET 10.0.405 Release build passed with zero warnings/errors; `dotnet test -c Release -m:1` passed 156/156 (69 SQL integration, 87 unit; no skipped tests). The Sports Office Edge smoke journey passed onboarding, manager card verification, the futsal minimum and basketball issue/return. Seeded navigation checked five student destinations, twelve administrator destinations and manager authorization. EF reports no pending model changes. Existing AirPlayAU accepted additive migrations and was already current; no reset occurred. NuGet and npm vulnerability scans found no vulnerable packages. These checks do not prove every one of the pasted audit's 500 checklist bullets; notably real Google consent, external registry identity validation, manual assistive technology, broad malicious-input fuzzing (the added corpus is 256 deterministic malformed PNG samples), account-scale performance, multi-instance contention, and exhaustive UI combinations remain untested.

The isolated `scripts/VerifyDelivery.ps1` run passed before the final audit additions: Release build (zero warnings/errors), then-current tests, idempotent SQL applied twice to a new LocalDB database, EF update, publish file scan, Production `/health` and `/login`, and `/demo` denied with Development flags set. SQL Server emitted maximum-key-length warnings for ASP.NET Identity keys and the basketball issue index. The verifier database is retained. The final 156-test and browser checks passed after additions; AirPlayAU was migrated additively and not reset.

## Input conventions
Optional profile preferences use comma-separated tokens. Days use Mon through Sun. Hours use local whole hours 0–23. Match types use the four options in the specification. Scores use two nonnegative integers separated by a hyphen, en dash or colon. Administrative registration corrections accept unique numeric values up to 32 digits. The default maximum on-field roster is players per side multiplied by sides, with substitutes counted separately.

## Reproduction
Run from the repository root after restoring packages and tools per README.md.

```powershell
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
powershell -NoProfile -ExecutionPolicy Bypass -File tests/Browser/Smoke.ps1
```

The browser test requires Edge, Node, Playwright Core under .local and LocalDB. The process-only execution policy override is needed on systems that block local scripts. Test databases are retained.

## Navigation and accessibility

Install the test-only packages with `npm.cmd install --prefix .local playwright-core axe-core@4 --ignore-scripts`. After building Release, run `./tests/Browser/Smoke.ps1 -Navigation` in PowerShell. This uses a new seeded LocalDB database. Run the original smoke script separately for unseeded onboarding.

The navigation check visits login, 11 student destinations and 14 admin destinations. It checks document overflow at 320, 390, 768 and 1280 CSS pixels, keyboard skip navigation, More menu activation, page headings, student navigation isolation and uncaught page errors. It runs axe-core WCAG 2.0 and 2.1 A/AA rules at 390 pixels for login and students and 1280 pixels for administrators. Automated results do not certify WCAG conformance or cover every expanded state.

The initial run reported 26 instances of contrast and accessible-name issues on shared controls. The final run reported zero violations in the selected rules and no document overflow. The completed match in the optional demo fixture exercised all four attendance states, a 2–2 draw and a 3–2 correction. The ordinary onboarding journey uses a separate empty database. A source inventory found no stock Counter, WeatherForecast, Class1 or sample HTTP template files to remove.

## Limits
The browser journeys use demo accounts. Real Google consent and callbacks, external SMTP delivery, exhaustive combinations of control states, manual screen-reader checks, production load and multi-instance operation remain unverified. See PROGRESS.md for outstanding feature work.
