using AirPlay;
using Microsoft.EntityFrameworkCore;
using Xunit;

public sealed class ValidationDatabase : IAsyncLifetime
{
    readonly string connection = Design.Local.Replace("AirPlayAU", "AirPlayTest_" + Guid.NewGuid().ToString("N"));
    public Store Open() => new(new DbContextOptionsBuilder<Store>().UseSqlServer(connection).Options);
    public async Task InitializeAsync()
    {
        await using var db = Open();
        await db.Database.MigrateAsync();
    }
    public Task DisposeAsync() => Task.CompletedTask;
}

public sealed class SportsOfficeWorkflowTests(ValidationDatabase database) : IClassFixture<ValidationDatabase>
{
    static async Task Role(Store db, string userId, string roleName)
    {
        var role = await db.Roles.SingleAsync(r => r.Name == roleName);
        db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = userId, RoleId = role.Id });
    }

    [Fact]
    public async Task FutsalNeedsEightDistinctCardsAndManagerVerification()
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "f-owner", Registration = "F-CARD-0" };
        var manager = new Player { Id = "f-manager" };
        var admin = new Player { Id = "f-admin" };
        var group = Enumerable.Range(1, 7).Select(i => new Player { Id = "f-" + i, Registration = "F-CARD-" + i }).ToArray();
        db.Users.AddRange(new[] { owner, manager, admin }.Concat(group));
        var booking = new Booking { Owner = owner, Venue = new Venue { Name = "Futsal", SportId = 1 }, SportId = 1, Status = "Pending", Start = DateTime.UtcNow.AddDays(1), End = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Add(booking);
        await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); foreach (var p in group) await Role(db, p.Id, "STUDENT");
        await Role(db, manager.Id, "SPORTS_COURT_MANAGER"); await Role(db, admin.Id, "ADMIN"); await db.SaveChangesAsync();
        await UniversityWorkflows.AddFutsalCards(db, owner, booking.Id, group.Take(6).Select(p => p.Registration.Replace('-', ' ')));
        await db.SaveChangesAsync();
        Assert.Equal(7, await db.BookingCards.CountAsync(c => c.BookingId == booking.Id));
        var secondBooking = new Booking { Owner = group[0], Venue = booking.Venue, SportId = 1, Status = "Pending",
            Start = booking.Start.AddDays(1), End = booking.End.AddDays(1) };
        db.Add(secondBooking); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.AddFutsalCards(db, group[0], secondBooking.Id, []));
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, booking, manager, false, "Confirmed", ""));
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, booking, admin, true, "Confirmed", ""));
        await UniversityWorkflows.AddFutsalCards(db, owner, booking.Id, group.Select(p => p.Registration));
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, booking, manager, false, "Confirmed", ""));
        foreach (var card in await db.BookingCards.Where(c => c.BookingId == booking.Id).ToListAsync())
            await UniversityWorkflows.VerifyCard(db, manager, card.Id, true);
        await Reservations.Transition(db, booking, manager, false, "Confirmed", "");
        await db.SaveChangesAsync();
        Assert.Equal("Confirmed", booking.Status);
        Assert.Contains(await db.Audits.ToListAsync(), a => a.Action == "Booking status changed" && a.Detail == "Pending -> Confirmed");
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task ManagerCannotVerifyCardAfterStudentChangesUniversityIdentity()
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "stale-card-owner", Registration = "AU12345" };
        var manager = new Player { Id = "stale-card-manager" };
        db.AddRange(owner, manager);
        var booking = new Booking { Owner = owner, Venue = new Venue { Name = "Stale card court", SportId = 1 }, SportId = 1,
            Status = "Pending", Start = DateTime.UtcNow.AddDays(1), End = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Add(booking); await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, manager.Id, "SPORTS_COURT_MANAGER");
        var card = new BookingCard { BookingId = booking.Id, StudentId = owner.Id, CardNumber = owner.Registration };
        db.BookingCards.Add(card); await db.SaveChangesAsync();
        owner.Registration = "AU54321"; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.VerifyCard(db, manager, card.Id, true));
        Assert.False(card.Verified);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task StudentCardChangeIsUniqueAndBlockedByActiveSportsRecords()
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "card-change-owner", Registration = "CARDONE" };
        var other = new Player { Id = "card-change-other", Registration = "CARDTWO" };
        db.AddRange(owner, other); await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, other.Id, "STUDENT"); await db.SaveChangesAsync();
        var booking = new Booking { Owner = owner, Venue = new Venue { Name = "Card hold", SportId = 1 }, SportId = 1,
            Status = "Pending", Start = DateTime.UtcNow.AddDays(1), End = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Add(booking); await db.SaveChangesAsync();
        db.BookingCards.Add(new BookingCard { BookingId = booking.Id, StudentId = owner.Id, CardNumber = owner.Registration });
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.UpdateStudentCard(db, owner, "CARD THREE"));
        booking.Status = "Rejected"; await db.SaveChangesAsync();
        var issue = new BasketballIssue { StudentId = owner.Id, CardNumber = owner.Registration, Status = "Requested" };
        db.BasketballIssues.Add(issue); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.UpdateStudentCard(db, owner, "CARD THREE"));
        issue.Status = "Returned"; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.UpdateStudentCard(db, owner, "card-two"));
        await UniversityWorkflows.UpdateStudentCard(db, owner, " card-three ");
        Assert.Equal("CARDTHREE", owner.Registration);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task BasketballNeedsCardRegisterAndAvailableEquipment()
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "b-owner", Registration = "B-CARD" };
        var manager = new Player { Id = "b-manager" };
        db.AddRange(owner, manager);
        await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, manager.Id, "SPORTS_COURT_MANAGER"); await db.SaveChangesAsync();
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        stock.Total = stock.Available = 1;
        await UniversityWorkflows.RequestBasketball(db, owner); await db.SaveChangesAsync();
        Assert.Single(await db.Notices.Where(n => n.PlayerId == manager.Id).ToListAsync());
        Assert.Contains(await db.Audits.ToListAsync(), a => a.Action == "Basketball requested");
        var issue = await db.BasketballIssues.SingleAsync(i => i.StudentId == owner.Id);
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.IssueBasketball(db, manager, issue.Id));
        await UniversityWorkflows.VerifyBasketballCard(db, manager, issue.Id);
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.IssueBasketball(db, manager, issue.Id));
        await UniversityWorkflows.RecordRegisterSignature(db, manager, issue.Id);
        await UniversityWorkflows.IssueBasketball(db, manager, issue.Id);
        Assert.Equal(0, stock.Available);
        await Assert.ThrowsAsync<Refused>(() => UniversityWorkflows.IssueBasketball(db, manager, issue.Id));
        await UniversityWorkflows.ReturnBasketball(db, manager, issue.Id);
        Assert.Equal(1, stock.Available);
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task TableTennisAndBadmintonNeedOneManagerVerifiedCard(int sportId)
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "single-owner-" + sportId, Registration = "SINGLE-CARD-" + sportId };
        var manager = new Player { Id = "single-manager-" + sportId };
        db.AddRange(owner, manager);
        var booking = new Booking { Owner = owner, Venue = new Venue { Name = "Single sport " + sportId, SportId = sportId }, SportId = sportId, Status = "Pending", Start = DateTime.UtcNow.AddDays(1), End = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Add(booking); await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, manager.Id, "SPORTS_COURT_MANAGER");
        var card = new BookingCard { BookingId = booking.Id, StudentId = owner.Id, CardNumber = owner.Registration };
        db.BookingCards.Add(card); await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, booking, manager, false, "Confirmed", ""));
        await UniversityWorkflows.VerifyCard(db, manager, card.Id, true);
        await Reservations.Transition(db, booking, manager, false, "Confirmed", "");
        Assert.Equal("Confirmed", booking.Status);
        await tx.RollbackAsync();
    }

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    public async Task SingleCardSportsRejectCardsThatDoNotBelongToTheBookingOwner(int sportId)
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "wrong-card-owner-" + sportId, Registration = "OWNER-CARD-" + sportId };
        var other = new Player { Id = "wrong-card-other-" + sportId, Registration = "OTHER-CARD-" + sportId };
        var manager = new Player { Id = "wrong-card-manager-" + sportId };
        db.AddRange(owner, other, manager);
        var booking = new Booking { Owner = owner, Venue = new Venue { Name = "Wrong card court " + sportId, SportId = sportId },
            SportId = sportId, Status = "Pending", Start = DateTime.UtcNow.AddDays(1), End = DateTime.UtcNow.AddDays(1).AddHours(1) };
        db.Add(booking); await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, other.Id, "STUDENT"); await Role(db, manager.Id, "SPORTS_COURT_MANAGER");
        db.BookingCards.Add(new BookingCard { BookingId = booking.Id, StudentId = other.Id, CardNumber = other.Registration, Verified = true });
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, booking, manager, false, "Confirmed", ""));
        Assert.Equal("Pending", booking.Status);
        await tx.RollbackAsync();
    }

    [Fact]
    public async Task NewBookingNotifiesStudentsManagerAndAdminOnlyAfterItIsSaved()
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        var owner = new Player { Id = "notify-owner", Registration = "NOTIFY1" };
        var member = new Player { Id = "notify-member", Registration = "NOTIFY2" };
        var manager = new Player { Id = "notify-manager" };
        var admin = new Player { Id = "notify-admin" };
        var venue = new Venue { Name = "Notification court", SportId = 1 };
        db.AddRange(owner, member, manager, admin, venue); await db.SaveChangesAsync();
        await Role(db, owner.Id, "STUDENT"); await Role(db, member.Id, "STUDENT"); await Role(db, manager.Id, "SPORTS_COURT_MANAGER"); await Role(db, admin.Id, "ADMIN");
        await db.SaveChangesAsync();
        var start = Rules.Utc(Rules.Local(DateTime.UtcNow).Date.AddDays(2).AddHours(10));
        await Reservations.Reserve(db, owner, venue.Id, start, "Practice");
        await db.SaveChangesAsync();
        Assert.Single(await db.Notices.Where(n => n.PlayerId == owner.Id).ToListAsync());
        Assert.Single(await db.Notices.Where(n => n.PlayerId == manager.Id).ToListAsync());
        Assert.Single(await db.Notices.Where(n => n.PlayerId == admin.Id).ToListAsync());
        var booking = await db.Bookings.SingleAsync();
        Assert.Contains(await db.Audits.ToListAsync(), a => a.Action == "Booking requested" && a.Target == "Booking #" + booking.Id);
        await UniversityWorkflows.AddFutsalCards(db, owner, booking.Id, [member.Registration]);
        await db.SaveChangesAsync();
        Assert.Equal(2, await db.Notices.CountAsync(n => n.PlayerId == manager.Id));
        Assert.Single(await db.Notices.Where(n => n.PlayerId == admin.Id).ToListAsync());
        await UniversityWorkflows.AddFutsalCards(db, owner, booking.Id, [member.Registration]);
        await db.SaveChangesAsync();
        Assert.Equal(2, await db.Notices.CountAsync(n => n.PlayerId == manager.Id));
        Assert.Contains(await db.Audits.ToListAsync(), a => a.Action == "Futsal cards submitted");
        await tx.RollbackAsync();
    }
}

public sealed class ValidationSqlTests(ValidationDatabase database) : IClassFixture<ValidationDatabase>
{
    readonly Player owner = new() { Id = "owner", Registration = "CARD-owner" };
    readonly Player other = new() { Id = "other", Registration = "CARD-other" };
    readonly Player admin = new() { Id = "admin", Registration = "CARD-admin" };
    readonly Venue venue = new() { Name = "Test court", SportId = 1 };
    readonly DateTime start = Rules.Utc(Rules.Local(DateTime.UtcNow).Date.AddDays(2).AddHours(10));

    // Keep each scenario independent even if its final assertion fails.
    async Task Scenario(Func<Store, Booking, Task> check)
    {
        await using var db = database.Open();
        await using var tx = await db.Gate();
        db.AddRange(owner, other, admin, venue);
        var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
        db.UserRoles.AddRange(new[]
        {
            new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = owner.Id, RoleId = studentRole.Id },
            new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = other.Id, RoleId = studentRole.Id }
        });
        var b = new Booking { Venue = venue, Owner = owner, SportId = 1, Status = "Confirmed", Start = start, End = start.AddHours(1), Purpose = "Practice" };
        db.Add(b);
        await db.SaveChangesAsync();
        await check(db, b);
    }

    [Fact]
    public Task DashboardCharts() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        db.Seats.Add(new Seat { Game = new Game { Booking = b }, Player = other, Status = "Joined" });
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Analytics.Charts(db, other, db.Bookings));
        var rows = await Analytics.Charts(db, admin, db.Bookings);
        Assert.Contains(new ReportRow("Start hour (PKT)", "", "10:00", 1, 60), rows);
        Assert.Equal(1, rows.Single(r => r.Venue == "Joined seats by day").Count);
        Assert.Equal(0, rows.Single(r => r.Venue == "Cancellations by play date").Count);
    });

    [Fact]
    public Task ReportFilters() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        owner.Department = "CS";
        db.Games.Add(new Game { Booking = b, Cancelled = true });
        await db.SaveChangesAsync();
        var day = Rules.Local(start).Date;
        var f = new ReportFilter(day, day, venue.Id, 1, "Confirmed", "CS", "Cancelled", "Weekly");
        var data = await ReportData.Read(db, admin, f);
        Assert.Equal(60, Assert.Single(data.Totals).Minutes);
        Assert.Equal(60, Assert.Single(data.Usage).Reserved);
        Assert.Contains(data.Trends, x => x.Venue == "Bookings by week");
        Assert.Empty((await ReportData.Read(db, admin, f with { Match = "Scheduled or played" })).Totals);
        Assert.Empty((await ReportData.Read(db, admin, f with { Department = "Other" })).Totals);
        await Assert.ThrowsAsync<Refused>(() => ReportData.Read(db, owner, f));
        await Assert.ThrowsAsync<Refused>(() => ReportData.Read(db, admin, f with { Through = day.AddDays(-1) }));
    });

    [Fact]
    public Task AccuracyAcrossLocalMidnightAndMonthEnd() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        var day = new DateTime(2026, 2, 28);
        DateTime At(int minutes) => Rules.Utc(day.AddMinutes(minutes));
        venue.Open = 0; venue.Close = 24;
        b.Start = At(0); b.End = At(60);
        Booking Row(int minute, string status) => new()
        {
            Venue = venue, Owner = owner, SportId = 1, Start = At(minute), End = At(minute + 60), Status = status
        };
        db.AddRange(Row(-60, "Confirmed"), Row(60, "Cancelled"), Row(120, "No-show"),
            Row(1440, "Completed"), Row(1500, "Completed"), Row(2880, "Confirmed"));
        db.Closures.Add(new Closure { Venue = venue, Start = At(1380), End = At(1440) });
        db.Ratings.Add(new Rating { Player = owner, Target = "M1", Choice = "Helpful", Created = At(45) });
        await db.SaveChangesAsync();
        var scope = new ReportFilter(day, day.AddDays(1), Interval: "Monthly");
        var result = await ReportData.Read(db, admin, scope);
        Assert.Equal(5, result.Totals.Sum(x => x.Count));
        Assert.Equal(300, result.Totals.Sum(x => x.Minutes));
        Assert.Equal(1, result.Totals.Single(x => x.Status == "No-show").Count);
        Assert.Equal(new[] { 3, 2 }, result.Trends.Where(x => x.Venue == "Bookings by month").Select(x => x.Count));
        Assert.Equal(1, result.Trends.Where(x => x.Venue == "Cancellations by play date").Sum(x => x.Count));
        Assert.Equal(1, result.Trends.Single(x => x.Venue == "Feedback (all venues)").Count);
        var usage = Assert.Single(result.Usage);
        Assert.Equal(2820, usage.Available);
        Assert.Equal(180, usage.Reserved);
        Assert.Equal(6.38, Math.Round(usage.Percent!.Value, 2));
        var filtered = await ReportData.Read(db, admin, scope with { Status = "Completed" });
        Assert.Equal(2, Assert.Single(filtered.Totals).Count);
        Assert.Equal(120, Assert.Single(filtered.Usage).Reserved);
        Assert.DoesNotContain(filtered.Trends, x => x.Venue.StartsWith("Feedback"));
    });

    [Fact]
    public Task CircuitRejectsStaleIdentity() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        admin.Email = "admin@students.au.edu.pk";
        admin.EmailConfirmed = true;
        admin.SecurityStamp = "current";
        await db.SaveChangesAsync();
        long expires = DateTime.UtcNow.AddMinutes(1).Ticks;
        Task<Player> Verify(long end, string stamp = "current") => SessionAccess.Verify(db, admin.Id, stamp, end, true);
        Assert.Equal(admin.Id, (await Verify(expires)).Id);
        await Assert.ThrowsAsync<Refused>(() => Verify(0));
        await Assert.ThrowsAsync<Refused>(() => Verify(long.MaxValue));
        await Assert.ThrowsAsync<Refused>(() => Verify(DateTime.UtcNow.AddMinutes(-1).Ticks));
        await Assert.ThrowsAsync<Refused>(() => Verify(expires, "previous"));
        admin.Until = DateTime.UtcNow.AddMinutes(1);
        await Assert.ThrowsAsync<Refused>(() => Verify(expires));
        admin.Until = null;
        db.UserRoles.Remove(await db.UserRoles.SingleAsync(m => m.UserId == admin.Id));
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Verify(expires));
    });

    [Fact]
    public Task ChatPrivacyAfterChanges() => Scenario(async (db, b) =>
    {
        var game = new Game { Booking = b, Private = true };
        var seat = new Seat { Game = game, Status = "Joined", Player = other };
        var post = new Post { Game = game, Body = "Private text", Author = owner };
        db.AddRange(post, seat);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Rosters.ReportPost(db, admin, post.Id));
        await Rosters.ReportPost(db, other, post.Id);
        await db.SaveChangesAsync();
        Assert.Equal(other.Id, (await db.Tickets.SingleAsync()).AuthorId);
        post.Hidden = true; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Rosters.ReportPost(db, other, post.Id));
        post.Hidden = false; seat.Status = "Left"; await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Rosters.ReportPost(db, other, post.Id));
        seat.Status = "Joined"; b.Status = "Cancelled"; await db.SaveChangesAsync();
        Assert.Empty(await Rosters.ChatMemberships(db, other.Id).ToListAsync());
        await Assert.ThrowsAsync<Refused>(() => Rosters.Chat(db, other, game.Id, "Late"));
        await Assert.ThrowsAsync<Refused>(() => Rosters.ReportPost(db, other, post.Id));
    });

    [Fact]
    public Task AttendanceCorrections() => Scenario(async (db, b) =>
    {
        var seat = new Seat { Player = other, Game = new Game { Booking = b }, Status = "Joined" };
        db.Add(seat);
        await db.SaveChangesAsync();
        Task Mark(Player actor, string mark) => PostMatch.Mark(db, actor, seat.Id, mark);
        await Assert.ThrowsAsync<Refused>(() => Mark(owner, "Present"));
        b.Start = DateTime.UtcNow.AddHours(-2); b.End = b.Start.AddHours(1);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Mark(other, "Present"));
        await Mark(owner, "Absent");
        await Mark(owner, "Excused");
        Assert.Equal("Excused", seat.Attendance);
        await Mark(owner, "Unrecorded");
        Assert.Empty(seat.Attendance);
        seat.Status = "Left";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Mark(owner, "Absent"));
    });

    [Fact]
    public Task FinishedScores() => Scenario(async (db, b) =>
    {
        var game = new Game { Booking = b };
        db.Add(game); await db.SaveChangesAsync();
        Task Record(Player actor, string score) => PostMatch.Record(db, actor, game.Id, score, "Final");
        await Assert.ThrowsAsync<Refused>(() => Record(owner, "2-1"));
        b.Start = DateTime.UtcNow.AddHours(-2); b.End = b.Start.AddHours(1);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Record(other, "2-1"));
        await Assert.ThrowsAsync<Refused>(() => Record(owner, "-1-0"));
        await Record(owner, "2 : 2");
        Assert.Equal("Draw", PostMatch.Outcome(game.Result));
        Assert.Equal("Final", game.ResultNotes);
        await Record(owner, "1-2");
        Assert.Equal("Green wins", PostMatch.Outcome(game.Result));
    });

    [Fact]
    public Task PersonalStatistics() => Scenario(async (db, b) =>
    {
        var g = new Game { Booking = b };
        var seat = new Seat { Game = g, Player = other, Status = "Joined", Attendance = "Excused" };
        db.Add(seat); await db.SaveChangesAsync();
        Assert.Equal(1, (await StudentStats.Read(db, other)).Upcoming);
        Assert.Equal(0, (await StudentStats.Read(db, owner)).Joined);
        b.Start = DateTime.UtcNow.AddHours(-2); b.End = b.Start.AddHours(1);
        await db.SaveChangesAsync();
        Assert.Equal("No attendance marks", (await StudentStats.Read(db, other)).Rate);
        seat.Attendance = "Present"; await db.SaveChangesAsync();
        Assert.Equal("100% attendance", (await StudentStats.Read(db, other)).Rate);
        g.Cancelled = true; await db.SaveChangesAsync();
        Assert.Equal(0, (await StudentStats.Read(db, other)).Finished);
    });

    async Task MakeAdmin(Store db)
    {
        var role = await db.Roles.SingleAsync(r => r.Name == "ADMIN");
        db.UserRoles.Add(new() { UserId = admin.Id, RoleId = role.Id });
        await db.SaveChangesAsync();
    }

    [Fact]
    public Task AdminMetrics() => Scenario(async (db, b) =>
    {
        await Assert.ThrowsAsync<Refused>(() => AdminOverview.Read(db, owner));
        await MakeAdmin(db);
        db.Games.Add(new Game { Booking = b });
        await db.SaveChangesAsync();
        var metrics = await AdminOverview.Read(db, admin);
        Assert.Equal(1, metrics.Confirmed);
        Assert.Equal(1, metrics.Upcoming);
        Assert.Equal("No outcomes yet", metrics.NoShowRate);
        b.Status = "No-show"; await db.SaveChangesAsync();
        Assert.Equal("100%", (await AdminOverview.Read(db, admin)).NoShowRate);
    });

    [Fact]
    public Task DirectoryAccess() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        owner.Department = "CS";
        db.Seats.Add(new Seat { Game = new Game { Booking = b, Title = "Game" }, Player = other, Status = "Joined" });
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => StudentDirectory.History(db, other, owner.Id, 0));
        Assert.Single(await StudentDirectory.Search(db, admin, "", "CS", "Active", 0));
        Assert.Empty(await StudentDirectory.Search(db, admin, "", "CS", "Suspended", 0));
        Assert.Contains("Booking", Assert.Single(await StudentDirectory.History(db, admin, owner.Id, 0)).Title);
        Assert.Contains("Match", Assert.Single(await StudentDirectory.History(db, admin, other.Id, 0)).Title);
    });

    [Fact]
    public Task BookingPause() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        var until = DateTime.UtcNow.AddDays(1);
        await Assert.ThrowsAsync<Refused>(() => BookingRestrictions.Set(db, other, owner, until, "Review"));
        await BookingRestrictions.Set(db, admin, other, until, "Review");
        await db.SaveChangesAsync();
        Assert.False(other.Suspended());
        Task Reserve() => Reservations.Reserve(db, other, venue.Id, start.AddHours(1), "Practice");
        var error = await Assert.ThrowsAsync<Refused>(Reserve);
        Assert.Contains("Review", error.Message);
        await BookingRestrictions.Set(db, admin, other, null, "Resolved");
        await Reserve();
        Assert.Equal("Confirmed", b.Status);
    });

    [Fact]
    public Task CaseLifecycle() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        var ticket = new Ticket { Author = owner, Body = "Private" };
        db.Add(ticket); await db.SaveChangesAsync();
        Task Review(Player p, string state) => Cases.Review(db, p, ticket.Id, state, "Response");
        await Assert.ThrowsAsync<Refused>(() => Review(other, "Resolved"));
        await Review(admin, "In review");
        Assert.Equal(admin.Id, ticket.AssignedToId);
        Assert.Null(ticket.ResolvedAt);
        await Review(admin, "Resolved");
        await db.SaveChangesAsync();
        Assert.NotNull(ticket.ResolvedAt);
        Assert.Equal(2, await db.Notices.CountAsync(n => n.PlayerId == owner.Id));
        await Assert.ThrowsAsync<Refused>(() => Review(admin, "Dismissed"));
    });

    [Fact]
    public Task AuditProtection() => Scenario(async (db, b) =>
    {
        await MakeAdmin(db);
        await Assert.ThrowsAsync<Refused>(() => AuditTrail.Page(db, owner, "", 0));
        var ticket = new Ticket { Author = owner, Body = "Sensitive complaint" };
        db.Add(ticket);
        await AuditTrail.Save(db, admin, "Support", "Private reply");
        var entry = Assert.Single(await AuditTrail.Page(db, admin, "Ticket", 0));
        Assert.Equal($"Ticket #{ticket.Id}", entry.Target);
        Assert.DoesNotContain("Sensitive", entry.Detail);
        Assert.DoesNotContain("Private", entry.Detail);
        var audit = await db.Audits.SingleAsync();
        audit.Detail = "Edited";
        await Assert.ThrowsAsync<Refused>(() => db.SaveChangesAsync());
        db.Audits.Remove(audit);
        Assert.Throws<Refused>(() => db.SaveChanges());
    });

    [Fact]
    public Task FeedbackIsPersonalAndRejectsStaleSuggestions() => Scenario(async (db, b) =>
    {
        other.Department = "CS";
        var game = new Game { Booking = b };
        db.Add(game);
        await db.SaveChangesAsync();
        async Task Rate(Player p, string key, string choice)
        {
            await RecommendationFeedback.Save(db, p, key, choice);
            await db.SaveChangesAsync();
        }
        var player = "P" + other.Id;
        await Rate(owner, player, "Helpful");
        await Assert.ThrowsAsync<Refused>(() => Rate(owner, player, "Helpful"));
        await Rate(owner, player, "Dismiss");
        await Assert.ThrowsAsync<Refused>(() => Rate(admin, player, "Undo"));
        await Rate(owner, player, "Undo");
        other.Visible = false;
        game.Private = true;
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Rate(owner, player, "Helpful"));
        await Assert.ThrowsAsync<Refused>(() => Rate(other, "M" + game.Id, "Dismiss"));
        await Assert.ThrowsAsync<Refused>(() => Rate(other, $"S{venue.Id}/{b.Start.Ticks}", "Helpful"));
        Assert.Equal(3, await db.Ratings.CountAsync());
    });

    [Fact]
    public Task OnlyOrganizerCanChangeEligibleStartingSides() => Scenario(async (db, b) =>
    {
        var game = new Game { Booking = b };
        var first = new Seat { Game = game, Player = owner, Status = "Joined" };
        var second = new Seat { Game = game, Player = other, Status = "Joined" };
        var sub = new Seat { Game = game, Player = admin, Status = "Joined", Substitute = true };
        db.AddRange(first, second, sub);
        await db.SaveChangesAsync();
        Task Apply(Player p, int? seat = null) => TeamFormation.Apply(db, p, game.Id, new Recommendations(), seat);
        await Assert.ThrowsAsync<Refused>(() => Apply(other));
        await Apply(owner);
        Assert.NotEqual(first.Side, second.Side);
        Assert.Empty(sub.Side);
        await Assert.ThrowsAsync<Refused>(() => Apply(owner, sub.Id));
        await Assert.ThrowsAsync<Refused>(() => Apply(other, first.Id));
        await Apply(owner, first.Id);
        Assert.Equal(first.Side, second.Side);
        b.Status = "Cancelled";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Apply(owner));
        await Assert.ThrowsAsync<Refused>(() => Apply(owner, first.Id));
    });

    [Fact]
    public Task SharedHistoryRequiresAttendanceAndVisibleActivePlayers() => Scenario(async (db, b) =>
    {
        var now = DateTime.UtcNow;
        b.Start = now.AddHours(-2);
        b.End = now.AddHours(-1);
        var game = new Game { Booking = b, Private = true };
        other.Department = "CS";
        var mine = new Seat { Game = game, Player = owner, Status = "Joined", Attendance = "Present" };
        var theirs = new Seat { Game = game, Player = other, Status = "Joined", Attendance = "Present" };
        db.AddRange(mine, theirs);
        async Task<Dictionary<string, SharedHistory>> Read()
        {
            await db.SaveChangesAsync();
            return await Participation.WithTeammates(db, owner, [owner.Id, other.Id], now);
        }
        Assert.Equal(new SharedHistory(1, 1), Assert.Single(await Read()).Value);
        theirs.Attendance = "Absent";
        Assert.Equal(new SharedHistory(0, 1), Assert.Single(await Read()).Value);
        theirs.Attendance = "";
        Assert.Empty(await Read());
        theirs.Attendance = "Present";
        mine.Attendance = "Absent";
        Assert.Empty(await Read());
        mine.Attendance = "Present";
        other.Visible = false;
        Assert.Empty(await Read());
        other.Visible = true;
        other.Until = now.AddDays(1);
        Assert.Empty(await Read());
        other.Until = null;
        game.Cancelled = true;
        Assert.Empty(await Read());
    });

    [Theory]
    [InlineData("Pending", "Confirmed", true, false)]
    [InlineData("Pending", "Rejected", true, false)]
    [InlineData("Pending", "Completed", true, true)]
    [InlineData("Confirmed", "Rejected", true, true)]
    [InlineData("Confirmed", "No-show", true, true)]
    [InlineData("Cancelled", "Confirmed", true, true)]
    [InlineData("Completed", "Cancelled", true, true)]
    [InlineData("Expired", "Confirmed", true, true)]
    [InlineData("Confirmed", "Cancelled", false, false)]
    [InlineData("Pending", "Confirmed", false, true)]
    public Task InvalidTransitions(string current, string next, bool privileged, bool different) => Scenario(async (db, b) =>
    {
        b.Status = current; b.Start = DateTime.UtcNow.AddHours(1); b.End = b.Start.AddHours(1);
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, b, different ? admin : owner, privileged, next, "reason"));
        Assert.Equal(current, b.Status);
    });

    [Fact]
    public Task TransitionIgnoresForgedAdminFlag() => Scenario(async (db, b) =>
    {
        b.Status = "Confirmed";
        b.Start = DateTime.UtcNow.AddHours(-2);
        b.End = b.Start.AddHours(1);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, b, admin, true, "No-show", ""));
        Assert.Equal("Confirmed", b.Status);
    });

    [Fact]
    public Task ScheduledBookingTransitionsAreAuditedAsSystemActions() => Scenario(async (db, b) =>
    {
        b.Status = "Pending";
        b.Created = DateTime.UtcNow.AddHours(-25);
        var completed = new Booking { Owner = other, Venue = venue, SportId = 1, Status = "Confirmed",
            Start = DateTime.UtcNow.AddHours(-26), End = DateTime.UtcNow.AddHours(-25) };
        db.Bookings.Add(completed); await db.SaveChangesAsync();
        await Scheduled.Tick(db); await db.SaveChangesAsync();
        var systemActions = await db.Audits.Where(a => a.ActorId == null).ToListAsync();
        Assert.Contains(systemActions, a => a.Target == "Booking #" + b.Id && a.Detail == "Pending -> Expired");
        Assert.Contains(systemActions, a => a.Target == "Booking #" + completed.Id && a.Detail == "Confirmed -> Completed");
    });

    [Fact]
    public Task DatabaseConstraintsRejectInvalidBasketballStockAndStatus() => Scenario(async (db, b) =>
    {
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        stock.Total = 0; stock.Available = 1;
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        await db.Entry(stock).ReloadAsync();
        db.BasketballIssues.Add(new BasketballIssue { StudentId = owner.Id, CardNumber = owner.Registration, Status = "Lost" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    });

    [Fact]
    public Task DatabaseAllowsOnlyOneActiveBasketballIssuePerStudent() => Scenario(async (db, b) =>
    {
        db.BasketballIssues.Add(new BasketballIssue { StudentId = owner.Id, CardNumber = owner.Registration, Status = "Requested" });
        await db.SaveChangesAsync();
        db.BasketballIssues.Add(new BasketballIssue { StudentId = owner.Id, CardNumber = owner.Registration, Status = "Requested" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    });

    [Fact]
    public Task DatabaseConstraintsRejectUnknownBusinessStatuses() => Scenario(async (db, b) =>
    {
        b.Venue.Status = "Forged";
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        await db.Entry(b.Venue).ReloadAsync();
        b.Status = "Forged";
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        await db.Entry(b).ReloadAsync();
        var game = new Game { Booking = b };
        db.Add(game); await db.SaveChangesAsync();
        var seat = new Seat { Game = game, Player = owner, Status = "Forged" };
        db.Seats.Add(seat);
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        db.Entry(seat).State = EntityState.Detached;
        db.Tickets.Add(new Ticket { Author = owner, Body = "test", Status = "Forged" });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    });

    [Fact]
    public Task ApprovalRequiresCurrentHoldAndReasonForRejection() => Scenario(async (db, b) =>
    {
        var managerRole = await db.Roles.SingleAsync(r => r.Name == "SPORTS_COURT_MANAGER");
        db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = admin.Id, RoleId = managerRole.Id });
        // Use distinct registered students for each futsal card.
        var cardStudents = Enumerable.Range(0, 7).Select(i => new Player { Id = "card" + i, Name = "Card" + i, Registration = "CARD-" + i }).ToList();
        db.Users.AddRange(cardStudents);
        await db.SaveChangesAsync();
        var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
        db.UserRoles.AddRange(cardStudents.Select(p => new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = p.Id, RoleId = studentRole.Id }));
        await db.SaveChangesAsync();
        db.BookingCards.RemoveRange(db.BookingCards.Where(c => c.BookingId == b.Id));
        db.BookingCards.Add(new BookingCard { BookingId = b.Id, StudentId = owner.Id, CardNumber = owner.Registration, Verified = true });
        for (var i = 0; i < 7; i++) db.BookingCards.Add(new BookingCard { BookingId = b.Id, StudentId = cardStudents[i].Id, CardNumber = cardStudents[i].Registration, Verified = true });
        await db.SaveChangesAsync();
        b.Status = "Pending";
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, b, admin, true, "Rejected", " "));
        b.Created = DateTime.UtcNow.AddHours(-25);
        await Assert.ThrowsAsync<Refused>(() => Reservations.Transition(db, b, admin, true, "Confirmed", ""));
        b.Created = DateTime.UtcNow;
        await Reservations.Transition(db, b, admin, true, "Confirmed", "");
        Assert.Equal("Confirmed", b.Status);
    });

    [Theory]
    [InlineData("maintenance")]
    [InlineData("past")]
    [InlineData("off-grid")]
    [InlineData("too far ahead")]
    [InlineData("too soon")]
    [InlineData("active limit")]
    [InlineData("unknown purpose")]
    [InlineData("missing team")]
    [InlineData("suspension")]
    [InlineData("inactive sport")]
    public Task InvalidReservation(string rule) => Scenario(async (db, b) =>
    {
        var time = start.AddDays(1);
        var purpose = "Practice";
        switch (rule)
        {
            case "maintenance": venue.Status = "Under maintenance"; break;
            case "past": time = start.AddDays(-4); break;
            case "off-grid": time = time.AddMinutes(1); break;
            case "too far ahead": time = start.AddDays(7); break;
            case "too soon": venue.Notice = 6 * 1440; break;
            case "active limit": venue.Limit = 1; break;
            case "unknown purpose": purpose = "Other"; break;
            case "missing team": purpose = "Team"; break;
            case "suspension": owner.Until = DateTime.UtcNow.AddDays(1); break;
            case "inactive sport": (await db.Sports.SingleAsync(s => s.Id == 1)).Active = false; break;
        }
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.Reserve(db, owner, venue.Id, time, purpose));
        Assert.Single(await db.Bookings.ToListAsync());
    });

    [Fact]
    public Task RequestChecksAvailabilityWithoutMovingTheOriginal() => Scenario(async (db, b) =>
    {
        await Reservations.Reserve(db, other, venue.Id, start.AddHours(1), "Practice");
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Reservations.RequestMove(db, b, owner, start.AddHours(1)));
        await Assert.ThrowsAsync<Refused>(() => Reservations.RequestMove(db, b, other, start.AddHours(2)));
        await Assert.ThrowsAsync<Refused>(() => Reservations.RequestMove(db, b, owner, start.AddMinutes(5)));
        await Assert.ThrowsAsync<Refused>(() => Reservations.RequestMove(db, b, owner, start));
        Assert.Null(b.Requested);
        await Reservations.RequestMove(db, b, owner, start.AddHours(2));
        Assert.Equal(start, b.Start);
        Assert.Equal(start.AddHours(2), b.Requested);
        await Reservations.Reserve(db, owner, venue.Id, b.Requested!.Value, b.Purpose, b);
        Assert.Equal(start.AddHours(2), b.Start);
        Assert.Null(b.Requested);
    });

    [Fact]
    public Task PublicationRequiresEligibleOwner() => Scenario(async (db, b) =>
    {
        var g = new Game { BookingId = b.Id, Title = "Match" };
        await Assert.ThrowsAsync<Refused>(() => Rosters.Publish(db, other, g));
        b.Status = "Pending";
        await Assert.ThrowsAsync<Refused>(() => Rosters.Publish(db, owner, g));
        b.Status = "Confirmed";
        await Rosters.Publish(db, owner, g);
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<Refused>(() => Rosters.Publish(db, owner, new() { BookingId = b.Id, Title = "Duplicate" }));
    });

    [Theory]
    [InlineData("private")]
    [InlineData("approval")]
    [InlineData("invitation")]
    [InlineData("conflict")]
    [InlineData("expired")]
    [InlineData("suspended")]
    [InlineData("cancelled")]
    [InlineData("hidden")]
    [InlineData("long note")]
    [InlineData("chat")]
    public Task RosterRules(string rule) => Scenario(async (db, b) =>
    {
        var g = new Game { BookingId = b.Id, Title = "Match", Private = rule == "private", Policy = rule == "approval" ? "Approval" : rule == "invitation" ? "Invite" : "Open" };
        await Rosters.Publish(db, owner, g); await db.SaveChangesAsync();
        Task Act(Player actor, string action, string note = "") => Rosters.Update(db, actor, g.Id, false, other.Id, action, note: note);
        switch (rule)
        {
            case "approval":
                await Act(other, "Join"); await db.SaveChangesAsync();
                await Assert.ThrowsAsync<Refused>(() => Act(admin, "Approve"));
                await Act(owner, "Approve"); await db.SaveChangesAsync();
                Assert.True(await db.Seats.AnyAsync(s => s.PlayerId == other.Id && s.Status == "Joined")); return;
            case "expired":
                await Act(owner, "Invite"); await db.SaveChangesAsync();
                (await db.Seats.SingleAsync(s => s.PlayerId == other.Id)).Expires = DateTime.UtcNow.AddMinutes(-1);
                await db.SaveChangesAsync(); await Assert.ThrowsAsync<Refused>(() => Act(other, "Accept")); return;
            case "suspended": other.Until = DateTime.UtcNow.AddDays(1); await Assert.ThrowsAsync<Refused>(() => Act(owner, "Invite")); break;
            case "hidden": other.Visible = false; await Assert.ThrowsAsync<Refused>(() => Act(owner, "Invite")); return;
            case "long note": await Assert.ThrowsAsync<Refused>(() => Act(owner, "Invite", new string('a', 241))); return;
            case "cancelled": g.Cancelled = true; break;
            case "conflict":
                db.Add(new Booking { Owner = other, Venue = new Venue { SportId = 1, Name = "Second" }, SportId = 1, Start = start, End = start.AddHours(1), Status = "Confirmed" });
                await db.SaveChangesAsync(); break;
            case "chat":
                await Assert.ThrowsAsync<Refused>(() => Rosters.Chat(db, owner, g.Id, " "));
                await Assert.ThrowsAsync<Refused>(() => Rosters.Chat(db, owner, g.Id, new string('x', 1001)));
                await Rosters.Chat(db, owner, g.Id, "First"); await db.SaveChangesAsync();
                await Assert.ThrowsAsync<Refused>(() => Rosters.Chat(db, owner, g.Id, "Second")); return;
        }
        await Assert.ThrowsAsync<Refused>(() => Act(other, "Join"));
    });
}

