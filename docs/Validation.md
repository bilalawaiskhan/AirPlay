# AirPlay validation record

The Phase 10 Release build passed with zero warnings and zero errors. The local run passed 80 unit tests and 46 SQL Server integration tests with no skips. A separate headless Edge journey uses the Development provider on port 7265. Each run migrates fresh LocalDB databases. No existing application records are required.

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
| Recommendations and results | Weight bounds, preference ranking, goalkeeper split and team sizes, score syntax, CSV and XML encoding |

The browser suite caught a closure reason reused in a booking rejection. It now checks that the second action refuses a blank reason after a successful closure.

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

## Limits
This run does not verify Google consent and callbacks with real credentials, external SMTP delivery, every production configuration, all post-match administrative actions, accessibility, load or multi-instance operation. The browser journey uses demo accounts. See PROGRESS.md for outstanding feature work.
