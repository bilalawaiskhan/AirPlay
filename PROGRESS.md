# AirPlay delivery record
Read PROJECT_SPEC.md for the full acceptance checklist and README.md for setup. This is a working local build with open acceptance items. No public deployment.

## Implementation plan and outcomes
Follow the ordered tasks in section 40. For each change restore as needed, build, run the relevant unit suite and run SQL tests after changes to workflow rules. Test affected screens against a fresh schema. The initial build required NuGet access outside the sandbox. The installed 10.0.302 SDK supports net10.0. Packages were updated from flagged versions to 10.0.16. NuGet restore and the debug build succeeded with no warnings. No production load or penetration testing has been conducted.

1. Foundation built. Four source projects, two xUnit projects, local dotnet-ef manifest, configuration via environment and user secrets.
2. Identity, external Google flow, explicit admin allowlist, opt-in local demo login, schema and seeds built. Initial, InvitationTracking and NotificationPreferences migrations applied to AirPlayAU and fresh SQL test instances. Live Google consent and callback require credentials.
3. Responsive Blazor shell built. First browser runs revealed a missing runtime script. RequiresAspNetWebAssets, MapStaticAssets and the fingerprint-aware asset reference fixed it.
4. Student profiles, sport and facility settings, closures and PNG uploads built. PNG rejection covered by unit tests. Headless Edge submitted a valid PNG.
5. Calendar and reservation service built. Transaction-owned SQL app lock serializes competing writes. Concurrency, adjacent slots, rollback on failed reschedule, daily limit, owner cancellation, approval holds, rejection, maintenance and expiry exercised on LocalDB.
6. Match publication, join and approval, invitation-only access, capacity, waitlist promotion and substitution implemented. SQL tests exercise concurrent join, duplicate, full match and cancellation. Browser tested a private invitation.
7. Teams, discovery, invitation decisions, limits, membership requests, archival and captain transfer built. SQL checks include unauthorized removal and transfer. Current invitation fields retain the most recent invitation for each roster membership.
8. Persisted inbox, authenticated chat, reminders, scheduled bulletins and expiry worker built. Idempotence verified for expired holds and announcement dispatch. Blazor circuits receive local refresh hints with a 12-second fallback. Optional SMTP is implemented but external delivery requires configuration and verification.
9. Weighted content ranking, time recommendations, dismissal, feedback and deterministic sides built. Ranking, missing data and balanced goalkeepers covered by unit tests. No trained model or human relevance evaluation.
10. Attendance, results, suspensions, account corrections, support and audit views built. Role checks and security stamp revalidation protect server actions. Further end-to-end moderation and post-match verification pending.
11. SQL aggregated booking reports, charts, CSV, Excel XML, printing and filters built. Browser tested file content for a real test venue. Utilization denominator uses current nominal hours and does not reconstruct historical closures.
12. Latest xUnit run on LocalDB passed 11 unit tests and 1 multi-step integration test. Browser tests covered admin and student demo login, facility creation, profile completion, booking, match creation, chat, team creation, private invitation acceptance, membership approval, CSV and Excel XML. Additional tests passed closure and reopening, booking approval, student cancellation, participant chat reads and sign-out. The measured 390 px student view had no horizontal overflow.
13. Release publish succeeded and EF reported no pending model changes. Deployment, demonstration and engineering notes prepared. See docs/Guide.md.

## Remaining acceptance work
- Configure and verify real Google sign-in, account denial and admin provisioning. Configure a production host, patched shared runtime, SQL credentials, durable keys and backups. Configure and test SMTP if email is desired.
- Full accessibility, device, production load and security review, all negative cases in section 36, worker restart and parallel instance tests are outstanding. Large lists are bounded, without comprehensive paging. Circuit refresh cost and serialized writes need measurement before campus-wide use.
- UI and workflow gaps include advanced discovery filters, full historical invitation records, match drafts, organizer transfer, granular restrictions, no-show escalation, per-event notification preferences, full notification deep links and complete report breakdowns. Some requirements are represented by combined tabs. See PROJECT_SPEC.md sections 11–30 for the complete target.
- Add retention for orphan files, test all administrative transitions, refine registration formatting, strengthen feedback evaluation, and review report accuracy for changed operating schedules. Review session expiry for long-lived circuits. Do not treat the current demo as production sign-off.

## Published Release check
Ran the published application on loopback using fresh SQL Server LocalDB databases. Development displayed the optional seeded match recommendation. Production redirected anonymous requests to login and returned 404 for POST /demo even with Demo configured. Database health checks passed. A repeat unseeded browser test passed through logout. Test servers were stopped. The ignored .local folder contains tool caches and published output. Isolated AirPlayBrowser_* and AirPlayTest_* databases were retained. No credentials were included in source control.

## Registration validation update
Only verified @students.au.edu.pk addresses are eligible for registration and sign-in, including allowlisted administrators. Both Google domain checks and Identity validation precede persistence. Cookies and active circuits recheck account eligibility. Demo accounts use synthetic student addresses and remain excluded from SMTP. Existing development fixtures are upgraded only through their bound Demo login.
Release build passed with no warnings. All 25 unit and 2 SQL integration tests passed. The Edge smoke run on 7265 passed, including the domain notice and development onboarding. Real Google authorization still requires configured credentials. An existing Debug process was left intact and must be restarted for this change.

## Expanded validation review
The final Release run passed 73 unit tests, 35 SQL integration tests, and the expanded browser journey. The Release build and publish succeeded. Regression coverage now includes field constraints, reschedule requests, expired approvals, booking state transitions, suspension and reactivation, form isolation and support privacy. See docs/Validation.md for the tested scope and remaining gaps.

## Monochrome interface
Adapted the linked flight-booking layout to AirPlay with original goalkeeper and ball artwork, locally hosted DM Sans, top navigation and responsive court search. More opens secondary pages. The search filters available court times by day, venue, sport and time of day. Selection opens review with the chosen purpose. Booking limits and player conflicts are still enforced on submission. The interface uses a light theme. The Release build and browser test passed at 1280 and 390 pixels, including search through submission. Previews in docs/previews show fictional local data.

## Phase 9 follow-up — match ranking
Release build passed on .NET 10.0.405 with 75 unit and 35 LocalDB tests. Match scoring now omits unknown and disabled signals, includes attended venues and checks joined conflicts beyond the browsing limit. Added a private-match browser assertion. The first Edge run stopped during Node startup under memory pressure, before the assertion ran. No accuracy study.

## Phase 9 follow-up — teammate history
Added shared participation and attendance scoring with a three-mark minimum for consistency. Release build passed with zero warnings, 76 unit tests and 36 SQL integration tests passed on fresh LocalDB schemas. The Edge retry passed including the private-match recommendation assertion and mobile overflow check. No existing database was reset. The 75% threshold remains unevaluated with real students. Recommendation latency at campus scale is unmeasured.

## Phase 9 — court times
Release build, 78 unit tests, 36 LocalDB tests and Edge passed. Verified captain selection through booking review after correcting the browser selector. Daily limits include earlier active-status bookings today. Utilization uses nominal opening hours.

## Phase 9 — team balancing
Release build and 79 unit tests passed. The focused SQL test passed for organizer scope, substitutes, side changes and booking cancellation. Edge verified balance explanations. Ten-player tests exercise the five-a-side split. Manual overrides can leave unequal sides and display a warning.

## Phase 9 — recommendation feedback
Release build, 79 unit tests, 38 SQL tests and Edge passed. Verified Helpful, undo, dismissal and restoration in Edge. SQL checks include another user's undo attempt, repeat votes, a hidden profile, private game and unavailable court. No schema changes.

## Phase 9 — ranking evaluation
Shared the portal top-five selection with a deterministic synthetic fixture. Release build passed with zero warnings, all 80 unit tests passed and the final Edge journey passed. The 38 SQL tests passed before the selection extraction. Median in-memory time was 6.07 ms and p95 was 11.79 ms for 30 samples. See docs/Guide.md for scope, reproduction and remaining real-world evaluation gaps.

## Phase 10 — Allow authorized attendance corrections on finished matches
Release build and AttendanceCorrections SQL test passed. Joined participants support Present, Absent, Excused and Unrecorded. The last two do not affect attendance rates.

## Phase 10 — Record Blue and Green match outcomes and optional notes
Release build and FinishedScores LocalDB test passed including score corrections, draw, invalid input, ownership and match timing. MatchNotes adds one nullable column. Completion uses the booking end time.

## Phase 10 — Show personal match totals and attendance from full SQL history
Release build and PersonalStatistics SQL test passed for student isolation, upcoming games, excused marks and cancellations. Statistics count joined seats on valid matches. They do not infer wins.

## Phase 10 — Add an administrator overview with SQL metrics and quick actions
Release build and AdminMetrics SQL test passed including role rejection and no-show denominator. Active means a student account without suspension. Counts are all-time except today and upcoming items. Open cases include all support categories. Chart expansion remains in Phase 11.

## Phase 10 — Add paged administrator account search and student history
Release build and DirectoryAccess SQL test passed. Admin search covers name, registration, email, department and status. History includes bookings and match seats, with server-side role checks.

## Phase 10 — Enforce expiring booking pauses separately from account suspension
Release build and BookingPause SQL test passed. The BookingPause migration adds optional expiry and reason. Manual pauses block booking, moves, pending approval and court suggestions. Existing reservations remain intact. No automatic penalty is inferred.

## Phase 10 — Assign private complaints and track review through resolution
Release build and CaseLifecycle SQL test passed. Edge verified private review, assignment, reporter response, terminal status, dashboard, account history, pause and restoration. Added case pages and filters after that run. The smoke script now waits for startup. CaseAssignment adds optional assignment and closure fields.

## Phase 10 — Record transactional admin changes and protect searchable audit history
Release build passed with zero warnings or errors. All 80 unit and 46 LocalDB tests passed. EF reported no pending model changes. Edge verified the full journey including audit search, privacy, complaint closure, account history, booking restrictions and mobile overflow. Post-match corrections were tested through SQL services, not a browser. Only fresh databases were migrated. Direct SQL write permissions remain a deployment responsibility.

## Phase 11 — Chart booking demand, participation and cancellations on the admin dashboard
Release build and DashboardCharts LocalDB test passed. The charts count reservations by scheduled PKT start and joined seats by match date. Cancellations use scheduled play date because cancellation timestamps are unavailable.

## Phase 11 — Deduct recorded closures from available facility minutes
Release build and UsageClipsAndMergesClosures passed. Clipped overlapping closures count once. A fully closed day has no percentage. Current opening hours and retained closures cannot reconstruct historical changes.

## Phase 11 — Apply one reporting scope across totals, charts and facility usage
Release build and ReportFilters SQL test passed for combined criteria, match inclusion, weekly grouping, dates, role and department isolation. Weekly labels use Monday. Feedback appears for date-only scopes since events lack a reliable booking link.

## Phase 11 — Stream scoped CSV reports after rechecking administrator access
Release build and both ReportTests passed, including Urdu text, quoted commas, formula-like text and numeric utilization. Export uses the displayed snapshot and identifies each series explicitly.

## Phase 11 — Export typed Excel workbooks and retain SpreadsheetML downloads
Release build, workbook round-trip test and Edge journey passed. Excel uses ClosedXML with typed numbers, formula-safe text and a frozen filter header. Edge tested all formats after changing the match and weekly filters. Explicit selector labels fixed the initial browser timeout.

## Phase 11 — Verify report accuracy across PKT date boundaries and month end
Release build passed without warnings, 82 unit tests and 49 SQL tests passed, Edge downloaded all three formats, and EF found no pending changes. The controlled two-day fixture produced 180 reserved minutes over 2,820 available minutes. See docs/Validation.md for reconciliation and docs/Guide.md for interpretation. Production load and historical schedule reconstruction remain unverified.

## Phase 12 — Reject stale circuit identities, expired sessions and revoked roles
Baseline Release suite passed 82 unit and 49 SQL tests. CircuitRejectsStaleIdentity then passed on LocalDB for valid, missing, out-of-range and expired lifetimes, changed stamps, suspension and role removal. Cookie validation also requires the signed expiry claim.

## Phase 12 — Exercise competing reservations, invitation acceptance and worker ticks
LocalDB concurrency test passed. Six contenders made one reservation, five invitees competed for one remaining place and three worker passes produced exactly one expiration notification per losing invitee. The test uses independent contexts and transactions on a fresh database.

## Phase 12 — Fix keyboard navigation, menu contrast and inbox labels across responsive layouts
Seeded Edge visited all 25 role-specific destinations and login. Initial checks found 26 repeated contrast and name violations. A further test exposed a skip-link focus failure. After fixes, the same axe-core checks passed with zero violations and the four-width layout checks passed. Manual assistive technology testing is outstanding.

## Phase 12 — Batch match reminder reads and index booking and expiry ranges
ScheduleIndexes adds three indexes without deleting data. Release build and both WorkerQueryTests passed on migrated LocalDB. One and twenty due matches each used five reader commands per first tick, including one roster projection. Repeat ticks sent no duplicate reminders. This measures the reminder scenario only.

## Phase 12 — Isolate match drafts and recheck chat access on every action
Release build passed with zero warnings. All 82 unit and 54 integration tests passed, including ChatPrivacyAfterChanges. Edge verified roster field isolation, private chat, bookings, moderation, downloads and sign-out. EF found no pending model changes.

## Phase 12 — Verify seeded post-match corrections and navigation workflows in Edge
The expanded seeded journey passed public join and leave, closed chat access, invitation decline, notification reads, announcement publish and withdrawal, report reset, all four attendance states and an organizer draw corrected by an administrator. The fixture runs only in the optional empty demo seed. The scan covered all 25 role destinations and login. No stock template pages or sample endpoints were found. See docs/Validation.md for scope and remaining limits.

## Phase 13 — Verify release SQL and published Production host on isolated LocalDB
Clean source export restored with SDK 10.0.405 and EF 10.0.16. Release passed with zero warnings, 82 unit and 54 SQL integration tests passed without skips. Initial sqlcmd run identified QUOTED_IDENTIFIER requirements. With -I the shipped SQL applied twice to a new database and EF confirmed no outstanding migrations or model changes. Published HTTPS health, login without credentials, demo denial and empty users passed with demo flags deliberately enabled in Production. SQL Server warned about maximum Identity key widths. No existing database was reset.

## Phase 13 — Add a timed FYP demonstration with isolated fictional data
Documented a fresh database per rehearsal, student and administrator roles, public and private games, attendance corrections and technical defense. Checked fixture identities, dates, invitations and approval settings against Bootstrap. The timed presentation is a suggested manual sequence.

## Phase 13 — Launch a persistent local demo and inspect saved records
Tested RunDemo.cmd beside the published web folder and AirPlay.sql. HTTPS login offered Development access. Read-only Inspect.sql returned three students, two courts, two games, five seats and two notices. The launcher saves its generated database name beside the application. Keep this folder local.

## Phase 13 — Deliver manual validation and SQL persistence checklist
Phase 13 local handoff complete. Both Edge journeys passed on the exported application including seeded student and administrator navigation, post-match corrections, unseeded onboarding, private invitations, reports and suspension. Listed 136 automated cases. Manual checklist is for user acceptance. Real Google, SMTP, IIS, load and remaining acceptance work above are open. No public deployment.

## Local Windows launcher
Double-click Run AirPlay.cmd in the repository root for Development with AirPlayAU and optional empty-database fixtures. Verified existing server detection on 7264 from a different working directory. Tested startup with a temporary copy on 7268. Release build succeeded, EF confirmed schema current, health returned 200 and login offered demo access. Browser display was not visually checked.

## Local UI polish
Applied Air University blue and white styling to existing pages, spaced and wrapped workspace navigation, and added the supplied university insignia to the public header, signed-in header and favicon. Release web build succeeded with zero warnings. Real account verification and comprehensive visual review remain separate items.

## Air University Sports Office correction
Applied three canonical roles with a data-preserving migration, unique university card numbers, futsal group card verification, manager approval, four seeded sports, and a basketball inventory/physical register issue-return ledger. All new reservations remain pending. Admin manages inventory and manager authorization. Staff and student dashboards are separated. AirPlayAU migrated in place and retained its three accounts. Release build has zero warnings, EF reports no model drift, and 58 integration plus 82 unit tests pass. Workflow browser journey verified pre-booking, card verification, minimum-card rejection and basketball issue/return. Comprehensive manual accessibility/security review and institution-issued student identity validation remain unverified.

Audit follow-up: persistent booking notifications now fan out to assigned manager and admin accounts; futsal card submissions and basketball requests notify managers. Build zero warnings; xUnit 140/140 pass.

## Audit follow-up — normalize and lock university identity during Sports Office workflows

Card numbers now canonicalize to uppercase ASCII letters/digits (separators ignored, maximum 32 characters). Futsal card submission matches canonical identities and refuses ambiguous, suspended or non-student matches; manager verification rechecks that the card still belongs to the current active student. Profile edits cannot change a card attached to pending/confirmed bookings or open/issued basketball requests. Booking transitions re-read the actor's actual ADMIN role instead of trusting a caller flag. Basketball stock and issue status now have SQL check constraints in the additive BasketballIntegrityChecks migration. Added regression cases for normalization, stale verification, separator variants, final-item equipment contention, invalid database values and forged admin authority. Release test suite passed 149/149 (63 integration, 86 unit; zero skipped). Sports Office Edge workflow passed. Seeded navigation Edge check covered 5 student and 12 administrator destinations plus manager access. EF reports no pending model changes. Broader audit limits and unverified areas are listed in docs/Validation.md; no external production services or existing database were changed.

The final isolated Production delivery verification also passed. It applied the generated SQL twice to a new retained LocalDB database, confirmed EF is current, published the web host, and verified health/login plus demo denial in Production. Build had zero warnings/errors; SQL Server reported maximum-key-length warnings for Identity keys and the basketball issue index. The existing AirPlayAU database was not changed.

## Sports Office audit — status integrity, owner-bound card approval, audit coverage, and issue uniqueness

Added additive SQL constraints for recognized venue, ticket, seat and booking states, with migration preflight guards that refuse to alter databases containing invalid legacy values. Approval now revalidates current registered student cards: futsal requires at least eight distinct verified active student cards including the owner; table tennis and badminton accept only the booking owner's single card. Basketball allows only one requested/issued record per student via filtered unique SQL index. System-triggered state changes and user-triggered booking, equipment, roster, attendance and result actions now leave audit events; notification fanout avoids duplicate records. Added SQL regression tests and a deterministic malformed image corpus. Existing AirPlayAU was migrated additively and EF reports it current; no reset performed.

Final checks: .NET 10.0.405 Release build, zero warnings/errors; 156/156 tests passed (69 SQL integration, 87 unit); no pending EF model changes; Sports Office Edge smoke and seeded navigation checks passed (student 5 destinations, admin 12, manager authorization); NuGet and npm vulnerability scans were clean. Remaining audit limits are in docs/Validation.md.
