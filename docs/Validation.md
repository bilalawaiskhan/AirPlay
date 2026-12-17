# AirPlay validation record

The Phase 11 Release build passed with zero warnings and zero errors. The local run passed 82 unit tests and 49 SQL Server integration tests with no skips. The headless Edge journey passed using the Development provider on port 7265. Each run migrates fresh LocalDB databases. No existing application records are required.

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

The SQL fixture in `AccuracyAcrossLocalMidnightAndMonthEnd` covers 28 February and 1 March 2026 PKT. It places one booking before the range and one at the exclusive end. The five included bookings total 300 minutes. One cancellation and one no-show leave 180 confirmed or completed minutes. A recorded one-hour closure leaves 2,820 available minutes, producing 6.38% utilization. The Completed filter retains two bookings and 120 minutes. Separate unit tests cover overlapping closures and a zero denominator.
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

## Navigation and accessibility

Install the test-only packages with `npm.cmd install --prefix .local playwright-core axe-core@4 --ignore-scripts`. After building Release, run `./tests/Browser/Smoke.ps1 -Navigation` in PowerShell. This uses a new seeded LocalDB database. Run the original smoke script separately for unseeded onboarding.

The navigation check visits login, 11 student destinations and 14 admin destinations. It checks document overflow at 320, 390, 768 and 1280 CSS pixels, keyboard skip navigation, More menu activation, page headings, student navigation isolation and uncaught page errors. It runs axe-core WCAG 2.0 and 2.1 A/AA rules at 390 pixels for login and students and 1280 pixels for administrators. Automated results do not certify WCAG conformance or cover every expanded state.

## Limits
This run does not verify Google consent and callbacks with real credentials, external SMTP delivery, every production configuration, all post-match administrative actions, accessibility, load or multi-instance operation. The browser journey uses demo accounts. See PROGRESS.md for outstanding feature work.
