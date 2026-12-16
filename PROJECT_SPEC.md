# AIRPLAY — AI-POWERED SPORTS BOOKING AND MANAGEMENT SYSTEM

## 1. Development Instructions

Act as a senior full-stack .NET developer, software architect, database engineer, UI/UX designer, security engineer, and QA engineer.

Build a complete, functional, professional, production-oriented web application called **AirPlay – AI-Powered Sports Booking and Management System**.

This is a Final Year Project for Air University, Pakistan.

You are responsible for implementing the entire application inside the current VS Code workspace, including frontend, backend, database, authentication, authorization, business logic, AI recommendation features, testing, documentation, and deployment configuration.

Do not simply provide code snippets or explain how to build the project. Actually create, modify, and organize the required files.

### Development rules

- Inspect the existing workspace before making changes.
- If the workspace is empty, initialize the complete solution.
- If existing code is present, preserve functional implementations and improve them where necessary.
- Create a detailed implementation plan before beginning development.
- Maintain an `AGENTS.md` file containing permanent project instructions.
- Maintain a `PROJECT_SPEC.md` file containing the complete project specification.
- Maintain a `PROGRESS.md` file tracking completed, pending, and in-progress features.
- Implement the application in logical phases.
- Build and test the application after each major phase.
- Resolve compilation errors, dependency conflicts, database issues, and runtime errors.
- Do not leave placeholder pages, nonfunctional buttons, fake APIs, or incomplete core functionality.
- Do not hardcode application data that should come from the database.
- Do not expose secrets, passwords, API keys, or connection credentials.
- Use maintainable, reusable, clean, and well-documented code.
- Use asynchronous database operations wherever appropriate.
- Follow SOLID principles and separation of concerns without unnecessary overengineering.
- Do not introduce unnecessary paid services.
- Make reasonable technical decisions independently when requirements are clear.
- Ask for clarification only when an essential decision, external credential, or permission is required.
- Never claim a feature is complete unless it has been implemented and appropriately tested.
- Continue implementation until all acceptance criteria are satisfied or a genuine external blocker is encountered.

---

# 2. Project Overview

## Project Name

AirPlay

## Full Title

AirPlay – AI-Powered Sports Booking and Management System

## Project Description

AirPlay is a centralized university sports management platform designed exclusively for Air University.

The system enables students to discover available sports facilities, reserve time slots, organize matches, find teammates, join existing matches, send invitations, manage teams, communicate with participants, and receive intelligent sports recommendations.

University administrators use the same platform to manage facilities, schedules, bookings, students, restrictions, announcements, and sports-related analytics.

The initial version will focus on **5-a-side futsal**, while maintaining an extensible architecture that supports additional sports in the future.

## Problem Statement

Traditional university sports booking processes may involve manual registers, informal WhatsApp groups, physical visits, inconsistent scheduling, and limited visibility of available facilities.

These processes can result in:

- Double bookings.
- Scheduling conflicts.
- Difficulty finding teammates.
- Unfair facility allocation.
- Poor communication between students.
- Lack of centralized booking records.
- Limited administrative oversight.
- Underutilization of sports facilities.
- Difficulty organizing matches.

AirPlay will solve these problems through a unified digital platform.

## Project Objectives

- Digitize university sports facility reservations.
- Prevent double bookings and scheduling conflicts.
- Simplify match creation and participation.
- Help students find suitable teammates.
- Enable secure university-only authentication.
- Improve communication between players.
- Provide intelligent personalized recommendations.
- Ensure fair usage of university sports facilities.
- Provide administrators with centralized management.
- Generate meaningful sports participation and facility utilization reports.

---

# 3. Technology Stack

Use the following technology stack.

## Frontend

- ASP.NET Core Blazor Web App.
- Interactive Server rendering for authenticated interactive features.
- Razor components.
- HTML5.
- CSS3.
- Responsive layouts.
- Bootstrap or a compatible Blazor component library where beneficial.
- Minimal JavaScript, only where necessary.
- Accessible icons and data visualizations.

## Backend

- C#.
- ASP.NET Core.
- Entity Framework Core.
- ASP.NET Core Identity.
- Google OAuth 2.0 authentication.
- Role-based and resource-based authorization.
- SignalR where appropriate for real-time functionality.
- Dependency injection.
- Background services for scheduled application operations.

## Database

- Microsoft SQL Server.
- SQL Server Express, LocalDB, or a configured SQL Server development instance.
- Entity Framework Core Code First.
- EF Core migrations.
- Relational database design.
- Appropriate indexes, constraints, and foreign keys.

## Framework Version

Prefer .NET 10 LTS with compatible stable packages if the installed environment supports it.

Inspect installed SDKs before initializing the project. If unavailable, identify the installation requirement or use an appropriate supported LTS version and document the decision.

## Testing

- xUnit.
- Unit tests.
- Integration tests.
- Authorization tests.
- Database concurrency tests.
- UI/end-to-end tests where practical.

## Development Environment

- Visual Studio Code.
- .NET CLI.
- Git.
- SQL Server.
- Windows-compatible development workflow.

---

# 4. Solution Architecture

Use a clean, modular solution structure.

Suggested structure:

    AirPlay/
    ├── AirPlay.sln
    ├── src/
    │   ├── AirPlay.Web/
    │   ├── AirPlay.Application/
    │   ├── AirPlay.Domain/
    │   └── AirPlay.Infrastructure/
    ├── tests/
    │   ├── AirPlay.UnitTests/
    │   └── AirPlay.IntegrationTests/
    ├── docs/
    ├── README.md
    ├── AGENTS.md
    ├── PROJECT_SPEC.md
    ├── PROGRESS.md
    └── .gitignore

## Domain Layer

Contains:

- Domain entities.
- Enumerations.
- Domain rules.
- Value objects where appropriate.
- Domain exceptions.

## Application Layer

Contains:

- Business logic.
- Service interfaces.
- DTOs.
- Validation.
- Booking workflows.
- Match management workflows.
- Recommendation algorithms.
- Authorization-related application rules.

## Infrastructure Layer

Contains:

- EF Core DbContext.
- Entity configurations.
- Database migrations.
- Identity integration.
- External authentication.
- Notification implementations.
- Email integrations.
- Data access implementations.
- Background processing.

## Web Layer

Contains:

- Razor components.
- Pages.
- Layouts.
- Navigation.
- Authentication endpoints.
- Administrative interface.
- Student interface.
- SignalR integration.
- Static assets.
- Application startup configuration.

Avoid circular dependencies.

Do not create unnecessary generic repositories or abstraction layers when EF Core already provides the required functionality.

---

# 5. User Roles

Implement two primary roles.

## Student

Students can:

- Authenticate using their Air University Google account.
- Complete and update their profile.
- Browse sports facilities.
- View available time slots.
- Create facility bookings.
- Organize futsal matches.
- Join available matches.
- Create teams.
- Find teammates.
- Send and receive invitations.
- Manage their participation.
- Communicate with match participants.
- Receive notifications.
- View AI recommendations.
- View their booking and match history.
- Report inappropriate behavior.
- Submit feedback.

## Administrator

Administrators can:

- Access a separate administrative dashboard.
- Manage sports.
- Manage sports facilities.
- Configure operating hours.
- Configure booking rules.
- Manage bookings.
- Approve or reject booking requests.
- Manage matches.
- Manage student accounts.
- Restrict or suspend users.
- Manage facility closures.
- Publish announcements.
- Review reports and complaints.
- Monitor facility utilization.
- Generate reports.
- Review audit logs.
- Configure application settings.

Administrative permissions must be enforced server-side.

Hiding administrative buttons from students is not sufficient security.

---

# 6. Authentication and Authorization

## Google Authentication

Use Google OAuth 2.0 as the primary authentication method.

Only allow verified Air University student accounts belonging to:

`students.au.edu.pk`

Example:

`000000@students.au.edu.pk`

Reject personal Gmail accounts and other unauthorized domains.

## Authentication Requirements

- Validate the Google authentication response server-side.
- Require a verified email address.
- Validate the exact email domain.
- Validate the hosted-domain claim when available and appropriate.
- Do not rely solely on the Google account selection screen or hosted-domain hint.
- Prevent bypasses through similar-looking domains.
- Automatically create a student account on first successful authorized login.
- Store a stable external provider identifier.
- Prevent duplicate user accounts.
- Retrieve the user's name, email, and profile picture where available.
- Support secure logout.
- Use secure authentication cookies.
- Support session expiration.
- Redirect unauthenticated users to the login page.
- Redirect authenticated users according to their assigned role.
- Provide meaningful authentication error messages.
- Prevent suspended users from accessing protected features.

## Administrator Authentication

Administrators should authenticate through explicitly authorized Google accounts configured by the application owner.

Administrator roles must be assigned through a secure administrative provisioning process.

Do not automatically grant administrative access based on an email domain.

Do not allow users to choose their own role.

Do not include publicly accessible administrator registration.

Provide a documented secure process for provisioning the initial administrator.

## Development Authentication

If Google OAuth credentials are not yet available, provide an optional development-only authentication mechanism.

It must:

- Work only in the Development environment.
- Be disabled by default or explicitly enabled through development configuration.
- Support testing student and administrator workflows.
- Never be available in production.

## Secret Management

Use:

- .NET User Secrets during local development.
- Environment variables or a secure secret store in production.

Never commit Google Client IDs with sensitive configuration, Client Secrets, database passwords, or email credentials to source control.

Document the Google Cloud Console setup process, callback URL configuration, and required environment variables.

---

# 7. Student Profile Management

On first login, display a profile completion page.

## Student Profile Fields

- Full name.
- University email.
- Registration number.
- Department.
- Degree program.
- Semester.
- Profile picture.
- Short biography.
- Preferred sports.
- Preferred playing positions.
- Self-reported skill level.
- Preferred playing days.
- Preferred playing times.
- Profile visibility preferences.
- Notification preferences.
- Account creation date.
- Account status.

Extract the registration number from the email prefix when it matches the expected format. Allow appropriate administrative correction if necessary.

## Futsal Skill Levels

- Beginner.
- Intermediate.
- Advanced.

## Futsal Positions

- Goalkeeper.
- Defender.
- Winger.
- Pivot.
- Universal.

Allow students to select multiple preferred positions.

## Profile Features

- Edit personal profile.
- Upload or update profile picture.
- Display participation statistics.
- Display upcoming matches.
- Display sports preferences.
- Display attendance and reliability indicators where appropriate.
- Control visibility of optional personal information.

Do not publicly expose private university account details unnecessarily.

---

# 8. Sports Management

The initial sport is 5-a-side futsal.

Do not hardcode the entire application around futsal.

Create a configurable Sport entity so additional sports can be introduced later.

Possible future sports:

- Cricket.
- Basketball.
- Badminton.
- Volleyball.
- Table tennis.
- Football.

Each sport should support configurable:

- Name.
- Description.
- Icon.
- Minimum players.
- Maximum players.
- Players per team.
- Number of teams.
- Supported positions.
- Default match duration.
- Active or inactive status.

For standard futsal:

- Two teams.
- Five players per team.
- Ten total on-field players.
- Optional configurable substitute capacity.

Future sports do not need complete specialized workflows in the initial release, but the database and architecture must support their addition.

---

# 9. Sports Facility Management

Create a facility management module.

A facility represents a bookable sports venue.

## Facility Information

- Facility ID.
- Facility name.
- Associated sport or supported sports.
- Description.
- Campus.
- Location.
- Facility image.
- Maximum capacity.
- Opening hours.
- Closing hours.
- Default booking duration.
- Booking rules.
- Facility status.
- Approval requirement.
- Created date.
- Updated date.

## Facility Statuses

- Available.
- Temporarily unavailable.
- Under maintenance.
- Closed.
- Inactive.

## Student Facility Features

- Browse facilities.
- View facility details.
- View photographs.
- View operating hours.
- View booking rules.
- View available time slots.
- Filter by sport, date, and availability.
- Book an available time slot.

## Administrator Facility Features

- Create facilities.
- Edit facilities.
- Activate or deactivate facilities.
- Configure operating hours.
- Configure slot durations.
- Configure booking restrictions.
- Block specific dates or time periods.
- Schedule maintenance.
- View upcoming reservations.
- View facility utilization.

Prevent facility deletion when historical records require preservation.

Use deactivation or soft deletion where appropriate.

---

# 10. Booking and Time Slot System

This is a critical application module.

## Booking Workflow

1. Student selects a sports facility.
2. Student selects a date.
3. System displays available time slots.
4. Student selects a time slot.
5. Student chooses the booking purpose.
6. Student reviews booking details.
7. Student submits the booking.
8. Server validates all booking rules.
9. System creates a confirmed or pending booking according to facility policy.
10. Student receives a notification.
11. The reserved time becomes unavailable to other users.

## Booking Purposes

- Organize a public match.
- Organize a private match.
- Reserve a facility for an existing team.
- Practice or training session.

## Booking Information

- Unique booking reference.
- Student who created the booking.
- Facility.
- Sport.
- Booking date.
- Start time.
- End time.
- Purpose.
- Booking status.
- Approval information.
- Cancellation reason.
- Created timestamp.
- Updated timestamp.

## Booking Statuses

- Pending.
- Confirmed.
- Rejected.
- Cancelled.
- Completed.
- No-show.
- Expired.

Define valid state transitions and enforce them server-side.

## Booking Rules

Implement configurable booking rules.

Suggested initial defaults:

- Default booking duration: 60 minutes.
- Maximum advance booking window: 7 days.
- Minimum advance notice: 30 minutes.
- Maximum active bookings per student: 2.
- Maximum daily bookings per student: 1.
- Student cancellation deadline: 2 hours before the booking.

These values must be configurable by administrators.

Prevent:

- Booking in the past.
- Booking outside facility operating hours.
- Booking unavailable facilities.
- Booking during maintenance.
- Booking during blocked periods.
- Overlapping reservations.
- Exceeding booking limits.
- Duplicate submissions.
- Unauthorized cancellation.
- Invalid status transitions.

## Double Booking Prevention

Implement robust database-level concurrency protection.

A simple availability check followed by an insert is insufficient.

Use an appropriate transactional strategy, such as:

- Materialized bookable slot inventory with unique reservation constraints.
- SQL Server transaction isolation and appropriate locking.
- Optimistic concurrency where suitable.
- Database constraints and transactional validation.

If a booking covers multiple slots, reserve all required slots atomically.

Pending bookings that reserve capacity must prevent conflicting bookings until they expire, are rejected, or are cancelled.

Test concurrent booking requests to ensure two users cannot reserve the same facility at overlapping times.

## Booking Calendar

Provide:

- Daily view.
- Weekly view.
- Date navigation.
- Available slots.
- Reserved slots.
- Blocked slots.
- Pending reservations where appropriate.
- Selected slot indicators.
- Current user's reservations.

Use clear visual distinctions without relying exclusively on color.

## Booking Management

Students can:

- View upcoming bookings.
- View booking history.
- View booking details.
- Cancel eligible bookings.
- Request rescheduling.
- Create a match from an eligible booking.

Administrators can:

- View all bookings.
- Filter bookings.
- Approve bookings.
- Reject bookings with a reason.
- Cancel bookings with a reason.
- Reschedule bookings.
- Create administrative reservations.
- Mark bookings completed.
- Mark no-shows.

Rescheduling must be transactional and must not release the original reservation unless the replacement reservation succeeds.

## Time Zone

Use Pakistan Standard Time for user-facing scheduling.

Store timestamps consistently in UTC where appropriate and convert them for display.

Use explicit time zone handling to prevent date and time errors.

---

# 11. Match Creation and Management

Allow students to organize futsal matches using eligible facility bookings.

A booking represents facility reservation.

A match represents the sports activity and its participants.

Keep these concepts separate but related.

## Match Creation Workflow

1. Student reserves a facility or selects an existing eligible booking.
2. Student enters match information.
3. Student selects match visibility.
4. Student configures participant requirements.
5. Student selects skill preferences.
6. Student publishes the match.
7. Other eligible students can discover or receive invitations to the match.
8. Players join or request participation.
9. Teams are formed.
10. Match is played.
11. Organizer records attendance and optional results.

## Match Information

- Match ID.
- Match title.
- Description.
- Organizer.
- Booking reference.
- Sport.
- Facility.
- Date.
- Start time.
- End time.
- Match visibility.
- Match type.
- Required players.
- Maximum players.
- Substitute capacity.
- Skill preference.
- Available positions.
- Joining policy.
- Match status.
- Created timestamp.

## Match Visibility

### Public Match

- Discoverable by eligible students.
- Students can join or request participation.
- Appears in match discovery and recommendations.

### Private Match

- Visible only to authorized participants and invitees.
- Students join through invitations.
- Must not appear in public discovery.

## Match Types

- Casual.
- Competitive.
- Practice.
- Friendly.

## Joining Policies

- Instant join.
- Organizer approval required.
- Invitation only.

## Match Statuses

- Draft.
- Open.
- Full.
- Confirmed.
- In progress.
- Completed.
- Cancelled.

Enforce valid transitions.

A match associated with a pending booking must clearly display that the facility reservation is not yet confirmed.

Prevent a match from proceeding when its booking is rejected or cancelled.

## Match Organizer Permissions

- Edit match details.
- Invite players.
- Approve or reject join requests.
- Remove participants with an appropriate reason.
- Assign teams.
- Assign positions.
- Manage substitutes.
- Manage the waitlist.
- Cancel the match.
- Record attendance.
- Submit match results.
- Transfer organizer responsibility where permitted.

## Match Participant Permissions

- View match information.
- Join eligible matches.
- Request participation.
- Accept or decline invitations.
- Leave matches.
- View assigned team and position.
- Communicate with authorized participants.
- View match updates.
- Submit feedback after participation.

## Match Capacity

Standard 5-a-side futsal requires ten on-field players.

The system must:

- Prevent exceeding configured capacity.
- Prevent duplicate participation.
- Prevent joining overlapping confirmed activities.
- Support optional substitutes.
- Support a waitlist.
- Automatically offer or allocate newly available positions according to match policy.
- Handle simultaneous join requests safely.
- Clearly show remaining player positions.

Do not allow the same student to occupy multiple positions in the same match.

---

# 12. Match Discovery

Create a dedicated Find Matches page.

Students should be able to discover upcoming public matches.

## Match Cards

Display:

- Match title.
- Sport.
- Facility.
- Date and time.
- Organizer.
- Skill preference.
- Match type.
- Current participant count.
- Maximum participant count.
- Remaining positions.
- Match status.
- Join or request button.

## Filters

- Date.
- Time.
- Sport.
- Facility.
- Skill level.
- Match type.
- Available positions.
- Open matches.
- Recommended matches.

## Sorting

- Soonest match.
- Most relevant.
- Most available positions.
- Recently created.

Support pagination or efficient incremental loading.

Private matches must never appear in unauthorized discovery results.

---

# 13. Team Management

Allow students to create and manage persistent sports teams.

Distinguish persistent teams from temporary teams assigned to an individual match.

## Team Information

- Team name.
- Team logo.
- Description.
- Sport.
- Captain.
- Team members.
- Member positions.
- Skill preference.
- Team visibility.
- Recruitment status.
- Created date.

## Team Captain Features

- Create a team.
- Edit team information.
- Invite students.
- Approve membership requests.
- Remove members.
- Assign member roles.
- Transfer captaincy.
- Organize team matches.
- Disband or archive the team.

## Team Member Features

- View team information.
- View team members.
- View team activities.
- Leave a team.
- Receive team invitations.
- Participate in team bookings.

## Team Discovery

Students can:

- Search public teams.
- Filter by sport.
- Filter by recruitment status.
- Request to join a team.

Enforce configurable team membership limits.

Preserve historical match records when a team is archived.

---

# 14. Find Teammates

Create a dedicated teammate discovery module.

Students should be able to find suitable players within Air University.

## Search and Filters

- Student name.
- Department.
- Sport.
- Skill level.
- Preferred position.
- Availability.
- Preferred playing times.
- Recruitment or participation availability.

## Player Cards

Display only authorized profile information:

- Profile picture.
- Name.
- Preferred position.
- Skill level.
- Preferred sport.
- Availability summary.
- Relevant participation statistics.
- Invite button.

## Actions

- Invite to a match.
- Invite to a team.
- View permitted profile information.

Respect profile visibility settings.

Implement invitation rate limits and appropriate blocking or reporting controls.

---

# 15. Invitations System

Implement a complete invitation workflow.

## Invitation Types

- Match invitation.
- Team invitation.

## Invitation Information

- Invitation ID.
- Sender.
- Recipient.
- Invitation type.
- Related match or team.
- Optional message.
- Status.
- Sent date.
- Expiration date.
- Response date.

## Invitation Statuses

- Pending.
- Accepted.
- Declined.
- Cancelled.
- Expired.

## Requirements

- Send invitations to eligible students.
- Receive invitations.
- Accept invitations.
- Decline invitations.
- Withdraw pending invitations.
- Automatically expire outdated invitations.
- Prevent duplicate pending invitations.
- Prevent invitations to suspended users.
- Prevent accepting invitations for cancelled or completed matches.
- Revalidate capacity and schedule availability when accepting.
- Notify the sender of the response.
- Ensure invitation acceptance and participant creation occur atomically.

Provide dedicated Received and Sent invitation views.

---

# 16. Notifications

Implement a persistent in-app notification system.

Use SignalR where appropriate to deliver real-time updates.

## Notification Events

- Booking created.
- Booking confirmed.
- Booking approved.
- Booking rejected.
- Booking cancelled.
- Booking rescheduled.
- Upcoming booking reminder.
- Match invitation received.
- Team invitation received.
- Invitation accepted.
- Invitation declined.
- Join request received.
- Join request approved.
- Join request rejected.
- New match participant.
- Participant withdrawal.
- Waitlist promotion.
- Match cancellation.
- Match schedule changes.
- Team updates.
- New announcements.
- Facility closure.
- Administrative account actions.

## Notification Features

- Notification bell.
- Unread notification count.
- Notification dropdown.
- Full notification center.
- Mark as read.
- Mark all as read.
- Notification timestamps.
- Links to relevant application pages.
- Notification preferences.

Notifications must be stored in the database.

Real-time notifications must not replace persistent notification storage.

## Email Notifications

Implement an optional configurable email service for important events.

Do not require a paid email provider.

If SMTP or another email provider is not configured, in-app notifications must continue to work.

Do not falsely indicate that an email was delivered when no provider is configured.

---

# 17. Match Communication

Implement a simple match-specific group chat.

## Requirements

- Only authorized match participants and organizers can access the conversation.
- Use SignalR for real-time message delivery.
- Persist messages in the database.
- Display sender name.
- Display message timestamp.
- Support message history.
- Support unread indicators.
- Validate message length.
- Rate-limit message sending.
- Prevent script injection.
- Allow reporting inappropriate messages.
- Remove chat access when participation is revoked, according to the defined policy.

Do not implement unnecessary public social media features.

Private one-to-one messaging, voice calls, and video calls are outside the initial project scope.

---

# 18. AI-Powered Recommendation Engine

The AI component is an important part of the Final Year Project.

Implement a genuine, explainable recommendation engine.

Do not implement random suggestions and label them as AI.

Do not make the entire application dependent on an external paid AI API.

Use a hybrid recommendation approach consisting of:

- Content-based filtering.
- Weighted feature scoring.
- User preference matching.
- Historical participation analysis.
- Availability matching.
- Optional machine learning enhancements when sufficient data exists.

## A. Match Recommendations

Recommend suitable upcoming public matches using:

- Preferred sport.
- Preferred playing position.
- Skill level compatibility.
- Student availability.
- Preferred playing time.
- Historical participation.
- Remaining player positions.
- Match type preference.
- Facility preference.

Example initial scoring model:

- Sport compatibility: 25%.
- Availability compatibility: 25%.
- Position compatibility: 20%.
- Skill compatibility: 15%.
- Historical preferences: 10%.
- Other relevant preferences: 5%.

Normalize scores and handle missing information appropriately.

Exclude ineligible matches before ranking.

## B. Teammate Recommendations

Recommend suitable teammates using:

- Preferred sport.
- Complementary positions.
- Availability overlap.
- Skill compatibility.
- Previous participation.
- Attendance reliability.
- Explicit student preferences.

Avoid recommendations based on sensitive personal characteristics.

## C. Time Slot Recommendations

Recommend available booking times using:

- Student preferred playing hours.
- Historical booking patterns.
- Facility availability.
- Team member availability where authorized.
- Facility utilization.
- Existing student schedule conflicts.

Do not recommend unavailable or invalid time slots.

## D. Intelligent Team Balancing

Provide an automatic team formation feature for futsal.

Given ten eligible players, recommend two teams of five.

Consider:

- Self-reported skill levels.
- Preferred positions.
- Goalkeeper availability.
- Balanced team composition.
- Optional historical performance indicators when sufficient reliable data exists.

Use a deterministic optimization or heuristic algorithm.

Minimize differences between team skill scores while maintaining positional balance.

Allow the organizer to manually adjust suggested teams.

Display an explanation of the suggested balance.

## E. Cold Start Handling

For new users without historical activity:

- Use onboarding preferences.
- Use declared skill level.
- Use preferred playing times.
- Use eligible popular matches where appropriate.

Do not require historical data for recommendations to work.

## F. Explainable Recommendations

Display reasons such as:

- Matches your preferred playing time.
- Needs a player in your preferred position.
- Matches your skill preference.
- Compatible with your availability.
- Suitable for your team composition.

## G. Recommendation Feedback

Allow students to:

- Mark recommendations as helpful.
- Dismiss recommendations.
- Update preferences.
- Provide relevant feedback.

Store recommendation feedback for future improvements.

## H. AI Architecture

Create dedicated recommendation service interfaces and implementations.

Separate:

- Feature extraction.
- Eligibility filtering.
- Scoring.
- Ranking.
- Explanation generation.
- Feedback collection.

Make scoring weights configurable.

Document the algorithms, limitations, assumptions, and evaluation methodology.

## I. AI Evaluation

Provide tests and documentation demonstrating:

- Recommendation relevance.
- Ranking correctness.
- Eligibility filtering.
- Cold-start behavior.
- Team balancing quality.
- Handling of missing data.
- Recommendation response time.

Include an optional reproducible evaluation dataset.

If an ML.NET model is introduced, document its training data, evaluation metrics, model version, and fallback behavior.

Do not fabricate training results or accuracy statistics.

---

# 19. Attendance and Match Results

Implement post-match management.

## Attendance

The organizer or authorized administrator can mark participants as:

- Present.
- Absent.
- Excused.
- Unrecorded.

Attendance must be associated with actual match participation.

Allow authorized corrections.

## Match Results

For completed futsal matches, optionally record:

- Team A score.
- Team B score.
- Match outcome.
- Draw.
- Completion date.
- Optional match notes.

Validate score values.

Do not allow unauthorized students to modify results.

## Student Statistics

Display appropriate statistics such as:

- Matches joined.
- Matches completed.
- Matches organized.
- Attendance rate.
- Upcoming matches.
- Preferred positions.
- Optional wins, losses, and draws when reliable result data exists.

Avoid presenting incomplete or unverified statistics as definitive player performance ratings.

---

# 20. Fair Usage and No-Show Management

Implement configurable fair usage policies.

## Features

- Daily booking limits.
- Active booking limits.
- Cancellation deadlines.
- No-show tracking.
- Booking cooldown periods.
- Temporary booking restrictions.
- Administrative overrides.
- Restriction expiration dates.

Students should receive clear explanations when a restriction prevents an action.

Do not automatically impose severe penalties based on unverified reports.

Administrative restrictions must include:

- Reason.
- Administrator responsible.
- Start date.
- Expiration date where applicable.
- Audit record.

---

# 21. Administrator Dashboard

Create a professional, separate administrative dashboard.

## Dashboard Metrics

- Total registered students.
- Active students.
- Total facilities.
- Available facilities.
- Bookings today.
- Pending booking approvals.
- Confirmed bookings.
- Cancelled bookings.
- Completed matches.
- Upcoming matches.
- Facility utilization.
- No-show rate.
- Open complaints.

## Dashboard Charts

- Bookings over time.
- Facility utilization by facility.
- Peak booking hours.
- Match participation trends.
- Booking status distribution.
- Cancellation trends.
- Sports popularity.

All dashboard statistics must come from actual database records.

Do not use randomly generated chart values.

Provide meaningful empty states when insufficient data exists.

## Quick Actions

- Add facility.
- Review pending bookings.
- Block a facility.
- Publish announcement.
- Review reports.
- Manage students.

---

# 22. Administrator Management Modules

## A. Student Management

- Search students.
- Filter by department.
- Filter by account status.
- View authorized student details.
- View booking history.
- View participation history.
- View restrictions.
- Suspend or reactivate accounts.
- Manage booking restrictions.
- Review reported behavior.

## B. Booking Management

- View all reservations.
- Search by booking reference.
- Filter by facility.
- Filter by date.
- Filter by status.
- Approve or reject requests.
- Cancel or reschedule reservations.
- Record administrative notes.
- View conflict information.

## C. Match Management

- View matches.
- Filter by status.
- Review participants.
- Review reported matches.
- Cancel inappropriate or invalid matches.
- Correct records when authorized.

## D. Facility Management

- Create and edit facilities.
- Configure schedules.
- Manage closures.
- Manage maintenance.
- Configure booking rules.
- View utilization.

## E. Sports Management

- Add sports.
- Edit sport configurations.
- Activate or deactivate sports.
- Configure player limits.
- Configure supported positions.

## F. System Settings

- Booking duration.
- Booking window.
- Booking limits.
- Cancellation deadlines.
- Pending booking expiration.
- Match capacity rules.
- Reminder timing.
- Notification settings.
- Recommendation weights.
- Fair usage policies.

Validate settings before applying them.

Changes must not silently invalidate existing confirmed bookings.

---

# 23. Announcements

Allow administrators to publish announcements.

## Announcement Information

- Title.
- Content.
- Author.
- Priority.
- Target audience.
- Publication date.
- Expiration date.
- Status.

## Announcement Types

- General sports updates.
- Facility maintenance.
- Facility closures.
- Booking policy changes.
- University sports events.
- Important notices.

Display active announcements on the student dashboard.

Support scheduled publication and expiration.

Sanitize announcement content.

---

# 24. Feedback, Complaints and Reporting

Students should be able to submit:

- Facility feedback.
- Booking complaints.
- Match complaints.
- User behavior reports.
- Chat message reports.
- Application feedback.

## Report Information

- Report reference.
- Reporter.
- Report category.
- Description.
- Related entity where applicable.
- Submission date.
- Status.
- Assigned administrator.
- Administrative response.
- Resolution date.

## Report Statuses

- Open.
- Under review.
- Resolved.
- Dismissed.

Administrators can review, update, and resolve reports.

Protect reporter information from unauthorized users.

Do not expose complaint details publicly.

---

# 25. Reports and Analytics

Provide administrator reporting functionality.

## Reports

- Daily booking report.
- Weekly booking report.
- Monthly booking report.
- Facility utilization report.
- Student participation report.
- Match activity report.
- Cancellation report.
- No-show report.
- Peak booking hours report.
- Sports popularity report.
- Recommendation feedback report.

## Filters

- Date range.
- Sport.
- Facility.
- Department where appropriate.
- Booking status.
- Match status.

## Export

Support:

- CSV export.
- Excel export using an appropriate compatible library.
- Print-friendly report views.

PDF export may be included if it can be implemented reliably without unnecessary paid dependencies.

Ensure exports respect authorization and do not expose unnecessary personal information.

Protect CSV and spreadsheet exports against formula injection.

---

# 26. Database Design

Create a normalized relational SQL Server database.

Use appropriate primary keys, foreign keys, indexes, constraints, and relationships.

## Core Entities

### Authentication and Users

- ApplicationUser.
- StudentProfile.
- UserPreference.
- UserAvailability.
- UserRestriction.
- Identity role and authentication tables.

### Sports and Facilities

- Sport.
- SportPosition.
- Facility.
- FacilitySport.
- FacilityOperatingHour.
- FacilityClosure.
- BookingPolicy.
- FacilitySlot or equivalent reservation inventory.

### Bookings

- Booking.
- BookingSlot or equivalent slot reservation mapping.
- BookingStatusHistory.

### Matches

- Match.
- MatchParticipant.
- MatchJoinRequest.
- MatchWaitlistEntry.
- MatchSide.
- MatchResult.
- AttendanceRecord.

### Persistent Teams

- Team.
- TeamMember.
- TeamJoinRequest.

### Communication

- Invitation.
- Notification.
- ChatMessage.

### AI

- RecommendationFeedback.
- RecommendationConfiguration.
- RecommendationInteraction where useful.

### Administration

- Announcement.
- Report.
- Feedback.
- AuditLog.
- SystemSetting.

The final entity structure may be adjusted when technically necessary, provided all functional requirements are preserved.

## Database Requirements

- Use EF Core Fluent API configurations where appropriate.
- Configure relationships explicitly.
- Configure required and optional properties.
- Use meaningful maximum string lengths.
- Add unique constraints for identifiers that must be unique.
- Prevent duplicate team membership.
- Prevent duplicate match participation.
- Prevent conflicting slot reservations.
- Add concurrency tokens where appropriate.
- Add indexes for frequently queried fields.
- Preserve historical records.
- Configure delete behaviors carefully.
- Avoid unnecessary cascade deletion.
- Use UTC timestamps consistently.
- Use transactions for critical multi-entity operations.

## Database Seeding

Seed initial configuration:

- Student role.
- Administrator role.
- Futsal sport.
- Futsal positions.
- Default booking policies.
- Default recommendation weights.
- Initial system settings.

Create optional development-only demonstration data:

- Sample students.
- Sample facilities.
- Sample teams.
- Sample bookings.
- Sample matches.
- Sample notifications.

Use clearly fictional demonstration data.

Do not present sample facility names or schedules as verified Air University information.

Do not seed production passwords or unrestricted administrator accounts.

---

# 27. Student Pages

Implement the following complete pages.

## Public Pages

- Landing page.
- Login page.
- Access denied page.
- Authentication error page.
- Privacy information page.
- Terms or acceptable use page.
- Not found page.
- General error page.

## Student Pages

- Profile onboarding.
- Student dashboard.
- Browse facilities.
- Facility details.
- Booking calendar.
- Create booking.
- Booking confirmation.
- My bookings.
- Booking details.
- Find matches.
- Match details.
- Create match.
- Edit match.
- My matches.
- Match participants.
- Team balancing.
- Match chat.
- Match attendance and results.
- Find teammates.
- Student profile.
- Browse teams.
- Create team.
- Team details.
- My teams.
- Manage team.
- Received invitations.
- Sent invitations.
- Notification center.
- AI recommendations.
- Announcements.
- Feedback and complaints.
- My reports.
- Profile settings.
- Privacy settings.
- Notification settings.

Pages may share components or combine related workflows where this improves usability.

Every navigation link must lead to a working destination.

---

# 28. Administrator Pages

Implement:

- Administrator dashboard.
- Student management.
- Student details.
- Sports management.
- Facility management.
- Create facility.
- Edit facility.
- Facility schedule management.
- Facility closure management.
- Booking management.
- Pending booking approvals.
- Booking details.
- Match management.
- Team management and oversight.
- Announcement management.
- Create announcement.
- Edit announcement.
- Reports and analytics.
- Complaint management.
- Complaint details.
- User restrictions.
- Booking policy settings.
- Recommendation configuration.
- System settings.
- Audit logs.
- Administrator profile.

Use reusable administrative tables, filters, dialogs, forms, and pagination.

---

# 29. Student Dashboard

Design the student dashboard as the main application home page.

## Dashboard Content

- Personalized welcome message.
- Next upcoming booking.
- Next upcoming match.
- Pending invitations.
- Available facility overview.
- Recommended matches.
- Recommended teammates.
- Recent notifications.
- Active announcements.
- Personal participation statistics.

## Quick Actions

- Book a facility.
- Create a match.
- Find a match.
- Find teammates.
- Create a team.
- View invitations.

Include clear empty states for new students.

---

# 30. UI/UX Design Requirements

AirPlay must look like a polished modern sports management platform, not a default Blazor template.

## Brand Identity

Application name: AirPlay.

Suggested tagline:

**Book. Play. Connect.**

Use a modern, energetic, professional sports-oriented visual identity.

## Suggested Color Palette

- Primary navy: #0F172A.
- Deep blue: #1E3A8A.
- Accent blue: #2563EB.
- Sports green: #22C55E.
- Light background: #F8FAFC.
- White: #FFFFFF.
- Muted text: #64748B.
- Error: #DC2626.
- Warning: #F59E0B.

Maintain sufficient text contrast.

Use centralized CSS variables or design tokens.

## Typography

Use a clean, modern sans-serif typeface.

Use Inter or a suitable system font fallback.

## Layout

Desktop:

- Collapsible sidebar.
- Top navigation bar.
- Notification bell.
- Profile dropdown.
- Main content area.
- Responsive cards and tables.

Mobile:

- Responsive navigation.
- Collapsible menu.
- Touch-friendly controls.
- Mobile-friendly booking calendar.
- Responsive forms and cards.

## Student Navigation

- Dashboard.
- Book Facilities.
- My Bookings.
- Find Matches.
- My Matches.
- Find Teammates.
- Teams.
- Invitations.
- AI Recommendations.
- Announcements.
- Settings.

## Administrator Navigation

- Dashboard.
- Students.
- Sports.
- Facilities.
- Bookings.
- Matches.
- Teams.
- Announcements.
- Reports.
- Complaints.
- Audit Logs.
- Settings.

## UI Components

Create reusable components for:

- Buttons.
- Form inputs.
- Select menus.
- Search bars.
- Filter controls.
- Status indicators.
- Match cards.
- Facility cards.
- Player cards.
- Team cards.
- Booking calendar.
- Data tables.
- Pagination.
- Confirmation dialogs.
- Toast notifications.
- Loading indicators.
- Skeleton loaders.
- Empty states.
- Error states.
- Charts.
- Breadcrumbs.

## Design Quality

- Consistent spacing.
- Consistent typography.
- Professional visual hierarchy.
- Rounded cards where appropriate.
- Subtle shadows.
- Meaningful icons.
- Clear primary actions.
- Responsive behavior.
- Accessible forms.
- Keyboard navigation.
- Visible focus indicators.
- Appropriate ARIA attributes.
- WCAG 2.2 AA accessibility targets where practical.

Avoid excessive animations, gradients, and decorative elements.

## Dark Mode

Implement light and dark theme support if practical.

Persist the user's theme preference.

Ensure both themes maintain appropriate contrast and usability.

## Logo

Create a replaceable AirPlay logo asset or simple original SVG wordmark.

Do not use copyrighted university branding without permission.

Make it easy to replace the temporary logo with the final approved project logo.

---

# 31. Security Requirements

Security is mandatory.

Implement:

- Server-side authorization.
- Role-based authorization.
- Resource ownership checks.
- Secure authentication cookies.
- HTTPS configuration.
- Anti-forgery protection where applicable.
- Input validation.
- Output encoding.
- XSS prevention.
- SQL injection prevention.
- Protection against insecure direct object references.
- Rate limiting for sensitive actions.
- Safe file upload validation.
- Secure secret management.
- Secure session handling.
- Appropriate security headers.
- Production-safe exception handling.
- Logging without sensitive data exposure.

## Resource Authorization

Students must not be able to:

- Modify another student's booking without authorization.
- Access private matches without permission.
- Read unauthorized chat messages.
- Accept invitations intended for another user.
- Change their own role.
- Approve their own booking through administrative endpoints.
- Access administrative reports.
- Modify another student's profile.
- Manipulate match capacity through direct requests.
- Bypass booking limits by calling backend services directly.

Apply authorization checks to every relevant server-side operation.

## File Uploads

For profile pictures, facility images, and team logos:

- Validate allowed file types.
- Validate file signatures where appropriate.
- Enforce file size limits.
- Generate safe file names.
- Prevent path traversal.
- Reject executable or unsafe content.
- Store uploads securely.
- Provide fallback images.

## Privacy

Collect only information required for university sports management.

Respect profile visibility settings.

Do not expose private emails, complaint details, or administrative records unnecessarily.

Do not log OAuth tokens or credentials.

---

# 32. Audit Logging

Implement administrative audit logs.

Record important actions including:

- Booking approval.
- Booking rejection.
- Administrative cancellation.
- Booking rescheduling.
- Facility creation.
- Facility updates.
- Facility closures.
- Account suspension.
- Account reactivation.
- Role changes.
- Booking policy changes.
- System settings changes.
- Complaint resolution.
- Administrative record corrections.

## Audit Information

- Actor.
- Action.
- Entity type.
- Entity identifier.
- Timestamp.
- Relevant change summary.
- Reason where applicable.

Prevent unauthorized modification or deletion of audit records.

Do not include secrets or unnecessary sensitive information in audit logs.

---

# 33. Background Jobs

Implement reliable background processing for:

- Upcoming booking reminders.
- Upcoming match reminders.
- Invitation expiration.
- Pending booking expiration.
- Waitlist offer expiration.
- Scheduled announcements.
- Restriction expiration.
- Eligible booking and match status updates.

Jobs must be idempotent.

Prevent duplicate notifications and repeated processing.

Use persistent database state to support recovery after application restarts.

Do not automatically mark attendance or fabricate match results.

Document any limitations of in-process background services in multi-instance deployments.

---

# 34. Validation and Error Handling

Implement client-side validation for usability and server-side validation for correctness.

Handle:

- Invalid form inputs.
- Duplicate records.
- Booking conflicts.
- Expired invitations.
- Full matches.
- Unauthorized access.
- Missing records.
- Database failures.
- Authentication failures.
- File upload failures.
- Invalid state transitions.
- Concurrency conflicts.
- Network disconnections.

Display meaningful user-friendly error messages.

Use structured application logging.

Do not display stack traces or database credentials in production.

Preserve form input when recoverable errors occur.

---

# 35. Performance Requirements

- Use asynchronous I/O.
- Avoid unnecessary database queries.
- Prevent N+1 query problems.
- Use projections for read-only lists.
- Use no-tracking queries where appropriate.
- Paginate large datasets.
- Add suitable database indexes.
- Avoid loading entire database tables into memory.
- Optimize recommendation queries.
- Cache appropriate non-sensitive configuration data.
- Use efficient chart aggregation queries.
- Optimize image sizes.
- Dispose resources correctly.

For Blazor Interactive Server, use appropriate DbContext lifetimes, such as IDbContextFactory where necessary.

Do not share a long-lived DbContext across concurrent operations.

Ensure the application remains functional during normal university-scale concurrent usage.

Document performance assumptions and test results.

---

# 36. Testing Requirements

Create automated tests for all critical workflows.

## Authentication Tests

- Valid university account accepted.
- Personal Gmail account rejected.
- Similar-looking unauthorized domain rejected.
- Unverified email rejected.
- Unauthorized administrator access rejected.
- Suspended account restricted.

## Booking Tests

- Valid booking succeeds.
- Past booking rejected.
- Booking outside operating hours rejected.
- Booking during maintenance rejected.
- Overlapping booking rejected.
- Concurrent booking requests cannot double-book a slot.
- Booking limit enforced.
- Cancellation deadline enforced.
- Cancelled booking releases capacity.
- Rejected booking releases capacity.
- Expired pending booking releases capacity.
- Failed rescheduling preserves the original booking.

## Match Tests

- Match creation succeeds with eligible booking.
- Duplicate participation rejected.
- Capacity limit enforced.
- Concurrent joins cannot exceed capacity.
- Private match access restricted.
- Schedule conflicts rejected.
- Join approval works.
- Waitlist promotion works.
- Booking cancellation affects associated match correctly.

## Invitation Tests

- Invitation creation.
- Duplicate invitation prevention.
- Invitation acceptance.
- Invitation rejection.
- Invitation expiration.
- Unauthorized acceptance rejected.
- Full-match acceptance rejected.

## Team Tests

- Team creation.
- Team invitation.
- Membership request.
- Captain permissions.
- Unauthorized member removal rejected.
- Captaincy transfer.

## Recommendation Tests

- Relevant matches rank above irrelevant matches.
- Ineligible matches excluded.
- Preferred positions considered.
- Availability considered.
- Cold-start recommendations work.
- Team balancing produces valid teams.
- Missing profile data handled correctly.

## Security Tests

- Student cannot access administrator functions.
- Student cannot edit another student's booking.
- Unauthorized chat access rejected.
- Unauthorized role changes rejected.
- Private profile data protected.
- Invalid uploads rejected.

## Integration Tests

Use a suitable isolated SQL Server test database for tests that depend on SQL Server constraints, locking, transactions, or concurrency.

Do not rely exclusively on EF Core InMemory for relational correctness.

## End-to-End Testing

Test complete user journeys:

- Student login and onboarding.
- Facility booking.
- Match creation.
- Invitation sending.
- Invitation acceptance.
- Match joining.
- Team formation.
- Notifications.
- Administrative booking approval.
- Facility closure.
- Booking cancellation.
- Report generation.

Record actual test outcomes.

Do not claim tests passed unless they were executed successfully.

---

# 37. Documentation

Create comprehensive project documentation.

## README.md

Include:

- Project introduction.
- Features.
- Technology stack.
- Architecture overview.
- Prerequisites.
- Installation instructions.
- SQL Server configuration.
- Google OAuth configuration.
- Development authentication configuration.
- Database migration commands.
- Application startup commands.
- Test commands.
- Troubleshooting.
- Deployment instructions.
- Known limitations.

## Additional Documentation

Create documentation for:

- System architecture.
- Database schema.
- Entity relationship diagram.
- Use case diagram.
- Booking workflow.
- Match creation workflow.
- Authentication workflow.
- Invitation workflow.
- Recommendation algorithm.
- Security design.
- Testing strategy.
- Deployment.
- Student user guide.
- Administrator user guide.

Use Mermaid diagrams where suitable.

Include actual implementation details rather than generic documentation.

## FYP Documentation

Include a concise technical explanation suitable for a university project demonstration:

- Problem statement.
- Proposed solution.
- Functional requirements.
- Nonfunctional requirements.
- System modules.
- Architecture.
- Database design.
- AI methodology.
- Security controls.
- Testing methodology.
- Limitations.
- Future enhancements.

Do not fabricate survey results, user feedback, research citations, or evaluation metrics.

---

# 38. Deployment Requirements

Prepare the application for local development and eventual deployment.

## Local Development

Document commands for:

- Restoring packages.
- Building the solution.
- Configuring user secrets.
- Applying EF Core migrations.
- Seeding development data.
- Running the application.
- Running tests.

## Production Deployment

Provide configuration guidance for:

- IIS or a compatible ASP.NET Core hosting environment.
- SQL Server.
- HTTPS.
- Environment variables.
- Google OAuth redirect URLs.
- Database migration strategy.
- Persistent data protection keys.
- File storage.
- Logging.
- Database backups.
- Health checks.

Provide optional Docker configuration if it improves reproducibility.

Do not require Docker for ordinary Windows development.

Do not deploy to a public server without explicit authorization.

Do not run destructive database commands against an existing database without explicit approval.

---

# 39. Scope Boundaries

The initial release focuses on Air University futsal booking and management.

Do not unnecessarily implement:

- Online payments.
- E-commerce.
- Betting.
- Public non-university registration.
- Live video streaming.
- Voice calling.
- Complex social media functionality.
- Native Android or iOS applications.
- Facial recognition.
- Biometric attendance.
- Mandatory paid AI integrations.

Keep the architecture extensible for future enhancements.

---

# 40. Implementation Roadmap

Implement the project in the following order.

## Phase 1 — Project Foundation

- Inspect environment.
- Initialize solution.
- Create project structure.
- Configure dependencies.
- Create documentation files.
- Establish application architecture.
- Configure logging.
- Configure SQL Server.

## Phase 2 — Database and Authentication

- Create domain entities.
- Configure EF Core.
- Create migrations.
- Seed initial configuration.
- Implement Identity.
- Implement Google authentication.
- Implement authorization.
- Implement development authentication.

## Phase 3 — UI Foundation

- Create AirPlay design system.
- Create landing page.
- Create student layout.
- Create administrator layout.
- Create responsive navigation.
- Create reusable UI components.
- Implement error and loading states.

## Phase 4 — Student Profiles and Facilities

- Implement onboarding.
- Implement profile management.
- Implement sports management.
- Implement facility management.
- Implement operating hours.
- Implement facility closures.

## Phase 5 — Booking System

- Implement booking availability.
- Implement calendar.
- Implement transactional reservation logic.
- Implement booking policies.
- Implement booking management.
- Implement approval workflows.
- Implement cancellation and rescheduling.
- Test concurrency.

## Phase 6 — Match Management

- Implement match creation.
- Implement public and private matches.
- Implement match discovery.
- Implement participation.
- Implement approval requests.
- Implement waitlists.
- Implement participant management.

## Phase 7 — Teams and Invitations

- Implement persistent teams.
- Implement teammate discovery.
- Implement team membership.
- Implement invitations.
- Implement invitation responses.

## Phase 8 — Communication

- Implement persistent notifications.
- Implement real-time updates.
- Implement match chat.
- Implement reminders.
- Implement announcements.

## Phase 9 — AI Features

- Implement recommendation engine.
- Implement match recommendations.
- Implement teammate recommendations.
- Implement time slot recommendations.
- Implement intelligent team balancing.
- Implement recommendation feedback.
- Test and document AI algorithms.

## Phase 10 — Attendance and Administration

- Implement attendance.
- Implement match results.
- Implement student statistics.
- Implement administrative dashboard.
- Implement user management.
- Implement restrictions.
- Implement complaint management.
- Implement audit logs.

## Phase 11 — Analytics and Reports

- Implement dashboard charts.
- Implement utilization analytics.
- Implement reporting filters.
- Implement CSV export.
- Implement Excel export.
- Verify report accuracy.

## Phase 12 — Quality Assurance

- Complete automated tests.
- Test security.
- Test concurrency.
- Test mobile responsiveness.
- Test accessibility.
- Fix runtime issues.
- Remove unused template code.
- Verify all navigation and buttons.
- Review database design.
- Review performance.

## Phase 13 — Final Delivery

- Complete documentation.
- Verify setup instructions.
- Verify migrations on a clean database.
- Verify build.
- Verify automated tests.
- Verify production configuration.
- Prepare demonstration data.
- Prepare FYP demonstration guide.
- Update PROGRESS.md.
- Provide final implementation summary.

---

# 41. Final Acceptance Criteria

The project is complete only when:

- The solution builds successfully.
- The application runs successfully.
- SQL Server integration works.
- EF Core migrations work.
- Google authentication is implemented and ready for valid credentials.
- Unauthorized email domains are rejected.
- Student and administrator permissions are enforced.
- Students can complete profiles.
- Administrators can manage sports and facilities.
- Students can view real facility availability.
- Students can create bookings.
- Double booking is prevented under concurrent requests.
- Booking approval, cancellation, and rescheduling work.
- Students can create public and private matches.
- Students can discover and join matches.
- Match capacity is enforced.
- Waitlists work.
- Students can create teams.
- Students can find teammates.
- Invitations work.
- Notifications work.
- Match chat works.
- AI recommendations use meaningful scoring.
- Intelligent team balancing works.
- Attendance and results work.
- Administrative dashboards use real database data.
- Reports and exports work.
- Announcements work.
- Complaints and feedback work.
- Audit logs work.
- Security checks are implemented.
- Responsive layouts work.
- All essential buttons and navigation links function.
- Automated tests cover critical workflows.
- Documentation is complete.
- No critical feature remains a placeholder.
- No secrets are committed to source control.

External credential-dependent features must be clearly marked as awaiting configuration until they have been tested with valid credentials.

---

# 42. Final Instructions to Codex

Begin development now.

First:

1. Inspect the current workspace.
2. Inspect installed .NET SDKs and available development tools.
3. Determine the appropriate SQL Server development configuration.
4. Create AGENTS.md.
5. Create PROJECT_SPEC.md.
6. Create PROGRESS.md.
7. Establish the implementation plan.
8. Initialize the solution and projects.
9. Begin Phase 1.

Do not stop after creating the implementation plan.

Continue implementing the actual application.

At the end of every phase:

- Build the solution.
- Execute relevant tests.
- Fix discovered issues.
- Update PROGRESS.md.
- Record any architectural decisions.
- Identify genuine blockers.
- Continue to the next phase when possible.

If the conversation context becomes limited, preserve all important project state in the repository documentation so development can resume without losing requirements.

Do not reduce the project to a basic CRUD application.

Do not replace functional modules with mock data.

Do not silently omit requirements.

Do not redesign the project into a different technology stack.

Prioritize correctness, security, maintainability, functionality, and professional user experience.

The final product should be a fully functional, database-driven, university-exclusive, AI-powered sports booking and management platform suitable for an Air University Final Year Project demonstration.

Build AirPlay.