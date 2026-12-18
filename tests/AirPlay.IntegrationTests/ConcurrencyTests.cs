using AirPlay;
using Microsoft.EntityFrameworkCore;
using Xunit;

public class ConcurrencyTests : IClassFixture<ValidationDatabase>
{
    readonly ValidationDatabase database;
    public ConcurrencyTests(ValidationDatabase database) => this.database = database;

    async Task<int> Race(int count, Func<Store, int, Task> work)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<int> Run(int index)
        {
            await using var db = database.Open();
            await start.Task;
            await using var transaction = await db.Gate();
            try
            {
                await work(db, index);
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
                return 1;
            }
            catch (Refused) { return 0; }
        }
        var tasks = Enumerable.Range(0, count).Select(Run).ToArray();
        start.SetResult();
        return (await Task.WhenAll(tasks)).Sum();
    }

    [Fact]
    public async Task LastPlaceAndRepeatedWorkerTicksCommitOnce()
    {
        await using var db = database.Open();
        var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
        var players = Enumerable.Range(0, 6).Select(i => new Player { Name = $"Player {i}", Registration = $"CARD{i}", NormalizedEmail = $"{i}" }).ToArray();
        db.AddRange(players);
        db.UserRoles.AddRange(players.Select(p => new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = p.Id, RoleId = studentRole.Id }));
        var court = new Venue { SportId = 1, Name = "Race court" };
        db.Add(court);
        await db.SaveChangesAsync();
        var start = Rules.Utc(Rules.Local(DateTime.UtcNow).Date.AddDays(2).AddHours(12));
        var winners = await Race(players.Length, async (ctx, i) =>
        {
            var player = await ctx.Users.SingleAsync(p => p.Id == players[i].Id);
            await Reservations.Reserve(ctx, player, court.Id, start, "Public match");
        });
        Assert.Equal(1, winners);
        var booking = await db.Bookings.SingleAsync();
        Assert.Equal("Pending", booking.Status);
        booking.Status = "Confirmed";
        await db.SaveChangesAsync();
        var owner = players.Single(p => p.Id == booking.OwnerId);
        var game = new Game { BookingId = booking.Id, Title = "Last place", Required = 2, Capacity = 2 };
        await Rosters.Publish(db, owner, game);
        await db.SaveChangesAsync();
        var guests = players.Where(p => p != owner).ToArray();
        foreach (var guest in guests)
        {
            await Rosters.Update(db, owner, game.Id, false, guest.Id, "Invite");
            await db.SaveChangesAsync();
        }
        var accepted = await Race(guests.Length, async (ctx, i) =>
        {
            var guest = await ctx.Users.SingleAsync(p => p.Id == guests[i].Id);
            await Rosters.Update(ctx, guest, game.Id, false, guest.Id, "Accept");
        });
        Assert.Equal(1, accepted);
        Assert.Equal(2, await db.Seats.CountAsync(s => s.Status == "Joined"));
        await db.Seats.Where(s => s.Status == "Invited").ExecuteUpdateAsync(s => s.SetProperty(x => x.Expires, DateTime.UtcNow.AddMinutes(-1)));
        Assert.Equal(3, await Race(3, (ctx, _) => Scheduled.Tick(ctx)));
        Assert.Equal(4, await db.Seats.CountAsync(s => s.Status == "Expired"));
        Assert.Equal(4, await db.Notices.CountAsync(n => n.Body == "Invitation or waitlist offer expired."));
        Assert.Equal(4, await db.Notices.Where(n => n.Body == "Invitation or waitlist offer expired.").Select(n => n.PlayerId).Distinct().CountAsync());
    }

    [Fact]
    public async Task OnlyOneConcurrentBasketballIssueCanConsumeTheLastItem()
    {
        await using var db = database.Open();
        var students = new[]
        {
            new Player { Id = "basket-race-1", Registration = "BRACE1" },
            new Player { Id = "basket-race-2", Registration = "BRACE2" }
        };
        var manager = new Player { Id = "basket-race-manager" };
        db.AddRange(students); db.Add(manager);
        var studentRole = await db.Roles.SingleAsync(r => r.Name == "STUDENT");
        var managerRole = await db.Roles.SingleAsync(r => r.Name == "SPORTS_COURT_MANAGER");
        db.UserRoles.AddRange(students.Select(p => new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = p.Id, RoleId = studentRole.Id }));
        db.UserRoles.Add(new Microsoft.AspNetCore.Identity.IdentityUserRole<string> { UserId = manager.Id, RoleId = managerRole.Id });
        var stock = await db.BasketballInventory.SingleAsync(i => i.Item == "Basketball");
        stock.Total = stock.Available = 1;
        db.BasketballIssues.AddRange(students.Select(p => new BasketballIssue
        {
            StudentId = p.Id, CardNumber = p.Registration, CardVerified = true, RegisterSigned = true, Status = "Requested"
        }));
        await db.SaveChangesAsync();
        var ids = await db.BasketballIssues.OrderBy(i => i.Id).Select(i => i.Id).ToArrayAsync();
        var issued = await Race(ids.Length, async (ctx, index) =>
        {
            var actor = await ctx.Users.SingleAsync(p => p.Id == manager.Id);
            await UniversityWorkflows.IssueBasketball(ctx, actor, ids[index]);
        });
        Assert.Equal(1, issued);
        Assert.Equal(0, await db.BasketballInventory.Where(i => i.Item == "Basketball").Select(i => i.Available).SingleAsync());
        Assert.Equal(1, await db.BasketballIssues.CountAsync(i => i.Status == "Issued"));
    }
}
