using AirPlay;
using Xunit;
public class Ranking
{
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
    public void Balanced()
    {
        var players = Enumerable.Range(0, 10).Select(i => new Player { Skill = i % 3 + 1, Positions = i < 2 ? "Goalkeeper" : "Pivot" }).ToArray();
        var sides = new Recommendations().Balance(players);
        Assert.Equal(5, sides.Count(s => s == "Blue")); Assert.NotEqual(sides[0], sides[1]);
        Assert.True(Math.Abs(players.Select((p, i) => p.Skill * (sides[i] == "Blue" ? 1 : -1)).Sum()) <= 1);
    }
}
