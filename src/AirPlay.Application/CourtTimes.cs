using static AirPlay.Rules;
namespace AirPlay;

public interface ICourtTimes
{
    IEnumerable<Suggestion> Recommend(Player actor, DateTime now, IEnumerable<Venue> venues,
        IEnumerable<Booking> bookings, IEnumerable<Closure> closures, IEnumerable<Booking> joined,
        IEnumerable<int> usualHours, Team? team, IEnumerable<Seat> members);
}

public sealed class CourtTimes : ICourtTimes
{
    public IEnumerable<Suggestion> Recommend(Player actor, DateTime now, IEnumerable<Venue> venues,
        IEnumerable<Booking> bookings, IEnumerable<Closure> closures, IEnumerable<Booking> joined,
        IEnumerable<int> usualHours, Team? team, IEnumerable<Seat> members)
    {
        if (actor.Until > now || actor.BookingUntil > now || team != null && (team.Archived || team.CaptainId != actor.Id)) yield break;
        var today = Local(now).Date;
        var active = bookings.Where(b => b.Active()).ToArray();
        var mine = active.Where(b => b.OwnerId == actor.Id).ToArray();
        var live = mine.Count(b => b.End > now);
        var busy = mine.Concat(joined).ToArray();
        var daily = mine.ToLookup(b => Local(b.Start).Date);
        var reserved = active.ToLookup(b => b.VenueId);
        var blocked = closures.ToLookup(c => c.VenueId);
        var hours = usualHours.ToHashSet();
        static bool Declared(Player p) => p.Days != "" || p.Times != "";
        var peers = members.Where(s => team != null && s.TeamId == team.Id && s.Status == "Joined")
            .Select(s => s.Player).Where(p => p.Id != actor.Id && p.Visible && !(p.Until > now) && Declared(p)).ToArray();

        foreach (var v in venues.OrderBy(v => v.Id))
        {
            if (v.Status != "Available" || !v.Sport.Active || v.Minutes <= 0 || live >= v.Limit
                || team != null && team.SportId != v.SportId) continue;
            var days = reserved[v.Id].ToLookup(b => Local(b.Start).Date);
            for (var day = today; day <= today.AddDays(Math.Min(7, v.Window)); day = day.AddDays(1))
            {
                if (daily[day].Count() >= v.Daily) continue;
                var open = Utc(day.AddHours(v.Open));
                var close = Utc(day.AddHours(v.Close));
                var quiet = days[day].Count() * v.Minutes * 2 < (close - open).TotalMinutes;
                for (var start = open; start.AddMinutes(v.Minutes) <= close; start = start.AddMinutes(v.Minutes))
                {
                    var end = start.AddMinutes(v.Minutes);
                    if (start <= now || start < now.AddMinutes(v.Notice) || start > now.AddDays(v.Window)
                        || busy.Any(b => Overlap(start, end, b.Start, b.End))
                        || reserved[v.Id].Any(b => Overlap(start, end, b.Start, b.End))
                        || blocked[v.Id].Any(c => Overlap(start, end, c.Start, c.End))) continue;
                    var local = Local(start);
                    var reasons = new List<string> { "Available" };
                    int score = 30, possible = 40;
                    if (quiet) { score += 10; reasons.Add("Less than half booked that day"); }
                    if (Declared(actor))
                    {
                        possible += 35;
                        if (Recommendations.Preferred(actor, local)) { score += 35; reasons.Add("Fits your schedule"); }
                    }
                    if (hours.Count > 0)
                    {
                        possible += 15;
                        if (hours.Contains(local.Hour)) { score += 15; reasons.Add("Usual booking hour"); }
                    }
                    if (peers.Length > 0)
                    {
                        possible += 20;
                        int matches = peers.Count(p => Recommendations.Preferred(p, local));
                        score += 20 * matches / peers.Length;
                        reasons.Add($"{matches} of {peers.Length} teammate preferences match");
                    }
                    yield return new($"S{v.Id}/{start.Ticks}", $"{v.Name} / {local:ddd dd MMM, HH:mm}",
                        score * 100 / possible, string.Join(" · ", reasons));
                }
            }
        }
    }
}
