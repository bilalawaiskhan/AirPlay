using AirPlay;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Data.Common;
using Xunit;

public class WorkerQueryTests(ValidationDatabase fixture) : IClassFixture<ValidationDatabase>
{
    sealed class Counter : DbCommandInterceptor
    {
        public int Reads { get; set; }
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Reads++;
            return ValueTask.FromResult(result);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(20)]
    public async Task ReminderQueriesStayBounded(int count)
    {
        await using var source = fixture.Open();
        var counter = new Counter();
        await using var db = new Store(new DbContextOptionsBuilder<Store>()
            .UseSqlServer(source.Database.GetConnectionString()).AddInterceptors(counter).Options);
        await using var tx = await db.Gate();
        var start = DateTime.UtcNow.AddMinutes(30);
        for (int i = 0; i < count; i++)
        {
            var player = new Player { Name = $"Student {i}", NormalizedEmail = i.ToString(), Alerts = true };
            var venue = new Venue { Name = $"Court {i}", SportId = 1 };
            var booking = new Booking { Owner = player, Venue = venue, SportId = 1, Start = start,
                End = start.AddHours(1), Status = "Confirmed", Reminded = true };
            db.Add(new Seat { Game = new Game { Booking = booking, Title = $"Game {i}" }, Player = player, Status = "Joined" });
        }
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        counter.Reads = 0;
        await Scheduled.Tick(db);
        Assert.Equal(5, counter.Reads);
        await db.SaveChangesAsync();
        await Scheduled.Tick(db);
        await db.SaveChangesAsync();
        Assert.Equal(count, await db.Notices.CountAsync());
    }
}
