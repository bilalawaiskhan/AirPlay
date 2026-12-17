using Microsoft.EntityFrameworkCore;
using static AirPlay.Rules;
namespace AirPlay;

public record AdminOverview(int Students, int Active, int Today, int Pending, int Confirmed, int Cancelled,
    int Finished, int Upcoming, int Complaints, int NoShows, int Completed)
{
    public string NoShowRate => NoShows + Completed == 0 ? "No outcomes yet" : $"{100.0 * NoShows / (NoShows + Completed):0.#}%";

    public static async Task<AdminOverview> Read(Store db, Player actor)
    {
        Require(!actor.Suspended() && await PostMatch.IsAdmin(db, actor.Id));
        var now = DateTime.UtcNow;
        var day = Utc(Local(now).Date);
        var students = from p in db.Users join m in db.UserRoles on p.Id equals m.UserId
                       join r in db.Roles on m.RoleId equals r.Id where r.Name == "STUDENT" select p;
        var users = await students.GroupBy(p => 1).Select(g => new
            { Total = g.Count(), Active = g.Count(p => p.Until == null || p.Until <= now) }).SingleOrDefaultAsync();
        var bookings = await db.Bookings.GroupBy(b => b.Status).Select(g => new
            { Status = g.Key, Total = g.Count(), Today = g.Count(b => b.Start >= day && b.Start < day.AddDays(1)),
              Future = g.Count(b => b.Start > now) }).ToListAsync();
        int Count(string status) => bookings.FirstOrDefault(b => b.Status == status)?.Total ?? 0;
        var matches = await db.Games.Where(g => !g.Cancelled && (g.Booking.Status == "Confirmed" || g.Booking.Status == "Completed"))
            .GroupBy(g => 1).Select(g => new { Finished = g.Count(x => x.Booking.End <= now),
                Upcoming = g.Count(x => x.Booking.Start > now) }).SingleOrDefaultAsync();
        return new(users?.Total ?? 0, users?.Active ?? 0, bookings.Sum(b => b.Today),
            bookings.FirstOrDefault(b => b.Status == "Pending")?.Future ?? 0, Count("Confirmed"), Count("Cancelled"),
            matches?.Finished ?? 0, matches?.Upcoming ?? 0,
            await db.Tickets.CountAsync(t => t.Status == "Open" || t.Status == "In review"), Count("No-show"), Count("Completed"));
    }
}
