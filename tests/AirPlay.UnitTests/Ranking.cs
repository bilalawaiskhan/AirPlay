using AirPlay;
using Xunit;
public class Ranking
{
    [Fact]
    public void SharedAttendanceRequiresEvidenceAndPreservesColdStart()
    {
        var ai = new Recommendations();
        var player = new Player { Sports = "Futsal" };
        Suggestion Score(int present, int marked) => ai.Partner(player, player, new(present, marked));
        Assert.Equal(50, Score(0, 0).Score);
        Assert.Equal(Score(0, 0), Score(0, 2));
        Assert.Contains("Played together", Score(1, 2).Why);
        Assert.DoesNotContain("Consistent", Score(2, 2).Why);
        Assert.Contains("Consistent", Score(3, 4).Why);
        Assert.True(Score(3, 4).Score > Score(1, 2).Score);
        Assert.True(Score(1, 2).Score > Score(1, 4).Score);
    }

    [Fact]
    public void UnknownPreferencesAndDisabledWeightsDoNotClaimMatches()
    {
        var ai = new Recommendations();
        var game = new Game { Booking = new() };
        var weights = new Weights { Space = 0 };
        var cold = ai.Match(new(), game, "Futsal", 8, null, weights);
        Assert.Equal(100, cold.Score);
        Assert.Equal("Similar skill", cold.Why);
        var visitor = ai.Match(new(), game, "Futsal", 8, false, weights);
        Assert.Equal(60, visitor.Score);
        Assert.True(ai.Match(new(), game, "Futsal", 8, true, weights).Score > visitor.Score);
        weights.Skill = 0;
        Assert.Equal(0, ai.Match(new(), game, "Futsal", 8, null, weights).Score);
    }

    [Fact]
    public void MatchEligibilityRespectsActorRegistrationAndReservedPlaces()
    {
        var now = DateTime.UtcNow;
        var player = new Player();
        var game = new Game { Capacity = 1, Booking = new() { Status = "Confirmed", Start = now.AddDays(1) } };
        bool Eligible(params Seat[] roster) => Recommendations.Eligible(player, game, roster, now, false);
        Assert.True(Eligible());
        Assert.False(Recommendations.Eligible(player, game, [], now, true));
        Assert.False(Eligible(new Seat { Status = "Offered" }));
        Assert.False(Eligible(new Seat { Status = "Requested", PlayerId = player.Id }));
        Assert.True(Eligible(new Seat { Status = "Expired", PlayerId = player.Id }));
        game.Private = true;
        Assert.False(Eligible());
        game.Private = false;
        game.Policy = "Invite";
        Assert.False(Eligible());
        game.Policy = "Open";
        player.Until = now.AddDays(1);
        Assert.False(Eligible());
        player.Until = null;
        game.Booking.OwnerId = player.Id;
        Assert.False(Eligible());
        game.Booking.OwnerId = "other";
        game.Booking.Status = "Pending";
        Assert.False(Eligible());
        game.Booking.Status = "Confirmed";
        game.Booking.Start = now;
        Assert.False(Eligible());
    }

    [Fact]
    public void Relevance()
    {
        var p = new Player { Sports = "Futsal", Positions = "Pivot", Times = "15" };
        var g = new Game { Booking = new() { Start = DateTime.UtcNow.Date.AddHours(10) }, Positions = "Pivot" };
        var ai = new Recommendations();
        int Score() => ai.Match(p, g, "Futsal", 3, false, new()).Score;
        var good = Score(); g.Positions = "Defender"; Assert.True(Score() < good);
        int less = Score(); g.Booking.Start = g.Booking.Start.AddHours(2); Assert.True(Score() < less);
        Assert.NotEmpty(ai.Match(new(), g, "", 0, false, new()).Why);
    }
    [Fact]
    public void BalanceRejectsDuplicatesAndSuspensionsAndIsRepeatable()
    {
        var ai = new Recommendations();
        var p = new Player();
        Assert.Throws<Refused>(() => ai.Balance([p, p]));
        Assert.Throws<Refused>(() => ai.Balance([p, new() { Until = DateTime.UtcNow.AddDays(1) }]));
        var roster = Enumerable.Range(0, 10).Select(i => new Player
        {
            Positions = i < 2 ? "Goalkeeper" : "Winger", Skill = i % 3 + 1
        }).ToArray();
        var sides = ai.Balance(roster);
        Assert.Equal(sides, ai.Balance(roster));
        Assert.NotEqual(sides[0], sides[1]);
    }

    [Fact]
    public void Balanced()
    {
        var players = Enumerable.Range(0, 10).Select(i => new Player { Skill = i % 3 + 1, Positions = i < 2 ? "Goalkeeper" : "Pivot" }).ToArray();
        var sides = new Recommendations().Balance(players);
        Assert.Equal(5, sides.Count(s => s == "Blue")); Assert.NotEqual(sides[0], sides[1]);
        Assert.True(Math.Abs(players.Select((p, i) => p.Skill * (sides[i] == "Blue" ? 1 : -1)).Sum()) <= 1);
    }
}
