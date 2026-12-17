using static AirPlay.Rules;
namespace AirPlay;

public sealed record FacilityUsage(int VenueId, string Name, int Reserved, int Available, int Blocked)
{
    public double? Percent => Available > 0 ? 100d * Reserved / Available : null;

    public static FacilityUsage Calculate(Venue venue, DateTime from, DateTime through,
        IEnumerable<Closure> closures, IEnumerable<ReportRow> totals)
    {
        var periods = closures.Where(c => c.VenueId == venue.Id).OrderBy(c => c.Start).ToArray();
        var nominal = 0;
        var blocked = TimeSpan.Zero;
        for (var day = from.Date; day <= through.Date; day = day.AddDays(1))
        {
            var cursor = Utc(day.AddHours(venue.Open));
            var close = Utc(day.AddHours(venue.Close));
            nominal += (int)(close - cursor).TotalMinutes;
            foreach (var c in periods)
            {
                if (c.Start >= close) break;
                if (c.End <= cursor) continue;
                var left = c.Start > cursor ? c.Start : cursor;
                var right = c.End < close ? c.End : close;
                if (right <= left) continue;
                blocked += right - left;
                cursor = right;
            }
        }
        int reserved = totals.Where(x => x.VenueId == venue.Id && x.Status is "Confirmed" or "Completed").Sum(x => x.Minutes);
        int minutes = (int)blocked.TotalMinutes;
        return new(venue.Id, venue.Name, reserved, nominal - minutes, minutes);
    }
}
