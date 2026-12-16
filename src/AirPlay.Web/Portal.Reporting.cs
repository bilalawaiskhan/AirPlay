using AirPlay;
using static AirPlay.Rules;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Forms;
namespace AirPlay.Web;

public partial class Portal
{
    DateTime fromDate = Local(DateTime.UtcNow).Date.AddDays(-30), through = Local(DateTime.UtcNow).Date.AddDays(7);
    int reportVenue, days, reportSport;
    string reportStatus = "", department = "", matchState = "";
    List<ReportRow> trends = [];
    string period = "";
    List<ReportRow> report = [];
    Weights weights = new();
    async Task LoadReports(Store db)
    {
        if (!admin) return;
        if (weights.Id == 0) weights = await db.Weightss.SingleAsync();
        if (through < fromDate || (through - fromDate).Days > 730) { message = "Select a valid range within two years."; report = []; trends = []; return; }
        var start = Utc(fromDate); var end = Utc(through.AddDays(1));
        days = (end - start).Days; period = $"{fromDate:d} – {through:d}";
        var filtered = db.Bookings.Where(b => b.Start >= start && b.Start < end && (reportVenue == 0 || b.VenueId == reportVenue)
        && (reportSport == 0 || b.SportId == reportSport) && (reportStatus == "" || b.Status == reportStatus) && (department == "" || b.Owner.Department == department));
        report = await filtered
        .GroupBy(b => new { Venue = b.Venue.Name, Sport = b.Sport.Name, b.Status }).Select(g => new ReportRow(g.Key.Venue, g.Key.Sport, g.Key.Status, g.Count(), g.Sum(b => EF.Functions.DateDiffMinute(b.Start, b.End)))).ToListAsync();
        await Trends(db, filtered, start, end);
    }
    async Task Trends(Store db, IQueryable<Booking> filtered, DateTime start, DateTime end)
    {
        trends = await filtered.GroupBy(b => b.Start.AddHours(5).Hour).OrderByDescending(g => g.Count()).Select(g => new ReportRow("Start hour (PKT)", "", g.Key.ToString(), g.Count(), g.Sum(x => EF.Functions.DateDiffMinute(x.Start, x.End)))).ToListAsync();
        var ids = filtered.Select(b => b.Id);
        var activities = db.Games.Where(g => ids.Contains(g.BookingId) && (matchState == "" || (matchState == "Cancelled" ? g.Cancelled : !g.Cancelled)));
        trends.AddRange(await activities.GroupBy(g => g.Cancelled).Select(g => new ReportRow("Matches", "", g.Key ? "Cancelled" : "Scheduled or played", g.Count(), 0)).ToListAsync());
        var matches = activities.Select(g => g.Id);
        trends.AddRange(await db.Seats.Where(s => matches.Contains(s.GameId ?? 0) && s.Status == "Joined").GroupBy(s => new { s.Player.Department, s.Attendance }).Select(g => new ReportRow("Participation", g.Key.Department, g.Key.Attendance == "" ? "Unmarked" : g.Key.Attendance, g.Count(), 0)).ToListAsync());
        trends.AddRange(await db.Ratings.Where(r => r.Created >= start && r.Created < end).GroupBy(r => r.Choice).Select(g => new ReportRow("Feedback (all venues)", "", g.Key, g.Count(), 0)).ToListAsync());
    }
    Task SaveWeights() => Change("Weights", "Ranking", async (db, p) =>
    {
        var values = new[] { weights.Sport, weights.Availability, weights.Position, weights.Skill, weights.History, weights.Space };
        Require(values.All(x => x >= 0 && x <= 100) && values.Sum() > 0, "Choose weights between 0 and 100 with at least one positive value.");
        db.Entry(await db.Weightss.SingleAsync()).CurrentValues.SetValues(weights);
    }, true);


}
