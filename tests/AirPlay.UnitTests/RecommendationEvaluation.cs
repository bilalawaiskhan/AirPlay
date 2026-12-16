using System.Diagnostics;
using AirPlay;
using Xunit;
using Xunit.Abstractions;

public class RecommendationEvaluation(ITestOutputHelper output)
{
    [Fact]
    public void ReproducibleRankingAndLatency()
    {
        var engine = new Recommendations();
        var courts = new CourtTimes();
        var now = Rules.Utc(new DateTime(2026, 12, 17, 7, 0, 0));
        var actor = new Player { Id = "student", Sports = "Futsal", Positions = "Pivot", Times = "10" };
        var weights = new Weights();
        var matches = Enumerable.Range(1, 300).Select(i => new Game
        {
            Id = i, Private = i % 5 == 0, Positions = i % 2 == 0 ? "Pivot" : "Winger",
            Booking = new Booking { Status = "Confirmed", Start = now.AddHours(i % 12 + 1) }
        }).ToArray();
        var peers = Enumerable.Range(1, 200).Select(i => new Player
        {
            Id = i.ToString(), Sports = "Futsal", Times = i % 2 == 0 ? "10" : "12", Positions = "Winger"
        }).ToArray();
        var venues = Enumerable.Range(1, 10).Select(i => new Venue { Id = i, Sport = new() }).ToArray();
        Suggestion[] Run()
        {
            var games = matches.Where(g => Recommendations.Eligible(actor, g, [], now, false))
                .Select(g => engine.Match(actor, g, "Futsal", 5, null, weights));
            var partners = peers.Select(p => engine.Partner(actor, p));
            var slots = courts.Recommend(actor, now, venues, [], [], [], [], null, []);
            return Recommendations.Top(games.Concat(partners).Concat(slots), new HashSet<string> { "M2" }, 5).ToArray();
        }
        var baseline = Run();
        Assert.Equal(15, baseline.Length);
        Assert.Equal("M14", baseline[0].Key);
        Assert.Equal("P2", baseline[5].Key);
        Assert.Contains("10:00", baseline[10].Title);
        var times = new double[30];
        for (int i = 0; i < times.Length; i++)
        {
            var start = Stopwatch.GetTimestamp();
            var result = Run();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Assert.Equal(baseline, result);
        }
        Array.Sort(times);
        output.WriteLine($"In-memory ranking, 30 samples. Median {(times[14]+times[15])/2:F2} ms, p95 {times[28]:F2} ms.");
    }
}
