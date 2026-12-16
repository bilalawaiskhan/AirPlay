using AirPlay;
using Xunit;

public class CourtTimeTests
{
    readonly Player actor = new();
    readonly Venue court = new() { Id = 3, Sport = new(), Open = 9, Close = 12, Window = 1, Notice = 60 };
    readonly DateTime now = Rules.Utc(new DateTime(2026, 12, 17, 8, 0, 0));
    List<Suggestion> Slots(Booking[]? bookings = null, Closure[]? closures = null, Booking[]? joined = null,
        int[]? hours = null, Team? team = null, Seat[]? members = null) =>
        new CourtTimes().Recommend(actor, now, [court], bookings ?? [], closures ?? [], joined ?? [],
            hours ?? [], team, members ?? []).ToList();

    [Fact]
    public void NoticeBoundaryConflictsAndDailyLimit()
    {
        Assert.Equal(3, Slots().Count);
        var booking = new Booking { VenueId = 3, Start = now.AddHours(1), End = now.AddHours(2) };
        var closure = new Closure { VenueId = 3, Start = now.AddHours(2), End = now.AddHours(3) };
        var match = new Booking { Start = now.AddHours(3), End = now.AddHours(4) };
        Assert.Single(Slots([booking], [closure]));
        Assert.Empty(Slots([booking], [closure], [match]));
        booking.OwnerId = actor.Id;
        booking.Start = now.AddHours(-2);
        booking.End = now.AddHours(-1);
        Assert.Empty(Slots([booking]));
        booking.Status = "Cancelled";
        Assert.Equal(3, Slots([booking]).Count);
        court.Sport.Active = false;
        Assert.Empty(Slots());
    }

    [Fact]
    public void PersonalHistoryAndAuthorizedTeamPreferences()
    {
        Assert.DoesNotContain("Fits", Slots()[0].Why);
        actor.Times = "10";
        var ranked = Slots(hours: [10]).OrderByDescending(s => s.Score).First();
        Assert.Contains("10:00", ranked.Title);
        Assert.Contains("Usual", ranked.Why);
        var team = new Team { Id = 5 };
        Assert.Empty(Slots(team: team));
        team.CaptainId = actor.Id;
        var peer = new Seat { TeamId = 5, Status = "Joined", Player = new() { Times = "11" } };
        actor.Times = "";
        var best = Slots(team: team, members: [peer]).MaxBy(s => s.Score)!;
        Assert.Contains("11:00", best.Title);
        peer.Player.Visible = false;
        Assert.DoesNotContain("teammate", Slots(team: team, members: [peer])[0].Why);
        team.Archived = true;
        Assert.Empty(Slots(team: team));
    }
}
