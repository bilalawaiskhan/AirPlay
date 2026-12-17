using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public sealed record ReportFilter(DateTime From, DateTime Through, int Venue = 0, int Sport = 0,
    string Status = "", string Department = "", string Match = "", string Interval = "Daily")
{
    public void Validate()
    {
        Require(From.Year > 1 && Through.Year < 9999 && From.Date <= Through.Date && (Through.Date - From.Date).Days <= 730,
            "Select a valid range within two years.");
        Require(Interval is "Daily" or "Weekly" or "Monthly" && Match is "" or "Cancelled" or "Scheduled or played"
            && Status is "" or "Confirmed" or "Pending" or "Cancelled" or "Completed" or "No-show" or "Rejected" or "Expired",
            "Choose valid report filters.");
    }
}

public sealed record ReportData(ReportFilter Filter, List<ReportRow> Totals, List<ReportRow> Trends, List<FacilityUsage> Usage)
{
    public static async Task<ReportData> Read(Store db, Player actor, ReportFilter filter)
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id));
        filter.Validate();
        var start = Utc(filter.From.Date);
        var end = Utc(filter.Through.Date.AddDays(1));
        var bookings = db.Bookings.Where(b => b.Start >= start && b.Start < end
            && (filter.Venue == 0 || b.VenueId == filter.Venue)
            && (filter.Sport == 0 || b.SportId == filter.Sport)
            && (filter.Status == "" || b.Status == filter.Status)
            && (filter.Department == "" || b.Owner.Department == filter.Department));
        if (filter.Match != "")
        {
            bool cancelled = filter.Match == "Cancelled";
            bookings = bookings.Where(b => db.Games.Any(g => g.BookingId == b.Id && g.Cancelled == cancelled));
        }
        var totals = await bookings.GroupBy(b => new { b.VenueId, Venue = b.Venue.Name, Sport = b.Sport.Name, b.Status })
            .OrderBy(g => g.Key.Venue).ThenBy(g => g.Key.Status)
            .Select(g => new ReportRow(g.Key.Venue, g.Key.Sport, g.Key.Status, g.Count(),
                g.Sum(b => EF.Functions.DateDiffMinute(b.Start, b.End))) { VenueId = g.Key.VenueId }).ToListAsync();
        var closures = await db.Closures.AsNoTracking().Where(c => c.Start < end && c.End > start).ToListAsync();
        var facilities = await db.Venues.AsNoTracking().Where(v => (filter.Venue == 0 || v.Id == filter.Venue)
            && (filter.Sport == 0 || v.SportId == filter.Sport || bookings.Any(b => b.VenueId == v.Id)))
            .OrderBy(v => v.Name).ToListAsync();
        var usage = facilities.Select(v => FacilityUsage.Calculate(v, filter.From, filter.Through, closures, totals)).ToList();
        var trends = await Analytics.Charts(db, actor, bookings, filter.Interval);
        var ids = bookings.Select(b => b.Id);
        var games = db.Games.Where(g => ids.Contains(g.BookingId));
        trends.AddRange(await games.GroupBy(g => g.Cancelled)
            .Select(g => new ReportRow("Matches", "", g.Key ? "Cancelled" : "Scheduled or played", g.Count(), 0)).ToListAsync());
        var matches = games.Where(g => !g.Cancelled).Select(g => g.Id);
        trends.AddRange(await db.Seats.Where(s => matches.Contains(s.GameId ?? 0) && s.Status == "Joined")
            .GroupBy(s => new { s.Player.Department, s.Attendance })
            .Select(g => new ReportRow("Participation", g.Key.Department, g.Key.Attendance == "" ? "Unmarked" : g.Key.Attendance, g.Count(), 0)).ToListAsync());
        if (filter.Venue == 0 && filter.Sport == 0 && filter.Status == "" && filter.Department == "" && filter.Match == "")
            trends.AddRange(await db.Ratings.Where(r => r.Created >= start && r.Created < end)
                .GroupBy(r => r.Choice).Select(g => new ReportRow("Feedback (all venues)", "", g.Key, g.Count(), 0)).ToListAsync());
        return new(filter, totals, trends, usage);
    }
}
