namespace AirPlay;

public record Suggestion(string Key, string Title, int Score, string Why);
public interface IRecommendations
{
    Suggestion Match(Player p, Game game, string sport, int filled, bool history, Weights w);
    Suggestion Partner(Player p, Player other);
    string[] Balance(Player[] players);
}
public class Recommendations : IRecommendations
{
    static string[] Tokens(string csv) => csv.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public static bool Common(string a, string b) => Tokens(a).Intersect(Tokens(b), StringComparer.OrdinalIgnoreCase).Any();
    public static bool Preferred(Player p, DateTime local) => (p.Days == "" || Common(p.Days, local.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture))) && (p.Times == "" || Common(p.Times, local.Hour.ToString()));
    static Suggestion Score(string key, string title, params (int weight, bool hit, string reason)[] features)
    {
        var hits = features.Where(f => f.hit).ToArray();
        return new(key, title, 100 * hits.Sum(x => x.weight) / Math.Max(1, features.Sum(x => x.weight)), hits.Length == 0 ? "Available to explore" : string.Join(" · ", hits.Select(x => x.reason)));
    }
    public Suggestion Match(Player p, Game g, string sport, int filled, bool history, Weights w) =>
    Score("M" + g.Id, g.Title + " / " + Rules.Local(g.Booking.Start).ToString("ddd HH:mm"),
    (w.Sport, Common(p.Sports, sport), "Preferred sport"),
    (w.Availability, Preferred(p, Rules.Local(g.Booking.Start)), "Fits your hours"),
    (w.Position, Common(p.Positions, g.Positions), "Position needed"),
    (w.Skill, p.Skill == g.Skill, "Similar skill"),
    (w.History, history, "Familiar venue"), (w.Space, filled * 2 >= g.Required, "Filling up"));
    public Suggestion Partner(Player p, Player other) => Score("P" + other.Id, other.Name,
    (30, Common(p.Sports, other.Sports), "Shared sport"),
    (20, p.Positions != "" && other.Positions != "" && !Common(p.Positions, other.Positions), "Complementary roles"),
    (20, p.Skill == other.Skill, "Similar skill"), (15, Common(p.Days, other.Days), "Shared days"), (15, Common(p.Times, other.Times), "Shared hours"));
    public string[] Balance(Player[] players)
    {
        Rules.Require(players.Length is >= 2 and <= 10 && players.Length % 2 == 0, "Select an even roster of 2–10 players.");
        int best = int.MaxValue, mask = 0;
        for (int m = 1; m < (1 << players.Length); m += 2)
        {
            if (System.Numerics.BitOperations.PopCount((uint)m) != players.Length / 2) continue;
            int Gap(Func<Player, int> value) => Math.Abs(players.Select((p, i) => value(p) * ((m & (1 << i)) == 0 ? -1 : 1)).Sum());
            int cost = 12 * Gap(p => p.Skill) + 20 * Gap(p => Common(p.Positions, "Goalkeeper") ? 1 : 0)
            + new[] { "Defender", "Pivot", "Winger" }.Sum(role => Gap(p => Common(p.Positions, role) ? 1 : 0));
            if (cost < best) { best = cost; mask = m; }
        }
        return players.Select((_, i) => (mask & (1 << i)) == 0 ? "Blue" : "Green").ToArray();
    }
}
