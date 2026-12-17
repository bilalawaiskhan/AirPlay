using AirPlay;
using Xunit;
using Microsoft.EntityFrameworkCore;
public class SqlTests
{
    [Fact]
    public async Task Workflows()
    {
        var connection = Design.Local.Replace("AirPlayAU", "AirPlayTest_" + Guid.NewGuid().ToString("N"));
        Store Open() => new(new DbContextOptionsBuilder<Store>().UseSqlServer(connection).Options);
        await using var db = Open();
        await db.Database.MigrateAsync();
        var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
        var v = new Venue { Name = "Court", SportId = 1, Daily = 5, Limit = 5 };
        db.Add(v);
        foreach (var i in Enumerable.Range(1, 6))
        {
            db.Users.Add(new Player { Id = i.ToString(), Name = "P" + i, Registration = "CARD" + i, NormalizedEmail = i.ToString() });
            db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = i.ToString(), RoleId = studentRole.Id });
        }
        await db.SaveChangesAsync();
        var start = Rules.Utc(Rules.Local(DateTime.UtcNow).Date.AddDays(2).AddHours(10));
        async Task<bool> Try(Func<Store, Task> act)
        {
            await using var ctx = Open();
            await using var tx = await ctx.Gate();
            try { await act(ctx); await ctx.SaveChangesAsync(); await tx.CommitAsync(); return true; }
            catch (Refused e) { Console.WriteLine(e.Message); return false; }
        }
        Task<bool> Book(string id, DateTime time) => Try(async d => await Reservations.Reserve(d, await d.Users.SingleAsync(p => p.Id == id), v.Id, time, "Practice"));
        Assert.False(await Book("1", start.AddDays(-4)));
        Assert.False(await Book("1", start.AddHours(-5)));
        var results = await Task.WhenAll(Book("1", start), Book("2", start));
        Assert.Single(results, x => x);
        var b = await db.Bookings.AsNoTracking().SingleAsync();
        Assert.Equal("Pending", b.Status);
        await db.Bookings.Where(x => x.Id == b.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Confirmed"));
        b.Status = "Confirmed";
        Assert.True(await Book("3", start.AddHours(1)));
        Assert.False(await Try(async d =>
        {
            var original = await d.Bookings.Include(x => x.Owner).SingleAsync(x => x.Id == b.Id);
            await Reservations.Reserve(d, original.Owner, v.Id, start.AddHours(1), "Practice", original);
        }));
        Assert.Equal(start, (await db.Bookings.AsNoTracking().SingleAsync(x => x.Id == b.Id)).Start);
        Task<bool> Cancel(string id) => Try(async d => await Reservations.Transition(d, await d.Bookings.Include(x => x.Venue).SingleAsync(x => x.Id == b.Id), await d.Users.SingleAsync(p => p.Id == id), false, "Cancelled", ""));
        Assert.False(await Cancel("4"));
        Assert.True(await Cancel(b.OwnerId));
        Assert.True(await Book("4", start));
        await db.Bookings.Where(x => x.OwnerId == "4").ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, "Confirmed"));

        var game = new Game { BookingId = (await db.Bookings.SingleAsync(x => x.OwnerId == "4")).Id, Title = "Final", Required = 2, Capacity = 2 };
        Assert.True(await Try(async d => await Rosters.Publish(d, await d.Users.SingleAsync(x => x.Id == "4"), game)));
        Task<bool> Join(string who, string what, string? target = null) => Try(async d => await Rosters.Update(d, await d.Users.SingleAsync(x => x.Id == who), game.Id, false, target ?? who, what));
        Assert.True(await Join("4", "Invite", "5"));
        Assert.False(await Join("4", "Invite", "5"));
        Assert.False(await Join("2", "Accept", "5"));
        Assert.True((await Task.WhenAll(Join("1", "Join"), Join("2", "Join"))).All(x => x));
        Assert.Equal(2, await db.Seats.CountAsync(x => x.Status == "Joined"));
        Assert.False(await Join("5", "Accept"));
        var joined = await db.Seats.AsNoTracking().SingleAsync(x => x.Status == "Joined" && x.PlayerId != "4");
        var waiting = await db.Seats.AsNoTracking().SingleAsync(x => x.Status == "Waiting");
        Assert.False(await Join(joined.PlayerId, "Join"));
        Assert.True(await Join(joined.PlayerId, "Leave"));
        Assert.True(await Join(waiting.PlayerId, "Accept"));
        Assert.False(await Try(async d => await Rosters.Chat(d, await d.Users.SingleAsync(x => x.Id == "5"), game.Id, "test")));
        Assert.True(await Try(async d => await Rosters.Chat(d, await d.Users.SingleAsync(x => x.Id == "4"), game.Id, "test")));

        Assert.True(await Try(async d => await Rosters.Update(d, await d.Users.SingleAsync(x => x.Id == "5"), game.Id, false, "5", "Decline")));
        Assert.True(await CancelGameOwner());
        Task<bool> CancelGameOwner() => Try(async d => await Reservations.Transition(d, await d.Bookings.Include(x => x.Venue).SingleAsync(x => x.Id == game.BookingId), await d.Users.SingleAsync(x => x.Id == "4"), false, "Cancelled", ""));
        Assert.True((await db.Games.SingleAsync(x => x.Id == game.Id)).Cancelled);
        var team = new Team { CaptainId = "1", SportId = 1, Name = "Blue" };
        db.Add(team); db.Seats.Add(new Seat { PlayerId = "1", Team = team, Status = "Joined" }); await db.SaveChangesAsync();
        Task<bool> Club(string who, string target, string action) => Try(async d => await Rosters.Update(d, await d.Users.SingleAsync(x => x.Id == who), team.Id, true, target, action));
        Assert.True(await Club("2", "2", "Join"));
        Assert.False(await Club("3", "2", "Approve"));
        Assert.True(await Club("1", "2", "Approve"));
        Assert.True(await Club("1", "3", "Invite"));
        Assert.True(await Club("3", "3", "Accept"));
        Assert.False(await Club("3", "2", "Remove"));
        Assert.True(await Club("1", "2", "Transfer"));
        Assert.False(await Club("1", "3", "Remove"));
        Assert.True(await Club("2", "3", "Remove"));
        v.Approval = true; v.Daily = 1; await db.SaveChangesAsync();
        Assert.True(await Book("6", start));
        Assert.False(await Book("5", start));
        Assert.False(await Book("6", start.AddHours(2)));
        Assert.True(await Try(async d => { var request = await d.Bookings.Include(x => x.Venue).SingleAsync(x => x.OwnerId == "6"); request.SportId = 3; var managerRole = await d.Roles.SingleAsync(r => r.Name == "SPORTS_COURT_MANAGER"); d.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = "1", RoleId = managerRole.Id }); var card = await d.BookingCards.SingleAsync(c => c.BookingId == request.Id); card.Verified = true; await d.SaveChangesAsync(); await Reservations.Transition(d, request, await d.Users.SingleAsync(x => x.Id == "1"), true, "Rejected", "Closed"); }));
        Assert.True(await Book("5", start));
        db.Closures.Add(new Closure { VenueId = v.Id, Start = start.AddHours(2), End = start.AddHours(3), Reason = "Repairs" });
        await db.SaveChangesAsync();
        Assert.False(await Book("6", start.AddHours(2)));

        var pending = await db.Bookings.SingleAsync(x => x.OwnerId == "5" && x.Status == "Pending");
        pending.Created = DateTime.UtcNow.AddDays(-2);
        db.Bulletins.Add(new Bulletin { Title = "Campus", Body = "News", Start = DateTime.UtcNow.AddHours(-1), End = DateTime.UtcNow.AddHours(1) });
        await db.SaveChangesAsync();
        Assert.True(await Try(Scheduled.Tick));
        var count = await db.Notices.CountAsync();
        Assert.True(await Try(Scheduled.Tick));
        Assert.Equal(count, await db.Notices.CountAsync());
        Assert.Equal("Expired", (await db.Bookings.AsNoTracking().SingleAsync(x => x.Id == pending.Id)).Status);
        Assert.True(await Book("6", start));
    }
}
