namespace AirPlay;

public record Suggestion(string Key, string Title, int Score, string Why);
public readonly record struct SharedHistory(int Present, int Marked);
public interface IRecommendations
{
    Suggestion Match(Player p, Game game, string sport, int filled, bool? history, Weights w);
    Suggestion Partner(Player p, Player other, SharedHistory shared = default);
    string[] Balance(Player[] players);
}
public class Recommendations : IRecommendations
{
    public static IEnumerable<Suggestion> Top(IEnumerable<Suggestion> source, IReadOnlySet<string> dismissed, int perCategory) =>
        source.Where(s => !dismissed.Contains(s.Key)).GroupBy(s => s.Key[0])
            .SelectMany(group => group.OrderByDescending(s => s.Score).Take(perCategory));

    static string[] Tokens(string csv) => csv.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
    public static bool Common(string a, string b) => Tokens(a).Intersect(Tokens(b), StringComparer.OrdinalIgnoreCase).Any();
    public static bool Preferred(Player p, DateTime local) => (p.Days == "" || Common(p.Days, local.ToString("ddd", System.Globalization.CultureInfo.InvariantCulture))) && (p.Times == "" || Common(p.Times, local.Hour.ToString()));
    public static bool Eligible(Player p, Game g, IReadOnlyCollection<Seat> roster, DateTime now, bool busy) =>
        !(p.Until > now) && !busy && !g.Cancelled && !g.Private && g.Policy != "Invite"
        && g.Booking.OwnerId != p.Id && g.Booking.Status == "Confirmed" && g.Booking.Start > now
        && roster.Count(s => s.Status is "Joined" or "Offered") < g.Capacity + g.Subs
        && !roster.Any(s => s.PlayerId == p.Id && s.Status is not ("Left" or "Declined" or "Expired"));

    static Suggestion Score(string key, string title, params (int weight, bool? hit, string reason)[] features)
    {
        var known = features.Where(f => f.weight > 0 && f.hit.HasValue).ToArray();
        var hits = known.Where(f => f.hit == true).ToArray();
        return new(key, title, 100 * hits.Sum(x => x.weight) / Math.Max(1, known.Sum(x => x.weight)), hits.Length == 0 ? "Available to explore" : string.Join(" · ", hits.Select(x => x.reason)));
    }
    public Suggestion Match(Player p, Game g, string sport, int filled, bool? history, Weights w) =>
    Score("M" + g.Id, g.Title + " / " + Rules.Local(g.Booking.Start).ToString("ddd HH:mm"),
    (w.Sport, p.Sports == "" ? null : Common(p.Sports, sport), "Preferred sport"),
    (w.Availability, p.Days == "" && p.Times == "" ? null : Preferred(p, Rules.Local(g.Booking.Start)), "Fits your schedule"),
    (w.Position, p.Positions == "" || g.Positions == "" ? null : Common(p.Positions, g.Positions), "Position requested"),
    (w.Skill, p.Skill == g.Skill, "Similar skill"),
    (w.History, history, "Familiar venue"), (w.Space, filled * 2 >= g.Required, "Filling up"));
    public Suggestion Partner(Player p, Player other, SharedHistory shared = default) => Score("P" + other.Id, other.Name,
    (30, Common(p.Sports, other.Sports), "Shared sport"),
    (20, p.Positions != "" && other.Positions != "" && !Common(p.Positions, other.Positions), "Complementary roles"),
    (20, p.Skill == other.Skill, "Similar skill"), (15, Common(p.Days, other.Days), "Shared days"), (15, Common(p.Times, other.Times), "Shared hours"),
    (10, shared.Present > 0 ? true : null, "Played together"),
    (10, shared.Marked >= 3 ? shared.Present * 4 >= shared.Marked * 3 : null, "Consistent attendance in shared matches"));
    public string[] Balance(Player[] players)
    {
        Rules.Require(players.All(p => !p.Suspended()) && players.Select(p => p.Id).Distinct().Count() == players.Length,
            "The starting roster must contain distinct, active players.");
        Rules.Require(players.Length is >= 2 and <= 10 && players.Length % 2 == 0, "Select an even roster of 2–10 players.");
        int best = int.MaxValue, mask = 0;
        for (int m = 1; m < (1 << players.Length); m += 2)
        {
            if (System.Numerics.BitOperations.PopCount((uint)m) != players.Length / 2) continue;
            int Gap(Func<Player, int> value) => Math.Abs(players.Select((p, i) => value(p) * ((m & (1 << i)) == 0 ? -1 : 1)).Sum());
            // One goalkeeper per side when possible, then minimize skill and role differences.
            int cost = 1000 * Gap(p => Common(p.Positions, "Goalkeeper") ? 1 : 0) + 32 * Gap(p => p.Skill)
            + new[] { "Defender", "Pivot", "Winger" }.Sum(role => Gap(p => Common(p.Positions, role) ? 1 : 0));
            if (cost < best) { best = cost; mask = m; }
        }
        return players.Select((_, i) => (mask & (1 << i)) == 0 ? "Blue" : "Green").ToArray();
    }
}
