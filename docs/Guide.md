# Demonstration and engineering guide

## What to demonstrate
Manual registers cannot give simultaneous applicants a reliable shared view of scarce court time. AirPlay centralizes reservations and separates venue approval from match participation. Show the reservation race test and role checks alongside the interface. The FYP contribution includes explainable preference ranking and a deterministic team assignment algorithm. This project has no measured student adoption, accuracy or load results.

1. Follow README.md. Admin opens Facilities and registers a named court. Keep the default futsal sport, 08–20 PKT, one-hour slots and capacity ten. For approval testing enable Approval. The calendar can block a future interval with a reason. Existing reservations must be resolved first.
2. Student completes Profile, including degree, department and semester. Enter Futsal, Pivot, Mon, Tue and preferred hours such as 14, 15 in the appropriate fields. Public visibility controls directory discovery. Profile, venue and team pictures can be HTTPS URLs or RGB/RGBA PNGs. Submitted PNGs are readable by signed-in users with their randomized URL. Save changes after upload.
3. Choose Facilities, Calendar, tomorrow and an open slot. Review the time and purpose. A pending request holds the interval. Admin reviews Bookings and approves from a different account. A student can request a new time. Admin enters the replacement PKT time and selects Reschedule. Review current and requested times before applying.
4. Select Organize match on a confirmed booking. Set a title, required players, capacity and public or private visibility. Open Player2 in another browser context and complete onboarding. Use Invite player in the organizer’s match. Player2 accepts in Inbox. Demonstrate roster, chat and balancing with two or ten players. Use Teams to create a separate persistent club and approve a membership request. The captain can transfer control.
5. Try Recommendations, dismiss an item and check that it remains hidden. After a real match ends the organizer records attendance in Roster and optionally submits the score. Completion does not imply attendance.
6. Admin can update sports, review cases in Support, suspend a different account in Players with a reason and end time, publish campus notices, inspect Audit and filter Reports. Export CSV, Excel (.xlsx) or SpreadsheetML XML. Print through the browser. To close a court with active bookings, first notify and reschedule or cancel affected users. Use a reason for administrative cancellation.

## Reading the reports

The administrator dashboard and Reports share the last applied filters. Reset filters returns to the period from 30 days ago through seven days ahead. The campus overview at the top of the dashboard keeps its own time ranges. Select Apply filters to change the report. Downloads recheck the account and administrator role and use the displayed report snapshot.

- Dates include the whole final day in PKT. Weekly groups start on Monday and monthly groups on the first. A group label can precede the selected range. Only days with bookings contribute rows. The cancellation chart uses scheduled play dates.
- Booking department refers to the owner. Participation groups joined seats by the participant’s department. A student joining multiple games contributes multiple seats. Filtering by match activity excludes reservations with no match. Feedback counts events by creation date and is hidden when booking-specific filters apply.
- Facility usage counts confirmed and completed minutes. Pending, cancelled and no-show reservations do not contribute. The denominator uses current opening hours across the selected dates minus the union of recorded closures within opening hours. Historical changes to opening hours, removed closures and past facility status are unavailable. A fully closed period has no utilization percentage.
- Export rows identify their series. Sum only the Bookings rows to count reservations. Other rows describe the same records from different perspectives or count seats and feedback events. The native workbook freezes the header, supports filtering and stores percentages as numeric fractions formatted as percentages. CSV and XML express percentages on a 0–100 scale.

## Attendance and administration

Apply the additive MatchNotes, BookingPause and CaseAssignment migrations before running this version against an older database. Use the migration command in README.md against the intended connection. Existing scores remain stored as text. New displays interpret the first score as Blue and the second as Green. Confirm that convention for older results before relying on the outcome.

- In Matches, the organizer or an administrator can correct attendance for joined participants once the booking ends. The match must remain valid and the reservation must be Confirmed or Completed. Open Record result for score and optional notes. Match viewers can read these notes. Use Support for private details.
- Profile totals count joined matches across the full account history. Attendance is present divided by present plus absent. Excused and unrecorded marks are excluded. A finished match alone gives no evidence of attendance.
- The admin overview uses PKT for today. Active students hold the Student role and have no current suspension. The no-show denominator counts only Completed and No-show bookings. Open cases include every support category under review or awaiting review. Facility usage below the overview uses the report period.
- In Players, use Search accounts to apply name, email, registration, department and status filters. Account shows paged history. Pause bookings requires a reason and a future PKT expiry. Students can still sign in and cancel under the normal cancellation rules. Restore bookings ends a pause early. Suspension separately invalidates account access.
- Support keeps cases private to their author and administrators. A first response assigns the reviewer. Another administrator can take over if the reviewer loses access or is suspended. Resolved and dismissed cases are closed. Historical cases may lack reviewer and closure metadata.
- Audit searches by action, actor or target. Administrative writes and their generated record IDs are saved in the same SQL transaction. Summaries list changed fields and selected administrative reasons. Keep private details out of reasons. Tracked edits and deletes of audit rows are rejected. Deny UPDATE and DELETE on Audits to the runtime database principal to cover direct SQL, using separate credentials for schema migrations.

## Architecture and trust boundaries
The domain defines entities including the Identity player. Application holds policies, recommendation algorithms, image validation and export encoding. Infrastructure owns EF migrations, transactional booking and roster commands and scheduled state transitions. The web host provides auth endpoints, interactive server components, a context factory and a recurring worker. No browser-supplied role or player identity is trusted. The server reads the authenticated identifier and rechecks the security stamp, role, profile requirement, restrictions and resource ownership before mutations. Read access to chat requires joined status. Private discovery is filtered by organizer, invitation, membership or administrative scope. The browser receives rendered markup over a Blazor circuit. Queries execute on the server.

```mermaid
flowchart LR
 Student --> Profile --> Calendar --> Reserve
 Student --> Discovery --> Join
 Student --> Support
 Admin --> Sports --> Facilities --> Calendar
 Admin --> Decisions --> Reserve
 Admin --> Support
 Admin --> Reports
 Reserve --> Organize --> Invite --> Join --> Chat
 Join --> Balance --> Attendance
```

## Data model
The generated migration is the authoritative column and index list. Identity tables enforce external key uniqueness and normalized email uniqueness. All workflow timestamps use UTC, with Pakistan local scheduling fixed at UTC+05. A venue uses local whole opening hours. Foreign keys use no automatic cascade. Status transitions retain history. The Seat check constraint requires exactly one parent roster. Filtered player/group unique indexes prevent duplicate memberships.

```mermaid
erDiagram
 Player ||--o{ Booking : owns
 Sport ||--o{ Venue : supports
 Venue ||--o{ Closure : blocks
 Venue ||--o{ Booking : reserves
 Sport ||--o{ Booking : records
 Booking ||--o| Game : hosts
 Player ||--o{ Team : captains
 Team o|--o{ Booking : uses
 Team o|--o{ Seat : roster
 Game o|--o{ Seat : roster
 Player ||--o{ Seat : participates
 Game ||--o{ Post : contains
 Player ||--o{ Post : writes
 Player ||--o{ Notice : receives
 Player ||--o{ Ticket : submits
 Player ||--o{ Rating : evaluates
 Player ||--o{ Audit : acts
```

Bulletins hold publication times, audience and notification state. Weights contains the configurable match ranking coefficients. SQL audit entries are append-only in the application. Restrict database access separately.

## Workflow invariants
```mermaid
flowchart TD
 Login --> Google --> Verified{Verified and allowed?}
 Verified -->|No| Deny
 Verified -->|Yes| ExternalKey --> Role --> Profile
 Profile --> Slot --> Lock --> Validate
 Validate -->|Invalid| Rollback
 Validate -->|Valid| PendingOrConfirmed
 PendingOrConfirmed --> Pending --> Approved
 Pending --> RejectedOrExpired
 PendingOrConfirmed --> Confirmed
 Approved --> Confirmed --> Publish
 Publish --> Invitation --> Accept
 Publish --> JoinRequest --> Approval
 Approval --> Capacity
 Accept --> Capacity
 Capacity --> Joined
 Capacity --> Waitlist --> Offer --> Accept
 Joined --> Chat
```

A transaction-owned SQL Server sp_getapplock serializes mutations, including the empty-slot case. Intervals overlap when each starts before the other ends. Adjacent slots are legal. The booking service checks existing pending and confirmed intervals, closures, user schedules and limits before saving. A move updates the existing record only after validation. Cancellation propagates to the match. Match requests can wait when full, but invite acceptance fails if no seat remains. Offers count toward capacity and expire in 30 minutes. Invitations and pending holds expire after 24 hours or at start. The worker ticks each minute, stores sent markers with notifications, and completes unmarked reservations 24 hours after end. Restrictions expire by comparing the stored end to UTC. No background process infers attendance.

## Ranking and evaluation
Eligible public games exclude private, invitation-only, full, cancelled, past, conflicting and already requested games. Match scores divide the weight of matching features by the total enabled weight with known inputs. A missing preference, unspecified position requirement or empty venue history contributes neither points nor a penalty. A known mismatch still counts in the denominator. With no evidence the score is zero. A perfect score can reflect skill alone. Defaults are sport 25, preferred local day/hour 25, position 20, skill 15, familiar venue 10 and filling up 5. Comma-separated preferences use exact case-insensitive tokens. Familiar venues come from completed personal bookings and past matches marked present. Joined schedule conflicts are checked beyond the 300-game browsing limit. Partner scoring uses sport 30, complementary positions 20, skill 20 and shared days and hours 15 each. An additional 10 points apply for having played together and 10 for attendance of at least 75% across three or more marked games. Include the first weight only when both students were present at least once and the second only when enough marks exist. The SQL aggregate considers finished, non-cancelled matches the current student attended, joined seats and visible, active candidates. It ignores unmarked attendance. These thresholds are heuristic and have no measured predictive accuracy. Court times within seven days score 30 for availability and 10 when fewer than half the nominal slots are booked or pending that day. Optional weights are 35 for the local day/hour, 15 for an hour previously booked and completed, and 20 scaled by the share of teammates whose declared preferences match. Normalize by applicable weights. Only captains can select their active teams. Only joined, visible, unrestricted teammates with declarations count. A preference is no guarantee of attendance. Reservation checks run again on submission. Scores are heuristics, not probabilities. The latest feedback event per student and target determines visibility and helpful status. Undo clears that status. Students can restore currently eligible dismissed items under Recommendations. Feedback writes recheck eligibility and reject duplicate votes. Reports count events, including Undo. Votes do not automatically change model weights.

Equal-size partitions fix the first player on one side to remove mirrored duplicates. The cost is 1000 times the goalkeeper count gap, 32 times the absolute skill gap and the summed absolute defender, pivot and winger count gaps. For up to ten players at skill levels 1–3, each higher priority outweighs every lower one. Roster order breaks ties. Role counts use declared preferences. The organizer sees side sizes, goalkeeper counts and skill totals after each change. For ten players only 126 distinct five-player splits are evaluated. A leader can override individual assignments. No external inference service, training corpus or personal demographic features are used.

### Reproducing the ranking evaluation

Run `dotnet test tests/AirPlay.UnitTests -c Release --filter FullyQualifiedName~RecommendationEvaluation --logger "console;verbosity=detailed"` with .NET 10. The fixture generates 300 match candidates, 200 teammate candidates and 10 courts with a fixed PKT clock. It removes private games and one dismissed result and checks the leading match, teammate and hour plus the five-per-category limit. Equal scores preserve input order.

After one warm-up, the test times 30 runs of in-memory eligibility filtering, scoring, slot generation and selection using the same ranking code as the portal. It compares each result with the initial list. On 17 December 2026 the local Release suite measured a median of 6.07 ms and a nearest-rank 95th percentile of 11.79 ms. The fixture uses empty court schedules. SQL queries, network latency, rendering and concurrent users are outside this measurement. No fixed timing threshold is enforced. For a relevance study, gather independent student judgments on the first five results per category and report precision separately for new and returning students.

## Testing and operational limits
Run dotnet test from the root. Unit tests include domain spoofing, timing, restrictions, ranking, balance, upload rejection and spreadsheet safety. Integration uses a unique LocalDB per run. To reproduce the browser test after running `dotnet build -c Release`, install Node and Edge and run `npm.cmd install --prefix .local playwright-core --ignore-scripts` then `./tests/Browser/Smoke.ps1` in PowerShell at the root. The script starts a loopback Development server, uses a disposable database and stops the server. It creates an untrusted developer certificate if necessary. Test browser contexts ignore local certificate trust.

The global lock favors correctness over write throughput. All writers must follow the same protocol. In-process updates target one server. The fallback refresh recovers missed hints. A multi-node deployment needs shared keys, session affinity and a distributed update mechanism. Capabilities and remaining acceptance checks are tracked in PROGRESS.md. Test peak concurrent circuits and database query counts before a campus pilot. Use a patched runtime, TLS, restricted SQL permissions and regular tested backups. Avoid logging credentials and keep demo identities out of production.


