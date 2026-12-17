using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public static class Analytics
{
    public static async Task<List<ReportRow>> Charts(Store db, Player actor, IQueryable<Booking> bookings, string interval = "Daily")
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id));
        var groups = await bookings.GroupBy(b => new
        {
            Day = b.Start.AddHours(5).Date, Hour = b.Start.AddHours(5).Hour, b.Status, Sport = b.Sport.Name
        }).Select(g => new { g.Key, Count = g.Count(), Minutes = g.Sum(b => EF.Functions.DateDiffMinute(b.Start, b.End)) })
          .ToListAsync();
        var rows = new List<ReportRow>();
        DateTime Bucket(DateTime day) => interval switch
        {
            "Weekly" => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            "Monthly" => new DateTime(day.Year, day.Month, 1),
            _ => day
        };
        var unit = interval == "Weekly" ? "week" : interval == "Monthly" ? "month" : "day";
        foreach (var day in groups.GroupBy(x => Bucket(x.Key.Day)).OrderBy(g => g.Key))
        {
            var date = day.Key.ToString("yyyy-MM-dd");
            rows.Add(new("Bookings by " + unit, "", date, day.Sum(x => x.Count), day.Sum(x => x.Minutes)));
            var cancelled = day.Where(x => x.Key.Status == "Cancelled");
            rows.Add(new("Cancellations by play date", "", date, cancelled.Sum(x => x.Count), cancelled.Sum(x => x.Minutes)));
        }
        foreach (var hour in groups.GroupBy(x => x.Key.Hour).OrderByDescending(g => g.Sum(x => x.Count)).ThenBy(g => g.Key))
            rows.Add(new("Start hour (PKT)", "", $"{hour.Key:00}:00", hour.Sum(x => x.Count), hour.Sum(x => x.Minutes)));
        foreach (var status in groups.GroupBy(x => x.Key.Status).OrderBy(g => g.Key))
            rows.Add(new("Booking status", "", status.Key, status.Sum(x => x.Count), status.Sum(x => x.Minutes)));
        foreach (var sport in groups.GroupBy(x => x.Key.Sport).OrderByDescending(g => g.Sum(x => x.Count)).ThenBy(g => g.Key))
            rows.Add(new("Sport demand", "", sport.Key, sport.Sum(x => x.Count), sport.Sum(x => x.Minutes)));

        var ids = bookings.Select(b => b.Id);
        var players = await db.Seats.Where(s => s.Status == "Joined" && s.GameId != null && !s.Game!.Cancelled
            && ids.Contains(s.Game.BookingId)).GroupBy(s => s.Game!.Booking.Start.AddHours(5).Date)
            .OrderBy(g => g.Key).Select(g => new { Day = g.Key, Count = g.Count() }).ToListAsync();
        rows.AddRange(players.GroupBy(x => Bucket(x.Day)).Select(g =>
            new ReportRow("Joined seats by " + unit, "", g.Key.ToString("yyyy-MM-dd"), g.Sum(x => x.Count), 0)));
        return rows;
    }
}
