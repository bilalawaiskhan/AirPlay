using Microsoft.EntityFrameworkCore;
namespace AirPlay;

public record StudentStats(int Joined, int Finished, int Organized, int Upcoming, int Present, int Absent, int Invitations)
{
    public string Rate => Present + Absent == 0 ? "No attendance marks" : $"{100.0 * Present / (Present + Absent):0.#}% attendance";

    public static async Task<StudentStats> Read(Store db, Player actor)
    {
        Rules.Require(!actor.Suspended());
        var now = DateTime.UtcNow;
        var games = db.Games.Where(g => !g.Cancelled && (g.Booking.Status == "Confirmed" || g.Booking.Status == "Completed"));
        var played = from s in db.Seats join g in games on s.GameId equals g.Id
                     where s.PlayerId == actor.Id && s.Status == "Joined"
                     select new { g.Booking.End, g.Booking.Start, s.Attendance };
        var counts = await played.GroupBy(x => 1).Select(g => new
        {
            Total = g.Count(), Finished = g.Count(x => x.End <= now), Upcoming = g.Count(x => x.Start > now),
            Present = g.Count(x => x.End <= now && x.Attendance == "Present"),
            Absent = g.Count(x => x.End <= now && x.Attendance == "Absent")
        }).SingleOrDefaultAsync();
        return new(counts?.Total ?? 0, counts?.Finished ?? 0, await games.CountAsync(g => g.Booking.OwnerId == actor.Id),
            counts?.Upcoming ?? 0, counts?.Present ?? 0, counts?.Absent ?? 0,
            await db.Seats.CountAsync(s => s.PlayerId == actor.Id && s.Status == "Invited" && s.Expires > now));
    }
}
